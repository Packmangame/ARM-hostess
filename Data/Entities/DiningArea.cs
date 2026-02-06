namespace RestaurantArm.Wpf.Data.Entities;

public sealed class DiningArea
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public long AreaTypeId { get; set; }
    public bool IsSmokingAllowed { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public DiningAreaType? AreaType { get; set; }
    public ICollection<TableEntity> Tables { get; set; } = new List<TableEntity>();

    public override string ToString() => Name;
}
