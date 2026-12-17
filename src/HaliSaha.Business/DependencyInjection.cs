using HaliSaha.Business.Interfaces;
using HaliSaha.Business.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddHaliSahaBusiness(this IServiceCollection services)
    {
        services.AddHttpClient<IGeminiAiService, GeminiAiService>();
        // Transient: her form/işlem kendi DbContext'ini alsın (WinForms eşzamanlı kullanım)
        services.AddTransient<IAuthService, AuthService>();
        services.AddTransient<ISahaService, SahaService>();
        services.AddTransient<IMusteriService, MusteriService>();
        services.AddTransient<IRezervasyonService, RezervasyonService>();
        services.AddTransient<IUrunService, UrunService>();
        services.AddTransient<ISatisService, SatisService>();
        services.AddTransient<IKasaService, KasaService>();
        services.AddTransient<IAnalizService, AnalizService>();
        return services;
    }
}
