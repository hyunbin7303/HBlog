using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;
using MediatR;

namespace HBlog.Application.Commands.Connection;

public record CreateApiKeyCommand(Guid SiteId, string Name) : IRequest<ServiceResult<ApiKeyDto>>;

public class CreateApiKeyCommandHandler(IApiKeyRepository keys) : IRequestHandler<CreateApiKeyCommand, ServiceResult<ApiKeyDto>>
{
    public async Task<ServiceResult<ApiKeyDto>> Handle(CreateApiKeyCommand request, CancellationToken ct)
    {
        if ((await keys.ListAsync(request.SiteId, ct)).Count >= ApiKey.MaxPerSite)
            return ServiceResult.Fail<ApiKeyDto>(ServiceError.Conflict, $"A site can have up to {ApiKey.MaxPerSite} keys. Delete one you no longer use.");

        var key = ApiKey.Create(request.SiteId, request.Name);
        await keys.AddAsync(key, ct);
        return ServiceResult.Success(key.ToDto());
    }
}

public record DeleteApiKeyCommand(Guid SiteId, Guid KeyId) : IRequest<ServiceResult>;

public class DeleteApiKeyCommandHandler(IApiKeyRepository keys) : IRequestHandler<DeleteApiKeyCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(DeleteApiKeyCommand request, CancellationToken ct)
        => await keys.RemoveAsync(request.SiteId, request.KeyId, ct)
            ? ServiceResult.Success()
            : ServiceResult.Fail(ServiceError.NotFound, "Key not found.");
}

public record SetAllowedOriginsCommand(Guid SiteId, List<string> Origins) : IRequest<ServiceResult<AllowedOriginsDto>>;

public class SetAllowedOriginsCommandHandler(ISiteRepository sites) : IRequestHandler<SetAllowedOriginsCommand, ServiceResult<AllowedOriginsDto>>
{
    public async Task<ServiceResult<AllowedOriginsDto>> Handle(SetAllowedOriginsCommand request, CancellationToken ct)
    {
        var site = await sites.GetAsync(request.SiteId, ct);
        if (site is null)
            return ServiceResult.Fail<AllowedOriginsDto>(ServiceError.NotFound, "Site not found.");

        site.SetAllowedOrigins(request.Origins);
        await sites.TrySaveAsync(ct);
        return ServiceResult.Success(new AllowedOriginsDto(site.AllowedOrigins));
    }
}
