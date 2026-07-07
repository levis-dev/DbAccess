namespace DbAccess.Abstractions.Metadata
{
    public interface IMetadataProvider
    {
        string GetTableName(Type entityType);
        string GetColumnName(Type entityType, string propertyName);
        string GetPrimaryKeyColumn(Type entityType);
    }
}
