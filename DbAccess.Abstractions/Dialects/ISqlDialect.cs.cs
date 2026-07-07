namespace DbAccess.Abstractions.Dialects
{
    public interface ISqlDialect
    {
        string Name { get; }
        string ParameterPrefix { get; }
        string QuoteIdentifier(string identifier);
        string GeneratePagingClause(int skip, int take);

        // Nhận thêm tham số primaryKeyColumn
        string GetLastInsertIdSql(string primaryKeyColumn);
    }
}