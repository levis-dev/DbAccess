using DbAccess.Abstractions.Providers;
using DbAccess.Dapper;
using DemoApp.Models; // Sẽ tạo ở bước sau
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace DemoApp
{
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();
            ConfigureServices(services);

            ServiceProvider = services.BuildServiceProvider();

            // Khởi tạo Database tự động nếu chưa có bảng
            using (var scope = ServiceProvider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.EnsureCreated();
            }

            // Lấy MainWindow ra từ DI Container và hiển thị
            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            var connectionString = "Server=(localdb)\\mssqllocaldb;Database=DapperOrmWpfDemo;Trusted_Connection=True;";

            // 1. Đăng ký EF Core để lấy Schema Metadata
            services.AddDbContext<AppDbContext>(opts => opts.UseSqlServer(connectionString));

            // 2. Đăng ký Mock Providers cho Audit và Tenant
            services.AddScoped<ICurrentUserProvider, MockUserProvider>();
            services.AddScoped<ITenantProvider>(sp => null!);

            // 3. Khởi tạo ORM và chọn Database Engine
            services.AddCustomOrm<AppDbContext>().UseSqlServer(connectionString);
            // Nếu muốn đổi DB, chỉ việc comment dòng trên và dùng:
            // .UsePostgreSql(pgConnectionString);

            // 4. Đăng ký các Cửa sổ Giao diện (Windows) vào DI
            services.AddTransient<MainWindow>();
        }
    }
}