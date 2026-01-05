using BomMaster.Models;
using System.Windows;

namespace BomMaster.Views
{
    public partial class BomItemEditorWindow : Window
    {
        private BomItem _item;

        public BomItemEditorWindow(BomItem item)
        {
            InitializeComponent();
            _item = item;

            // Betöltjük az adatokat
            TxtName.Text = _item.Name;
            TxtQuantity.Text = _item.Quantity.ToString();
            
            // Fókusz a mennyiségre (mert azt gyakrabban írjuk át; cseles vagyok :) )
            TxtQuantity.Focus();
            TxtQuantity.SelectAll();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Validáció
            if (!int.TryParse(TxtQuantity.Text, out int qty) || qty < 1)
            {
                MessageBox.Show("A mennyiségnek pozitív egész számnak kell lennie!");
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtName.Text))
            {
                MessageBox.Show("A név nem lehet üres!");
                return;
            }

            // Visszaírás
            _item.Name = TxtName.Text;
            _item.Quantity = qty;

            DialogResult = true;
            Close();
        }
    }
}