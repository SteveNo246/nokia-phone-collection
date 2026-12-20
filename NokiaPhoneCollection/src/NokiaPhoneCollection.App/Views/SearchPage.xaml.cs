using Microsoft.UI.Xaml.Controls;
using NokiaPhoneCollection.App.ViewModels;

namespace NokiaPhoneCollection.App.Views;

public sealed partial class SearchPage : Page
{
    public SearchPage()
    {
        InitializeComponent();
        DataContext = new SearchViewModel(App.GetService<Core.Services.IPhoneService>());
    }
}
