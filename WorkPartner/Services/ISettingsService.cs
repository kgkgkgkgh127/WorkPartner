using System.Threading.Tasks;

namespace WorkPartner.Services
{
    public interface ISettingsService
    {
        Task SetTaskColorAsync(string taskName, string colorHex);
        AppSettings LoadSettings();
        void SaveSettings(AppSettings settings);
    }
}