using DbAccess.Abstractions.Dialects;

namespace DbAccess.Core.Dialects
{
    public class PostgreSqlDialect : ISqlDialect
    {
        public string Name => "PostgreSQL";
        public string ParameterPrefix => "@";
        public string QuoteIdentifier(string identifier) => $"\"{identifier}\"";
        public string GeneratePagingClause(int skip, int take) => $"LIMIT {take} OFFSET {skip}";

        // Postgres gắp trực tiếp ID trả về trên cùng dòng lệnh Insert
        //public string GetLastInsertIdSql() => " RETURNING \"Id\";";
        // PostgreSQL bọc tên cột khóa chính vào mệnh đề RETURNING
        public string GetLastInsertIdSql(string primaryKeyColumn) => $" RETURNING {QuoteIdentifier(primaryKeyColumn)};";

    }
}