using DKH.ApiManagementService.Api.Grpc.Services;
using DKH.ApiManagementService.Application;
using DKH.ApiManagementService.Application.Abstractions;
using DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleCatalog.v1;
using DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleEntitlement.v1;
using DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleState.v1;
using DKH.ApiManagementService.Infrastructure.Modularity;
using DKH.ApiManagementService.Infrastructure.Persistence;
using DKH.Platform.Authorization;
using DKH.Platform.Domain.Events;
using DKH.Platform.Grpc.IntegrationTesting;
using DKH.Platform.Identity;
using DKH.Platform.IntegrationTesting;
using DKH.Platform.Modularity;
using FluentAssertions;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using CatalogClient = DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleCatalog.v1.ModuleCatalogService.ModuleCatalogServiceClient;
using EntitlementClient = DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleEntitlement.v1.ModuleEntitlementService.ModuleEntitlementServiceClient;
using ProtoModule = DKH.ApiManagementService.Contracts.ApiManagement.Models.Module.v1;
using StateClient = DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleState.v1.ModuleStateService.ModuleStateServiceClient;

namespace DKH.ApiManagementService.IntegrationTests.Integration.Grpc;

[Trait("Category", "Integration")]
public class ModuleControlPlaneGrpcServiceTests : PlatformIntegrationTest
{
    private enum Caller
    {
        SuperAdmin,
        NonAdmin,
        Anonymous,
    }

    private PlatformGrpcTestFactory<GrpcTestExceptionPolicy> CreateFactory(
        string? manifestsDirectory = null,
        Caller caller = Caller.SuperAdmin,
        params string[] enabledModules)
    {
        var dbName = $"apimgmt-module-{Guid.NewGuid()}";

        var settings = new Dictionary<string, string?>();
        for (var i = 0; i < enabledModules.Length; i++)
        {
            settings[$"{PlatformConfigurationModuleEntitlementProvider.ConfigurationKey}:{i}"] = enabledModules[i];
        }

        if (manifestsDirectory is not null)
        {
            settings["Modularity:ManifestsDirectory"] = manifestsDirectory;
        }

        var factory = this.CreatePlatformGrpcTest<GrpcTestExceptionPolicy>(
                platformBuilder => platformBuilder
                    .AddPlatformAuthorization(policies => policies.AddRolePolicy(
                        "ApiManagementAdminAccess",
                        PlatformRoles.Realm.SuperAdmin)),
                configurationBuilder => configurationBuilder.AddInMemoryCollection(settings),
                typeof(ModuleCatalogGrpcService),
                typeof(ModuleStateGrpcService),
                typeof(ModuleEntitlementGrpcService))
            .WithPlatformConfiguration(services =>
            {
                services.AddApplication(new ConfigurationBuilder().Build());
                services.AddSingleton(new Dictionary<Type, object>());

                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
                services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

                services.AddSingleton(Substitute.For<IPlatformDomainEventDispatcher>());
                services.AddSingleton(Substitute.For<IPlatformCurrentUser>());

                services.AddSingleton<IModuleManifestSource, DirectoryModuleManifestSource>();
                services.AddSingleton<IPlatformModuleEntitlementProvider, PlatformConfigurationModuleEntitlementProvider>();
            });

        return caller switch
        {
            Caller.Anonymous => factory.WithAnonymousUser(),
            Caller.NonAdmin => factory.WithAuthenticatedUser(
                userId: Guid.NewGuid(),
                username: "non-admin",
                email: "non-admin@dkh.local",
                roles: [],
                permissions: [],
                tenantId: null,
                additionalClaims: []),
            _ => factory.WithAuthenticatedUser(
                userId: Guid.NewGuid(),
                username: "test-user",
                email: "test@dkh.local",
                roles: [PlatformRoles.Realm.SuperAdmin],
                permissions: [],
                tenantId: null,
                additionalClaims: []),
        };
    }

    [Fact]
    public async Task InstallModule_ThenGetState_ReturnsInstalledAsync()
    {
        await using var factory = CreateFactory();
        var client = this.CreateGrpcClient<StateClient, GrpcTestExceptionPolicy>(factory);

        await client.InstallModuleAsync(new InstallModuleRequest { ModuleId = "dkh.logistics", Version = "1.4.0" });
        var state = await client.GetModuleStateAsync(new GetModuleStateRequest { ModuleId = "dkh.logistics" });

        state.State.Should().Be(ProtoModule.ModuleState.Installed);
        state.Version.Should().Be("1.4.0");
    }

