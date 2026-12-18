using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace DKH.ApiManagementService.Tests.Architecture.A71;

public sealed partial class TransportInventoryTests
{
    private const string ApiName = "DKH.ApiManagementService.Api";
    private static readonly (string Kind, string Route)[] ExpectedRoutes =
    [
        ("MVC", "GET /api/v1/developer-portal/documents"),
        ("MVC", "GET /api/v1/webhook-subscriptions"),
        ("MVC", "GET /api/v1/webhook-subscriptions/{id:guid}"),
        ("MVC", "POST /api/v1/webhook-subscriptions"),
        ("MVC", "POST /api/v1/webhook-subscriptions/{id:guid}/disable"),
        ("MVC", "POST /api/v1/webhook-subscriptions/{id:guid}/rotate-secret"),
        ("MVC", "PUT /api/v1/webhook-subscriptions/{id:guid}"),
        ("gRPC", "/proto.api_management.api.ai_provider_crud.v1.AiProviderCrudService/Create"),
        ("gRPC", "/proto.api_management.api.ai_provider_crud.v1.AiProviderCrudService/Delete"),
        ("gRPC", "/proto.api_management.api.ai_provider_crud.v1.AiProviderCrudService/Get"),
        ("gRPC", "/proto.api_management.api.ai_provider_crud.v1.AiProviderCrudService/List"),
        ("gRPC", "/proto.api_management.api.ai_provider_crud.v1.AiProviderCrudService/PermanentlyDelete"),
        ("gRPC", "/proto.api_management.api.ai_provider_crud.v1.AiProviderCrudService/ResolveActiveProvider"),
        ("gRPC", "/proto.api_management.api.ai_provider_crud.v1.AiProviderCrudService/Restore"),
        ("gRPC", "/proto.api_management.api.ai_provider_crud.v1.AiProviderCrudService/Update"),
        ("gRPC", "/proto.api_management.api.api_key_crud.v1.ApiKeysCrudService/CreateApiKey"),
        ("gRPC", "/proto.api_management.api.api_key_crud.v1.ApiKeysCrudService/DeleteApiKey"),
        ("gRPC", "/proto.api_management.api.api_key_crud.v1.ApiKeysCrudService/GetApiKey"),
        ("gRPC", "/proto.api_management.api.api_key_crud.v1.ApiKeysCrudService/ListApiKeys"),
        ("gRPC", "/proto.api_management.api.api_key_crud.v1.ApiKeysCrudService/PermanentlyDeleteApiKey"),
        ("gRPC", "/proto.api_management.api.api_key_crud.v1.ApiKeysCrudService/RegenerateApiKey"),
        ("gRPC", "/proto.api_management.api.api_key_crud.v1.ApiKeysCrudService/RestoreApiKey"),
        ("gRPC", "/proto.api_management.api.api_key_crud.v1.ApiKeysCrudService/UpdateApiKey"),
        ("gRPC", "/proto.api_management.api.api_key_query.v1.ApiKeyQueryService/CheckPermission"),
        ("gRPC", "/proto.api_management.api.api_key_query.v1.ApiKeyQueryService/ValidateApiKey"),
        ("gRPC", "/proto.api_management.api.api_key_usage.v1.ApiKeyUsageService/GetUsageHistory"),
        ("gRPC", "/proto.api_management.api.api_key_usage.v1.ApiKeyUsageService/GetUsageStats"),
        ("gRPC", "/proto.api_management.api.api_key_usage.v1.ApiKeyUsageService/RecordUsage"),
        ("gRPC", "/proto.api_management.api.module_catalog.v1.ModuleCatalogService/GetDependencyGraph"),
        ("gRPC", "/proto.api_management.api.module_catalog.v1.ModuleCatalogService/ListComponents"),
        ("gRPC", "/proto.api_management.api.module_catalog.v1.ModuleCatalogService/ListEditions"),
        ("gRPC", "/proto.api_management.api.module_entitlement.v1.ModuleEntitlementService/CheckEntitlement"),
        ("gRPC", "/proto.api_management.api.module_entitlement.v1.ModuleEntitlementService/ListEntitlements"),
        ("gRPC", "/proto.api_management.api.module_state.v1.ModuleStateService/DisableModule"),
        ("gRPC", "/proto.api_management.api.module_state.v1.ModuleStateService/EnableModule"),
        ("gRPC", "/proto.api_management.api.module_state.v1.ModuleStateService/GetModuleState"),
        ("gRPC", "/proto.api_management.api.module_state.v1.ModuleStateService/InstallModule"),
        ("gRPC", "/proto.api_management.api.module_state.v1.ModuleStateService/ReportComponent"),
        ("gRPC", "/proto.api_management.api.scope_token.v1.ScopeTokenService/IssueTemporaryScopeToken"),
        ("gRPC", "/proto.platform.authz.resource_access.v1.ResourceAccessGrantsService/BulkGrantAccess"),
        ("gRPC", "/proto.platform.authz.resource_access.v1.ResourceAccessGrantsService/BulkRevokeAccess"),
        ("gRPC", "/proto.platform.authz.resource_access.v1.ResourceAccessGrantsService/CheckAccess"),
        ("gRPC", "/proto.platform.authz.resource_access.v1.ResourceAccessGrantsService/GrantAccess"),
        ("gRPC", "/proto.platform.authz.resource_access.v1.ResourceAccessGrantsService/ListAllGrants"),
        ("gRPC", "/proto.platform.authz.resource_access.v1.ResourceAccessGrantsService/ListGrants"),
        ("gRPC", "/proto.platform.authz.resource_access.v1.ResourceAccessGrantsService/RevokeAccess"),
    ];

