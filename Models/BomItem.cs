using System; 
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization; // JSON-höz

namespace BomMaster.Models
{
    public class BomItem : INotifyPropertyChanged
    {
        // BELSŐ AZONOSÍTÓ - Nem mentjük el, csak futásidőben használjuk
        [JsonIgnore]
        public Guid RuntimeId { get; set; } = Guid.NewGuid();

        private string _name = "Új Elem";
        private int _quantity = 1;
        private Article? _article;
        private bool _isExpanded = true;
        private bool _isSelected;

        [JsonIgnore]
        public BomItem? Parent { get; set; }

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public int Quantity
        {
            get => _quantity;
            set { _quantity = value; OnPropertyChanged(); NotifyTotalChange(); }
        }

        public Article? Article
        {
            get => _article;
            set { _article = value; OnPropertyChanged(); NotifyTotalChange(); }
        }

        public ObservableCollection<BomItem> Children { get; set; }

        public bool IsExpanded
        {
            get => _isExpanded;
            set { _isExpanded = value; OnPropertyChanged(); }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public BomItem()
        {
            Children = new ObservableCollection<BomItem>();
            Children.CollectionChanged += (s, e) => NotifyTotalChange();
        }

        public double TotalPrice
        {
            get
            {
                double myPrice = (Article != null) ? Article.Price * Quantity : 0;
                double childrenPrice = Children.Sum(c => c.TotalPrice);
                return myPrice + childrenPrice;
            }
        }

        public void NotifyTotalChange()
        {
            OnPropertyChanged(nameof(TotalPrice));
            Parent?.NotifyTotalChange();
        }

        public BomItem Clone()
        {
            var newItem = new BomItem
            {
                RuntimeId = Guid.NewGuid(), // Új azonosító a másolatnak
                Name = this.Name,
                Quantity = this.Quantity,
                Article = this.Article,
                IsExpanded = true
            };
            foreach (var child in Children)
            {
                newItem.Children.Add(child.Clone());
            }
            return newItem;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}