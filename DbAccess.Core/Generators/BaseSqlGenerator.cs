using DbAccess.Abstractions.Dialects;
using DbAccess.Abstractions.Generators;
using DbAccess.Abstractions.Metadata;
using System.Text;

namespace DbAccess.Core.Generators
{
    public class BaseSqlGenerator : ISqlGenerator
    {
        private readonly ISqlDialect _dialect;
        private readonly IMetadataProvider _metadata;

        public BaseSqlGenerator(ISqlDialect dialect, IMetadataProvider metadata)
        {
            _dialect = dialect;
            _metadata = metadata;
        }

        public virtual string GenerateSelectById(Type entityType)
        {
            var tableName = _dialect.QuoteIdentifier(_metadata.GetTableName(entityType));
            var pkColumn = _dialect.QuoteIdentifier(_metadata.GetPrimaryKeyColumn(entityType));
            return $"SELECT * FROM {tableName} WHERE {pkColumn} = {_dialect.ParameterPrefix}Id";
        }

        public string GenerateInsert(Type entityType)
        {
            var tableName = _dialect.QuoteIdentifier(_metadata.GetTableName(entityType));

            // Lấy ra cột Khóa chính thực tế từ Metadata Provider (Ví dụ: "Id" hoặc "ProductId")
            var pkColumnName = _metadata.GetPrimaryKeyColumn(entityType);

            // Lấy danh sách các thuộc tính của Entity
            var properties = entityType.GetProperties();

            // Lọc bỏ thuộc tính trùng với cột khóa chính tự tăng (không chèn thủ công cột này)
            var insertProperties = properties
                .Where(p => _metadata.GetColumnName(entityType, p.Name) != pkColumnName)
                .ToList();

            // Khởi tạo danh sách Cột và Biến tham số
            var columns = string.Join(", ", insertProperties.Select(p => _dialect.QuoteIdentifier(_metadata.GetColumnName(entityType, p.Name))));
            var values = string.Join(", ", insertProperties.Select(p => _dialect.ParameterPrefix + p.Name));

            var sqlBuilder = new StringBuilder();
            sqlBuilder.Append($"INSERT INTO {tableName} ({columns}) VALUES ({values})");

            // ĐÂY RỒI: Nối cú pháp lấy ID tự động dựa theo loại database đang chạy
            var lastInsertIdCommand = _dialect.GetLastInsertIdSql(pkColumnName);
            sqlBuilder.Append(lastInsertIdCommand);

            return sqlBuilder.ToString();
        }

        //public virtual string GenerateInsert(Type entityType)
        //{
        //    var tableName = _dialect.QuoteIdentifier(_metadata.GetTableName(entityType));

        //    var updateOnlyAuditFields = new HashSet<string> { nameof(IAuditable.UpdatedAt), nameof(IAuditable.UpdatedBy) };

        //    var properties = entityType.GetProperties()
        //        .Where(p => p.Name != "Id")
        //        .Where(p => !updateOnlyAuditFields.Contains(p.Name)); // ✅ exclude update-only fields

        //    var columns = string.Join(", ", properties.Select(p => _dialect.QuoteIdentifier(_metadata.GetColumnName(entityType, p.Name))));
        //    var values = string.Join(", ", properties.Select(p => _dialect.ParameterPrefix + p.Name));

        //    return $"INSERT INTO {tableName} ({columns}) VALUES ({values})";
        //}

        public virtual string GenerateUpdate(Type entityType)
        {
            var tableName = _dialect.QuoteIdentifier(_metadata.GetTableName(entityType));
            var pkColumn = _dialect.QuoteIdentifier(_metadata.GetPrimaryKeyColumn(entityType));
            var properties = entityType.GetProperties().Where(p => p.Name != "Id");

            var setClauses = string.Join(", ", properties.Select(p =>
                $"{_dialect.QuoteIdentifier(_metadata.GetColumnName(entityType, p.Name))} = {_dialect.ParameterPrefix}{p.Name}"));

            return $"UPDATE {tableName} SET {setClauses} WHERE {pkColumn} = {_dialect.ParameterPrefix}Id";
        }

        public virtual string GenerateDelete(Type entityType)
        {
            var tableName = _dialect.QuoteIdentifier(_metadata.GetTableName(entityType));
            var pkColumn = _dialect.QuoteIdentifier(_metadata.GetPrimaryKeyColumn(entityType));
            return $"DELETE FROM {tableName} WHERE {pkColumn} = {_dialect.ParameterPrefix}Id";
        }

        public virtual string GenerateSoftDelete(Type entityType)
        {
            var tableName = _dialect.QuoteIdentifier(_metadata.GetTableName(entityType));
            var pkColumn = _dialect.QuoteIdentifier(_metadata.GetPrimaryKeyColumn(entityType));
            var isDeletedColumn = _dialect.QuoteIdentifier(_metadata.GetColumnName(entityType, "IsDeleted"));

            // Chuyển DELETE thành UPDATE IsDeleted = 1 (hoặc true tùy dialect, Dapper tự map true -> 1)
            return $"UPDATE {tableName} SET {isDeletedColumn} = {_dialect.ParameterPrefix}IsDeleted WHERE {pkColumn} = {_dialect.ParameterPrefix}Id";
        }

        public string GenerateGetById(Type entityType)
        {
            var tableName = _dialect.QuoteIdentifier(_metadata.GetTableName(entityType));
            var pkColumnName = _metadata.GetPrimaryKeyColumn(entityType);
            var quotedPkColumn = _dialect.QuoteIdentifier(pkColumnName);

            // Lấy danh sách tất cả các thuộc tính để SELECT (ví dụ: SELECT "Id", "Name", "Price"...)
            var properties = entityType.GetProperties();
            var columns = string.Join(", ", properties.Select(p =>
                _dialect.QuoteIdentifier(_metadata.GetColumnName(entityType, p.Name))));

            // Dùng ParameterPrefix của Dialect (@p0 hoặc tương tự)
            // Dapper tự động map tham số tên 'Id' nếu ta truyền object { Id = id }
            return $"SELECT {columns} FROM {tableName} WHERE {quotedPkColumn} = @Id";
        }
    }
}