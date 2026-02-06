namespace RestaurantArm.Wpf.Data.Entities;

public sealed class ReservationStatus
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    public override string ToString() => Title;
}
