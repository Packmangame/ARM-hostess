namespace RestaurantArm.Wpf.Data.Entities;

public sealed class Reservation
{
    public long Id { get; set; }

    public long ClientId { get; set; }
    public long ReservationTypeId { get; set; }
    public long StatusId { get; set; }

    public long? DiningAreaId { get; set; }

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public int PartySize { get; set; }
    public string? Comment { get; set; }

    public long CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Client? Client { get; set; }
    public ReservationType? ReservationType { get; set; }
    public ReservationStatus? Status { get; set; }
    public DiningArea? DiningArea { get; set; }
    public UserEntity? CreatedByUser { get; set; }

    public ICollection<ReservationTable> ReservationTables { get; set; } = new List<ReservationTable>();
}
