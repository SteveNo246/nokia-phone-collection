using Microsoft.UI.Xaml.Controls;
using NokiaPhoneCollection.App.ViewModels;

namespace NokiaPhoneCollection.App.Views;

public sealed partial class PhonesPage : Page
{
    private readonly PhonesViewModel _vm;

    public PhonesPage()
    {
        InitializeComponent();
        _vm = new PhonesViewModel(App.GetService<Core.Services.IPhoneService>());
        DataContext = _vm;
        Loaded += async (_, _) => await _vm.LoadCommand.ExecuteAsync(null);
    }
}
