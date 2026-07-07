using DbAccess.Abstractions.Metadata;
using System.Linq.Expressions;

namespace DbAccess.Core.Ast
{
    public class ExpressionToAstTranslator
    {
        private readonly IMetadataProvider _metadata;

        public ExpressionToAstTranslator(IMetadataProvider metadata)
        {
            _metadata = metadata;
        }

        public SqlNode Translate(Expression expression)
        {
            // Bỏ qua lớp vỏ Lambda (nếu có) để đi vào thân hàm (Body)
            if (expression is LambdaExpression lambda)
            {
                return Parse(lambda.Body);
            }
            return Parse(expression);
        }

        private SqlNode Parse(Expression expression)
        {
            // Xử lý phép toán hai ngôi (==, !=, >, <, &&, ||)
            if (expression is BinaryExpression binary)
            {
                var left = Parse(binary.Left);
                var right = Parse(binary.Right);
                var op = GetSqlOperator(binary.NodeType);
                return new SqlBinaryNode(left, op, right);
            }

            // Xử lý Property của Entity (VD: x.Name)
            if (expression is MemberExpression member && member.Expression is ParameterExpression)
            {
                var columnName = _metadata.GetColumnName(member.Member.DeclaringType, member.Member.Name);
                return new SqlColumnNode(columnName);
            }

            // Xử lý giá trị truyền vào (Constants hoặc Variables trong closure)
            var value = GetExpressionValue(expression);
            return new SqlParameterNode(value);
        }

        private string GetSqlOperator(ExpressionType type)
        {
            return type switch
            {
                ExpressionType.Equal => "=",
                ExpressionType.NotEqual => "<>",
                ExpressionType.GreaterThan => ">",
                ExpressionType.GreaterThanOrEqual => ">=",
                ExpressionType.LessThan => "<",
                ExpressionType.LessThanOrEqual => "<=",
                ExpressionType.AndAlso => "AND",
                ExpressionType.OrElse => "OR",
                _ => throw new NotSupportedException($"Toán tử {type} chưa được hỗ trợ.")
            };
        }

        private object GetExpressionValue(Expression expression)
        {
            if (expression is ConstantExpression constant)
                return constant.Value;

            // Đánh giá (Evaluate) các biến cục bộ được truyền vào lambda (Closures)
            var objectMember = Expression.Convert(expression, typeof(object));
            var getterLambda = Expression.Lambda<Func<object>>(objectMember);
            return getterLambda.Compile().Invoke(); // Fix me: Consider using FastExpressionCompiler or caching the compiled expression tree for performance
        }
    }
}