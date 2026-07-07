using DbAccess.Abstractions.Providers;

namespace DemoApp.Models
{
    public class MockUserProvider : ICurrentUserProvider
    {
        public string GetCurrentUserId() => "WPF_Desktop_User";
    }
}
