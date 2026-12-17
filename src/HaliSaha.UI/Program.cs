using HaliSaha.Business;
using HaliSaha.Data.Context;
using HaliSaha.Data.Seed;
using HaliSaha.UI.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
            .AddUserSecrets(typeof(Program).Assembly, optional: true)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);

        var conn = configuration.GetConnectionString("Default")
                   ?? "Server=127.0.0.1;Port=3306;Database=halisaha;User=root;Password=;";

        // XAMPP genelde MariaDB/MySQL 8.x; AutoDetect için sunucunun ayakta olması gerekir.
        var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));
        // WinForms: tek scope uzun yaşar; Scoped DbContext eşzamanlı sorguda çakışır.
        services.AddDbContext<HaliSahaDbContext>(options =>
            options.UseMySql(conn, serverVersion), ServiceLifetime.Transient);

        services.AddHaliSahaBusiness();
        services.AddTransient<LoginForm>();
        services.AddTransient<MainForm>();
        services.AddTransient<DashboardForm>();
        services.AddTransient<MusteriForm>();
        services.AddTransient<SahaForm>();
        services.AddTransient<UrunForm>();
        services.AddTransient<RezervasyonForm>();
        services.AddTransient<SatisForm>();
        services.AddTransient<KasaForm>();
        services.AddTransient<RaporForm>();
        services.AddTransient<AnalizForm>();
        services.AddTransient<AyarlarForm>();
        services.AddTransient<PersonelDashboardForm>();
        services.AddTransient<HizliRezervasyonForm>();
        services.AddTransient<MusteriLoginForm>();
        services.AddTransient<MusteriShellForm>();
        services.AddTransient<MusteriAnaSayfaForm>();
        services.AddTransient<MusteriRezerveForm>();
        services.AddTransient<MusteriRezervasyonlarimForm>();
        services.AddTransient<MusteriSiparisForm>();
        services.AddTransient<MusteriProfilForm>();

        using var provider = services.BuildServiceProvider();

        try
        {
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<HaliSahaDbContext>();
            DbSeeder.SeedAsync(db).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Veritabanına bağlanılamadı.\n\n" +
                "1) XAMPP MySQL'in çalıştığından emin olun\n" +
                "2) appsettings.json içindeki bağlantı bilgisini kontrol edin\n\n" +
                ex.Message,
                "Veritabanı Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        using (var scope = provider.CreateScope())
        {
            var login = scope.ServiceProvider.GetRequiredService<LoginForm>();
            if (login.ShowDialog() != DialogResult.OK)
                return;

            if (HaliSaha.UI.Helpers.Oturum.MusteriMi)
            {
                var shell = scope.ServiceProvider.GetRequiredService<MusteriShellForm>();
                Application.Run(shell);
            }
            else
            {
                var main = scope.ServiceProvider.GetRequiredService<MainForm>();
                Application.Run(main);
            }
        }
    }
}
