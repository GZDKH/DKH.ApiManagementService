using System.Buffers.Binary;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.ApiManagementService.Tests.Architecture.A71;

internal static class ApiManagementTransportInventory
{
    internal static (string Kind, string Route, IMethodSymbol Method)[] Discover(CSharpCompilation compilation, Func<string, string>? fullAssemblyPath = null)
    {
        const string controllerBase = "Microsoft.AspNetCore.Mvc.ControllerBase";
        const string httpMethodAttribute = "Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute";
        var ownerTypes = compilation.SyntaxTrees.SelectMany(tree => tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Select(node => compilation.GetSemanticModel(tree).GetDeclaredSymbol(node))).OfType<INamedTypeSymbol>()
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).ToArray();
        var program = compilation.SyntaxTrees.Single(tree => Path.GetFileName(tree.FilePath) == "Program.cs");
        var programModel = compilation.GetSemanticModel(program);
        var calls = program.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Select(node => programModel.GetOperation(node)).OfType<IInvocationOperation>().ToArray();
        var mapCalls = calls.Where(c => c.TargetMethod.Name.StartsWith("Map", StringComparison.Ordinal)).ToArray();
        Require(mapCalls.Length > 0 && mapCalls.All(c => c.TargetMethod.Name == "MapService"
            && c.TargetMethod.ContainingAssembly.Name == "DKH.Platform.Grpc"
            && c.TargetMethod.TypeArguments.Length == 1), "Unclassified mapped endpoint in Program.cs.");
        var grpcTypes = mapCalls.Select(c => (INamedTypeSymbol)c.TargetMethod.TypeArguments.Single()).ToArray();
        Require(grpcTypes.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).Count() == grpcTypes.Length, "Duplicate gRPC registration.");
        var grpcCandidates = ownerTypes.Where(t => t.GetMembers().OfType<IMethodSymbol>().Any(m => m.IsOverride && IsRpc(m))).ToArray();
        Require(grpcCandidates.ToHashSet(SymbolEqualityComparer.Default).SetEquals(grpcTypes), "gRPC registration/candidate mismatch.");
        var grpcConfig = calls.Where(c => c.TargetMethod.ContainingAssembly.Name == "DKH.Platform.Grpc"
            && c.TargetMethod.Name is "AddPlatformGrpc" or "ConfigureDefaultRoute").ToArray();
        Require(grpcConfig.Length == 2 && grpcConfig.Any(c => c.TargetMethod.Name == "ConfigureDefaultRoute")
            && calls.Count(c => c.TargetMethod.Name == "AddPlatformRestfulApi"
                && c.TargetMethod.ContainingAssembly.Name == "DKH.Platform.RestfulApi") == 1, "Unbound framework registration.");

        var entries = new List<(string Kind, string Route, IMethodSymbol Method)>();
        foreach (var type in ownerTypes.Where(t => IsDerived(t, controllerBase)))
        {
            Require(type.DeclaredAccessibility == Accessibility.Public && !type.IsAbstract
                && type.GetAttributes().Any(a => TypeName(a.AttributeClass) == "Microsoft.AspNetCore.Mvc.ApiControllerAttribute"),
                "Unclassified MVC controller " + TypeName(type));
            var prefix = GetAttributeString(type, "Microsoft.AspNetCore.Mvc.RouteAttribute");
            foreach (var method in type.GetMembers().OfType<IMethodSymbol>()
                .Where(m => m.MethodKind == MethodKind.Ordinary && m.DeclaredAccessibility == Accessibility.Public && !m.IsStatic
                    && !m.GetAttributes().Any(a => TypeName(a.AttributeClass) == "Microsoft.AspNetCore.Mvc.NonActionAttribute")))
            {
                var route = method.GetAttributes().Single(a => IsDerived(a.AttributeClass, httpMethodAttribute));
                var suffix = route.ConstructorArguments.Length == 0 ? null : (string?)route.ConstructorArguments.Single().Value;
                var verb = route.AttributeClass!.Name["Http".Length..^"Attribute".Length].ToUpperInvariant();
                entries.Add(("MVC", verb + " /" + string.Join("/", new[] { prefix, suffix }.OfType<string>()), method));
            }
        }

        foreach (var type in grpcTypes)
        {
            var generatedBase = type.BaseType!;
            Require(generatedBase.GetAttributes().Any(a => TypeName(a.AttributeClass) == "Grpc.Core.BindServiceMethodAttribute"),
                "Generated gRPC binding absent for " + TypeName(type));
            var generatedService = generatedBase.ContainingType;
            var serviceAssembly = compilation.References.OfType<PortableExecutableReference>().Single(reference =>
                SymbolEqualityComparer.Default.Equals(compilation.GetAssemblyOrModuleSymbol(reference), generatedService.ContainingAssembly)).FilePath
                ?? throw new InvalidOperationException("Missing compiler assembly path for " + TypeName(type));
            var serviceName = ServiceName(fullAssemblyPath?.Invoke(serviceAssembly) ?? serviceAssembly, generatedService.ContainingNamespace.ToDisplayString(), generatedService.Name);
            var expected = generatedBase.GetMembers().OfType<IMethodSymbol>().Where(IsRpc).ToArray();
            var actual = type.GetMembers().OfType<IMethodSymbol>().Where(m => m.IsOverride && IsRpc(m)).ToArray();
            Require(expected.Length != 0 && expected.ToHashSet(SymbolEqualityComparer.Default).SetEquals(actual.Select(m => m.OverriddenMethod)),
                "Generated/implemented RPC mismatch for " + serviceName);
            entries.AddRange(actual.Select(m => ("gRPC", $"/{serviceName}/{m.Name}", m)));
        }

        Require(entries.Count > 0 && entries.Select(e => e.Route).Distinct(StringComparer.Ordinal).Count() == entries.Count, "Duplicate endpoint.");
        return [.. entries.OrderBy(entry => entry.Kind, StringComparer.Ordinal)
            .ThenBy(entry => entry.Route, StringComparer.Ordinal)];
    }

    private static string ServiceName(string assemblyPath, string serviceNamespace, string serviceType)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        var type = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition).Single(t =>
            metadata.GetString(t.Name) == serviceType && metadata.GetString(t.Namespace) == serviceNamespace);
        var initializer = type.GetMethods().Select(metadata.GetMethodDefinition).Single(m => metadata.GetString(m.Name) == ".cctor");
        var il = pe.GetMethodBody(initializer.RelativeVirtualAddress).GetILBytes()!;
        Require(il.Length >= 10 && il[0] == 0x72 && il[5] == 0x80,
            "Generated gRPC static initializer lacks ldstr/stsfld for " + serviceType);
        var fieldHandle = (FieldDefinitionHandle)MetadataTokens.EntityHandle(BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(6, 4)));
        Require(metadata.GetString(metadata.GetFieldDefinition(fieldHandle).Name) == "__ServiceName",
            "Generated gRPC service-name field is unbound for " + serviceType);
        var value = metadata.GetUserString(MetadataTokens.UserStringHandle(BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(1, 4)) & 0x00ffffff));
        Require(value.Length > serviceType.Length && value.EndsWith("." + serviceType, StringComparison.Ordinal),
            "Invalid generated gRPC service name for " + serviceType);
        return value;
    }

    private static string TypeName(ITypeSymbol? type) => type?.ToDisplayString() ?? string.Empty;
    private static bool IsRpc(IMethodSymbol m) => m.MethodKind == MethodKind.Ordinary && m.DeclaredAccessibility == Accessibility.Public
        && m.Parameters.Length == 2 && TypeName(m.Parameters[1].Type) == "Grpc.Core.ServerCallContext";
    private static bool IsDerived(INamedTypeSymbol? type, string parent)
    {
        for (; type is not null; type = type.BaseType)
        {
            if (TypeName(type) == parent)
            {
                return true;
            }
        }

        return false;
    }
    private static string GetAttributeString(ISymbol symbol, string attribute) => (string)symbol.GetAttributes()
        .Single(a => TypeName(a.AttributeClass) == attribute).ConstructorArguments.Single().Value!;
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
