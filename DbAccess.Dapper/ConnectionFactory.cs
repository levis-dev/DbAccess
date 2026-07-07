using DbAccess.Abstractions.UoW;
using System.Data;

namespace DbAccess.Dapper
{
    public class ConnectionFactory : IConnectionFactory
    {
        private readonly Func<IDbConnection> _writeDbCreator;
        private readonly Func<IDbConnection> _readDbCreator;

        public ConnectionFactory(Func<IDbConnection> writeDbCreator, Func<IDbConnection> readDbCreator = null)
        {
            _writeDbCreator = writeDbCreator;
            // Nếu không cấu hình Replica, mặc định lấy Write làm Read luôn
            _readDbCreator = readDbCreator ?? writeDbCreator;
        }

        public IDbConnection GetWriteConnection() => _writeDbCreator();
        public IDbConnection GetReadConnection() => _readDbCreator();
    }
}