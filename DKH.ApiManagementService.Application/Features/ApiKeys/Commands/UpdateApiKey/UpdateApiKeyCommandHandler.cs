using DKH.ApiManagementService.Application.Abstractions;
using DKH.ApiManagementService.Application.Features.ApiKeys.Mappers;
using DKH.ApiManagementService.Contracts.ApiManagement.Models.ApiKey.v1;
using DKH.Platform.Exceptions;
using MediatR;

namespace DKH.ApiManagementService.Application.Features.ApiKeys.Commands.UpdateApiKey;

public sealed class UpdateApiKeyCommandHandler(IApiKeyRepository repository) : IRequestHandler<UpdateApiKeyCommand, ApiKeyModel>
{
    public async Task<ApiKeyModel> Handle(UpdateApiKeyCommand request, CancellationToken cancellationToken)
    {
        var entity = await repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw PlatformNotFoundException.WithMessage($"API key {request.Id} not found");

        entity.Update(
            request.Name,
            request.Description,
            request.Permissions,
            request.ExpiresAt,
            request.CustomerId,
            request.Environment,
            request.RateLimitTier);
        await repository.UpdateAsync(entity, cancellationToken);

        return entity.ToProto();
    }
}
