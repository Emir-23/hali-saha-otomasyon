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
        services.AddDbContext<HaliSahaDbContext>(options =>
            options.UseMySql(conn, serverVersion));

        services.AddHaliSahaBusiness();
        services.AddTransient<LoginForm>();
        services.AddTransient<MainForm>();
        services.AddTransient<MusteriForm>();
        services.AddTransient<SahaForm>();
        services.AddTransient<UrunForm>();
        services.AddTransient<RezervasyonForm>();
        services.AddTransient<SatisForm>();
        services.AddTransient<AnalizForm>();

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

            var main = scope.ServiceProvider.GetRequiredService<MainForm>();
            Application.Run(main);
        }
    }
}
