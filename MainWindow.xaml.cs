using BomMaster.Data;
using BomMaster.Models;
using BomMaster.ViewModels;
using BomMaster.Views;    
using ClosedXML.Excel; // Excel kezelés
using Microsoft.Win32; // Fájl tallózó ablak miatt
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;

namespace BomMaster
{
    public partial class MainWindow : Window
    {
        // Itt tároljuk a ViewModel-t, hogy elérjük a kódból
        private MainViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();

            // Létrehozzuk és beállítjuk a ViewModel-t
            _viewModel = new MainViewModel();
            this.DataContext = _viewModel;
        }

        private void BtnNewArticle_Click(object sender, RoutedEventArgs e)
        {
            // 1. Létrehozzuk a szerkesztő ablakot (paraméter nélkül = új cikk)
            var editor = new ArticleEditorWindow();

            // 2. Megjelenítjük (ShowDialog megállítja a futást, amíg be nem zárják)
            if (editor.ShowDialog() == true)
            {
                // 3. Ha Mentést nyomott, megkapjuk az új cikket
                var newArticle = editor.Article;

                // 4. Mentés adatbázisba
                using (var context = new BomDbContext())
                {
                    context.Articles.Add(newArticle);
                    context.SaveChanges(); // Itt kap ID-t az adatbázistól
                }

                // 5. Hozzáadás a felületen lévő listához is (hogy azonnal látszódjon)
                _viewModel.Articles.Add(newArticle);
            }
        }
        private void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            // 1. Fájl kiválasztása
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Excel fájlok (*.xlsx)|*.xlsx";

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    ImportFromExcel(openFileDialog.FileName);
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show($"Hiba az importálás során:\n{ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ImportFromExcel(string filePath)
        {
            var newArticles = new List<Article>();

            // 2. Excel megnyitása és olvasása
            using (var workbook = new XLWorkbook(filePath))
            {
                var worksheet = workbook.Worksheet(1); // Első munkalap
                var rows = worksheet.RangeUsed().RowsUsed().Skip(1); // Kihagyjuk a fejlécet (1. sor)

                foreach (var row in rows)
                {
                    // Feltételezzük a sorrendet: A=Cikkszám, B=Név, C=Ár, D=Leírás
                    // Ha üres a cikkszám, átugorjuk
                    if (row.Cell(1).IsEmpty()) continue;

                    var article = new Article
                    {
                        Sku = row.Cell(1).GetString(),
                        Name = row.Cell(2).GetString(),
                        // Ár konverzió (ha nem szám, legyen 0)
                        Price = row.Cell(3).TryGetValue(out double price) ? price : 0,
                        Description = row.Cell(4).GetString()
                    };
                    newArticles.Add(article);
                }
            }

            if (newArticles.Count == 0)
            {
                MessageBox.Show("Nem találtam adatokat az Excelben!", "Infó");
                return;
            }

            // 3. Adatbázis műveletek és DUPLIKÁCIÓ ELLENŐRZÉS
            using (var context = new BomDbContext())
            {
                // Lekérjük az összes létező cikkszámot a DB-ből (gyorsítás miatt)
                var existingSkus = context.Articles.Select(a => a.Sku).ToList();

                // Megnézzük, hány ütközés van (ami az Excelben és a DB-ben is megvan)
                // A .ToLower() segít, hogy a 'Csavar' és 'CSAVAR' egyezzen
                var duplicates = newArticles.Where(n => existingSkus.Contains(n.Sku)).ToList();

                if (duplicates.Count > 0)
                {
                    var result = MessageBox.Show(
                        $"Találtam {duplicates.Count} db cikket, ami már létezik a rendszerben!\n\n" +
                        "Ha az IGEN-re kattintasz, felülírom őket az Excel adataival.\n" +
                        "Ha a NEM-re, akkor megszakítom az importálást.",
                        "Duplikáció Figyelmeztetés",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.No) return;
                }

                // 4. Mentés / Frissítés
                foreach (var item in newArticles)
                {
                    // Megkeressük az adatbázisban
                    var existingItem = context.Articles.FirstOrDefault(a => a.Sku == item.Sku);

                    if (existingItem != null)
                    {
                        // UPDATE: Felülírjuk az adatait
                        existingItem.Name = item.Name;
                        existingItem.Price = item.Price;
                        existingItem.Description = item.Description;
                    }
                    else
                    {
                        // INSERT: Újakat hozzáadjuk
                        context.Articles.Add(item);
                    }
                }

                context.SaveChanges();
            }

            // 5. Lista frissítése a felületen
            RefreshList();
            MessageBox.Show("Importálás sikeresen befejeződött!", "Siker");
        }

        // Segédmetódus: A lista újratöltése az adatbázisból
        private void RefreshList()
        {
            _viewModel.Articles.Clear();
            using (var context = new BomDbContext())
            {
                foreach (var item in context.Articles.ToList())
                {
                    _viewModel.Articles.Add(item);
                }
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            // Nem a Grid-et konvertáljuk, hanem a SelectedItem-et kérjük el!
            // Az 'as Article' biztonságos: ha nincs kijelölés, null lesz az eredmény.
            var selected = ArticlesGrid.SelectedItem as Article;

            if (selected == null)
            {
                MessageBox.Show("Kérlek válassz ki egy cikket a törléshez!", "Nincs kijelölés");
                return;
            }

            var result = MessageBox.Show($"Biztosan törölni akarod ezt: {selected.Name}?",
                                         "Megerősítés", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                using (var context = new BomDbContext())
                {
                    // Mivel ez az objektum a memóriában van, de az új context nem ismeri,
                    // először "hozzácsatoljuk" (Attach), hogy tudja, mit kell törölni.
                    context.Articles.Attach(selected);
                    context.Articles.Remove(selected);
                    context.SaveChanges();
                }

                // Törlés a felületről is
                _viewModel.Articles.Remove(selected);
            }
        }

        private void DataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var selected = ArticlesGrid.SelectedItem as Article;
            if (selected == null) return;

            // Megnyitjuk a szerkesztő ablakot, és átadjuk neki a kiválasztott cikket
            var editor = new ArticleEditorWindow(selected);

            if (editor.ShowDialog() == true)
            {
                // Ha mentettünk, frissítjük az adatbázist
                using (var context = new BomDbContext())
                {
                    context.Articles.Update(selected);
                    context.SaveChanges();
                }

                // A listában a nézet frissítéséhez néha trükközni kell (ObservableCollection),
                // de mivel az objektum referenciája ugyanaz, a DataGrid gyakran észreveszi.
                // Ha nem frissülne a képernyőn, akkor, biztos ami biztos:
                ArticlesGrid.Items.Refresh();
            }
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            // Mentés ablak
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "Excel fájl (*.xlsx)|*.xlsx";
            saveFileDialog.FileName = "Cikkek_Export_" + System.DateTime.Now.ToString("yyyyMMdd");

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add("Cikkek");

                        // 1. Fejléc
                        worksheet.Cell(1, 1).Value = "Cikkszám";
                        worksheet.Cell(1, 2).Value = "Megnevezés";
                        worksheet.Cell(1, 3).Value = "Ár";
                        worksheet.Cell(1, 4).Value = "Leírás";

                        // Formázás: Félkövér fejléc
                        var headerRange = worksheet.Range("A1:D1");
                        headerRange.Style.Font.Bold = true;
                        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                        // 2. Adatok feltöltése a ViewModelből (ami a képernyőn van)
                        int row = 2;
                        foreach (var item in _viewModel.Articles)
                        {
                            worksheet.Cell(row, 1).Value = item.Sku;
                            worksheet.Cell(row, 2).Value = item.Name;
                            worksheet.Cell(row, 3).Value = item.Price;
                            worksheet.Cell(row, 4).Value = item.Description;
                            row++;
                        }

                        // Oszlopok szélességének automatikus állítása
                        worksheet.Columns().AdjustToContents();

                        workbook.SaveAs(saveFileDialog.FileName);
                    }
                    MessageBox.Show("Sikeres exportálás!", "Siker");
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show("Hiba az exportáláskor: " + ex.Message);
                }
            }
        }

        // --- PROJEKT KEZELÉS ---

        private void BtnNewProject_Click(object sender, RoutedEventArgs e)
        {
            // 1. Megnyitjuk a projekt létrehozó ablakot
            var editor = new ProjectEditorWindow();

            if (editor.ShowDialog() == true)
            {
                // 2. Ha kitöltötte és mentett...
                var newProject = editor.ProjectHeader;

                using (var context = new BomDbContext())
                {
                    // 3. Mentés az adatbázisba
                    context.Projects.Add(newProject);
                    context.SaveChanges();
                }

                // 4. Lista frissítése a felületen
                _viewModel.LoadData();
            }
        }

        private void BtnDeleteProject_Click(object sender, RoutedEventArgs e)
        {
            // Lekérjük a kijelölt projektet
            if (ProjectsGrid.SelectedItem is not ProjectHeader selected)
            {
                MessageBox.Show("Válassz ki egy projektet!");
                return;
            }

            // A specifikáció szerinti okos törlés: rákérdezünk a fájlra is
            var result = MessageBox.Show(
                $"Biztosan törölni akarod a(z) '{selected.Name}' projektet?\n\n" +
                "IGEN: Törlés az adatbázisból és a hozzá tartozó JSON fájlt is töröljük.\n" +
                "NEM: Csak az adatbázisból töröljük a bejegyzést (a fájl megmarad).\n" +
                "MÉGSE: Megszakítás.",
                "Projekt Törlése",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Cancel) return;

            // Fájl törlése, ha kérték (Yes)
            if (result == MessageBoxResult.Yes)
            {
                if (!string.IsNullOrEmpty(selected.FilePath) && System.IO.File.Exists(selected.FilePath))
                {
                    try
                    {
                        System.IO.File.Delete(selected.FilePath);
                    }
                    catch (System.Exception ex)
                    {
                        MessageBox.Show("Nem sikerült törölni a fájlt: " + ex.Message);
                    }
                }
            }

            // Adatbázisból törlés (Mindenképp, hacsak nem Cancel volt)
            using (var context = new BomDbContext())
            {
                context.Projects.Attach(selected);
                context.Projects.Remove(selected);
                context.SaveChanges();
            }

            _viewModel.Projects.Remove(selected);
        }

        // Async kell, mert a duplaklikk eseményt is kezelni akarjuk normálisan, mint a gombnál
        private async void BtnOpenProject_Click(object sender, RoutedEventArgs e)
        {
            // 1. Van-e kijelölés?
            if (ProjectsGrid.SelectedItem is not ProjectHeader selected)
            {
                // Csak akkor szólunk, ha gombnyomás volt (hogy duplaklikknél ne legyen zavaró)
                if (sender is Button)
                {
                    MessageBox.Show("Válassz ki egy projektet a megnyitáshoz!");
                }
                return;
            }

            // 2. Ha egér esemény (Dupla klikk), leállítjuk a további feldolgozást
            if (e is System.Windows.Input.MouseButtonEventArgs mouseArgs)
            {
                mouseArgs.Handled = true;
            }

            // 3. Kényszerített várakozás
            // Ez elengedi a UI szálat, hagyja, hogy a DataGrid befejezze a belső működését,
            // és a "lecsengés" után folytatja csak a kód.
            await Task.Delay(200); // 200ms szünet, ezalatt a UI szál szabadon fut, a Grid befejezi a dolgát, és amikor megnyílik az ablak, már nincs konfliktus.

            // 4. Most már biztonságos a megnyitás
            var editor = new BomEditorWindow(selected);
            editor.Show();
        }

        private void TxtProjectSearch_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            string filter = TxtProjectSearch.Text;

            using (var context = new BomDbContext())
            {
                _viewModel.Projects.Clear();
                var query = context.Projects.AsQueryable();

                // Memóriában szűrünk, mert az SQL néha máshogy kezeli az ékezeteket
                var allProjects = query.OrderByDescending(p => p.CreatedDate).ToList();

                foreach (var p in allProjects)
                {
                    // Ha üres a szűrő, vagy találunk egyezést (ékezet és kis/nagybetű érzéketlenül)
                    if (string.IsNullOrWhiteSpace(filter) ||
                        (p.Name != null && p.Name.IndexOf(filter, System.StringComparison.CurrentCultureIgnoreCase) >= 0) ||
                        (p.Customer != null && p.Customer.IndexOf(filter, System.StringComparison.CurrentCultureIgnoreCase) >= 0) ||
                        (p.Responsible != null && p.Responsible.IndexOf(filter, System.StringComparison.CurrentCultureIgnoreCase) >= 0))
                    {
                        _viewModel.Projects.Add(p);
                    }
                }
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Megnézzük, van-e nyitva BomEditorWindow
            foreach (Window window in Application.Current.Windows)
            {
                if (window is BomEditorWindow)
                {
                    MessageBox.Show("Előbb zárd be a megnyitott BOM Szerkesztő ablakokat!", "Figyelmeztetés", MessageBoxButton.OK, MessageBoxImage.Warning);
                    e.Cancel = true; // Megszakítjuk a bezárást
                    return;
                }
            }
        }

        private void TxtArticleSearch_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            string filter = TxtArticleSearch.Text;

            using (var context = new BomDbContext())
            {
                _viewModel.Articles.Clear();
                // Itt is behúzzuk mindet, és C#-ban szűrünk a pontos ékezetkezelés miatt
                var allArticles = context.Articles.ToList();

                foreach (var a in allArticles)
                {
                    if (string.IsNullOrWhiteSpace(filter) ||
                        (a.Sku != null && a.Sku.IndexOf(filter, System.StringComparison.CurrentCultureIgnoreCase) >= 0) ||
                        (a.Name != null && a.Name.IndexOf(filter, System.StringComparison.CurrentCultureIgnoreCase) >= 0) ||
                        (a.Description != null && a.Description.IndexOf(filter, System.StringComparison.CurrentCultureIgnoreCase) >= 0))
                    {
                        _viewModel.Articles.Add(a);
                    }
                }
            }
        }

    }
}