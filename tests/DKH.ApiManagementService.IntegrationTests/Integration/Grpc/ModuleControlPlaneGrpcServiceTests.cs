using DKH.ApiManagementService.Api.Grpc.Services;
using DKH.ApiManagementService.Application;
using DKH.ApiManagementService.Application.Abstractions;
using DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleCatalog.v1;
using DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleEntitlement.v1;
using DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleState.v1;
using DKH.ApiManagementService.Domain.Entities;
using DKH.ApiManagementService.Domain.Enums;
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

    [Fact]
    public async Task DependencyGraph_ResolvesDependenciesBeforeConsumersAsync()
    {
        var directory = Directory.CreateTempSubdirectory("dkh-graph-");
        try
        {
            var consumer = directory.CreateSubdirectory("consumer");
            var provider = directory.CreateSubdirectory("provider");
            await File.WriteAllTextAsync(Path.Combine(consumer.FullName, "module.json"),
                /*lang=json,strict*/
                """{"id":"dkh.consumer","kind":"service","name":{"en":"Consumer"},"version":"1.0.0","requires":[{"capabilityId":"sample.capability"}]}""");
            await File.WriteAllTextAsync(Path.Combine(provider.FullName, "module.json"),
                /*lang=json,strict*/
                """{"id":"dkh.provider","kind":"service","name":{"en":"Provider"},"version":"1.0.0","provides":[{"id":"sample.capability"}]}""");
            await using var factory = CreateFactory(manifestsDirectory: directory.FullName, caller: Caller.Anonymous);
            var client = this.CreateGrpcClient<CatalogClient, GrpcTestExceptionPolicy>(factory);

            var graph = await client.GetDependencyGraphAsync(new GetDependencyGraphRequest());

            graph.OrderedComponentIds.Should().Equal("dkh.provider", "dkh.consumer");
            graph.Problems.Should().BeEmpty();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ListEditions_ReturnsManifestPayloadInSourceOrderAsync()
    {
        var directory = Directory.CreateTempSubdirectory("dkh-editions-");
        try
        {
            foreach (var id in new[] { "second", "first" })
            {
                var edition = directory.CreateSubdirectory(id);
                await File.WriteAllTextAsync(Path.Combine(edition.FullName, "edition.json"),
                    $$"""{"id":"{{id}}","name":{"en":"Edition {{id}}"},"components":["dkh.second","dkh.first"],"requiresEntitlement":"edition.{{id}}"}""");
            }

            await using var factory = CreateFactory(manifestsDirectory: directory.FullName, caller: Caller.Anonymous);
            var client = this.CreateGrpcClient<CatalogClient, GrpcTestExceptionPolicy>(factory);
            var manifests = await factory.Services.GetRequiredService<IModuleManifestSource>().GetEditionsAsync();
            var response = await client.ListEditionsAsync(new ListEditionsRequest());

            response.Editions.Select(item => item.Id).Should().Equal(manifests.Select(item => item.Id));
            response.Editions.Select(item => item.Id).Should().BeEquivalentTo("first", "second");
            foreach (var edition in response.Editions)
            {
                edition.Name.Values["en"].Should().Be($"Edition {edition.Id}");
                edition.ComponentIds.Should().Equal("dkh.second", "dkh.first");
                edition.RequiresEntitlement.Should().Be($"edition.{edition.Id}");
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task DisableModule_MissingAndReplayPreserveLifecycleAsync()
    {
        await using var factory = CreateFactory();
        var client = this.CreateGrpcClient<StateClient, GrpcTestExceptionPolicy>(factory);
        var request = new DisableModuleRequest { ModuleId = "dkh.sample" };
        var missing = async () => await client.DisableModuleAsync(request);
        var error = await missing.Should().ThrowAsync<RpcException>();
        error.Which.StatusCode.Should().Be(StatusCode.NotFound);
        error.Which.Status.Detail.Should().Be("Module 'dkh.sample' is not installed.");

        await client.InstallModuleAsync(new InstallModuleRequest { ModuleId = request.ModuleId, Version = "1.0.0" });
        await client.EnableModuleAsync(new EnableModuleRequest { ModuleId = request.ModuleId });
        var first = await client.DisableModuleAsync(request);
        var replay = await client.DisableModuleAsync(request);
        first.State.Should().Be(ProtoModule.ModuleState.Disabled);
        replay.Should().Be(first);
        (await client.GetModuleStateAsync(new GetModuleStateRequest { ModuleId = request.ModuleId })).Should().Be(first);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.ModuleStates.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task InstallModule_RepeatUpdatesVersionWithoutDuplicateAsync()
    {
        await using var factory = CreateFactory();
        var client = this.CreateGrpcClient<StateClient, GrpcTestExceptionPolicy>(factory);
        var request = new InstallModuleRequest { ModuleId = "dkh.sample", Version = "1.0.0" };
        await client.InstallModuleAsync(request);
        request.Version = "2.0.0";
        var updated = await client.InstallModuleAsync(request);
        var replay = await client.InstallModuleAsync(request);
        updated.State.Should().Be(ProtoModule.ModuleState.Installed);
        updated.Version.Should().Be("2.0.0");
        replay.Should().Be(updated);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.ModuleStates.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ReportComponent_AnonymousCreateUpdateAndReplayUpsertOneRowAsync()
    {
        await using var factory = CreateFactory(caller: Caller.Anonymous);
        var state = this.CreateGrpcClient<StateClient, GrpcTestExceptionPolicy>(factory);
        var catalog = this.CreateGrpcClient<CatalogClient, GrpcTestExceptionPolicy>(factory);
        var component = new ProtoModule.ModuleComponentModel
        {
            Id = "dkh.plugin",
            Kind = ProtoModule.ModuleKind.Plugin,
            Version = "1.0.0",
            State = ProtoModule.ModuleState.Enabled,
            Category = "Payments",
            Name = new ProtoModule.LocalizedText { Values = { ["en"] = "Plugin" } },
        };
        var request = new ReportComponentRequest { Component = component };
        (await state.ReportComponentAsync(request)).Should().Be(component);
        component.Version = "2.0.0";
        component.Name.Values["en"] = "Updated plugin";
        component.Provides.Add(new ProtoModule.ModuleCapability { Id = "sample.capability", Version = "2.0.0" });
        (await state.ReportComponentAsync(request)).Should().Be(component);
        (await state.ReportComponentAsync(request)).Should().Be(component);

        var result = (await catalog.ListComponentsAsync(new ListComponentsRequest())).Components.Should().ContainSingle(item => item.Id == component.Id).Subject;
        result.Id.Should().Be(component.Id);
        result.Kind.Should().Be(component.Kind);
        result.Version.Should().Be(component.Version);
        result.Name.Should().Be(component.Name);
        result.Provides.Should().Equal(component.Provides);
        result.State.Should().Be(component.State);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.ReportedModuleComponents.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ListEntitlements_ReturnsAllOrOnlyExactScopeAsync()
    {
        await using var factory = CreateFactory();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.ModuleEntitlements.AddRange(
                ModuleEntitlementEntity.Create(ModuleEntitlementScopeKind.Deployment, null, "global"),
                ModuleEntitlementEntity.Create(ModuleEntitlementScopeKind.Tenant, "alpha", "tenant-alpha", false),
                ModuleEntitlementEntity.Create(ModuleEntitlementScopeKind.Tenant, "beta", "tenant-beta"),
                ModuleEntitlementEntity.Create(ModuleEntitlementScopeKind.Storefront, "alpha", "storefront-alpha"));
            await db.SaveChangesAsync();
        }

        var client = this.CreateGrpcClient<EntitlementClient, GrpcTestExceptionPolicy>(factory);
        var all = await client.ListEntitlementsAsync(new ListEntitlementsRequest());
        all.Entitlements.Select(item => item.ModuleId).Should().BeEquivalentTo("global", "tenant-alpha", "tenant-beta", "storefront-alpha");
        var tenant = await client.ListEntitlementsAsync(new ListEntitlementsRequest
        {
            Scope = new ProtoModule.ModuleScope { Kind = ProtoModule.ModuleScopeKind.Tenant, Value = "alpha" },
        });
        var selected = tenant.Entitlements.Should().ContainSingle().Subject;
        selected.ModuleId.Should().Be("tenant-alpha");
        selected.Granted.Should().BeFalse();
        selected.Scope.Value.Should().Be("alpha");
        var deployment = await client.ListEntitlementsAsync(new ListEntitlementsRequest
        {
            Scope = new ProtoModule.ModuleScope { Kind = ProtoModule.ModuleScopeKind.Deployment },
        });
        deployment.Entitlements.Should().ContainSingle().Which.ModuleId.Should().Be("global");
    }
}
