using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Microsoft.AspNetCore.Http;

namespace ApiRepositorioLibros.Services
{
    public class GoogleDriveService : IGoogleDriveService
    {
        private readonly IConfiguration _config;
        private readonly string _pathCredenciales;
        private readonly string _folderId;

        public GoogleDriveService(IConfiguration config, IWebHostEnvironment env)
        {
            _config = config;

            // CAMBIO IMPORTANTE:
            // Antes: Construíamos la ruta buscando dentro de la carpeta del proyecto.
            // Ahora: Leemos la ruta completa directamente desde la configuración (secrets.json).

            _pathCredenciales = _config["GoogleDrive:RutaCredenciales"];

            // Validación de seguridad para que no falle silenciosamente
            if (string.IsNullOrEmpty(_pathCredenciales))
            {
                throw new Exception("La configuración 'GoogleDrive:RutaCredenciales' está vacía. Revisa tu secrets.json.");
            }

            _folderId = _config["GoogleDrive:FolderId"];
        }

        private DriveService GetDriveService()
        {
            GoogleCredential credential;

            using (var stream = new FileStream(_pathCredenciales, FileMode.Open, FileAccess.Read))
            {
                // Definimos que el alcance es para manejar archivos (DriveScope)
                credential = GoogleCredential.FromStream(stream)
                    .CreateScoped(DriveService.Scope.DriveFile);
            }

            return new DriveService(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = "ApiRepositorioLibros"
            });
        }

        public async Task<string> SubirArchivoAsync(IFormFile archivo, string nombreArchivo)
        {
            var service = GetDriveService();

            var fileMetadata = new Google.Apis.Drive.v3.Data.File()
            {
                Name = nombreArchivo,
                Parents = new List<string> { _folderId }
            };

            string fileId = "";

            using (var stream = archivo.OpenReadStream())
            {
                var request = service.Files.Create(
                    fileMetadata,
                    stream,
                    archivo.ContentType
                );

                // --- AGREGAR ESTA LÍNEA ES OBLIGATORIO PARA WORKSPACE / SHARED DRIVES ---
                request.SupportsAllDrives = true;
                // -----------------------------------------------------------------------

                request.Fields = "id";

                var response = await request.UploadAsync();

                if (response.Status != Google.Apis.Upload.UploadStatus.Completed)
                {
                    throw new Exception($"Error al subir a Google Drive: {response.Exception?.Message}");
                }

                fileId = request.ResponseBody.Id;
            }

            return fileId;
        }

        public async Task<Stream> DescargarArchivoAsync(string fileId)
        {
            var service = GetDriveService();
            var request = service.Files.Get(fileId);

            // --- AGREGAR TAMBIÉN AQUÍ ---
            request.SupportsAllDrives = true;
            // ----------------------------

            var stream = new MemoryStream();
            await request.DownloadAsync(stream);
            stream.Position = 0;
            return stream;
        }

        public async Task EliminarArchivoAsync(string fileId)
        {
            var service = GetDriveService();
            try
            {
                // Simplemente mandamos la orden de borrar
                await service.Files.Delete(fileId).ExecuteAsync();
            }
            catch (Exception e)
            {
                // Si el archivo ya no existe en Drive, no queremos que rompa la API
                Console.WriteLine($"Advertencia al borrar de Drive: {e.Message}");
            }
        }
    }
}