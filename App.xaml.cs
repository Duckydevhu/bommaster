using System.Windows;
using QuestPDF.Infrastructure; //pdf licenckezelés miatt

namespace BomMaster
{
    public partial class App : Application
    {
        public App()
        {
            // Beállítjuk az ingyenes licencet
            QuestPDF.Settings.License = LicenseType.Community;
        }
    }
}