namespace RestaurantArm.Wpf.Data.Entities;

public sealed class Employee
{
    public long Id { get; set; }
    public string FullName { get; set; } = "";
    public string? PhoneE164 { get; set; }
    public long PositionId { get; set; }
    public DateTime? HiredAt { get; set; }
    public DateTime? FiredAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Position? Position { get; set; }
    public ICollection<UserEntity> Users { get; set; } = new List<UserEntity>();
}
