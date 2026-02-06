namespace RestaurantArm.Wpf.Data.Entities;

public sealed class TableEntity
{
    public long Id { get; set; }
    public long DiningAreaId { get; set; }
    public string Label { get; set; } = "";
    public int CapacityMin { get; set; }
    public int CapacityMax { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public DiningArea? DiningArea { get; set; }
    public ICollection<ReservationTable> ReservationTables { get; set; } = new List<ReservationTable>();

    public override string ToString() => $"{Label} ({CapacityMin}-{CapacityMax})";
}
