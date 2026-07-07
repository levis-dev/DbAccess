using DbAccess.Abstractions.Dialects;

namespace DbAccess.Core.Ast
{
    public class SqlGenerationResult
    {
        public string Sql { get; set; }
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();
    }

    public class SqlAstGenerator
    {
        private readonly ISqlDialect _dialect;
        private int _paramCounter = 0;

        public SqlAstGenerator(ISqlDialect dialect)
        {
            _dialect = dialect;
        }

        public SqlGenerationResult Generate(SqlNode node)
        {
            var result = new SqlGenerationResult();
            result.Sql = Visit(node, result.Parameters);
            return result;
        }

        private string Visit(SqlNode node, Dictionary<string, object> parameters)
        {
            if (node is SqlBinaryNode binary)
            {
                // Bao ngoặc đơn để đảm bảo đúng thứ tự ưu tiên AND/OR
                return $"({Visit(binary.Left, parameters)} {binary.Operator} {Visit(binary.Right, parameters)})";
            }

            if (node is SqlColumnNode column)
            {
                return _dialect.QuoteIdentifier(column.ColumnName);
            }

            if (node is SqlParameterNode parameter)
            {
                var paramName = $"p{_paramCounter++}";
                // Lưu giá trị vào Dictionary để truyền xuống Dapper
                parameters.Add(paramName, parameter.Value);
                return _dialect.ParameterPrefix + paramName;
            }

            return string.Empty;
        }
    }
}