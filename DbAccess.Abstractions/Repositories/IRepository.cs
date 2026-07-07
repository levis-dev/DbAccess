using DbAccess.Abstractions.Specifications;
using Dapper;

namespace DbAccess.Abstractions.Repositories
{
    public interface IRepository<T> where T : class
    {
        Task<T> GetByIdAsync(object id);
        Task<int> InsertAsync(T entity);
        Task<int> UpdateAsync(T entity);
        Task<int> DeleteAsync(object id);

        // Hỗ trợ Specification
        Task<IEnumerable<T>> ListAsync(ISpecification<T> spec);
        Task<int> CountAsync(ISpecification<T> spec);

        Task<int> InsertRangeAsync(IEnumerable<T> entities);
        Task<int> UpdateRangeAsync(IEnumerable<T> entities);

        // Truy vấn danh sách từ SP (Đọc)
        Task<IEnumerable<TResult>> ExecuteStoredProcedureQueryAsync<TResult>(string procedureName, DynamicParameters parameters = null);

        // Truy vấn 1 dòng từ SP (Đọc)
        Task<TResult> ExecuteStoredProcedureSingleAsync<TResult>(string procedureName, DynamicParameters parameters = null);

        // Thực thi lệnh SP không trả về tập dữ liệu (Ghi - Thích hợp cho Insert/Update/Delete xử lý trong SP)
        Task<int> ExecuteStoredProcedureNonQueryAsync(string procedureName, DynamicParameters parameters = null);
    }
}