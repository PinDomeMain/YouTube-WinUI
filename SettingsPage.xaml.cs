using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace YouTube_WinUI
{
    public sealed partial class SettingsPage : Page
    {
        private MainWindow? _mainWindow;
        private bool _isLoadingSettings;

        public SettingsPage()
        {
            InitializeComponent();

            Loaded += SettingsPage_Loaded;
        }

        public void SetMainWindow(MainWindow mainWindow)
        {
            _mainWindow = mainWindow;
        }

        private async void SettingsPage_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            _isLoadingSettings = true;

            await AppSettingsService.LoadAsync();

            string theme =
                AppSettingsService.Current.Theme;

            for (int i = 0; i < ThemeComboBox.Items.Count; i++)
            {
                if (ThemeComboBox.Items[i] is ComboBoxItem item &&
                    item.Tag?.ToString() == theme)
                {
                    ThemeComboBox.SelectedIndex = i;
                    break;
                }
            }

            VersionText.Text = AppVersion.Current;

            _isLoadingSettings = false;
        }

        private async void ThemeComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (_isLoadingSettings)
                return;

            if (ThemeComboBox.SelectedItem is not ComboBoxItem item)
                return;

            string theme =
                item.Tag?.ToString() ?? "System";

            await AppSettingsService.SetThemeAsync(theme);

            if (_mainWindow != null)
            {
                await _mainWindow.ApplyAppThemeAsync(theme);
            }
        }
    }
}