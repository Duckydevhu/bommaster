using BomMaster.Models;
using System;
using System.Windows;

namespace BomMaster.Views
{
    public partial class ArticleEditorWindow : Window
    {
        // Ebben tároljuk az adatot, amit szerkesztünk
        public Article Article { get; private set; }

        public ArticleEditorWindow(Article articleToEdit = null)
        {
            InitializeComponent();

            if (articleToEdit != null)
            {
                // Ha kaptunk adatot, akkor SZERKESZTÉS -> Betöltjük a mezőket
                Article = articleToEdit;
                TxtSku.Text = Article.Sku;
                TxtName.Text = Article.Name;
                TxtPrice.Text = Article.Price.ToString();
                TxtDescription.Text = Article.Description;
                Title = "Cikk Szerkesztése";
            }
            else
            {
                // Ha nem kaptunk, akkor ÚJ LÉTREHOZÁS -> Üres objektum
                Article = new Article();
                Title = "Új Cikk Létrehozása";
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // 1. Validáció (Egyszerű ellenőrzés)
            if (string.IsNullOrWhiteSpace(TxtSku.Text) || string.IsNullOrWhiteSpace(TxtName.Text))
            {
                MessageBox.Show("A Cikkszám és a Megnevezés kötelező!", "Hiba", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(TxtPrice.Text, out double price))
            {
                MessageBox.Show("Az árnak számnak kell lennie!", "Hiba", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. Adatok visszaírása
            Article.Sku = TxtSku.Text;
            Article.Name = TxtName.Text;
            Article.Price = price;
            Article.Description = TxtDescription.Text;

            // 3. Jelezzük, hogy "OK" gombbal zártuk be
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            // Jelezzük, hogy "Mégse" történt
            DialogResult = false;
            Close();
        }
    }
}