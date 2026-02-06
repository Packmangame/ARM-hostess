using Microsoft.EntityFrameworkCore;
using RestaurantArm.Wpf.Data.Entities;
using RestaurantArm.Wpf.Mvvm;
using RestaurantArm.Wpf.Services;
using System.Collections.ObjectModel;
using System.Windows;

namespace RestaurantArm.Wpf.ViewModels;

public sealed class ReservationsViewModel : ObservableObject
{
    private readonly DbFactory _db;
    private readonly ReservationService _svc;

    public ObservableCollection<Reservation> Items { get; } = new();
    public ObservableCollection<Client> Clients { get; } = new();
    public ObservableCollection<ReservationStatus> Statuses { get; } = new();
    public ObservableCollection<ReservationType> Types { get; } = new();
    public ObservableCollection<DiningArea> Areas { get; } = new();

    public ObservableCollection<TableEntity> AvailableTables { get; } = new();
    public ObservableCollection<TableEntity> SelectedTables { get; } = new();

    private Reservation? _selectedReservation;
    public Reservation? SelectedReservation
    {
        get => _selectedReservation;
        set
        {
            if (Set(ref _selectedReservation, value))
            {
                if (value != null) _ = LoadReservationIntoFormAsync(value.Id);
                UpdateReservationCommand.RaiseCanExecuteChanged();
                CancelReservationCommand.RaiseCanExecuteChanged();
            }
        }
    }

    // Form fields
    private Client? _selectedClient;
    public Client? SelectedClient { get => _selectedClient; set => Set(ref _selectedClient, value); }

    private ReservationStatus? _selectedStatus;
    public ReservationStatus? SelectedStatus { get => _selectedStatus; set => Set(ref _selectedStatus, value); }

    private ReservationType? _selectedType;
    public ReservationType? SelectedType { get => _selectedType; set => Set(ref _selectedType, value); }

    private DiningArea? _selectedAreaForFullRent;
    public DiningArea? SelectedAreaForFullRent { get => _selectedAreaForFullRent; set => Set(ref _selectedAreaForFullRent, value); }

    private DateTime _date = DateTime.Today;
    public DateTime Date { get => _date; set => Set(ref _date, value); }

    private string _startTime = "18:00";
    public string StartTime { get => _startTime; set => Set(ref _startTime, value); }

    private string _endTime = "20:00";
    public string EndTime { get => _endTime; set => Set(ref _endTime, value); }

    private int _partySize = 4;
    public int PartySize { get => _partySize; set => Set(ref _partySize, value); }

    private string? _comment;
    public string? Comment { get => _comment; set => Set(ref _comment, value); }

    private string _actingLogin = "hostess";
    public string ActingLogin
    {
        get => _actingLogin;
        set => Set(ref _actingLogin, value);
    }

    private string _mode = "Создание";
    public string Mode { get => _mode; set => Set(ref _mode, value); }

    private TableEntity? _pickedAvailable;
    public TableEntity? PickedAvailable { get => _pickedAvailable; set { if (Set(ref _pickedAvailable, value)) AddSelectedTableCommand.RaiseCanExecuteChanged(); } }

    private TableEntity? _pickedSelected;
    public TableEntity? PickedSelected { get => _pickedSelected; set { if (Set(ref _pickedSelected, value)) RemoveSelectedTableCommand.RaiseCanExecuteChanged(); } }

    public RelayCommand LoadCommand { get; }
    public RelayCommand LoadAvailableTablesCommand { get; }
    public RelayCommand AddSelectedTableCommand { get; }
    public RelayCommand RemoveSelectedTableCommand { get; }
    public RelayCommand ClearFormCommand { get; }
    public RelayCommand CreateReservationCommand { get; }
    public RelayCommand UpdateReservationCommand { get; }
    public RelayCommand CancelReservationCommand { get; }

    public ReservationsViewModel(DbFactory db, ReservationService svc)
    {
        _db = db;
        _svc = svc;

        LoadCommand = new RelayCommand(async () => await LoadAsync());
        LoadAvailableTablesCommand = new RelayCommand(async () => await LoadAvailableAsync());
        AddSelectedTableCommand = new RelayCommand(AddTable, () => PickedAvailable != null);
        RemoveSelectedTableCommand = new RelayCommand(RemoveTable, () => PickedSelected != null);

        ClearFormCommand = new RelayCommand(ClearForm);
        CreateReservationCommand = new RelayCommand(async () => await CreateAsync());
        UpdateReservationCommand = new RelayCommand(async () => await UpdateAsync(), () => SelectedReservation != null);
        CancelReservationCommand = new RelayCommand(async () => await CancelAsync(), () => SelectedReservation != null);
    }

    private static bool TryParseTime(string hhmm, out TimeSpan ts)
        => TimeSpan.TryParse(hhmm, out ts);

    private DateTime GetStartUtc()
    {
        if (!TryParseTime(StartTime, out var t)) t = new TimeSpan(18, 0, 0);
        return Date.Date.Add(t);
    }

    private DateTime GetEndUtc()
    {
        if (!TryParseTime(EndTime, out var t)) t = new TimeSpan(20, 0, 0);
        return Date.Date.Add(t);
    }

