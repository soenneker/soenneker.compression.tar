using Soenneker.Utils.Directory.Registrars;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Soenneker.Compression.Tar.Abstract;

namespace Soenneker.Compression.Tar.Registrars;

/// <summary>
/// A utility library dealing with Tar compression and decompression
/// </summary>
public static class TarUtilRegistrar
{
    /// <summary>
    /// Adds <see cref="ITarUtil"/> as a singleton service. <para/>
    /// </summary>
    /// <param name="services">Service collection that receives the registration.</param>
    /// <returns>The same service collection, so additional registrations can be chained.</returns>
    public static IServiceCollection AddTarUtilAsSingleton(this IServiceCollection services)
    {
        services.AddDirectoryUtilAsSingleton();
        services.TryAddSingleton<ITarUtil, TarUtil>();

        return services;
    }

    /// <summary>
    /// Adds <see cref="ITarUtil"/> as a scoped service. <para/>
    /// </summary>
    /// <param name="services">Service collection that receives the registration.</param>
    /// <returns>The same service collection, so additional registrations can be chained.</returns>
    public static IServiceCollection AddTarUtilAsScoped(this IServiceCollection services)
    {
        services.AddDirectoryUtilAsScoped();
        services.TryAddScoped<ITarUtil, TarUtil>();

        return services;
    }
}
