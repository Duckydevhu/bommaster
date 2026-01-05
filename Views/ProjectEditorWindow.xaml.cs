using BomMaster.Models;
using System.Windows;

namespace BomMaster.Views
{
    public partial class ProjectEditorWindow : Window
    {
        // Ebben tároljuk majd az adatokat, amit a MainWindow kivesz innen
        public ProjectHeader ProjectHeader { get; private set; }

        public ProjectEditorWindow()
        {
            InitializeComponent();
            ProjectHeader = new ProjectHeader(); // Üres projekt előkészítése
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Validáció
            if (string.IsNullOrWhiteSpace(TxtName.Text))
            {
                MessageBox.Show("A projekt neve kötelező!");
                return;
            }

            // Adatok átírása az objektumba
            ProjectHeader.Name = TxtName.Text;
            ProjectHeader.Customer = TxtCustomer.Text;
            ProjectHeader.Responsible = TxtResponsible.Text;
            ProjectHeader.Description = TxtDescription.Text;

            // Generálunk egy fájlnevet a JSON-nek (de még nem hozzuk létre a fájlt)
            // Pl: Projekt_KovacsKft_20231023_12345.json
            string safeName = TxtName.Text.Replace(" ", "_"); // Szóközök cseréje, hogy ne legyen bibis
            ProjectHeader.FilePath = $"Projekt_{safeName}_{System.DateTime.Now.Ticks}.json";

            DialogResult = true;
            Close();
        }
    }
}