namespace DbAccess.Core.Ast
{
    // Lớp gốc cho tất cả các Node
    public abstract class SqlNode { }

    // Dành cho các phép toán hai ngôi (VD: A = B, A > B, A AND B)
    public class SqlBinaryNode : SqlNode
    {
        public SqlNode Left { get; }
        public string Operator { get; }
        public SqlNode Right { get; }

        public SqlBinaryNode(SqlNode left, string @operator, SqlNode right)
        {
            Left = left;
            Operator = @operator;
            Right = right;
        }
    }

    // Dành cho tên Cột trong Database
    public class SqlColumnNode : SqlNode
    {
        public string ColumnName { get; }

        public SqlColumnNode(string columnName)
        {
            ColumnName = columnName;
        }
    }

    // Dành cho giá trị tham số truyền vào (để chống SQL Injection)
    public class SqlParameterNode : SqlNode
    {
        public object Value { get; }

        public SqlParameterNode(object value)
        {
            Value = value;
        }
    }
}