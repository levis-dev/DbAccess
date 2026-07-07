using System.Data;

namespace DbAccess.Abstractions.Repositories
{
    public interface IDapperExecutor
    {
        Task<IEnumerable<T>> QueryAsync<T>(IDbConnection connection, string sql, object parameters = null, IDbTransaction transaction = null, CommandType commandType = CommandType.Text);
        Task<T> QuerySingleOrDefaultAsync<T>(IDbConnection connection, string sql, object parameters = null, IDbTransaction transaction = null, CommandType commandType = CommandType.Text);
        Task<int> ExecuteAsync(IDbConnection connection, string sql, object parameters = null, IDbTransaction transaction = null, CommandType commandType = CommandType.Text);
    }
}