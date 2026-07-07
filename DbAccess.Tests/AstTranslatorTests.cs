using DbAccess.Abstractions.Metadata;
using DbAccess.Core.Ast;
using DbAccess.Core.Dialects;
using Moq;
using System.Linq.Expressions;

namespace DbAccess.Tests
{
    // Class Dummy để Test
    public class TestUser { public int Age { get; set; } }

    public class AstTranslatorTests
    {
        [Fact]
        public void Translate_SimpleGreaterThanExpression_ReturnsCorrectSql()
        {
            // Arrange
            var mockMetadata = new Mock<IMetadataProvider>();
            mockMetadata.Setup(m => m.GetColumnName(typeof(TestUser), "Age")).Returns("AgeColumn");

            var translator = new ExpressionToAstTranslator(mockMetadata.Object);
            var dialect = new SqlServerDialect();
            var generator = new SqlAstGenerator(dialect);

            // Xây dựng Expression: x => x.Age > 18
            Expression<Func<TestUser, bool>> expression = x => x.Age > 18;

            // Act
            var astNode = translator.Translate(expression);
            var result = generator.Generate(astNode);

            // Assert
            Assert.NotNull(result);
            // Kiểm tra SQL sinh ra (Lưu ý AST bọc ngoặc theo cấu trúc cây)
            Assert.Equal("([AgeColumn] > @p0)", result.Sql);
            // Kiểm tra Parameter có đúng là 18 không
            Assert.True(result.Parameters.ContainsKey("p0"));
            Assert.Equal(18, result.Parameters["p0"]);
        }
    }
}