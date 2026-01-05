using BomMaster.Data;
using BomMaster.Models;
using System.Collections.ObjectModel;
using System.Linq;

namespace BomMaster.ViewModels
{
    public class MainViewModel
    {
        // Két listánk van: Cikkek és Projektek
        public ObservableCollection<Article> Articles { get; set; }
        public ObservableCollection<ProjectHeader> Projects { get; set; } 

        public MainViewModel()
        {
            Articles = new ObservableCollection<Article>();
            Projects = new ObservableCollection<ProjectHeader>(); 
            LoadData();
        }

        public void LoadData() // Public, hogy kívülről is frissíthessük
        {
            using (var context = new BomDbContext())
            {
                // 1. Cikkek betöltése (Töröljük az előzőt, hogy ne duplázódjon frissítéskor)
                Articles.Clear();
                foreach (var item in context.Articles.ToList())
                {
                    Articles.Add(item);
                }

                // 2. Projektek betöltése <--- ÚJ
                Projects.Clear();
                // A legfrissebb legyen elöl
                foreach (var item in context.Projects.OrderByDescending(p => p.CreatedDate).ToList())
                {
                    Projects.Add(item);
                }
            }
        }
    }
}