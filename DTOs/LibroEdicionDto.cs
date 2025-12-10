using System.ComponentModel.DataAnnotations;

namespace ApiRepositorioLibros.DTOs
{
    public class LibroEdicionDto
    {
        [Required]
        public string Titulo { get; set; } = string.Empty;

        public string? Autor { get; set; }
        public string? ISBN { get; set; }
        public string? Descripcion { get; set; }

        public IFormFile? ArchivoLibro { get; set; }
        public IFormFile? ImagenPortada { get; set; }
    }
}