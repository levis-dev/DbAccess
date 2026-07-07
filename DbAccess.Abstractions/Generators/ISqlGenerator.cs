namespace DbAccess.Abstractions.Generators
{
    public interface ISqlGenerator
    {
        string GenerateSelectById(Type entityType);
        string GenerateInsert(Type entityType);
        string GenerateUpdate(Type entityType);
        string GenerateDelete(Type entityType);
        string GenerateSoftDelete(Type entityType);
        string GenerateGetById(Type entityType);
    }
}
