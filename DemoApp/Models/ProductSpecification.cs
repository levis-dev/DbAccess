using DbAccess.Abstractions.Specifications;
using System.Linq.Expressions;

namespace DemoApp.Models
{
    public class ProductSpecification : BaseSpecification<Product>
    {
        public ProductSpecification(Expression<Func<Product, bool>> criteria) : base(criteria) { }
    }
}
