# Restaurant ARM (WPF + SQL Server)

## 1) Database (SSMS 22)
1. Open `Scripts/CreateAndSeed.sql` in SSMS.
2. Run the script. It creates DB `restaurant_arm` and seeds reference data and a few demo records.

## 2) App config
Edit `appsettings.json`:
- `ConnectionStrings:RestaurantDb` must point to your SQL Server and DB `restaurant_arm`.

Example:
```json
{
  "ConnectionStrings": {
    "RestaurantDb": "Server=...;Database=restaurant_arm;User Id=...;Password=...;TrustServerCertificate=True;"
  }
}
```

## 3) Core features implemented
### Reservations
- Create TABLES reservation with explicit list of tables.
- Create AREA_FULL reservation (full rent of a dining area).
- Edit existing reservation (time window, client, status, type, tables, full-rent area).
- Cancel reservation (status -> CANCELLED).

### Hard validation on Create/Update
- If you create/update a **TABLES** reservation and any selected table belongs to a dining area that has an **AREA_FULL** reservation intersecting the same time window, the operation is blocked.
- If any selected table is already reserved (TABLES) in the same time window (active statuses), the operation is blocked.

Active statuses used for conflicts: `NEW`, `CONFIRMED`, `SEATED`.

## Notes
- This is a source-only project (WPF targets Windows). Build it in Visual Studio on Windows.
- Authentication is not implemented; `ActingLogin` is a simple field used to select the acting user for audit columns.
