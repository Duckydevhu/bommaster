using BomMaster.Data;
using BomMaster.Models;
using BomMaster.Services;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace BomMaster.Views
{
    public partial class BomEditorWindow : Window
    {
        private ProjectHeader _project;
        public ObservableCollection<BomItem> RootItems { get; set; }

        private Point _startPoint;
        private bool _isDraggingInsideTree = false;
        private bool _isDirty = false;

        public BomEditorWindow(ProjectHeader project)
        {
            InitializeComponent();
            _project = project;
            Title = $"BOM Szerkesztő - {_project.Name}";

            RootItems = new ObservableCollection<BomItem>();
            RootItems.CollectionChanged += (s, e) => RecalculateTotal();

            BomTree.ItemsSource = RootItems;

            LoadProjectData();
            LoadCatalog();
            RecalculateTotal();
            MarkAsClean();
        }

        // --- ADATBETÖLTÉS ---
        private void LoadProjectData()
        {
            RootItems.Clear(); // Tiszta lappal indulunk

            if (!string.IsNullOrEmpty(_project.FilePath) && File.Exists(_project.FilePath))
            {
                try
                {
                    string json = File.ReadAllText(_project.FilePath);
                    var items = JsonSerializer.Deserialize<ObservableCollection<BomItem>>(json);

                    if (items != null)
                    {
                        foreach (var item in items)
                        {
                            // Itt generálunk friss Runtime ID-kat és szülői kapcsolatokat
                            InitializeItemRecursively(item);
                            RootItems.Add(item);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Hiba a betöltéskor: " + ex.Message);
                    if (RootItems.Count == 0) RootItems.Add(new BomItem { Name = _project.Name, Quantity = 1 });
                }
            }
            else
            {
                RootItems.Add(new BomItem { Name = _project.Name, Quantity = 1 });
            }
        }

        // Ez a metódus felkészíti az elemeket a memóriában való használatra
        private void InitializeItemRecursively(BomItem item)
        {
            // Biztosítjuk, hogy legyen egyedi runtime ID
            item.RuntimeId = Guid.NewGuid();

            // Feliratkozunk az árváltozásra
            item.Children.CollectionChanged += (s, e) => item.NotifyTotalChange();

            foreach (var child in item.Children)
            {
                child.Parent = item; // Szülő beállítása
                InitializeItemRecursively(child); // Tovább a mélybe
            }
        }

        // --- DRAG & DROP LOGIKA (RUNTIME ID ALAPJÁN) ---
        private void BomTree_Drop(object sender, DragEventArgs e)
        {
            bool changed = false;
            var targetParent = GetTargetParent(e);

            if (e.Data.GetDataPresent(typeof(Article)))
            {
                // CIKK HOZZÁADÁSA
                var article = (Article)e.Data.GetData(typeof(Article));
                var newItem = new BomItem { Name = article.Name, Quantity = 1, Article = article };
                InitializeItemRecursively(newItem); // Fontos: ID generálás neki is!

                AddToTarget(targetParent, newItem);
                changed = true;
            }
            else if (e.Data.GetDataPresent(typeof(BomItem)))
            {
                // ÁTHELYEZÉS
                var itemToMove = (BomItem)e.Data.GetData(typeof(BomItem));

                if (itemToMove == targetParent || IsDescendant(itemToMove, targetParent))
                {
                    MessageBox.Show("Önmagába nem helyezhető!", "Hiba");
                    return;
                }

                
                if (RemoveByRuntimeId(RootItems, itemToMove.RuntimeId))
                {
                    AddToTarget(targetParent, itemToMove);
                    changed = true;
                }
            }

            if (changed)
            {
                MarkAsDirty();
                // KÉNYSZERÍTETT FRISSÍTÉS: Ez oldja meg a vizuális "szétcsúszást"
                BomTree.ItemsSource = null;
                BomTree.ItemsSource = RootItems;
            }
        }

        // Ez a metódus sebészi pontossággal távolítja el az elemet az ID alapján
        private bool RemoveByRuntimeId(ObservableCollection<BomItem> collection, Guid targetId)
        {
            // 1. Itt van ezen a szinten?
            var found = collection.FirstOrDefault(x => x.RuntimeId == targetId);
            if (found != null)
            {
                collection.Remove(found);
                return true;
            }

            // 2. Keressük a gyerekekben
            foreach (var parentItem in collection)
            {
                if (RemoveByRuntimeId(parentItem.Children, targetId))
                {
                    parentItem.NotifyTotalChange(); // Árfrissítés
                    return true;
                }
            }
            return false;
        }

        private void AddToTarget(BomItem parent, BomItem item)
        {
            if (parent != null)
            {
                item.Parent = parent;
                parent.Children.Add(item);
                parent.IsExpanded = true;
                parent.NotifyTotalChange();
            }
            else
            {
                item.Parent = null;
                RootItems.Add(item);
            }
        }

        private void LoadCatalog()
        {
            using (var context = new BomDbContext())
            {
                CatalogGrid.ItemsSource = context.Articles.ToList();
            }
        }

        private void CatalogGrid_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && CatalogGrid.SelectedItem is Article selectedArticle)
            {
                DragDrop.DoDragDrop(CatalogGrid, selectedArticle, DragDropEffects.Copy);
            }
        }

        private void BomTree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) => _startPoint = e.GetPosition(null);

        private void BomTree_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && !_isDraggingInsideTree)
            {
                Point mousePos = e.GetPosition(null);
                Vector diff = _startPoint - mousePos;
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance || Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    if (BomTree.SelectedItem is BomItem selectedItem)
                    {
                        _isDraggingInsideTree = true;
                        DragDrop.DoDragDrop(BomTree, selectedItem, DragDropEffects.Move);
                        _isDraggingInsideTree = false;
                    }
                }
            }
        }

        private BomItem GetTargetParent(DragEventArgs e)
        {
            var point = e.GetPosition(BomTree);
            var hitResult = VisualTreeHelper.HitTest(BomTree, point);
            if (hitResult != null)
            {
                var targetItem = GetVisualParent<TreeViewItem>(hitResult.VisualHit);
                if (targetItem != null && targetItem.DataContext is BomItem targetParent) return targetParent;
            }
            return null;
        }

        private bool IsDescendant(BomItem parent, BomItem potentialDescendant)
        {
            if (potentialDescendant == null || parent == null) return false;
            if (parent.Children.Any(c => c.RuntimeId == potentialDescendant.RuntimeId)) return true;
            foreach (var child in parent.Children) if (IsDescendant(child, potentialDescendant)) return true;
            return false;
        }

        private static T GetVisualParent<T>(DependencyObject child) where T : DependencyObject
        {
            while ((child != null) && !(child is T)) child = VisualTreeHelper.GetParent(child);
            return child as T;
        }

        private void BtnDuplicate_Click(object sender, RoutedEventArgs e)
        {
            if (BomTree.SelectedItem is BomItem selected)
            {
                var copy = selected.Clone();
                // A másolatnak is kell ID és inicializálás
                InitializeItemRecursively(copy);

                if (selected.Parent != null)
                {
                    copy.Parent = selected.Parent;
                    selected.Parent.Children.Add(copy);
                    selected.Parent.NotifyTotalChange();
                }
                else
                {
                    RootItems.Add(copy);
                }
                MarkAsDirty();
                BomTree.ItemsSource = null;
                BomTree.ItemsSource = RootItems;
            }
        }

        private void BtnAddGroup_Click(object sender, RoutedEventArgs e)
        {
            var newGroup = new BomItem { Name = "Új Csoport", Quantity = 1, IsExpanded = true };
            InitializeItemRecursively(newGroup); // Neki is kell ID

            if (BomTree.SelectedItem is BomItem selectedParent)
            {
                newGroup.Parent = selectedParent;
                selectedParent.Children.Add(newGroup);
                selectedParent.NotifyTotalChange();
            }
            else RootItems.Add(newGroup);
            MarkAsDirty();
        }

        private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (BomTree.SelectedItem is not BomItem selected) return;

            if (RemoveByRuntimeId(RootItems, selected.RuntimeId))
            {
                MarkAsDirty();
                BomTree.ItemsSource = null;
                BomTree.ItemsSource = RootItems;
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(RootItems, options);
                File.WriteAllText(_project.FilePath, json);
                MarkAsClean();
                TxtSaveStatus.Visibility = Visibility.Visible;
                await Task.Delay(2000);
                TxtSaveStatus.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex) { MessageBox.Show("Mentési hiba: " + ex.Message); }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filter = TxtSearch.Text;
            using (var context = new BomDbContext())
            {
                if (string.IsNullOrWhiteSpace(filter)) CatalogGrid.ItemsSource = context.Articles.ToList();
                else { var all = context.Articles.ToList(); CatalogGrid.ItemsSource = all.Where(a => (a.Name != null && a.Name.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0) || (a.Sku != null && a.Sku.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList(); }
            }
        }

        private void RecalculateTotal()
        {
            double total = 0;
            foreach (var item in RootItems) total += item.TotalPrice;
            TxtTotalPrice.Text = $"{total:N0} Ft";
        }

        private void MarkAsDirty() { if (!_isDirty) { _isDirty = true; BtnSave.Content = "💾 Mentés*"; TxtSaveStatus.Visibility = Visibility.Collapsed; } RecalculateTotal(); }
        private void MarkAsClean() { _isDirty = false; BtnSave.Content = "💾 Mentés"; }
        private void BomTree_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (BomTree.SelectedItem is BomItem selectedItem)
            {
                var editor = new BomItemEditorWindow(selectedItem);
                if (editor.ShowDialog() == true) { selectedItem.NotifyTotalChange(); MarkAsDirty(); }
            }
        }
        private void BtnExpandAll_Click(object sender, RoutedEventArgs e) => ToggleExpansion(RootItems, true);
        private void BtnCollapseAll_Click(object sender, RoutedEventArgs e) => ToggleExpansion(RootItems, false);
        private void ToggleExpansion(ObservableCollection<BomItem> items, bool isExpanded)
        {
            foreach (var item in items) { item.IsExpanded = isExpanded; ToggleExpansion(item.Children, isExpanded); }
        }

        // FONTOS: 'async' kulcsszó kell a Task.Delay miatt, mert a WPF
        private async void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "Excel Fájl (*.xlsx)|*.xlsx";

            string safeDate = DateTime.Now.ToString("yyyy-MM-dd");
            saveFileDialog.FileName = $"{_project.Name.Replace(" ", "_")}_{safeDate}.xlsx";

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    // Exportálás végrehajtása
                    ExcelExporter.ExportBom(RootItems, saveFileDialog.FileName);

                    // Export szöveg frissítése és megjelenítése
                    TxtSaveStatus.Text = "Sikeres export!";
                    TxtSaveStatus.Foreground = Brushes.Blue; // Opcionális: Más szín, hogy megkülönböztessük a mentéstől
                    TxtSaveStatus.Visibility = Visibility.Visible;

                    // 2. Várunk 3 másodpercet
                    await Task.Delay(3000);

                    // 3. Eltüntetjük és visszaállítjuk az eredeti állapotot
                    TxtSaveStatus.Visibility = Visibility.Collapsed;
                    TxtSaveStatus.Text = "Mentve";
                    TxtSaveStatus.Foreground = Brushes.Green; // Vissza zöldre
                }
                catch (Exception ex)
                {
                    // A hiba maradhat felugró, mert az fontos figyelmeztetés
                    MessageBox.Show($"Hiba az exportálás során: {ex.Message}\n(Lehet, hogy nyitva van a fájl?)", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnExportPdf_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "PDF Fájl (*.pdf)|*.pdf";

            string safeDate = DateTime.Now.ToString("yyyy-MM-dd");
            saveFileDialog.FileName = $"{_project.Name.Replace(" ", "_")}_{safeDate}.pdf";

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    // Itt átadjuk a _project változót is a fedlaphoz!
                    PdfExporter.ExportBom(_project, RootItems, saveFileDialog.FileName);

                    TxtSaveStatus.Text = "PDF kész!";
                    TxtSaveStatus.Foreground = Brushes.Red;
                    TxtSaveStatus.Visibility = Visibility.Visible;

                    await Task.Delay(3000);

                    TxtSaveStatus.Visibility = Visibility.Collapsed;
                    TxtSaveStatus.Text = "Mentve";
                    TxtSaveStatus.Foreground = Brushes.Green;

                    // Opcionális: Megnyitás azonnal, de egyelőre kikommentelem
                    // System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = saveFileDialog.FileName, UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hiba a PDF generálás során: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

    }
}