using System;
using System.ComponentModel.DataAnnotations; // Ez kell a validációhoz

namespace BomMaster.Models
{
    public class Article
    {
        [Key] // Ez jelzi, hogy ez az elsődleges kulcs (ID) az adatbázisban
        public int Id { get; set; }

        [Required] // Kötelező mező
        [MaxLength(50)] // Max 50 karakter
        public string Sku { get; set; } = string.Empty; // Cikkszám

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty; // Megnevezés

        public string? Description { get; set; } // A '?' jelzi, hogy ez lehet üres is

        public double Price { get; set; } // Ár

        // Ez csak egy kényelmi tulajdonság, hogy szépen írja ki, ha kell
        public override string ToString()
        {
            return $"{Sku} - {Name}";
        }
    }
}