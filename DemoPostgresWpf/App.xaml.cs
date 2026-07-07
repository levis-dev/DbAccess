using DbAccess.Abstractions.Providers;
using DbAccess.Dapper;
using DemoPostgresWpf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace DemoPostgresWpf;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public static IServiceProvider ServiceProvider { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);

        ServiceProvider = services.BuildServiceProvider();

        // Khởi tạo Database Postgres nếu chưa có
        using (var scope = ServiceProvider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PgAppDbContext>();
            db.Database.EnsureCreated();
        }

        var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    //private void ConfigureServices(IServiceCollection services)
    //{
    //    // Thay đổi Username/Password cho phù hợp với máy của bạn
    //    var pgConnectionString = "Host=localhost;Database=WpfOrmDemo;Username=postgres;Password=yourpassword";

    //    // 1. EF Core (Chỉ để lấy Schema Metadata)
    //    services.AddDbContext<PgAppDbContext>(opts => opts.UseNpgsql(pgConnectionString));

    //    // 2. Cấu hình Providers
    //    services.AddScoped<ICurrentUserProvider, PgUserProvider>();
    //    services.AddScoped<ITenantProvider>(sp => null!);

    //    // 3. ĐĂNG KÝ CORE ORM CHO POSTGRESQL
    //    services.AddScoped<IConnectionFactory>(sp => new ConnectionFactory(() => new NpgsqlConnection(pgConnectionString)));
    //    services.AddScoped<IUnitOfWork, UnitOfWork>();
    //    services.AddScoped<IMetadataProvider>(sp => new EfMetadataProvider(sp.GetRequiredService<PgAppDbContext>().Model));

    //    // Đăng ký Dialect chuyên biệt cho Postgres (LIMIT/OFFSET, ngoặc kép "")
    //    services.AddSingleton<ISqlDialect, PostgreSqlDialect>();
    //    services.AddScoped<ISqlGenerator, BaseSqlGenerator>();
    //    services.AddScoped<IDapperExecutor, DapperExecutor>();

    //    // Đăng ký Repository
    //    services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

    //    // Đăng ký Giao diện
    //    services.AddTransient<MainWindow>();
    //}

    private void ConfigureServices(IServiceCollection services)
    {
        var pgConnectionString = "Host=localhost;Database=WpfOrmDemo;Username=postgres;Password=admin@123";
        // var sqlConnectionString = "Server=(localdb)\\mssqllocaldb;Database=WpfOrmDemo;Trusted_Connection=True;";

        // Đăng ký EF Core (Để lấy schema)
        services.AddDbContext<PgAppDbContext>(opts => opts.UseNpgsql(pgConnectionString));

        // Đăng ký Providers nội bộ
        services.AddScoped<ICurrentUserProvider, PgUserProvider>();
        services.AddScoped<ITenantProvider>(sp => null!);

        // Khởi tạo ORM và chọn Database Engine
        services.AddCustomOrm<PgAppDbContext>().UsePostgreSql(pgConnectionString);
        // Nếu muốn đổi DB, chỉ việc comment dòng trên và dùng:
        // .UseSqlServer(sqlConnectionString);

        services.AddTransient<MainWindow>();
    }
}

