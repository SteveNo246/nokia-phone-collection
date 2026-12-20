using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using NokiaPhoneCollection.Core.Data;
using NokiaPhoneCollection.Core.Services;

namespace NokiaPhoneCollection.App;

public partial class App : Application
{
    public static IHost Host { get; private set; } = null!;

    public static T GetService<T>() where T : class
        => Host.Services.GetRequiredService<T>();

    public App()
    {
        InitializeComponent();

        var dbDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NokiaPhoneCollection");
        Directory.CreateDirectory(dbDir);
        var dbPath = Path.Combine(dbDir, "phones.db");

        Host = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
            .ConfigureServices((_, services) =>
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlite($"Data Source={dbPath}"));

                services.AddSingleton<IPhoneService, PhoneService>();
                services.AddSingleton<IFirmwareService, FirmwareService>();
                services.AddSingleton<ISyncService>(_ => new SyncService(dbPath));
                services.AddSingleton<ImportExportService>();
            })
            .Build();

        // Ensure database is created
        using var scope = Host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var window = new MainWindow();
        window.Activate();
    }
}
