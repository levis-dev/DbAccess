using DbAccess.Abstractions.Dialects;
using DbAccess.Abstractions.Entities;
using DbAccess.Abstractions.Metadata;
using DbAccess.Abstractions.Providers;
using DbAccess.Abstractions.Specifications;
using DbAccess.Core.Ast;
using System.Linq.Expressions;
using System.Text;

namespace DbAccess.Core.Specifications
{
    public class SpecificationEvaluator
    {
        private readonly ISqlDialect _dialect;
        private readonly IMetadataProvider _metadata;
        private readonly ITenantProvider _tenantProvider;

        public SpecificationEvaluator(ISqlDialect dialect, IMetadataProvider metadata, ITenantProvider tenantProvider = null)
        {
            _dialect = dialect;
            _metadata = metadata;
            _tenantProvider = tenantProvider;
        }

        public SqlQueryResult GetQuery<T>(ISpecification<T> spec, bool isCountQuery = false) where T : class
        {
            var tableName = _dialect.QuoteIdentifier(_metadata.GetTableName(typeof(T)));
            var queryBuilder = new StringBuilder();
            var queryParameters = new Dictionary<string, object>();

            queryBuilder.Append(isCountQuery ? $"SELECT COUNT(*) FROM {tableName}" : $"SELECT * FROM {tableName}");

            // 1. Xử lý phần WHERE (Bao gồm User Criteria + Global Filters)
            ApplyCriteria(queryBuilder, queryParameters, spec);

            if (!isCountQuery)
            {
                // 2. Xử lý phần ORDER BY
                ApplySorting(queryBuilder, spec);

                // 3. Xử lý phần PAGING (Offset/Fetch)
                ApplyPaging(queryBuilder, spec);
            }

            return new SqlQueryResult { Sql = queryBuilder.ToString(), Parameters = queryParameters };
        }

        private void ApplyCriteria<T>(StringBuilder queryBuilder, Dictionary<string, object> parameters, ISpecification<T> spec) where T : class
        {
            SqlNode baseAstNode = null;

            if (spec.Criteria != null)
            {
                baseAstNode = new ExpressionToAstTranslator(_metadata).Translate(spec.Criteria);
            }

            if (typeof(ISoftDelete).IsAssignableFrom(typeof(T)))
            {
                var isDeletedCol = _metadata.GetColumnName(typeof(T), nameof(ISoftDelete.IsDeleted));
                var softDeleteNode = new SqlBinaryNode(new SqlColumnNode(isDeletedCol), "=", new SqlParameterNode(false));
                baseAstNode = baseAstNode == null ? softDeleteNode : new SqlBinaryNode(baseAstNode, "AND", softDeleteNode);
            }

            if (typeof(ITenant).IsAssignableFrom(typeof(T)) && _tenantProvider != null)
            {
                var tenantIdCol = _metadata.GetColumnName(typeof(T), nameof(ITenant.TenantId));
                var tenantNode = new SqlBinaryNode(new SqlColumnNode(tenantIdCol), "=", new SqlParameterNode(_tenantProvider.GetTenantId()));
                baseAstNode = baseAstNode == null ? tenantNode : new SqlBinaryNode(baseAstNode, "AND", tenantNode);
            }

            if (baseAstNode != null)
            {
                var generationResult = new SqlAstGenerator(_dialect).Generate(baseAstNode);
                queryBuilder.Append($" WHERE {generationResult.Sql}");

                // Copy tham số từ AST Generator ra ngoài
                foreach (var param in generationResult.Parameters)
                {
                    parameters.Add(param.Key, param.Value);
                }
            }
        }

        private void ApplySorting<T>(StringBuilder queryBuilder, ISpecification<T> spec) where T : class
        {
            if (spec.OrderBy != null)
                queryBuilder.Append($" ORDER BY {GetColumnName(spec.OrderBy, typeof(T))} ASC");
            else if (spec.OrderByDescending != null)
                queryBuilder.Append($" ORDER BY {GetColumnName(spec.OrderByDescending, typeof(T))} DESC");
            else if (spec.IsPagingEnabled)
                queryBuilder.Append($" ORDER BY {_dialect.QuoteIdentifier(_metadata.GetPrimaryKeyColumn(typeof(T)))}"); // Bắt buộc OrderBy trước khi Paging trong SQL Server
        }

        private void ApplyPaging<T>(StringBuilder queryBuilder, ISpecification<T> spec)
        {
            if (spec.IsPagingEnabled)
            {
                // Thay vì hardcode SQL Server, ta gọi dialect
                queryBuilder.Append($" {_dialect.GeneratePagingClause(spec.Skip, spec.Take)}");
            }
        }

        private string GetColumnName<T>(Expression<Func<T, object>> expression, Type entityType)
        {
            MemberExpression memberExpression = expression.Body as MemberExpression
                                                ?? (expression.Body as UnaryExpression)?.Operand as MemberExpression;
            if (memberExpression == null) throw new ArgumentException("Invalid OrderBy expression.");
            return _dialect.QuoteIdentifier(_metadata.GetColumnName(entityType, memberExpression.Member.Name));
        }
    }
}