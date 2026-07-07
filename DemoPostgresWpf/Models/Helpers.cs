using DbAccess.Abstractions.Providers;
using DbAccess.Abstractions.Specifications;
using System.Linq.Expressions;

namespace DemoPostgresWpf.Models
{
    public class PgUserProvider : ICurrentUserProvider
    {
        public string GetCurrentUserId() => "WPF_PgAdmin_User";
    }

    public class PgProductSpecification : BaseSpecification<PgProduct>
    {
        // Truyền thẳng skip và take vào constructor
        public PgProductSpecification(Expression<Func<PgProduct, bool>> criteria, int skip, int take) : base(criteria)
        {
            // Gọi hàm protected từ bên trong class kế thừa
            ApplyPaging(skip, take);
        }
    }
}