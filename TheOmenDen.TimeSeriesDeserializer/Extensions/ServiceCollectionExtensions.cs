using Microsoft.Extensions.DependencyInjection;
namespace TheOmenDen.TimeSeriesDeserializer.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTimeSeriesDeserializer<T>(this IServiceCollection services)
    {
        return services;
    }
}