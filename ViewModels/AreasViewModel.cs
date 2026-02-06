using Microsoft.EntityFrameworkCore;
using RestaurantArm.Wpf.Data.Entities;
using RestaurantArm.Wpf.Mvvm;
using RestaurantArm.Wpf.Services;
using System.Collections.ObjectModel;

namespace RestaurantArm.Wpf.ViewModels;

public sealed class AreasViewModel : ObservableObject
{
    private readonly DbFactory _db;
    public ObservableCollection<DiningArea> Items { get; } = new();
    public ObservableCollection<DiningAreaType> Types { get; } = new();

    private DiningArea? _selected;
    public DiningArea? Selected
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

    public AreasViewModel(DbFactory db)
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
        Types.Clear();

        await using var ctx = _db.Create();
        foreach (var t in await ctx.DiningAreaTypes.OrderBy(x => x.Title).ToListAsync()) Types.Add(t);
        foreach (var a in await ctx.DiningAreas.Include(x => x.AreaType).OrderBy(x => x.Name).ToListAsync()) Items.Add(a);

        Selected = Items.FirstOrDefault();
    }

    private void Add()
    {
        var typeId = Types.FirstOrDefault()?.Id ?? 0;
        var a = new DiningArea { Name = "Новый зал", AreaTypeId = typeId, IsActive = true };
        Items.Add(a);
        Selected = a;
    }

    private async Task SaveAsync()
    {
        if (Selected == null) return;
        await using var ctx = _db.Create();

        var exists = await ctx.DiningAreas.AnyAsync(x => x.Id == Selected.Id);
        if (!exists) ctx.DiningAreas.Add(Selected);
        else ctx.DiningAreas.Update(Selected);

        await ctx.SaveChangesAsync();
        await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        if (Selected == null) return;
        await using var ctx = _db.Create();

        var entity = await ctx.DiningAreas.FirstOrDefaultAsync(x => x.Id == Selected.Id);
        if (entity != null)
        {
            ctx.DiningAreas.Remove(entity);
            await ctx.SaveChangesAsync();
        }

        await LoadAsync();
    }
}
