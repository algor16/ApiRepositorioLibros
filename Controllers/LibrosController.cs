using ApiRepositorioLibros.Data;
using ApiRepositorioLibros.DTOs;
using ApiRepositorioLibros.Models;
using ApiRepositorioLibros.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiRepositorioLibros.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LibrosController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IGoogleDriveService _driveService;

        public LibrosController(AppDbContext context, IGoogleDriveService driveService)
        {
            _context = context;
            _driveService = driveService;
        }

        // GET: api/libros
        // Devuelve la lista de libros para el Frontend
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Libro>>> GetLibros()
        {
            // OJO: Si las imágenes son muy pesadas, en el futuro podríamos 
            // hacer un DTO para la lista que no incluya 'PortadaContenido' 
            // y cargar la imagen solo en el detalle. Por ahora, enviamos todo.
            return await _context.Libros.ToListAsync();
        }

        // GET: api/libros/descargar/5
        // Descarga el archivo desde Google Drive y lo entrega al usuario
        [HttpGet("descargar/{id}")]
        public async Task<IActionResult> DescargarLibro(int id)
        {
            var libro = await _context.Libros.FindAsync(id);
            if (libro == null) return NotFound("Libro no encontrado");

            try
            {
                // 1. Pedimos el stream a Google
                var stream = await _driveService.DescargarArchivoAsync(libro.DriveFileId);

                // 2. Devolvemos el archivo al navegador
                // Usamos el MimeType original para que el navegador sepa si abrirlo o guardarlo
                return File(stream, libro.MimeType ?? "application/octet-stream", $"{libro.Titulo}.{libro.Formato}");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al descargar: {ex.Message}");
            }
        }

        // GET: api/Libros/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Libro>> GetLibro(int id)
        {
            var libro = await _context.Libros.FindAsync(id);

            if (libro == null)
            {
                return NotFound();
            }

            return libro;
        }

        // POST: api/libros
        // Recibe datos + Archivos
        [DisableRequestSizeLimit] // 1. Desactiva el límite por defecto
        [RequestFormLimits(MultipartBodyLengthLimit = 629145600)]
        [HttpPost]
        // [Authorize(Roles = "Admin")] <--- Descomentaremos esto en la siguiente fase
        public async Task<ActionResult<Libro>> SubirLibro([FromForm] LibroCreacionDto libroDto)
        {
            // 1. Validaciones básicas
            if (libroDto.ArchivoLibro == null || libroDto.ArchivoLibro.Length == 0)
                return BadRequest("Debes subir un archivo de libro (PDF/EPUB).");

            var extension = Path.GetExtension(libroDto.ArchivoLibro.FileName).ToLower().Replace(".", "");
            if (extension != "pdf" && extension != "epub")
                return BadRequest("Solo se permiten formatos PDF o EPUB.");

            try
            {
                // 2. Subir el PDF/EPUB a Google Drive
                var driveId = await _driveService.SubirArchivoAsync(
                    libroDto.ArchivoLibro,
                    libroDto.Titulo + "." + extension // Nombramos el archivo en Drive
                );

                // 3. Procesar la Portada (Si existe) para guardarla en DB
                byte[]? portadaBytes = null;
                string? portadaMime = null;

                if (libroDto.ImagenPortada != null)
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        await libroDto.ImagenPortada.CopyToAsync(memoryStream);
                        portadaBytes = memoryStream.ToArray();
                        portadaMime = libroDto.ImagenPortada.ContentType;
                    }
                }

                // 4. Crear el objeto Libro para la BD
                var nuevoLibro = new Libro
                {
                    Titulo = libroDto.Titulo,
                    ISBN = libroDto.ISBN,
                    Autor = libroDto.Autor,
                    Descripcion = libroDto.Descripcion,
                    DriveFileId = driveId, // <--- El ID que nos dio Google
                    Formato = extension,
                    MimeType = libroDto.ArchivoLibro.ContentType,
                    PortadaContenido = portadaBytes, // <--- La imagen en bytes
                    PortadaMimeType = portadaMime,
                    FechaSubida = DateTime.UtcNow
                    // UsuarioId = ... (Lo pondremos cuando tengamos el Token JWT)
                };

                _context.Libros.Add(nuevoLibro);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetLibros), new { id = nuevoLibro.Id }, nuevoLibro);
            }
            catch (DbUpdateException dbEx)
            {
                // Esto nos dará la razón exacta que devuelve Postgres
                var errorReal = dbEx.InnerException?.Message ?? dbEx.Message;
                return StatusCode(500, $"Error Base de Datos: {errorReal}");
            }
        }

        // PUT: api/Libros/5
        [DisableRequestSizeLimit]
        [RequestFormLimits(MultipartBodyLengthLimit = 629145600)]
        [HttpPut("{id}")]
        public async Task<IActionResult> EditarLibro(int id, [FromForm] LibroEdicionDto libroDto)
        {
            var libro = await _context.Libros.FindAsync(id);
            if (libro == null) return NotFound("Libro no encontrado");

            // 1. Actualizamos textos siempre
            libro.Titulo = libroDto.Titulo;
            libro.Autor = libroDto.Autor;
            libro.ISBN = libroDto.ISBN;
            libro.Descripcion = libroDto.Descripcion;

            // 2. Lógica para el ARCHIVO PDF/EPUB
            if (libroDto.ArchivoLibro != null)
            {
                // A. Borrar el archivo viejo de Drive
                await _driveService.EliminarArchivoAsync(libro.DriveFileId);

                // B. Subir el nuevo
                var extension = Path.GetExtension(libroDto.ArchivoLibro.FileName).ToLower().Replace(".", "");
                var nuevoDriveId = await _driveService.SubirArchivoAsync(
                    libroDto.ArchivoLibro,
                    libroDto.Titulo + "." + extension
                );

                // C. Actualizar referencias en BD
                libro.DriveFileId = nuevoDriveId;
                libro.Formato = extension;
                libro.MimeType = libroDto.ArchivoLibro.ContentType;
            }

            // 3. Lógica para la PORTADA
            if (libroDto.ImagenPortada != null)
            {
                using (var memoryStream = new MemoryStream())
                {
                    await libroDto.ImagenPortada.CopyToAsync(memoryStream);
                    libro.PortadaContenido = memoryStream.ToArray();
                    libro.PortadaMimeType = libroDto.ImagenPortada.ContentType;
                }
            }
            
            await _context.SaveChangesAsync();
            return Ok(libro);
        }

        // DELETE: api/Libros/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarLibro(int id)
        {
            var libro = await _context.Libros.FindAsync(id);
            if (libro == null) return NotFound("Libro no encontrado");

            // 1. Borrar de Google Drive
            await _driveService.EliminarArchivoAsync(libro.DriveFileId);

            // 2. Borrar de la Base de Datos
            _context.Libros.Remove(libro);
            await _context.SaveChangesAsync();

            return NoContent(); // 204 No Content (Estándar para borrados)
        }
    }
}