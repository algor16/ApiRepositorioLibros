using System.ComponentModel.DataAnnotations;

namespace ApiRepositorioLibros.DTOs
{
    public class LibroCreacionDto
    {
        [Required]
        public string Titulo { get; set; } = string.Empty;

        public string? Autor { get; set; }
        public string? Descripcion { get; set; }
        public string? ISBN { get; set; }

        [Required]
        public IFormFile ArchivoLibro { get; set; } // El PDF o EPUB

        public IFormFile? ImagenPortada { get; set; } // La imagen (JPG/PNG)
    }
}