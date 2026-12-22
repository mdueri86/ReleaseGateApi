using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReleaseGateApi.Domain.Abstractions;

namespace ReleaseGateApi.Data;

public static class DataServiceCollectionExtensions
{
    public static IServiceCollection AddReleaseGateData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ReleaseGateDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IReleaseRepository, ReleaseRepository>();
        return services;
    }
}
