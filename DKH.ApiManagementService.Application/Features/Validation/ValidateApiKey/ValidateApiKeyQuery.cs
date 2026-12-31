using MediatR;

namespace DKH.ApiManagementService.Application.Features.Validation.ValidateApiKey;

public sealed record ValidateApiKeyQuery(string RawKey) : IRequest<ValidateApiKeyResult>;
