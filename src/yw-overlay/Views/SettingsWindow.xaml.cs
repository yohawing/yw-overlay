using System.Windows;
using YwOverlay.Services;

namespace YwOverlay.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsService _settingsService;

    public SettingsWindow(SettingsService settingsService)
    {
        InitializeComponent();
        _settingsService = settingsService;

        var s = _settingsService.Settings;
        TopmostRadio.IsChecked = s.AlwaysOnTop;
        DesktopRadio.IsChecked = !s.AlwaysOnTop;
        MergedRadio.IsChecked = s.Merged;
        SeparatedRadio.IsChecked = !s.Merged;
        ShowGpuCheck.IsChecked = s.ShowGpu;
        ShowSystemCheck.IsChecked = s.ShowSystem;
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        var s = _settingsService.Settings;
        s.AlwaysOnTop = TopmostRadio.IsChecked == true;
        s.Merged = MergedRadio.IsChecked == true;
        s.ShowGpu = ShowGpuCheck.IsChecked == true;
        s.ShowSystem = ShowSystemCheck.IsChecked == true;
        _settingsService.Save();
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
