using Microsoft.UI.Xaml.Controls;
using NokiaPhoneCollection.App.ViewModels;

namespace NokiaPhoneCollection.App.Views;

public sealed partial class FirmwarePage : Page
{
    public FirmwarePage()
    {
        InitializeComponent();
        var vm = new FirmwareViewModel(App.GetService<Core.Services.IFirmwareService>());
        DataContext = vm;
        Loaded += async (_, _) => await vm.LoadCommand.ExecuteAsync(null);
    }
}
