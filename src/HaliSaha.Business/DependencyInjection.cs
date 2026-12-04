using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddHaliSahaBusiness(this IServiceCollection services)
    {
        services.AddHttpClient<IGeminiAiService, GeminiAiService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISahaService, SahaService>();
        services.AddScoped<IMusteriService, MusteriService>();
        services.AddScoped<IRezervasyonService, RezervasyonService>();
        services.AddScoped<IUrunService, UrunService>();
        services.AddScoped<ISatisService, SatisService>();
        services.AddScoped<IAnalizService, AnalizService>();
        return services;
    }
}
