namespace RestaurantArm.Wpf.Data.Entities;

public sealed class ReservationType
{
    public long Id { get; set; }
    public string Code { get; set; } = ""; // TABLES | AREA_FULL
    public string Title { get; set; } = "";

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    public override string ToString() => Title;
}
