using Microsoft.EntityFrameworkCore;
using RestaurantArm.Wpf.Data;
using RestaurantArm.Wpf.Data.Entities;

namespace RestaurantArm.Wpf.Services;

public sealed class ReservationService
{
    private readonly DbFactory _db;

    public ReservationService(DbFactory db) => _db = db;

    // Какие статусы считаем "активными" для конфликтов
    private static readonly string[] ActiveStatusCodes = { "NEW", "CONFIRMED", "SEATED" };

    private async Task<List<long>> GetActiveStatusIdsAsync(RestaurantDbContext ctx)
        => await ctx.ReservationStatuses
            .Where(s => ActiveStatusCodes.Contains(s.Code))
            .Select(s => s.Id)
            .ToListAsync();

    private async Task<long> GetTypeIdAsync(RestaurantDbContext ctx, string code)
        => await ctx.ReservationTypes
            .Where(t => t.Code == code)
            .Select(t => t.Id)
            .SingleAsync();

    public async Task<List<TableEntity>> GetAvailableTablesAsync(DateTime startUtc, DateTime endUtc)
    {
        await using var ctx = _db.Create();
        var activeStatusIds = await GetActiveStatusIdsAsync(ctx);
        var areaFullTypeId = await GetTypeIdAsync(ctx, "AREA_FULL");

        // 1) залы, заблокированные целиком
        var blockedAreaIds = await ctx.Reservations
            .Where(r => r.ReservationTypeId == areaFullTypeId
                        && r.DiningAreaId != null
                        && activeStatusIds.Contains(r.StatusId)
                        && r.StartAt < endUtc && startUtc < r.EndAt)
            .Select(r => r.DiningAreaId!.Value)
            .Distinct()
            .ToListAsync();

        // 2) столы, занятые в пересечении
        var busyTableIds = await ctx.ReservationTables
            .Where(rt => rt.Reservation != null
                         && activeStatusIds.Contains(rt.Reservation.StatusId)
                         && rt.Reservation.StartAt < endUtc && startUtc < rt.Reservation.EndAt)
            .Select(rt => rt.TableId)
            .Distinct()
            .ToListAsync();

        return await ctx.Tables
            .Include(t => t.DiningArea)
            .Where(t => t.IsActive
                        && !blockedAreaIds.Contains(t.DiningAreaId)
                        && !busyTableIds.Contains(t.Id))
            .OrderBy(t => t.DiningAreaId)
            .ThenBy(t => t.Label)
            .ToListAsync();
    }

    private async Task EnsureNoAreaFullForTablesAsync(
        RestaurantDbContext ctx,
        DateTime startUtc,
        DateTime endUtc,
        IReadOnlyCollection<long> tableIds,
        long? ignoreReservationId)
    {
        if (tableIds.Count == 0) return;

        var activeStatusIds = await GetActiveStatusIdsAsync(ctx);
        var areaFullTypeId = await GetTypeIdAsync(ctx, "AREA_FULL");

        // залы выбранных столов
        var tableAreaIds = await ctx.Tables
            .Where(t => tableIds.Contains(t.Id))
            .Select(t => t.DiningAreaId)
            .Distinct()
            .ToListAsync();

        if (tableAreaIds.Count == 0) return;

        var query = ctx.Reservations
            .Where(r => r.ReservationTypeId == areaFullTypeId
                        && r.DiningAreaId != null
                        && tableAreaIds.Contains(r.DiningAreaId.Value)
                        && activeStatusIds.Contains(r.StatusId)
                        && r.StartAt < endUtc && startUtc < r.EndAt);

        if (ignoreReservationId.HasValue)
            query = query.Where(r => r.Id != ignoreReservationId.Value);

        var isBlocked = await query.AnyAsync();
        if (isBlocked)
            throw new InvalidOperationException("Cannot create/update TABLES reservation: at least one selected table is in an area rented fully (AREA_FULL) for the same time window.");
    }

    private async Task EnsureTablesNotBusyAsync(
        RestaurantDbContext ctx,
        DateTime startUtc,
        DateTime endUtc,
        IReadOnlyCollection<long> tableIds,
        long? ignoreReservationId)
    {
        if (tableIds.Count == 0) return;

        var activeStatusIds = await GetActiveStatusIdsAsync(ctx);

        var query = ctx.ReservationTables
            .Where(rt => tableIds.Contains(rt.TableId)
                         && rt.Reservation != null
                         && activeStatusIds.Contains(rt.Reservation.StatusId)
                         && rt.Reservation.StartAt < endUtc && startUtc < rt.Reservation.EndAt);

        if (ignoreReservationId.HasValue)
            query = query.Where(rt => rt.ReservationId != ignoreReservationId.Value);

        var anyBusy = await query.AnyAsync();
        if (anyBusy)
            throw new InvalidOperationException("Cannot create/update reservation: one or more selected tables are already reserved for the same time window.");
    }

