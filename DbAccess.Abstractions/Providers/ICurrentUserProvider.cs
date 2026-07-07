namespace DbAccess.Abstractions.Providers
{
    public interface ICurrentUserProvider
    {
        string GetCurrentUserId();
    }
}