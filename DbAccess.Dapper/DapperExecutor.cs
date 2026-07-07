using Dapper;
using DbAccess.Abstractions.Repositories;
using System.Data;

namespace DbAccess.Dapper
{
    public class DapperExecutor : IDapperExecutor
    {
        public async Task<IEnumerable<T>> QueryAsync<T>(IDbConnection connection, string sql, object parameters = null, IDbTransaction transaction = null, CommandType commandType = CommandType.Text)
        {
            return await connection.QueryAsync<T>(sql, parameters, transaction, commandType: commandType);
        }

        public async Task<T> QuerySingleOrDefaultAsync<T>(IDbConnection connection, string sql, object parameters = null, IDbTransaction transaction = null, CommandType commandType = CommandType.Text)
        {
            return await connection.QuerySingleOrDefaultAsync<T>(sql, parameters, transaction, commandType: commandType);
        }

        public async Task<int> ExecuteAsync(IDbConnection connection, string sql, object parameters = null, IDbTransaction transaction = null, CommandType commandType = CommandType.Text)
        {
            return await connection.ExecuteAsync(sql, parameters, transaction, commandType: commandType);
        }
    }
}