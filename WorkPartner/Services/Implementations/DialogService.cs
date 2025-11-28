using System.Windows;

namespace WorkPartner.Services.Implementations
{
    public class DialogService : IDialogService
    {
        public void ShowMessageBox(string message)
        {
            MessageBox.Show(message, "알림", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public void ShowAlert(string message, string title)
        {
            var alertWindow = new AlertWindow(message, title);

            if (Application.Current.MainWindow != null && Application.Current.MainWindow.IsVisible)
            {
                alertWindow.Owner = null;
                alertWindow.Topmost = true;
                alertWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                alertWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            alertWindow.ShowDialog();
        }
    }
}