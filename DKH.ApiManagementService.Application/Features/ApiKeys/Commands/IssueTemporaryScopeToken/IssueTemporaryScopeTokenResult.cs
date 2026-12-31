namespace DKH.ApiManagementService.Application.Features.ApiKeys.Commands.IssueTemporaryScopeToken;

public sealed record IssueTemporaryScopeTokenResult(string RawToken, DateTimeOffset ExpiresAt);
