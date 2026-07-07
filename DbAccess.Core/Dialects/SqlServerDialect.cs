using DbAccess.Abstractions.Dialects;

namespace DbAccess.Core.Dialects
{
    public class SqlServerDialect : ISqlDialect
    {
        public string Name => "SQL Server";
        public string ParameterPrefix => "@";
        public string QuoteIdentifier(string identifier) => $"[{identifier}]";
        public string GeneratePagingClause(int skip, int take) => $"OFFSET {skip} ROWS FETCH NEXT {take} ROWS ONLY";

        // SQL Server dùng SCOPE_IDENTITY()
        //public string GetLastInsertIdSql() => "; SELECT CAST(SCOPE_IDENTITY() as int);";
        // SQL Server không cần dùng đến tên cột, nhưng vẫn nhận vào để đúng Interface
        public string GetLastInsertIdSql(string primaryKeyColumn) => "; SELECT CAST(SCOPE_IDENTITY() as int);";
    }
}