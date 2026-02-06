using Microsoft.EntityFrameworkCore;
using RestaurantArm.Wpf.Data.Entities;
using RestaurantArm.Wpf.Mvvm;
using RestaurantArm.Wpf.Services;
using System.Collections.ObjectModel;

namespace RestaurantArm.Wpf.ViewModels;

public sealed class ClientsViewModel : ObservableObject
{
    private readonly DbFactory _db;
    public ObservableCollection<Client> Items { get; } = new();

    private Client? _selected;
    public Client? Selected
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

    public ClientsViewModel(DbFactory db)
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
        await using var ctx = _db.Create();
        var list = await ctx.Clients.OrderBy(x => x.Name).ToListAsync();
        foreach (var x in list) Items.Add(x);
        Selected = Items.FirstOrDefault();
    }

    private void Add()
    {
        var c = new Client { ClientType = "PERSON", Name = "Новый клиент" };
        Items.Add(c);
        Selected = c;
    }

    private async Task SaveAsync()
    {
        if (Selected == null) return;
        await using var ctx = _db.Create();

        var exists = await ctx.Clients.AnyAsync(x => x.Id == Selected.Id);
        if (!exists) ctx.Clients.Add(Selected);
        else ctx.Clients.Update(Selected);

        await ctx.SaveChangesAsync();
        await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        if (Selected == null) return;
        await using var ctx = _db.Create();

        var entity = await ctx.Clients.FirstOrDefaultAsync(x => x.Id == Selected.Id);
        if (entity != null)
        {
            ctx.Clients.Remove(entity);
            await ctx.SaveChangesAsync();
        }

        await LoadAsync();
    }
}
