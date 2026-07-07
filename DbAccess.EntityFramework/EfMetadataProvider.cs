using DbAccess.Abstractions.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DbAccess.EntityFramework
{
    public class EfMetadataProvider : IMetadataProvider
    {
        private readonly IModel _model;

        public EfMetadataProvider(IModel model)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
        }

        public string GetTableName(Type entityType)
        {
            var entity = _model.FindEntityType(entityType);
            if (entity == null)
                throw new InvalidOperationException($"Entity type '{entityType.Name}' not found in EF Core model.");

            return entity.GetTableName() ?? entityType.Name;
        }

        public string GetColumnName(Type entityType, string propertyName)
        {
            var entity = _model.FindEntityType(entityType);
            if (entity == null)
                throw new InvalidOperationException($"Entity type '{entityType.Name}' not found.");

            var property = entity.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException($"Property '{propertyName}' not found on entity '{entityType.Name}'.");

            // Lấy StoreObjectIdentifier định danh cho Bảng (bắt buộc từ EF Core 5.0+)
            var tableName = entity.GetTableName();
            var schema = entity.GetSchema();
            var storeObjectId = StoreObjectIdentifier.Table(tableName, schema);

            return property.GetColumnName(storeObjectId) ?? propertyName;
        }

        public string GetPrimaryKeyColumn(Type entityType)
        {
            var entity = _model.FindEntityType(entityType);
            if (entity == null)
                throw new InvalidOperationException($"Entity type '{entityType.Name}' not found.");

            var pk = entity.FindPrimaryKey();
            if (pk == null || pk.Properties.Count == 0)
                throw new InvalidOperationException($"Primary key not found for entity '{entityType.Name}'.");

            var tableName = entity.GetTableName();
            var schema = entity.GetSchema();
            var storeObjectId = StoreObjectIdentifier.Table(tableName, schema);

            // Giả định PK là cột đơn cho giai đoạn thiết lập nền tảng
            var firstPkProperty = pk.Properties.First();
            return firstPkProperty.GetColumnName(storeObjectId) ?? firstPkProperty.Name;
        }
    }
}