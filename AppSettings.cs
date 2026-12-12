using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace YouTube_WinUI
{
    public sealed class AppSettings
    {
        public string Theme { get; set; } = "System";
    }
public static class AppSettingsService
    {
        private static readonly string SettingsDirectory =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "YouTube_WinUI");

        private static readonly string SettingsFile =
            Path.Combine(
                SettingsDirectory,
                "settings.json");

        private static AppSettings _current = new();

        public static AppSettings Current => _current;

        public static async Task LoadAsync()
        {
            try
            {
                if (!File.Exists(SettingsFile))
                {
                    _current = new AppSettings();
                    return;
                }

                string json =
                    await File.ReadAllTextAsync(SettingsFile);

                var settings =
                    JsonSerializer.Deserialize<AppSettings>(json);

                _current =
                    settings ?? new AppSettings();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Settings load error: {ex}");

                _current = new AppSettings();
            }
        }

        public static async Task SaveAsync()
        {
            try
            {
                Directory.CreateDirectory(SettingsDirectory);

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };

                string json =
                    JsonSerializer.Serialize(
                        _current,
                        options);

                await File.WriteAllTextAsync(
                    SettingsFile,
                    json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Settings save error: {ex}");
            }
        }

        public static async Task SetThemeAsync(string theme)
        {
            _current.Theme = theme;

            await SaveAsync();
        }
    }

    public static class AppVersion
    {
        public const string Current = "1.0.0";
    }
}
