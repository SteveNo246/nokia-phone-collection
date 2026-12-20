using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NokiaPhoneCollection.Core.Models;
using NokiaPhoneCollection.Core.Services;

namespace NokiaPhoneCollection.App.ViewModels;

public partial class PhonesViewModel : ObservableObject
{
    private readonly IPhoneService _phoneService;

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private int _totalCount;

    public ObservableCollection<Phone> Phones { get; } = new();

    public PhonesViewModel(IPhoneService phoneService)
    {
        _phoneService = phoneService;
    }

    [RelayCommand]
    private async Task LoadAsync(CancellationToken ct)
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var phones = await _phoneService.GetAllAsync(ct);
            Phones.Clear();
            foreach (var p in phones) Phones.Add(p);
            TotalCount = phones.Count;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"加载失败: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(Phone? phone, CancellationToken ct)
    {
        if (phone == null) return;
        try
        {
            await _phoneService.DeleteAsync(phone.Id, ct);
            Phones.Remove(phone);
            TotalCount = Phones.Count;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"删除失败: {ex.Message}";
        }
    }
}
