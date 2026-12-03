using Lab1Api.Repositories.Contracts;

namespace Lab1Api.Repositories;

public static class RepositoryServiceCollectionExtensions
{
    public static IServiceCollection AddRepositories(this IServiceCollection services) => services
        .AddScoped<IStudioRepository, StudioRepository>()
        .AddScoped<ITagRepository, TagRepository>()
        .AddScoped<IGameRepository, GameRepository>();
}