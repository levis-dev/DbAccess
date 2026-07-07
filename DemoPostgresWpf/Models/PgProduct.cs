using DbAccess.Abstractions.Entities;

public class PgProduct : ISoftDelete, IAuditable
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsDeleted { get; set; }

    // Thông tin tạo mới (Bắt buộc)
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;

    // Thông tin cập nhật (Phải là Nullable)
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; } // THÊM DẤU ? Ở ĐÂY
}