using Dapper;
using DbAccess.Abstractions.Dialects;
using DbAccess.Abstractions.Entities;
using DbAccess.Abstractions.Generators;
using DbAccess.Abstractions.Metadata;
using DbAccess.Abstractions.Providers;
using DbAccess.Abstractions.Repositories;
using DbAccess.Abstractions.Specifications;
using DbAccess.Abstractions.UoW;
using DbAccess.Core.Specifications;
using System.Data;

namespace DbAccess.Dapper
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly IUnitOfWork _uow;
        protected readonly ISqlGenerator _sqlGenerator;
        protected readonly IDapperExecutor _executor;
        protected readonly SpecificationEvaluator _evaluator;
        protected readonly ITenantProvider _tenantProvider;
        protected readonly ICurrentUserProvider _currentUserProvider;
        protected readonly IConnectionFactory _connectionFactory;

        public Repository(
            IDapperExecutor executor,
            ISqlGenerator sqlGenerator,
            IUnitOfWork uow,
            IConnectionFactory connectionFactory,
            ISqlDialect dialect,
            IMetadataProvider metadata,
            ICurrentUserProvider currentUserProvider = null,
            ITenantProvider tenantProvider = null)
        {
            _uow = uow;
            _sqlGenerator = sqlGenerator;
            _executor = executor;
            _connectionFactory = connectionFactory;
            _tenantProvider = tenantProvider;
            _currentUserProvider = currentUserProvider;
            _evaluator = new SpecificationEvaluator(dialect, metadata, tenantProvider);
        }

        // Logic điều hướng Đọc thông minh (Read-your-own-writes)
        private async Task<TResult> ExecuteReadOperationAsync<TResult>(Func<IDbConnection, Task<TResult>> queryFunc)
        {
            // Nếu đang trong Transaction, BẮT BUỘC đọc từ Write DB để tránh Replication Lag
            if (_uow.HasActiveTransaction)
            {
                return await queryFunc(_uow.Connection);
            }

            // Nếu chỉ đọc đơn thuần, mở kết nối tới Read DB (Replica)
            using var readConn = _connectionFactory.GetReadConnection();
            if (readConn.State != ConnectionState.Open) readConn.Open();

            return await queryFunc(readConn);
        }

        // Helper method chuyển đổi Parameters
        private DynamicParameters GetDapperParameters(object parameters)
        {
            if (parameters is IDictionary<string, object> dict && dict.Count > 0)
                return new DynamicParameters(dict);
            return null;
        }

        // Helper method gán Audit & Tenant
        private void ApplyAuditAndTenantInfo(T entity, bool isUpdate = false)
        {
            if (entity is IAuditable auditable)
            {
                var userId = _currentUserProvider?.GetCurrentUserId();
                var now = DateTime.UtcNow;

                if (!isUpdate)
                {
                    auditable.CreatedAt = now;
                    auditable.CreatedBy = userId;
                }
                else
                {
                    auditable.UpdatedAt = now;
                    auditable.UpdatedBy = userId;
                }
            }

            if (!isUpdate && entity is ITenant tenant && _tenantProvider != null)
            {
                tenant.TenantId = _tenantProvider.GetTenantId();
            }
        }
        public virtual async Task<int> InsertAsync(T entity)
        {
            ApplyAuditAndTenantInfo(entity, isUpdate: false);

            // Câu lệnh bây giờ đã có đuôi: "; SELECT CAST(SCOPE_IDENTITY()..." hoặc "RETURNING "Id";"
            var sql = _sqlGenerator.GenerateInsert(typeof(T));

            // THAY ĐỔI: Sử dụng Query để lấy ra 1 giá trị ID duy nhất thay vì Execute thông thường
            var generatedId = await _executor.QuerySingleOrDefaultAsync<int>(_uow.Connection, sql, entity, _uow.Transaction);

            // (Tùy chọn) Khuyên dùng: Gán ngược lại ID vừa sinh ra vào chính đối tượng entity 
            // để tầng UI (WPF) có thể lấy ra dùng ngay mà không cần load lại CSDL.
            var idProperty = typeof(T).GetProperty("Id");
            if (idProperty != null && idProperty.CanWrite)
            {
                idProperty.SetValue(entity, generatedId);
            }

            return generatedId; // Trả về ID cho người gọi
        }

        public virtual async Task<int> UpdateAsync(T entity)
        {
            ApplyAuditAndTenantInfo(entity, isUpdate: true);
            var sql = _sqlGenerator.GenerateUpdate(typeof(T));
            return await _executor.ExecuteAsync(_uow.Connection, sql, entity, _uow.Transaction);
        }

        //public virtual async Task<IEnumerable<T>> ListAsync(ISpecification<T> spec)
        //{
        //    var queryResult = _evaluator.GetQuery(spec);
        //    return await _executor.QueryAsync<T>(_uow.Connection, queryResult.Sql, GetDapperParameters(queryResult.Parameters), _uow.Transaction);
        //}

        //public virtual async Task<int> CountAsync(ISpecification<T> spec)
        //{
        //    var queryResult = _evaluator.GetQuery(spec, isCountQuery: true);
        //    return await _executor.QuerySingleOrDefaultAsync<int>(_uow.Connection, queryResult.Sql, GetDapperParameters(queryResult.Parameters), _uow.Transaction);
        //}

        public virtual async Task<T> GetByIdAsync(object id)
        {
            var sql = _sqlGenerator.GenerateGetById(typeof(T));

            // Lấy tên cột Primary Key để truyền tham số chính xác cho Dapper
            var pkName = "Id"; // Mặc định nếu không tìm thấy metadata
            var pkProp = typeof(T).GetProperties().FirstOrDefault(p => p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase));
            if (pkProp != null) pkName = pkProp.Name;

            return await ExecuteReadOperationAsync(async (conn) =>
            {
                // Tạo một Dictionary hoặc Anonymous object linh hoạt
                var parameters = new Dictionary<string, object> { { "Id", id } };

                return await _executor.QuerySingleOrDefaultAsync<T>(
                    conn,
                    sql,
                    parameters,
                    _uow.Transaction
                );
            });
        }

        public virtual async Task<int> DeleteAsync(object id)
        {
            if (typeof(ISoftDelete).IsAssignableFrom(typeof(T)))
            {
                var sql = _sqlGenerator.GenerateSoftDelete(typeof(T));
                return await _executor.ExecuteAsync(_uow.Connection, sql, new { Id = id, IsDeleted = true }, _uow.Transaction);
            }
            else
            {
                var sql = _sqlGenerator.GenerateDelete(typeof(T));
                return await _executor.ExecuteAsync(_uow.Connection, sql, new { Id = id }, _uow.Transaction);
            }
        }

        public virtual async Task<int> InsertRangeAsync(IEnumerable<T> entities)
        {
            foreach (var entity in entities)
            {
                ApplyAuditAndTenantInfo(entity, isUpdate: false);
            }
            var sql = _sqlGenerator.GenerateInsert(typeof(T));
            // Dapper tự động xử lý IEnumerable rất tối ưu
            return await _executor.ExecuteAsync(_uow.Connection, sql, entities, _uow.Transaction);
        }

        public virtual async Task<int> UpdateRangeAsync(IEnumerable<T> entities)
        {
            foreach (var entity in entities)
            {
                ApplyAuditAndTenantInfo(entity, isUpdate: true);
            }
            var sql = _sqlGenerator.GenerateUpdate(typeof(T));
            return await _executor.ExecuteAsync(_uow.Connection, sql, entities, _uow.Transaction);
        }

        // ==== CÁC HÀM ĐỌC (Bọc qua hàm ExecuteReadOperationAsync) ====
        public virtual async Task<IEnumerable<T>> ListAsync(ISpecification<T> spec)
        {
            var queryResult = _evaluator.GetQuery(spec);

            return await ExecuteReadOperationAsync(async (conn) =>
            {
                // Truyền conn (Read hoặc Write) vào Dapper, và truyền transaction nếu có
                return await _executor.QueryAsync<T>(conn, queryResult.Sql, GetDapperParameters(queryResult.Parameters), _uow.Transaction);
            });
        }

        public virtual async Task<int> CountAsync(ISpecification<T> spec)
        {
            var queryResult = _evaluator.GetQuery(spec, isCountQuery: true);

            return await ExecuteReadOperationAsync(async (conn) =>
            {
                return await _executor.QuerySingleOrDefaultAsync<int>(conn, queryResult.Sql, GetDapperParameters(queryResult.Parameters), _uow.Transaction);
            });
        }

        // ==== CÁC HÀM THỰC THI STORED PROCEDURE ====
        /// <summary>
        /// Gọi Stored Procedure dạng ĐỌC danh sách (Trả về IEnumerable)
        /// Điều hướng: Trỏ về Replica DB (Nếu không có Transaction) để giảm tải cho DB chính.
        /// </summary>
        public virtual async Task<IEnumerable<TResult>> ExecuteStoredProcedureQueryAsync<TResult>(string procedureName, DynamicParameters parameters = null)
        {
            return await ExecuteReadOperationAsync(async (conn) =>
            {
                return await _executor.QueryAsync<TResult>(
                    conn,
                    procedureName,
                    parameters,
                    _uow.Transaction,
                    CommandType.StoredProcedure
                );
            });
        }

        /// <summary>
        /// Gọi Stored Procedure dạng ĐỌC một dòng duy nhất
        /// Điều hướng: Trỏ về Replica DB (Nếu không có Transaction).
        /// </summary>
        public virtual async Task<TResult> ExecuteStoredProcedureSingleAsync<TResult>(string procedureName, DynamicParameters parameters = null)
        {
            return await ExecuteReadOperationAsync(async (conn) =>
            {
                return await _executor.QuerySingleOrDefaultAsync<TResult>(
                    conn,
                    procedureName,
                    parameters,
                    _uow.Transaction,
                    CommandType.StoredProcedure
                );
            });
        }

        /// <summary>
        /// Gọi Stored Procedure dạng GHI/CẬP NHẬT dữ liệu
        /// Điều hướng: LUÔN LUÔN sử dụng Write Connection từ UnitOfWork để đảm bảo tính toàn vẹn dữ liệu.
        /// </summary>
        public virtual async Task<int> ExecuteStoredProcedureNonQueryAsync(string procedureName, DynamicParameters parameters = null)
        {
            // Không đi qua ExecuteReadOperationAsync, bắt buộc ép chạy trên Primary Connection
            return await _executor.ExecuteAsync(
                _uow.Connection,
                procedureName,
                parameters,
                _uow.Transaction,
                CommandType.StoredProcedure
            );
        }
    }
}