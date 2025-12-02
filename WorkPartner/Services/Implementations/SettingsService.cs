using System.Threading.Tasks;

namespace WorkPartner.Services.Implementations
{
    public class SettingsService : ISettingsService
    {
        public AppSettings LoadSettings()
        {
            return DataManager.LoadSettings();
        }

        public Task SetTaskColorAsync(string taskName, string colorHex)
        {
            var settings = DataManager.LoadSettings();
            settings.TaskColors[taskName] = colorHex;
            DataManager.SaveSettings(settings);
            return Task.CompletedTask;
        }



        public void SaveSettings(AppSettings settings)
        {
            DataManager.SaveSettings(settings);
        }
    }
}