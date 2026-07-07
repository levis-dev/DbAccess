using System.Data;

namespace DbAccess.Abstractions.UoW
{
    public interface IConnectionFactory
    {
        IDbConnection GetWriteConnection();
        IDbConnection GetReadConnection();
    }
}