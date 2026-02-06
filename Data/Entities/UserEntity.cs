namespace RestaurantArm.Wpf.Data.Entities;

public sealed class UserEntity
{
    public long Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; }
    public long? EmployeeId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Employee? Employee { get; set; }
    public ICollection<Reservation> CreatedReservations { get; set; } = new List<Reservation>();
    public ICollection<ReservationTable> AssignedReservationTables { get; set; } = new List<ReservationTable>();

    public override string ToString() => Login;
}
