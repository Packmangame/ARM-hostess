using Microsoft.EntityFrameworkCore;
using RestaurantArm.Wpf.Data.Entities;
using RestaurantArm.Wpf.Mvvm;
using RestaurantArm.Wpf.Services;
using System.Collections.ObjectModel;

namespace RestaurantArm.Wpf.ViewModels;

public sealed class TablesViewModel : ObservableObject
{
    private readonly DbFactory _db;
    public ObservableCollection<TableEntity> Items { get; } = new();
    public ObservableCollection<DiningArea> Areas { get; } = new();

    private TableEntity? _selected;
    public TableEntity? Selected
    {
        get => _selected;
        set
        {
            if (Set(ref _selected, value))
            {
                SaveCommand.RaiseCanExecuteChanged();
                DeleteCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public RelayCommand LoadCommand { get; }
    public RelayCommand AddCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand DeleteCommand { get; }

    public TablesViewModel(DbFactory db)
    {
        _db = db;
        LoadCommand = new RelayCommand(async () => await LoadAsync());
        AddCommand = new RelayCommand(Add);
        SaveCommand = new RelayCommand(async () => await SaveAsync(), () => Selected != null);
        DeleteCommand = new RelayCommand(async () => await DeleteAsync(), () => Selected != null);
    }

    private async Task LoadAsync()
    {
        Items.Clear();
        Areas.Clear();

        await using var ctx = _db.Create();
        foreach (var a in await ctx.DiningAreas.OrderBy(a => a.Name).ToListAsync()) Areas.Add(a);
        foreach (var t in await ctx.Tables.Include(t => t.DiningArea).OrderBy(t => t.DiningAreaId).ThenBy(t => t.Label).ToListAsync()) Items.Add(t);

        Selected = Items.FirstOrDefault();
    }

    private void Add()
    {
        var areaId = Areas.FirstOrDefault()?.Id ?? 0;
        var t = new TableEntity { DiningAreaId = areaId, Label = "Новый", CapacityMin = 1, CapacityMax = 2, IsActive = true };
        Items.Add(t);
        Selected = t;
    }

    private async Task SaveAsync()
    {
        if (Selected == null) return;
        await using var ctx = _db.Create();

        var exists = await ctx.Tables.AnyAsync(x => x.Id == Selected.Id);
        if (!exists) ctx.Tables.Add(Selected);
        else ctx.Tables.Update(Selected);

        await ctx.SaveChangesAsync();
        await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        if (Selected == null) return;
        await using var ctx = _db.Create();

        var entity = await ctx.Tables.FirstOrDefaultAsync(x => x.Id == Selected.Id);
        if (entity != null)
        {
            ctx.Tables.Remove(entity);
            await ctx.SaveChangesAsync();
        }

        await LoadAsync();
    }
}
