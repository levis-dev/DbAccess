namespace DbAccess.Core.Specifications
{
    // Lớp chứa kết quả SQL cuối cùng và danh sách tham số (Parameters)
    public class SqlQueryResult
    {
        public string Sql { get; set; }
        public object Parameters { get; set; }
    }
}