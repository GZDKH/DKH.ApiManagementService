using DKH.ApiManagementService.Application.Features.ApiKeys.Queries.GetApiKey;

namespace DKH.ApiManagementService.Tests;

public sealed class ApplicationTransportBoundaryTests
{
    [Fact]
    public void ApplicationAssembly_DoesNotReferenceGrpcCore()
    {
        var referencedNames = typeof(GetApiKeyQueryHandler).Assembly
            .GetReferencedAssemblies()
            .Select(static assembly => assembly.Name)
            .ToArray();

        Assert.DoesNotContain("Grpc.Core", referencedNames);
        Assert.DoesNotContain("Grpc.Core.Api", referencedNames);
    }
}
