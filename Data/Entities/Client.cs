namespace RestaurantArm.Wpf.Data.Entities;

public sealed class Client
{
    public long Id { get; set; }
    public string ClientType { get; set; } = "PERSON"; // PERSON|COMPANY
    public string Name { get; set; } = "";
    public string? PhoneE164 { get; set; }
    public string? Email { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    public override string ToString() => $"{Name} [{ClientType}]";
}
