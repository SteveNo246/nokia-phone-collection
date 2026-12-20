using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NokiaPhoneCollection.App.Views;

namespace NokiaPhoneCollection.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = "诺基亚手机收藏";
        AppWindow.SetIcon("Assets/AppIcon.ico");

        // Mica backdrop
        SystemBackdrop = new MicaBackdrop();

        // Custom title bar
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        NavView.SelectionChanged += NavView_SelectionChanged;
        NavView.SelectedItem = NavView.MenuItems[0];
        ContentFrame.Navigate(typeof(PhonesPage));
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item)
        {
            var tag = item.Tag?.ToString();
            Type? pageType = tag switch
            {
                "phones" => typeof(PhonesPage),
                "search" => typeof(SearchPage),
                "firmware" => typeof(FirmwarePage),
                "settings" => typeof(SettingsPage),
                _ => null
            };

            if (pageType != null)
                ContentFrame.Navigate(pageType);
        }
    }
}
