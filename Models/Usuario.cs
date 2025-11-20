using System.ComponentModel.DataAnnotations;

namespace ApiRepositorioLibros.Models
{
    public class Usuario
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Rol { get; set; } = "Usuario"; // 'Admin' o 'Usuario'

        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    }
}