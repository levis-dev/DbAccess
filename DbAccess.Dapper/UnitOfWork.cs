using DbAccess.Abstractions.UoW;
using System.Data;

namespace DbAccess.Dapper
{
    public class UnitOfWork : IUnitOfWork, IDisposable
    {
        private IDbConnection _connection;
        private IDbTransaction _transaction;
        private readonly IConnectionFactory _connectionFactory;
        private bool _disposed;

        public UnitOfWork(IConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // Tự động khởi tạo Write Connection khi có ai đó gọi đến UoW
        public IDbConnection Connection
        {
            get
            {
                if (_connection == null)
                {
                    _connection = _connectionFactory.GetWriteConnection();
                    if (_connection.State != ConnectionState.Open)
                        _connection.Open();
                }
                return _connection;
            }
        }

        public IDbTransaction Transaction => _transaction;

        // Cờ hiệu để Repository biết hệ thống có đang trong 1 Transaction hay không
        public bool HasActiveTransaction => _transaction != null;

        public void BeginTransaction()
        {
            _transaction = Connection.BeginTransaction();
        }

        public void Commit()
        {
            _transaction?.Commit();
            Dispose();
        }

        public void Rollback()
        {
            _transaction?.Rollback();
            Dispose();
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _transaction?.Dispose();
                _connection?.Dispose();
                _transaction = null;
                _connection = null;
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }
    }
}