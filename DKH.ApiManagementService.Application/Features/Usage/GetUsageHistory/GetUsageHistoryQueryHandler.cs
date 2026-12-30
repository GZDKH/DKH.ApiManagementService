using DKH.ApiManagementService.Application.Abstractions;
using DKH.ApiManagementService.Application.Features.ApiKeys.Mappers;
using DKH.ApiManagementService.Contracts.ApiManagement.Models.ApiKeyUsage.v1;
using DKH.Platform.Grpc.Common.Types;
using Google.Protobuf.WellKnownTypes;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DKH.ApiManagementService.Application.Features.Usage.GetUsageHistory;

public sealed class GetUsageHistoryQueryHandler(IAppDbContext dbContext) : IRequestHandler<GetUsageHistoryQuery, GetUsageHistoryResult>
{
    public async Task<GetUsageHistoryResult> Handle(GetUsageHistoryQuery request, CancellationToken cancellationToken)
    {
        var query = dbContext.ApiKeyUsageRecords
            .AsNoTracking()
            .Where(x => x.ApiKeyId == request.ApiKeyId
                && x.Timestamp >= request.From
                && x.Timestamp <= request.To);

        var totalCount = await query.CountAsync(cancellationToken);
        var page = Math.Max(1, request.Page);
        var pageSize = request.PageSize;
        var skip = (long)(page - 1) * pageSize;
        if (totalCount == 0 || pageSize <= 0 || skip >= totalCount)
        {
            return new GetUsageHistoryResult([], totalCount);
        }

        var entities = await query
            .OrderByDescending(x => x.Timestamp)
            .ThenByDescending(x => x.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var records = entities.Select(static e => new ApiKeyUsageModel
        {
            Id = GuidValue.FromGuid(e.Id),
            ApiKeyId = GuidValue.FromGuid(e.ApiKeyId),
            Endpoint = e.Endpoint,
            StatusCode = e.StatusCode,
            IpAddress = e.IpAddress,
            UserAgent = e.UserAgent,
            Timestamp = Timestamp.FromDateTimeOffset(e.Timestamp),
            ResponseTimeMs = e.ResponseTimeMs,
            CustomerId = e.CustomerId.HasValue ? GuidValue.FromGuid(e.CustomerId.Value) : null,
            Environment = e.Environment.ToProtoEnvironment(),
            RateLimitTier = e.RateLimitTier.ToProtoRateLimitTier(),
            RateLimitRequestsPerMinute = e.RateLimitRequestsPerMinute,
        }).ToList();

        return new GetUsageHistoryResult(records, totalCount);
    }
}
