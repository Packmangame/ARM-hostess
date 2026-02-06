namespace RestaurantArm.Wpf.Data.Entities;

public sealed class ReservationTable
{
    public long ReservationId { get; set; }
    public long TableId { get; set; }
    public DateTime AssignedAt { get; set; }
    public long AssignedByUserId { get; set; }

    public Reservation? Reservation { get; set; }
    public TableEntity? Table { get; set; }
    public UserEntity? AssignedByUser { get; set; }
}
