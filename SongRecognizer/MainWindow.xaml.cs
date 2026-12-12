using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using SongRecognizer.Views;

namespace SongRecognizer;

public sealed partial class MainWindow : Window
{
    private NavigationViewItem? _lastSelectedItem;

    public MainWindow()
    {
        this.InitializeComponent();
        _lastSelectedItem = RecognitionNavigationItem;
        AppNavigation.SelectedItem = RecognitionNavigationItem;
        if (ContentFrame.CurrentSourcePageType != typeof(MainPage))
        {
            ContentFrame.Navigate(typeof(MainPage));
        }
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarDragRegion);

        if (MicaController.IsSupported())
        {
            SystemBackdrop = new MicaBackdrop();
        }
        else if (DesktopAcrylicController.IsSupported())
        {
            SystemBackdrop = new DesktopAcrylicBackdrop();
        }

        AppWindow.Resize(new Windows.Graphics.SizeInt32(520, 760));
    }

    private void MenuToggleButton_Click(object sender, RoutedEventArgs e)
    {
        AppNavigation.IsPaneOpen = !AppNavigation.IsPaneOpen;
    }

    private async void AppNavigation_SelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            var dialog = new SettingsDialog(App.SettingsService, App.MainViewModel)
            {
                XamlRoot = sender.XamlRoot
            };

            await dialog.ShowAsync();
            sender.SelectedItem = _lastSelectedItem;
            return;
        }

        if (args.SelectedItemContainer is not NavigationViewItem selectedItem)
        {
            return;
        }

        var pageType = selectedItem.Tag?.ToString() switch
        {
            "recognition" => typeof(MainPage),
            "history" => typeof(HistoryPage),
            _ => null
        };

        if (pageType is null)
        {
            return;
        }

        _lastSelectedItem = selectedItem;
        if (ContentFrame.CurrentSourcePageType != pageType)
        {
            if (pageType == typeof(MainPage))
            {
                App.MainViewModel.IsSelectionMode = false;
            }

            ContentFrame.Navigate(pageType);
        }
    }
}
