using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RestaurantArm.Wpf.Data;

namespace RestaurantArm.Wpf.Services;

public sealed class DbFactory
{
    private readonly string _connStr;

    public DbFactory(IConfiguration cfg)
    {
        _connStr = cfg.GetConnectionString("RestaurantDb")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:RestaurantDb");
    }

    public RestaurantDbContext Create()
    {
        var opt = new DbContextOptionsBuilder<RestaurantDbContext>()
            .UseSqlServer(_connStr)
            .EnableSensitiveDataLogging(false)
            .Options;

        return new RestaurantDbContext(opt);
    }
}