    private async Task<long> GetActingUserIdAsync()
    {
        await using var ctx = _db.Create();
        return await ctx.Users.Where(u => u.Login == ActingLogin).Select(u => u.Id).FirstAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            Items.Clear(); Clients.Clear(); Statuses.Clear(); Types.Clear(); Areas.Clear();
            AvailableTables.Clear(); SelectedTables.Clear();

            await using var ctx = _db.Create();

            foreach (var x in await ctx.Clients.OrderBy(x => x.Name).ToListAsync()) Clients.Add(x);
            foreach (var x in await ctx.ReservationStatuses.OrderBy(x => x.Title).ToListAsync()) Statuses.Add(x);
            foreach (var x in await ctx.ReservationTypes.OrderBy(x => x.Title).ToListAsync()) Types.Add(x);
            foreach (var x in await ctx.DiningAreas.OrderBy(x => x.Name).ToListAsync()) Areas.Add(x);

            var list = await ctx.Reservations
                .Include(r => r.Client)
                .Include(r => r.Status)
                .Include(r => r.ReservationType)
                .Include(r => r.DiningArea)
                .Include(r => r.ReservationTables).ThenInclude(rt => rt.Table).ThenInclude(t => t!.DiningArea)
                .OrderByDescending(r => r.StartAt)
                .Take(300)
                .ToListAsync();

            foreach (var r in list) Items.Add(r);

            ClearForm();
            SelectedReservation = null;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Загрузка данных", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ClearForm()
    {
        Mode = "Создание";
        SelectedClient = Clients.FirstOrDefault();
        SelectedStatus = Statuses.FirstOrDefault(s => s.Code == "NEW") ?? Statuses.FirstOrDefault();
        SelectedType = Types.FirstOrDefault(t => t.Code == "TABLES") ?? Types.FirstOrDefault();
        SelectedAreaForFullRent = Areas.FirstOrDefault();
        Date = DateTime.Today;
        StartTime = "18:00";
        EndTime = "20:00";
        PartySize = 4;
        Comment = null;
        SelectedTables.Clear();
        AvailableTables.Clear();
    }

    private async Task LoadReservationIntoFormAsync(long reservationId)
    {
        try
        {
            var res = await _svc.GetReservationWithDetailsAsync(reservationId);
            if (res == null) return;

            Mode = $"Редактирование #{res.Id}";

            SelectedClient = Clients.FirstOrDefault(c => c.Id == res.ClientId);
            SelectedStatus = Statuses.FirstOrDefault(s => s.Id == res.StatusId);
            SelectedType = Types.FirstOrDefault(t => t.Id == res.ReservationTypeId);
            SelectedAreaForFullRent = res.DiningAreaId.HasValue ? Areas.FirstOrDefault(a => a.Id == res.DiningAreaId.Value) : Areas.FirstOrDefault();

            Date = res.StartAt.Date;
            StartTime = res.StartAt.ToString("HH:mm");
            EndTime = res.EndAt.ToString("HH:mm");
            PartySize = res.PartySize;
            Comment = res.Comment;

            SelectedTables.Clear();
            foreach (var rt in res.ReservationTables.OrderBy(x => x.TableId))
            {
                if (rt.Table != null)
                    SelectedTables.Add(rt.Table);
            }

            AvailableTables.Clear();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Загрузка бронирования", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadAvailableAsync()
    {
        try
        {
            AvailableTables.Clear();
            var start = GetStartUtc();
            var end = GetEndUtc();

            var list = await _svc.GetAvailableTablesAsync(start, end);
            foreach (var t in list) AvailableTables.Add(t);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Свободные столы", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AddTable()
    {
        if (PickedAvailable == null) return;
        if (SelectedTables.Any(x => x.Id == PickedAvailable.Id)) return;
        SelectedTables.Add(PickedAvailable);
    }

    private void RemoveTable()
    {
        if (PickedSelected == null) return;
        SelectedTables.Remove(PickedSelected);
    }

    private async Task CreateAsync()
    {
        try
        {
            if (SelectedClient == null || SelectedStatus == null || SelectedType == null)
                throw new InvalidOperationException("Заполните Клиент/Тип/Статус.");

            var start = GetStartUtc();
            var end = GetEndUtc();
            if (end <= start) throw new InvalidOperationException("Время окончания должно быть позже начала.");

            var actingUserId = await GetActingUserIdAsync();

            var typeCode = SelectedType.Code;
            var tableIds = SelectedTables.Select(t => t.Id).ToList();
            long? areaId = typeCode == "AREA_FULL" ? SelectedAreaForFullRent?.Id : null;

            await _svc.CreateReservationAsync(
                clientId: SelectedClient.Id,
                reservationTypeCode: typeCode,
                statusId: SelectedStatus.Id,
                createdByUserId: actingUserId,
                startUtc: start,
                endUtc: end,
                partySize: PartySize,
                diningAreaIdForAreaFull: areaId,
                tableIds: tableIds,
                comment: Comment
            );

            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Создание бронирования", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task UpdateAsync()
    {
        try
        {
            if (SelectedReservation == null) return;
            if (SelectedClient == null || SelectedStatus == null || SelectedType == null)
                throw new InvalidOperationException("Заполните Клиент/Тип/Статус.");

            var start = GetStartUtc();
            var end = GetEndUtc();
            if (end <= start) throw new InvalidOperationException("Время окончания должно быть позже начала.");

            var actingUserId = await GetActingUserIdAsync();

            var typeCode = SelectedType.Code;
            var tableIds = SelectedTables.Select(t => t.Id).ToList();
            long? areaId = typeCode == "AREA_FULL" ? SelectedAreaForFullRent?.Id : null;

            await _svc.UpdateReservationAsync(
                reservationId: SelectedReservation.Id,
                clientId: SelectedClient.Id,
                reservationTypeCode: typeCode,
                statusId: SelectedStatus.Id,
                startUtc: start,
                endUtc: end,
                partySize: PartySize,
                diningAreaIdForAreaFull: areaId,
                newTableIds: tableIds,
                actingUserId: actingUserId,
                comment: Comment
            );

            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Обновление бронирования", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task CancelAsync()
    {
        try
        {
            if (SelectedReservation == null) return;
            await _svc.CancelReservationAsync(SelectedReservation.Id);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Отмена бронирования", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