    public async Task<long> CreateReservationAsync(
        long clientId,
        string reservationTypeCode,
        long statusId,
        long createdByUserId,
        DateTime startUtc,
        DateTime endUtc,
        int partySize,
        long? diningAreaIdForAreaFull,
        IReadOnlyCollection<long> tableIds,
        string? comment)
    {
        await using var ctx = _db.Create();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var typeId = await GetTypeIdAsync(ctx, reservationTypeCode);

        // Валидация перед сохранением
        if (reservationTypeCode == "AREA_FULL")
        {
            if (diningAreaIdForAreaFull == null)
                throw new InvalidOperationException("AREA_FULL reservation requires diningAreaId.");

            // Дополнительно можно проверять, что в этом зале нет активных бронирований столов
            // но это не требуется как обязательное правило (зависит от бизнеса).
        }
        else if (reservationTypeCode == "TABLES")
        {
            var distinctTableIds = tableIds.Distinct().ToList();
            if (distinctTableIds.Count == 0)
                throw new InvalidOperationException("TABLES reservation requires at least one table.");

            await EnsureNoAreaFullForTablesAsync(ctx, startUtc, endUtc, distinctTableIds, ignoreReservationId: null);
            await EnsureTablesNotBusyAsync(ctx, startUtc, endUtc, distinctTableIds, ignoreReservationId: null);
        }

        var res = new Reservation
        {
            ClientId = clientId,
            ReservationTypeId = typeId,
            StatusId = statusId,
            StartAt = startUtc,
            EndAt = endUtc,
            PartySize = partySize,
            Comment = comment,
            CreatedByUserId = createdByUserId,
            DiningAreaId = reservationTypeCode == "AREA_FULL" ? diningAreaIdForAreaFull : null
        };

        ctx.Reservations.Add(res);
        await ctx.SaveChangesAsync();

        if (reservationTypeCode == "TABLES")
        {
            foreach (var tableId in tableIds.Distinct())
            {
                ctx.ReservationTables.Add(new ReservationTable
                {
                    ReservationId = res.Id,
                    TableId = tableId,
                    AssignedByUserId = createdByUserId
                });
            }
            await ctx.SaveChangesAsync();
        }

        await tx.CommitAsync();
        return res.Id;
    }

    public async Task UpdateReservationAsync(
        long reservationId,
        long clientId,
        string reservationTypeCode,
        long statusId,
        DateTime startUtc,
        DateTime endUtc,
        int partySize,
        long? diningAreaIdForAreaFull,
        IReadOnlyCollection<long> newTableIds,
        long actingUserId,
        string? comment)
    {
        await using var ctx = _db.Create();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var res = await ctx.Reservations
            .Include(r => r.ReservationTables)
            .FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new InvalidOperationException("Reservation not found.");

        var typeId = await GetTypeIdAsync(ctx, reservationTypeCode);

        // Валидации
        if (reservationTypeCode == "AREA_FULL")
        {
            if (diningAreaIdForAreaFull == null)
                throw new InvalidOperationException("AREA_FULL reservation requires diningAreaId.");
        }
        else if (reservationTypeCode == "TABLES")
        {
            var distinctTableIds = newTableIds.Distinct().ToList();
            if (distinctTableIds.Count == 0)
                throw new InvalidOperationException("TABLES reservation requires at least one table.");

            await EnsureNoAreaFullForTablesAsync(ctx, startUtc, endUtc, distinctTableIds, ignoreReservationId: reservationId);
            await EnsureTablesNotBusyAsync(ctx, startUtc, endUtc, distinctTableIds, ignoreReservationId: reservationId);
        }

        // Обновление полей
        res.ClientId = clientId;
        res.ReservationTypeId = typeId;
        res.StatusId = statusId;
        res.StartAt = startUtc;
        res.EndAt = endUtc;
        res.PartySize = partySize;
        res.Comment = comment;
        res.DiningAreaId = reservationTypeCode == "AREA_FULL" ? diningAreaIdForAreaFull : null;

        await ctx.SaveChangesAsync();

        // Переназначение столов (только для TABLES)
        if (reservationTypeCode == "TABLES")
        {
            var desired = newTableIds.Distinct().ToHashSet();
            var current = res.ReservationTables.Select(x => x.TableId).ToHashSet();

            var toRemove = current.Except(desired).ToList();
            var toAdd = desired.Except(current).ToList();

            if (toRemove.Count > 0)
            {
                var removeEntities = await ctx.ReservationTables
                    .Where(rt => rt.ReservationId == reservationId && toRemove.Contains(rt.TableId))
                    .ToListAsync();
                ctx.ReservationTables.RemoveRange(removeEntities);
                await ctx.SaveChangesAsync();
            }

            if (toAdd.Count > 0)
            {
                foreach (var tableId in toAdd)
                {
                    ctx.ReservationTables.Add(new ReservationTable
                    {
                        ReservationId = reservationId,
                        TableId = tableId,
                        AssignedByUserId = actingUserId
                    });
                }
                await ctx.SaveChangesAsync();
            }
        }
        else
        {
            // если перевели бронь в AREA_FULL, очищаем столы
            var existing = await ctx.ReservationTables.Where(rt => rt.ReservationId == reservationId).ToListAsync();
            if (existing.Count > 0)
            {
                ctx.ReservationTables.RemoveRange(existing);
                await ctx.SaveChangesAsync();
            }
        }

        await tx.CommitAsync();
    }

    public async Task CancelReservationAsync(long reservationId)
    {
        await using var ctx = _db.Create();
        var cancelledId = await ctx.ReservationStatuses.Where(s => s.Code == "CANCELLED").Select(s => s.Id).SingleAsync();

        var res = await ctx.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new InvalidOperationException("Reservation not found.");

        res.StatusId = cancelledId;
        await ctx.SaveChangesAsync();
    }

    public async Task<Reservation?> GetReservationWithDetailsAsync(long reservationId)
    {
        await using var ctx = _db.Create();
        return await ctx.Reservations
            .Include(r => r.Client)
            .Include(r => r.Status)
            .Include(r => r.ReservationType)
            .Include(r => r.DiningArea)
            .Include(r => r.ReservationTables).ThenInclude(rt => rt.Table).ThenInclude(t => t!.DiningArea)
            .FirstOrDefaultAsync(r => r.Id == reservationId);
    }
}
