namespace RestaurantArm.Wpf.Data.Entities;

public sealed class Position
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
