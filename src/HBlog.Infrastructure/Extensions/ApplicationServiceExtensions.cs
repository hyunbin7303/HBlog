using HBlog.Application.Automapper;
using HBlog.Application.Services;
using HBlog.Domain.Repositories;
using HBlog.Infrastructure.Helpers;
using HBlog.Infrastructure.Repositories;
using HBlog.Infrastructure.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace HBlog.Infrastructure.Extensions
{
    public static class ApplicationServiceExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services){

            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IPostRepository, PostRepository>();
            services.AddScoped<ITagRepository, TagRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();

            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ITagService, TagService>();


            services.AddScoped<LogUserActivity>();
            services.AddSignalR();

            services.AddSingleton<PresenceTracker>();

            services.AddAutoMapper(o => o.AddProfile(typeof(AutoMapperProfiles)));
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AutoMapperProfiles).Assembly));
			return services;
        }

    }
}