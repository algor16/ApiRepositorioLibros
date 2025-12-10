using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiRepositorioLibros.Models
{
    public class Libro
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Titulo { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? Autor { get; set; }

        public string? Descripcion { get; set; }

        // --- DATOS DE GOOGLE DRIVE ---
        [Required]
        [MaxLength(100)]
        public string DriveFileId { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string Formato { get; set; } = string.Empty; // "pdf" o "epub"

        [MaxLength(100)]
        public string? MimeType { get; set; }

        // --- PORTADA (Guardada en DB) ---
        public byte[]? PortadaContenido { get; set; } // Postgres lo mapea a BYTEA

        [MaxLength(50)]
        public string? PortadaMimeType { get; set; } // "image/jpeg"

        [MaxLength(20)] // Un ISBN-13 tiene 13 dígitos, con guiones unos 17. 20 es seguro.
        public string? ISBN { get; set; }

        public DateTime FechaSubida { get; set; } = DateTime.UtcNow;

        // Relación con Usuario (Foreign Key)
        public int? UsuarioId { get; set; }

        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }
    }
}