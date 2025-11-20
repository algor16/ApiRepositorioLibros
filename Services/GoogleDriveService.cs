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

            // Obtenemos la ruta del archivo JSON y el ID de la carpeta desde appsettings
            var fileName = _config["GoogleDrive:CredentialsFileName"];
            _pathCredenciales = Path.Combine(env.ContentRootPath, fileName);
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
    }
}