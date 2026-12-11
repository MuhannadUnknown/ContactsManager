using System.Configuration;
using System.Data;
using System.Windows;
using ContactsManager.Data;
using Microsoft.EntityFrameworkCore;

namespace ContactsManager
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e) 
        {

            try
            {
                using (var db = new AppDbContext())
                {
                    db.Database.Migrate();
                }
            }
            catch (Exception) 
            {
                MessageBox.Show("حدث خطا أثناء إجراء اتصال بقاعدة البيانات",
                    "خطأ",MessageBoxButton.OK, MessageBoxImage.Error);

                Shutdown();
                return;
            }

            base.OnStartup(e);
        }

    }

}
