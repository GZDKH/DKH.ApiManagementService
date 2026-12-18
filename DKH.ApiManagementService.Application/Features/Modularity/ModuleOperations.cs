using DKH.ApiManagementService.Application.Abstractions;
using DKH.ApiManagementService.Domain.Entities;
using DKH.ApiManagementService.Domain.Enums;
using DKH.Platform.Modularity;
using Microsoft.EntityFrameworkCore;

namespace DKH.ApiManagementService.Application.Features.Modularity;

public sealed record ModuleCatalogSnapshot(
    IReadOnlyList<(PlatformModuleManifest Manifest, ModuleLifecycleState? State)> Components,
    IReadOnlyList<ReportedModuleComponentEntity> ReportedComponents);

public sealed record ReportedComponentInput(string Id, string Kind, Dictionary<string, string> Name,
    string Version, Dictionary<string, string>? Description, string? Category,
    List<ReportedCapability> Provides, List<ReportedDependency> Requires,
    string? RequiresEntitlement, ModuleLifecycleState State);

public sealed class ModuleOperations(IAppDbContext dbContext, IModuleManifestSource manifestSource)
{
    public async Task<ModuleCatalogSnapshot> ListComponentsAsync(CancellationToken cancellationToken)
    {
        var components = await manifestSource.GetComponentsAsync(cancellationToken);
        var states = await dbContext.ModuleStates.AsNoTracking()
            .ToDictionaryAsync(x => x.ModuleId, x => x.State, cancellationToken);
        var directoryIds = new HashSet<string>(StringComparer.Ordinal);
        var directory = new List<(PlatformModuleManifest, ModuleLifecycleState?)>();
        foreach (var component in components)
        {
            directoryIds.Add(component.Id);
            directory.Add((component, states.TryGetValue(component.Id, out var state) ? state : null));
        }

        // Directory declarations win over side-load components reported by host services.
        var reported = await dbContext.ReportedModuleComponents.AsNoTracking().ToListAsync(cancellationToken);
        return new ModuleCatalogSnapshot(directory, [.. reported.Where(component => !directoryIds.Contains(component.ModuleId))]);
    }

    public Task<IReadOnlyList<PlatformEditionManifest>> ListEditionsAsync(CancellationToken cancellationToken)
        => manifestSource.GetEditionsAsync(cancellationToken);

    public async Task<PlatformModuleResolutionResult> GetDependencyGraphAsync(CancellationToken cancellationToken)
    {
        var components = await manifestSource.GetComponentsAsync(cancellationToken);
        var editions = await manifestSource.GetEditionsAsync(cancellationToken);
        return PlatformModuleDependencyResolver.Resolve(components, editions);
    }

    public async Task<IReadOnlyList<ModuleEntitlementEntity>> ListEntitlementsAsync(
        ModuleEntitlementScopeKind? scopeKind, string? scopeValue, CancellationToken cancellationToken)
    {
        var query = dbContext.ModuleEntitlements.AsNoTracking();
        if (scopeKind is not null)
        {
            query = query.Where(x => x.ScopeKind == scopeKind.Value && x.ScopeValue == scopeValue);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<ModuleStateEntity> InstallAsync(string moduleId, string version, CancellationToken cancellationToken)
    {
        var entity = await dbContext.ModuleStates.FirstOrDefaultAsync(x => x.ModuleId == moduleId, cancellationToken);
        if (entity is null)
        {
            entity = ModuleStateEntity.Create(moduleId, version, ModuleLifecycleState.Installed);
            dbContext.ModuleStates.Add(entity);
        }
        else
        {
            entity.Install(version);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task ReportComponentAsync(ReportedComponentInput component, CancellationToken cancellationToken)
    {
        var entity = await dbContext.ReportedModuleComponents.FirstOrDefaultAsync(x => x.ModuleId == component.Id, cancellationToken);
        if (entity is null)
        {
            entity = ReportedModuleComponentEntity.Create(component.Id, component.Kind, component.Name, component.Version,
                component.Description, component.Category, component.Provides, component.Requires, component.RequiresEntitlement, component.State);
            dbContext.ReportedModuleComponents.Add(entity);
        }
        else
        {
            entity.Update(component.Kind, component.Name, component.Version, component.Description, component.Category,
                component.Provides, component.Requires, component.RequiresEntitlement, component.State);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<ModuleStateEntity?> EnableAsync(string moduleId, CancellationToken cancellationToken)
        => TransitionAsync(moduleId, entity => entity.Enable(), cancellationToken);

    public Task<ModuleStateEntity?> DisableAsync(string moduleId, CancellationToken cancellationToken)
        => TransitionAsync(moduleId, entity => entity.Disable(), cancellationToken);

    public async Task<ModuleStateEntity?> GetStateAsync(string moduleId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.ModuleStates.AsNoTracking().FirstOrDefaultAsync(x => x.ModuleId == moduleId, cancellationToken);
        if (entity is not null)
        {
            return entity;
        }

        // A deployed manifest supplies an enabled default until an operator records explicit state.
        var components = await manifestSource.GetComponentsAsync(cancellationToken);
        var manifest = components.FirstOrDefault(component => string.Equals(component.Id, moduleId, StringComparison.Ordinal));
        return manifest is null ? null : ModuleStateEntity.Create(manifest.Id, manifest.Version, ModuleLifecycleState.Enabled);
    }

    private async Task<ModuleStateEntity?> TransitionAsync(string moduleId, Action<ModuleStateEntity> transition, CancellationToken cancellationToken)
    {
        var entity = await dbContext.ModuleStates.FirstOrDefaultAsync(x => x.ModuleId == moduleId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        transition(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }
}
