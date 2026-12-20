using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using NokiaPhoneCollection.Core.Models;
using NokiaPhoneCollection.Core.Services;

namespace NokiaPhoneCollection.App.ViewModels;

public partial class FirmwareViewModel : ObservableObject
{
    private readonly IFirmwareService _firmwareService;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private int _totalCount;

    public ObservableCollection<Firmware> Results { get; } = new();
    public ObservableCollection<string> Types { get; } = new();

    public FirmwareViewModel(IFirmwareService firmwareService) => _firmwareService = firmwareService;

    [RelayCommand]
    private async Task LoadAsync(CancellationToken ct)
    {
        IsLoading = true;
        try
        {
            var types = await _firmwareService.GetDistinctTypesAsync(ct);
            Types.Clear();
            foreach (var t in types) Types.Add(t);
            TotalCount = await _firmwareService.GetCountAsync(ct);
            await SearchAsync(ct);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task SearchAsync(CancellationToken ct)
    {
        var results = await _firmwareService.SearchAsync(SearchQuery, ct: ct);
        Results.Clear();
        foreach (var f in results) Results.Add(f);
    }
}