    [Fact]
    public async Task EnableModule_TransitionsStateToEnabledAsync()
    {
        await using var factory = CreateFactory();
        var client = this.CreateGrpcClient<StateClient, GrpcTestExceptionPolicy>(factory);

        await client.InstallModuleAsync(new InstallModuleRequest { ModuleId = "dkh.logistics", Version = "1.4.0" });
        await client.EnableModuleAsync(new EnableModuleRequest { ModuleId = "dkh.logistics" });
        var state = await client.GetModuleStateAsync(new GetModuleStateRequest { ModuleId = "dkh.logistics" });

        state.State.Should().Be(ProtoModule.ModuleState.Enabled);
    }

    [Fact]
    public async Task GetModuleState_ManifestPresentWithoutRecord_DefaultsToEnabledAsync()
    {
        // A module shipped as a manifest is deployed → Enabled by default, with NO InstallModule call.
        // This is what keeps the nav-mapped sections (navigation.ts capabilityModuleId) visible after
        // activation, instead of Discovered → hidden (the 2026-06-05 regression).
        var directory = Directory.CreateTempSubdirectory("dkh-modules-").FullName;
        await File.WriteAllTextAsync(
            Path.Combine(directory, "module.json"),
                                 /*lang=json,strict*/
                                 """{ "id": "dkh.product-catalog", "kind": "service", "name": { "en": "Catalog" }, "version": "3.15.0" }""");

        await using var factory = CreateFactory(manifestsDirectory: directory, caller: Caller.Anonymous);
        var client = this.CreateGrpcClient<StateClient, GrpcTestExceptionPolicy>(factory);

        var state = await client.GetModuleStateAsync(new GetModuleStateRequest { ModuleId = "dkh.product-catalog" });

        state.State.Should().Be(ProtoModule.ModuleState.Enabled);
        state.Version.Should().Be("3.15.0");
    }

    [Fact]
    public async Task CheckEntitlement_ReflectsConfiguredEnabledModulesAsync()
    {
        await using var factory = CreateFactory(manifestsDirectory: null, enabledModules: "dkh.test-enabled");
        var client = this.CreateGrpcClient<EntitlementClient, GrpcTestExceptionPolicy>(factory);

        var granted = await client.CheckEntitlementAsync(new CheckEntitlementRequest { ModuleId = "dkh.test-enabled" });
        var denied = await client.CheckEntitlementAsync(new CheckEntitlementRequest { ModuleId = "dkh.ai.claude" });

        granted.Granted.Should().BeTrue();
        denied.Granted.Should().BeFalse();
    }

    [Fact]
    public async Task CheckEntitlement_AllowsAnonymousCaller_ForRuntimeGateAsync()
    {
        await using var factory = CreateFactory(
            manifestsDirectory: null,
            caller: Caller.Anonymous,
            enabledModules: "dkh.test-enabled");
        var client = this.CreateGrpcClient<EntitlementClient, GrpcTestExceptionPolicy>(factory);

        var response = await client.CheckEntitlementAsync(new CheckEntitlementRequest { ModuleId = "dkh.test-enabled" });

        response.Granted.Should().BeTrue();
    }

    [Fact]
    public async Task ListComponents_IngestsManifestsFromDirectoryAsync()
    {
        var directory = Directory.CreateTempSubdirectory("dkh-modules-").FullName;
        await File.WriteAllTextAsync(
            Path.Combine(directory, "module.json"),
                                 /*lang=json,strict*/
                                 """{ "id": "dkh.logistics", "kind": "service", "name": { "en": "Logistics" }, "version": "1.4.0", "requiresEntitlement": "logistics" }""");

        await using var factory = CreateFactory(manifestsDirectory: directory);
        var client = this.CreateGrpcClient<CatalogClient, GrpcTestExceptionPolicy>(factory);

        var response = await client.ListComponentsAsync(new ListComponentsRequest());

        var component = response.Components.Should().ContainSingle().Subject;
        component.Id.Should().Be("dkh.logistics");
        component.Kind.Should().Be(ProtoModule.ModuleKind.Service);
        component.RequiresEntitlement.Should().Be("logistics");
        component.State.Should().Be(ProtoModule.ModuleState.Discovered);
    }

