using Microsoft.Extensions.DependencyInjection;

namespace DbAccess.Dapper.Setup
{
    public interface IDbAccessBuilder
    {
        IServiceCollection Services { get; }
    }

    public class DbAccessBuilder : IDbAccessBuilder
    {
        public IServiceCollection Services { get; }

        public DbAccessBuilder(IServiceCollection services)
        {
            Services = services;
        }
    }
}