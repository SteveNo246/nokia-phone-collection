using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using NokiaPhoneCollection.Core.Models;
using NokiaPhoneCollection.Core.Services;

namespace NokiaPhoneCollection.App.ViewModels;

public partial class SearchViewModel : ObservableObject
{
    private readonly IPhoneService _phoneService;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private int _resultCount;

    public ObservableCollection<Phone> Results { get; } = new();

    public SearchViewModel(IPhoneService phoneService) => _phoneService = phoneService;

    [RelayCommand]
    private async Task SearchAsync(CancellationToken ct)
    {
        IsLoading = true;
        try
        {
            var results = await _phoneService.SearchAsync(SearchQuery, ct: ct);
            Results.Clear();
            foreach (var p in results) Results.Add(p);
            ResultCount = results.Count;
        }
        finally { IsLoading = false; }
    }
}