    private static readonly Lazy<Task<CSharpCompilation>> OwnerCompilation = new(LoadOwnerCompilationAsync);

    [Fact]
    public async Task Registered_HTTP_and_gRPC_inventory_matches_the_owner_contractAsync()
    {
        var compilation = await OwnerCompilation.Value;
        Assert.Equal(ExpectedRoutes, ApiManagementTransportInventory.Discover(compilation).Select(entry => (entry.Kind, entry.Route)));
    }

    [Fact]
    public async Task Compilable_Program_without_ScopeToken_registration_is_refusedAsync()
    {
        var compilation = await OwnerCompilation.Value;
        var program = compilation.SyntaxTrees.Single(tree => Path.GetFileName(tree.FilePath) == "Program.cs");
        var model = compilation.GetSemanticModel(program);
        var statement = program.GetRoot().DescendantNodes().OfType<ExpressionStatementSyntax>().Single(candidate =>
            model.GetOperation(candidate.Expression) is IInvocationOperation call
            && call.TargetMethod.Name == "MapService"
            && call.TargetMethod.ContainingAssembly.Name == "DKH.Platform.Grpc"
            && call.TargetMethod.TypeArguments.Single().Name == "ScopeTokenGrpcService");
        var changedProgram = program.WithRootAndOptions(
            program.GetRoot().RemoveNode(statement, SyntaxRemoveOptions.KeepNoTrivia)!, program.Options);
        var candidate = compilation.ReplaceSyntaxTree(program, changedProgram);
        RequireCompiles(candidate);

        var refusal = Assert.Throws<InvalidOperationException>(() => ApiManagementTransportInventory.Discover(candidate));
        Assert.Equal("gRPC registration/candidate mismatch.", refusal.Message);
    }

    private static async Task<CSharpCompilation> LoadOwnerCompilationAsync()
    {
        var project = FindApiProject();
        var directory = Path.GetDirectoryName(project)!;
        var configuration = typeof(TransportInventoryTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var options = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        string[] arguments =
        [
            "msbuild", project, "-nologo", "-nodeReuse:false", "-t:ResolveReferences", "-p:BuildProjectReferences=false",
            "-p:Configuration=" + configuration,
            "-getItem:Compile,ReferencePath",
            "-getProperty:AssemblyName,IntermediateOutputPath,DefineConstants,LangVersion",
        ];
        foreach (var argument in arguments)
        {
            options.ArgumentList.Add(argument);
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        using var process = Process.Start(options) ?? throw new InvalidOperationException("Unable to query ApiManagement API MSBuild inputs.");
        var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await Task.WhenAll(process.WaitForExitAsync(timeout.Token), stdout, stderr).WaitAsync(timeout.Token);
        }
        catch (OperationCanceledException error) when (timeout.IsCancellationRequested)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw new TimeoutException("ApiManagement API MSBuild failed to exit and close its output within one minute.", error);
        }

        var result = await stdout;
        Assert.True(process.ExitCode == 0, "ApiManagement API input resolution failed: " + result + await stderr);
        using var document = JsonDocument.Parse(result);
        var properties = document.RootElement.GetProperty("Properties");
        var items = document.RootElement.GetProperty("Items");
        Assert.Equal(ApiName, properties.GetProperty("AssemblyName").GetString());
        Assert.True(LanguageVersionFacts.TryParse(properties.GetProperty("LangVersion").GetString(), out var language));
        var defines = properties.GetProperty("DefineConstants").GetString()!
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(language).WithPreprocessorSymbols(defines);
        var globalUsings = Path.GetFullPath(Path.Combine(properties.GetProperty("IntermediateOutputPath").GetString()!,
            ApiName + ".GlobalUsings.g.cs"), directory);
        var sources = items.GetProperty("Compile").EnumerateArray()
            .Select(item => item.GetProperty("FullPath").GetString()!).Append(globalUsings).Distinct(StringComparer.Ordinal)
            .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), parseOptions, path));
        var references = items.GetProperty("ReferencePath").EnumerateArray().Select(item =>
        {
            var aliases = item.TryGetProperty("Aliases", out var value)
                ? value.GetString()!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                : [];
            var referenceOptions = aliases.Length == 0
                ? MetadataReferenceProperties.Assembly
                : MetadataReferenceProperties.Assembly.WithAliases(aliases);
            return MetadataReference.CreateFromFile(item.GetProperty("FullPath").GetString()!, referenceOptions);
        });
        var compilation = CSharpCompilation.Create(ApiName, sources, references,
            new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));
        RequireCompiles(compilation);
        return compilation;
    }

    private static string FindApiProject()
    {
        for (var parent = new DirectoryInfo(AppContext.BaseDirectory); parent is not null; parent = parent.Parent)
        {
            var project = Path.Combine(parent.FullName, ApiName, ApiName + ".csproj");
            if (File.Exists(project))
            {
                return project;
            }
        }

        throw new InvalidOperationException("ApiManagement API project not found from the owner test assembly.");
    }

    private static void RequireCompiles(CSharpCompilation compilation)
    {
        var errors = compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.Empty(errors);
    }
}
