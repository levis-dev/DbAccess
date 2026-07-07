using Dapper;
using DbAccess.Abstractions.Providers;
using DbAccess.Abstractions.Repositories;
using DbAccess.Abstractions.Specifications;

namespace DbAccess.Dapper
{
    public class CachedRepository<T> : IRepository<T> where T : class
    {
        private readonly IRepository<T> _innerRepository;
        private readonly ICacheProvider _cacheProvider; // Đổi từ ICacheService thành ICacheProvider
        private readonly string _cachePrefix;

        public CachedRepository(IRepository<T> innerRepository, ICacheProvider cacheProvider)
        {
            _innerRepository = innerRepository;
            _cacheProvider = cacheProvider; // Inject đúng Provider
            _cachePrefix = $"{typeof(T).Name}:";
        }

        // Hàm hỗ trợ kích hoạt xóa Cache hàng loạt theo tên lớp dữ liệu
        private async Task EvictCacheAsync()
        {
            await _cacheProvider.RemoveByPrefixAsync(_cachePrefix);
        }

        // ==========================================
        // CÁC HÀM ĐỌC DỮ LIỆU (Sử dụng Provider để Đọc/Ghi Cache)
        // ==========================================
        public async Task<T> GetByIdAsync(object id)
        {
            string cacheKey = $"{_cachePrefix}id:{id}";

            var cachedData = await _cacheProvider.GetAsync<T>(cacheKey);
            if (cachedData != null) return cachedData;

            var data = await _innerRepository.GetByIdAsync(id);
            if (data != null) await _cacheProvider.SetAsync(cacheKey, data, TimeSpan.FromMinutes(10));

            return data;
        }

        public async Task<IEnumerable<T>> ListAsync(ISpecification<T> spec)
        {
            // Logic băm sinh Key từ Spec...
            // Ví dụ: var cacheKey = $"{_cachePrefix}list:{_specHasher.Hash(spec)}";
            // Check cache qua _cacheProvider...
            return await _innerRepository.ListAsync(spec);
        }

        // ==========================================
        // CÁC HÀM GHI ENTITY: AUTO TRICK VÀO ĐỂ XÓA CACHE
        // ==========================================
        public async Task<int> InsertAsync(T entity)
        {
            var result = await _innerRepository.InsertAsync(entity);
            await EvictCacheAsync();
            return result;
        }

        public async Task<int> UpdateAsync(T entity)
        {
            var result = await _innerRepository.UpdateAsync(entity);
            await EvictCacheAsync();
            return result;
        }


        public async Task<int> InsertRangeAsync(IEnumerable<T> entities)
        {
            var result = await _innerRepository.InsertRangeAsync(entities);
            await EvictCacheAsync();
            return result;
        }

        // ====================================================================
        // BỔ SUNG CÁC HÀM CÒN THIẾU ĐỂ SỬA LỖI BIÊN DỊCH
        // ====================================================================

        /// <summary>
        /// Xóa bản ghi theo ID (Hành vi Ghi)
        /// Luồng: Thực thi xóa dưới DB -> Dọn sạch Cache của Entity này
        /// </summary>
        public async Task<int> DeleteAsync(object id)
        {
            var result = await _innerRepository.DeleteAsync(id);
            await EvictCacheAsync(); // Dữ liệu bị xóa -> Cache không còn đúng -> Xóa sạch
            return result;
        }

        /// <summary>
        /// Cập nhật hàng loạt (Hành vi Ghi)
        /// Luồng: Thực thi cập nhật dưới DB -> Dọn sạch Cache của Entity này
        /// </summary>
        public async Task<int> UpdateRangeAsync(IEnumerable<T> entities)
        {
            var result = await _innerRepository.UpdateRangeAsync(entities);
            await EvictCacheAsync(); // Dữ liệu thay đổi hàng loạt -> Xóa sạch bộ đệm
            return result;
        }

        /// <summary>
        /// Đếm số lượng bản ghi theo Specification (Hành vi Đọc)
        /// Luồng: Đi qua trực tiếp xuống lớp Inner (Lớp Inner sẽ tự động đọc từ Replica/Read DB)
        /// </summary>
        public async Task<int> CountAsync(ISpecification<T> spec)
        {
            // Pass-through trực tiếp xuống Inner Repository để tận dụng cơ chế Read DB
            return await _innerRepository.CountAsync(spec);
        }

        // ==========================================
        // STORED PROCEDURE: KHÔNG CACHE ĐỌC, CHỈ CAN THIỆP ĐỂ XÓA KHI GHI
        // ==========================================
        public async Task<IEnumerable<TResult>> ExecuteStoredProcedureQueryAsync<TResult>(string procedureName, DynamicParameters parameters = null)
        {
            return await _innerRepository.ExecuteStoredProcedureQueryAsync<TResult>(procedureName, parameters);
        }

        public async Task<TResult> ExecuteStoredProcedureSingleAsync<TResult>(string procedureName, DynamicParameters parameters = null)
        {
            return await _innerRepository.ExecuteStoredProcedureSingleAsync<TResult>(procedureName, parameters);
        }

        public async Task<int> ExecuteStoredProcedureNonQueryAsync(string procedureName, DynamicParameters parameters = null)
        {
            var rowsAffected = await _innerRepository.ExecuteStoredProcedureNonQueryAsync(procedureName, parameters);

            // Nếu chạy SP dạng NonQuery (lệnh Ghi), lập tức xóa toàn bộ cache của thực thể này
            await EvictCacheAsync();

            return rowsAffected;
        }
    }
}