using System;
using System.ComponentModel.DataAnnotations;

namespace BomMaster.Models
{
    public class ProjectHeader
    {
        [Key]
        public int Id { get; set; }

        [Required] // Kötelező
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty; // Projekt neve

        [MaxLength(100)]
        public string Responsible { get; set; } = string.Empty; // Projekt felelős

        [MaxLength(100)]
        public string Customer { get; set; } = string.Empty; // Megrendelő

        public DateTime CreatedDate { get; set; } = DateTime.Now; // Létrehozás dátuma (alapból: most)

        public string? Description { get; set; } // Leírás

        // Hibrid tárolás miatt csak az útvonalat tároljuk, a tartalom JSON fájlban lesz
        public string FilePath { get; set; } = string.Empty;
    }
}