    [Fact]
    public async Task ListComponents_SurfacesPluginAlongsideService_WithPluginKindAsync()
    {
        // Phase 8: a loaded plugin must appear in the unified catalog as kind=plugin — alongside
        // services — so the control plane sees plugins and services through one ListComponents view.
        var directory = Directory.CreateTempSubdirectory("dkh-modules-").FullName;
        var serviceDir = Directory.CreateDirectory(Path.Combine(directory, "services", "dkh.logistics")).FullName;
        var pluginDir = Directory.CreateDirectory(Path.Combine(directory, "plugins", "dkh.ai.claude")).FullName;
        await File.WriteAllTextAsync(
            Path.Combine(serviceDir, "module.json"),
                                 /*lang=json,strict*/
                                 """{ "id": "dkh.logistics", "kind": "service", "name": { "en": "Logistics" }, "version": "1.4.0", "requiresEntitlement": "logistics" }""");
        await File.WriteAllTextAsync(
            Path.Combine(pluginDir, "module.json"),
                                 /*lang=json,strict*/
                                 """{ "id": "dkh.ai.claude", "kind": "plugin", "name": { "en": "Claude AI" }, "version": "0.1.0", "requiresEntitlement": "ai.assistant", "provides": [ { "id": "ai.provider.claude" } ] }""");

        await using var factory = CreateFactory(manifestsDirectory: directory);
        var client = this.CreateGrpcClient<CatalogClient, GrpcTestExceptionPolicy>(factory);

        var response = await client.ListComponentsAsync(new ListComponentsRequest());

        response.Components.Should().HaveCount(2);

        var plugin = response.Components.Should().ContainSingle(component => component.Id == "dkh.ai.claude").Subject;
        plugin.Kind.Should().Be(ProtoModule.ModuleKind.Plugin);
        plugin.RequiresEntitlement.Should().Be("ai.assistant");
        plugin.State.Should().Be(ProtoModule.ModuleState.Discovered);
        plugin.Provides.Should().ContainSingle(capability => capability.Id == "ai.provider.claude");

        response.Components.Should().ContainSingle(component => component.Id == "dkh.logistics")
            .Which.Kind.Should().Be(ProtoModule.ModuleKind.Service);
    }

    [Fact]
    public async Task ListCatalog_AllowsAnonymousCaller_ForCapabilitiesManifestAsync()
    {
        var directory = Directory.CreateTempSubdirectory("dkh-modules-").FullName;
        await File.WriteAllTextAsync(
            Path.Combine(directory, "module.json"),
                                 /*lang=json,strict*/
                                 """{ "id": "dkh.logistics", "kind": "service", "name": { "en": "Logistics" }, "version": "1.4.0", "requiresEntitlement": "logistics" }""");

        await using var factory = CreateFactory(manifestsDirectory: directory, caller: Caller.Anonymous);
        var client = this.CreateGrpcClient<CatalogClient, GrpcTestExceptionPolicy>(factory);

        // The gateways proxy these reads without admin authority — they must resolve anonymously
        // so the capabilities endpoint can never 403.
        var components = await client.ListComponentsAsync(new ListComponentsRequest());
        var editions = await client.ListEditionsAsync(new ListEditionsRequest());

        components.Components.Should().ContainSingle(component => component.Id == "dkh.logistics");
        editions.Editions.Should().BeEmpty();
    }

    [Fact]
    public async Task GetModuleState_AllowsAnonymousCaller_ReachesHandlerAsync()
    {
        await using var factory = CreateFactory(caller: Caller.Anonymous);
        var client = this.CreateGrpcClient<StateClient, GrpcTestExceptionPolicy>(factory);

        var act = async () => await client.GetModuleStateAsync(new GetModuleStateRequest { ModuleId = "dkh.unknown" });

        // NotFound (not PermissionDenied / Unauthenticated) proves the anonymous call reached the
        // handler — the module simply has no recorded state.
        var exception = await act.Should().ThrowAsync<RpcException>();
        exception.Which.StatusCode.Should().Be(StatusCode.NotFound);
    }

    [Fact]
    public async Task InstallModule_StillRequiresAdmin_RejectsNonAdminCallerAsync()
    {
        await using var factory = CreateFactory(caller: Caller.NonAdmin);
        var client = this.CreateGrpcClient<StateClient, GrpcTestExceptionPolicy>(factory);

        var act = async () => await client.InstallModuleAsync(
            new InstallModuleRequest { ModuleId = "dkh.logistics", Version = "1.4.0" });

        var exception = await act.Should().ThrowAsync<RpcException>();
        exception.Which.StatusCode.Should().Be(StatusCode.PermissionDenied);
    }

    [Fact]
    public async Task ListEntitlements_StillRequiresAdmin_RejectsNonAdminCallerAsync()
    {
        await using var factory = CreateFactory(caller: Caller.NonAdmin);
        var client = this.CreateGrpcClient<EntitlementClient, GrpcTestExceptionPolicy>(factory);

        var act = async () => await client.ListEntitlementsAsync(new ListEntitlementsRequest());

        var exception = await act.Should().ThrowAsync<RpcException>();
        exception.Which.StatusCode.Should().Be(StatusCode.PermissionDenied);
    }
}
