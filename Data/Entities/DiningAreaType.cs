namespace RestaurantArm.Wpf.Data.Entities;

public sealed class DiningAreaType
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";

    public ICollection<DiningArea> DiningAreas { get; set; } = new List<DiningArea>();
}
