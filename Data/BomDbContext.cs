using BomMaster.Models;
using Microsoft.EntityFrameworkCore;

namespace BomMaster.Data
{
    // A DbContext az EF Core "főnöke", ebből származtatjuk a sajátunkat
    public class BomDbContext : DbContext
    {
        // Ez mondja meg, hogy legyen egy 'Articles' tábla az Article modell alapján
        public DbSet<Article> Articles { get; set; }
        public DbSet<ProjectHeader> Projects { get; set; }

        // Itt állítjuk be az adatbázis típusát és helyét
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // Teljes, abszolút útvonalat építünk, a korábbival megjártam :( .
            // Ez megkeresi, hol van épp a futó program (pl. bin\Debug\net8.0...), 
            // és oda teszi a db fájlt.
            string dbPath = System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "bom_master.db");

            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }
    }
}