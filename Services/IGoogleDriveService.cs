using Microsoft.AspNetCore.Http;

namespace ApiRepositorioLibros.Services
{
    public interface IGoogleDriveService
    {
        // Recibe el archivo del formulario y devuelve el ID de Google Drive
        Task<string> SubirArchivoAsync(IFormFile archivo, string nombreArchivo);

        Task EliminarArchivoAsync(string fileId);

        // Recibe el ID de Google y devuelve el archivo como un flujo de datos (Stream)
        Task<Stream> DescargarArchivoAsync(string fileId);
    }
}