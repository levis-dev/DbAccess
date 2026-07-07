namespace DbAccess.Abstractions.Providers
{
    public interface ITenantProvider
    {
        string GetTenantId();
    }
}