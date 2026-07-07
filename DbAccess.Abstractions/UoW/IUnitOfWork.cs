using System.Data;

namespace DbAccess.Abstractions.UoW
{
    public interface IUnitOfWork : IDisposable
    {
        IDbConnection Connection { get; }
        IDbTransaction Transaction { get; }
        bool HasActiveTransaction { get; }

        void BeginTransaction();
        void Commit();
        void Rollback();
    }
}