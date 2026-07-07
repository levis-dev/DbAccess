using DbAccess.Abstractions.Dialects;
using DbAccess.Abstractions.Generators;
using DbAccess.Abstractions.Metadata;
using DbAccess.Abstractions.Repositories;
using DbAccess.Abstractions.UoW;
using DbAccess.Core.Dialects;
using DbAccess.Core.Generators;
using DbAccess.Dapper.Setup;
using DbAccess.EntityFramework;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DbAccess.Dapper
{
    public static class ServiceCollectionExtensions
    {
        // 1. Hàm đăng ký các dịch vụ lõi (Dùng chung cho mọi DB)
        public static IDbAccessBuilder AddCustomOrm<TDbContext>(this IServiceCollection services)
            where TDbContext : DbContext
        {
            // Đăng ký Metadata dựa trên EF Core
            services.AddScoped<IMetadataProvider>(sp =>
            {
                var dbContext = sp.GetRequiredService<TDbContext>();
                return new EfMetadataProvider(dbContext.Model);
            });

            // Đăng ký Generator, Executor, UoW và Repository chung
            services.AddScoped<ISqlGenerator, BaseSqlGenerator>();
            services.AddScoped<IDapperExecutor, DapperExecutor>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>)); // Bọc Cache vào đây nếu cần

            return new DbAccessBuilder(services);
        }

        // 2. Extension cho SQL Server
        public static IDbAccessBuilder UsePostgreSql(this IDbAccessBuilder builder, string writeConnectionString, string readConnectionString = null)
        {
            builder.Services.AddSingleton<ISqlDialect, PostgreSqlDialect>();

            // Đăng ký Connection Factory với cả 2 chuỗi
            builder.Services.AddScoped<IConnectionFactory>(sp => new ConnectionFactory(
                writeDbCreator: () => new NpgsqlConnection(writeConnectionString),
                readDbCreator: string.IsNullOrWhiteSpace(readConnectionString)
                    ? null
                    : () => new NpgsqlConnection(readConnectionString)
            ));

            return builder;
        }

        public static IDbAccessBuilder UseSqlServer(this IDbAccessBuilder builder, string writeConnectionString, string readConnectionString = null)
        {
            builder.Services.AddSingleton<ISqlDialect, SqlServerDialect>();

            builder.Services.AddScoped<IConnectionFactory>(sp => new ConnectionFactory(
                writeDbCreator: () => new SqlConnection(writeConnectionString),
                readDbCreator: string.IsNullOrWhiteSpace(readConnectionString)
                    ? null
                    : () => new SqlConnection(readConnectionString)
            ));

            return builder;
        }

        // Bạn có thể dễ dàng thêm UseMySql(), UseSqlite() sau này...
    }
}