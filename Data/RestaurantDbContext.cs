using Microsoft.EntityFrameworkCore;
using RestaurantArm.Wpf.Data.Entities;

namespace RestaurantArm.Wpf.Data;

public sealed class RestaurantDbContext : DbContext
{
    public RestaurantDbContext(DbContextOptions<RestaurantDbContext> options) : base(options) { }

    public DbSet<DiningAreaType> DiningAreaTypes => Set<DiningAreaType>();
    public DbSet<DiningArea> DiningAreas => Set<DiningArea>();
    public DbSet<TableEntity> Tables => Set<TableEntity>();

    public DbSet<ReservationStatus> ReservationStatuses => Set<ReservationStatus>();
    public DbSet<ReservationType> ReservationTypes => Set<ReservationType>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    public DbSet<Client> Clients => Set<Client>();

    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<UserEntity> Users => Set<UserEntity>();

    public DbSet<ReservationTable> ReservationTables => Set<ReservationTable>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Important for SQL Server: EF Core uses OUTPUT clause for INSERT/UPDATE.
        // If a target table has triggers, EF must be configured with HasTrigger(...)
        // otherwise SaveChanges may throw DbUpdateException.

        b.Entity<DiningAreaType>().ToTable("dining_area_types");

        b.Entity<DiningArea>().ToTable("dining_areas", tb =>
        {
            tb.HasTrigger("trg_dining_areas_updated");
        });

        b.Entity<TableEntity>().ToTable("tables", tb =>
        {
            tb.HasTrigger("trg_tables_updated");
        });

        b.Entity<ReservationStatus>().ToTable("reservation_statuses");
        b.Entity<ReservationType>().ToTable("reservation_types");

        b.Entity<Reservation>().ToTable("reservations", tb =>
        {
            tb.HasTrigger("trg_reservations_updated");
            tb.HasTrigger("trg_reservations_require_area_for_area_full");
        });

        b.Entity<Client>().ToTable("clients", tb =>
        {
            tb.HasTrigger("trg_clients_updated");
        });

        b.Entity<Position>().ToTable("positions");

        b.Entity<Employee>().ToTable("employees", tb =>
        {
            tb.HasTrigger("trg_employees_updated");
        });

        b.Entity<UserEntity>().ToTable("users", tb =>
        {
            tb.HasTrigger("trg_users_updated");
        });

        b.Entity<ReservationTable>().ToTable("reservation_tables");

        // ---------------- dining_area_types ----------------
        b.Entity<DiningAreaType>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32);
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        });

        // ---------------- dining_areas ----------------
        b.Entity<DiningArea>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
            e.Property(x => x.AreaTypeId).HasColumnName("area_type_id");
            e.Property(x => x.IsSmokingAllowed).HasColumnName("is_smoking_allowed");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.AreaType)
                .WithMany(x => x.DiningAreas)
                .HasForeignKey(x => x.AreaTypeId);
        });

        // ---------------- tables ----------------
        b.Entity<TableEntity>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DiningAreaId).HasColumnName("dining_area_id");
            e.Property(x => x.Label).HasColumnName("label").HasMaxLength(32);
            e.Property(x => x.CapacityMin).HasColumnName("capacity_min");
            e.Property(x => x.CapacityMax).HasColumnName("capacity_max");
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.DiningArea)
                .WithMany(x => x.Tables)
                .HasForeignKey(x => x.DiningAreaId);
        });

        // ---------------- clients ----------------
        b.Entity<Client>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ClientType).HasColumnName("client_type").HasMaxLength(16);
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
            e.Property(x => x.PhoneE164).HasColumnName("phone_e164").HasMaxLength(20);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(128);
            e.Property(x => x.Note).HasColumnName("note");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasIndex(x => x.PhoneE164)
                .IsUnique()
                .HasFilter("[phone_e164] IS NOT NULL");
        });

        // ---------------- positions ----------------
        b.Entity<Position>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32);
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        });

        // ---------------- employees ----------------
        b.Entity<Employee>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(128);
            e.Property(x => x.PhoneE164).HasColumnName("phone_e164").HasMaxLength(20);
            e.Property(x => x.PositionId).HasColumnName("position_id");
            e.Property(x => x.HiredAt).HasColumnName("hired_at");
            e.Property(x => x.FiredAt).HasColumnName("fired_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.Position)
                .WithMany(x => x.Employees)
                .HasForeignKey(x => x.PositionId);
        });

        // ---------------- users ----------------
        b.Entity<UserEntity>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Login).HasColumnName("login").HasMaxLength(64);
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255);
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.EmployeeId).HasColumnName("employee_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasIndex(x => x.Login).IsUnique();

            e.HasOne(x => x.Employee)
                .WithMany(x => x.Users)
                .HasForeignKey(x => x.EmployeeId);
        });

        // ---------------- reservation_statuses ----------------
        b.Entity<ReservationStatus>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32);
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        });

        // ---------------- reservation_types ----------------
        b.Entity<ReservationType>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32);
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        });

        // ---------------- reservations ----------------
        b.Entity<Reservation>(e =>
        {
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.ReservationTypeId).HasColumnName("reservation_type_id");
            e.Property(x => x.StatusId).HasColumnName("status_id");
            e.Property(x => x.DiningAreaId).HasColumnName("dining_area_id");
            e.Property(x => x.StartAt).HasColumnName("start_at");
            e.Property(x => x.EndAt).HasColumnName("end_at");
            e.Property(x => x.PartySize).HasColumnName("party_size");
            e.Property(x => x.Comment).HasColumnName("comment");
            e.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.Client).WithMany(x => x.Reservations).HasForeignKey(x => x.ClientId);
            e.HasOne(x => x.ReservationType).WithMany(x => x.Reservations).HasForeignKey(x => x.ReservationTypeId);
            e.HasOne(x => x.Status).WithMany(x => x.Reservations).HasForeignKey(x => x.StatusId);
            e.HasOne(x => x.DiningArea).WithMany().HasForeignKey(x => x.DiningAreaId);
            e.HasOne(x => x.CreatedByUser).WithMany(x => x.CreatedReservations).HasForeignKey(x => x.CreatedByUserId);
        });

        // ---------------- reservation_tables ----------------
        b.Entity<ReservationTable>(e =>
        {
            e.HasKey(x => new { x.ReservationId, x.TableId });
            e.Property(x => x.ReservationId).HasColumnName("reservation_id");
            e.Property(x => x.TableId).HasColumnName("table_id");
            e.Property(x => x.AssignedAt).HasColumnName("assigned_at");
            e.Property(x => x.AssignedByUserId).HasColumnName("assigned_by_user_id");

            e.HasOne(x => x.Reservation)
                .WithMany(x => x.ReservationTables)
                .HasForeignKey(x => x.ReservationId);
            e.HasOne(x => x.Table)
                .WithMany(x => x.ReservationTables)
                .HasForeignKey(x => x.TableId);
            e.HasOne(x => x.AssignedByUser)
                .WithMany(x => x.AssignedReservationTables)
                .HasForeignKey(x => x.AssignedByUserId);
        });
    }
}
