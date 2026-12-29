using HBlog.Infrastructure.Authentications;
using HBlog.Application.Automapper;
using HBlog.Application.Media;
using HBlog.Application.Queries.Entries;
using HBlog.Application.Services;
using HBlog.Application.Queries.Public;
using HBlog.Domain.Repositories;
using HBlog.Infrastructure.Helpers;
using HBlog.Infrastructure.Media;
using HBlog.Infrastructure.Repositories;
using HBlog.Infrastructure.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HBlog.Infrastructure.Extensions
{
    public static class ApplicationServiceExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration config){

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ISiteRepository, SiteRepository>();
            services.AddScoped<IEntryRepository, EntryRepository>();
            services.AddScoped<IEntryReader, EntryReader>();
            services.AddScoped<IMediaRepository, MediaRepository>();
            services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
            services.AddScoped<IPublicReader, PublicReader>();
            services.AddScoped<IInviteRepository, InviteRepository>();
            services.AddScoped<InvitedSignUp>();
            services.AddScoped<PasswordResets>();
            services.Configure<MediaOptions>(config.GetSection(MediaOptions.SectionName));
            services.AddSingleton<IMediaStorage, S3MediaStorage>();
            services.AddSingleton<IImageProcessor, ImageProcessor>();

            services.AddScoped<IUserService, UserService>();


            services.AddScoped<LogUserActivity>();
            services.AddSignalR();

            services.AddSingleton<PresenceTracker>();

            services.AddAutoMapper(o => o.AddProfile(typeof(AutoMapperProfiles)));
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AutoMapperProfiles).Assembly));
			return services;
        }

    }
}