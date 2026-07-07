namespace DbAccess.Abstractions.Providers
{
    public interface ICacheProvider
    {
        Task<T> GetAsync<T>(string key);
        Task SetAsync<T>(string key, T value, TimeSpan? slidingExpiration = null);
        Task RemoveAsync(string key);
        // Xóa toàn bộ key bắt đầu bằng prefix của Entity
        Task RemoveByPrefixAsync(string prefix);
    }
}