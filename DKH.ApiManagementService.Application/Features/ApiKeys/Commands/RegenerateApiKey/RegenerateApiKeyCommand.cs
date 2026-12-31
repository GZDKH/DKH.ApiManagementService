using MediatR;

namespace DKH.ApiManagementService.Application.Features.ApiKeys.Commands.RegenerateApiKey;

public sealed record RegenerateApiKeyCommand(Guid Id) : IRequest<RegenerateApiKeyResult>;
