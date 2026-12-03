using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Extensions
{
    public interface IBlobStorageService
    {
        bool EstaConfigurado();
        Task<string> SubirImagenAsync(Stream contenido, string nombre_archivo, string? content_type);
        Task<string> SubirImagenEnCarpetaAsync(Stream contenido, string nombre_archivo, string? content_type, string? carpeta);
        Task EliminarImagenPorUrlAsync(string? url);
        Task<string> SubirDocumentoPrivadoAsync(Stream contenido, string nombre_archivo, string? content_type);
        Task<(Stream Contenido, string ContentType, string NombreArchivo)?> DescargarDocumentoPrivadoAsync(string nombre_blob);
        Task EliminarDocumentoPrivadoAsync(string? nombre_blob);
    }

    public class BlobStorageService : IBlobStorageService
    {
        private readonly IConfiguration _configuration;

        public BlobStorageService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public bool EstaConfigurado()
        {
            return !string.IsNullOrWhiteSpace(ObtenerConnectionString());
        }

        public Task<string> SubirImagenAsync(Stream contenido, string nombre_archivo, string? content_type)
        {
            return SubirImagenEnCarpetaAsync(contenido, nombre_archivo, content_type, ObtenerCarpetaInmuebles());
        }

        public async Task<string> SubirImagenEnCarpetaAsync(Stream contenido, string nombre_archivo, string? content_type, string? carpeta)
        {
            var connection_string = ObtenerConnectionString();
            if (string.IsNullOrWhiteSpace(connection_string))
            {
                throw new InvalidOperationException("Falta configurar AzureStorage:ConnectionString.");
            }

            var contenedor = ObtenerContenedor();
            var container = new BlobContainerClient(connection_string, contenedor);
            await container.CreateIfNotExistsAsync(PublicAccessType.Blob);

            var extension = Path.GetExtension(nombre_archivo ?? string.Empty).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(extension))
            {
                extension = ObtenerExtensionDesdeMime(content_type);
            }

            var carpeta_limpia = (carpeta ?? string.Empty).Trim().Trim('/');
            var nombre_unico = $"{Guid.NewGuid():N}{extension}";
            var blob_name = string.IsNullOrEmpty(carpeta_limpia)
                ? nombre_unico
                : $"{carpeta_limpia}/{nombre_unico}";

            var blob = container.GetBlobClient(blob_name);
            var tipo_contenido = !string.IsNullOrWhiteSpace(content_type)
                ? content_type
                : ObtenerMimeDesdeExtension(extension);

            await blob.UploadAsync(
                contenido,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders { ContentType = tipo_contenido }
                });

            return blob.Uri.ToString();
        }

        public async Task EliminarImagenPorUrlAsync(string? url)
        {
            if (!EstaConfigurado() || string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return;
            }

            try
            {
                var connection_string = ObtenerConnectionString()!;
                var contenedor = ObtenerContenedor();
                var container = new BlobContainerClient(connection_string, contenedor);

                if (!string.Equals(uri.Host, container.Uri.Host, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                var prefijo = $"/{contenedor}/";
                if (!uri.AbsolutePath.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                var segmento = uri.AbsolutePath.Substring(prefijo.Length);
                var blob_name = Uri.UnescapeDataString(segmento);
                if (!string.IsNullOrWhiteSpace(blob_name))
                {
                    await container.DeleteBlobIfExistsAsync(blob_name);
                }
            }
            catch
            {
                // No bloquear la eliminación en base de datos si falla la limpieza del blob
            }
        }

        public async Task<string> SubirDocumentoPrivadoAsync(Stream contenido, string nombre_archivo, string? content_type)
        {
            var connection_string = ObtenerConnectionString();
            if (string.IsNullOrWhiteSpace(connection_string))
            {
                throw new InvalidOperationException("Falta configurar AzureStorage:ConnectionString.");
            }

            var contenedor = ObtenerContenedorDocumentos();
            var container = new BlobContainerClient(connection_string, contenedor);
            await container.CreateIfNotExistsAsync(PublicAccessType.None);

            var extension = Path.GetExtension(nombre_archivo ?? string.Empty).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(extension))
            {
                extension = ObtenerExtensionDesdeMime(content_type);
            }

            var blob_name = $"{Guid.NewGuid():N}{extension}";
            var blob = container.GetBlobClient(blob_name);
            var tipo_contenido = !string.IsNullOrWhiteSpace(content_type)
                ? content_type
                : ObtenerMimeDesdeExtension(extension);

            await blob.UploadAsync(
                contenido,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders { ContentType = tipo_contenido }
                });

            return blob_name;
        }

        public async Task<(Stream Contenido, string ContentType, string NombreArchivo)?> DescargarDocumentoPrivadoAsync(string nombre_blob)
        {
            if (string.IsNullOrWhiteSpace(nombre_blob))
            {
                return null;
            }

            var connection_string = ObtenerConnectionString();
            if (string.IsNullOrWhiteSpace(connection_string))
            {
                throw new InvalidOperationException("Falta configurar AzureStorage:ConnectionString.");
            }

            var contenedor = ObtenerContenedorDocumentos();
            var container = new BlobContainerClient(connection_string, contenedor);
            var blob = container.GetBlobClient(nombre_blob.Trim());

            if (!await blob.ExistsAsync())
            {
                return null;
            }

            var descarga = await blob.DownloadStreamingAsync();
            using var resultado = descarga.Value;
            var memoria = new MemoryStream();
            await resultado.Content.CopyToAsync(memoria);
            memoria.Position = 0;

            var content_type = !string.IsNullOrWhiteSpace(resultado.Details.ContentType)
                ? resultado.Details.ContentType
                : ObtenerMimeDesdeExtension(Path.GetExtension(nombre_blob));

            return (memoria, content_type, Path.GetFileName(nombre_blob));
        }

        public async Task EliminarDocumentoPrivadoAsync(string? nombre_blob)
        {
            if (!EstaConfigurado() || string.IsNullOrWhiteSpace(nombre_blob))
            {
                return;
            }

            try
            {
                var connection_string = ObtenerConnectionString()!;
                var contenedor = ObtenerContenedorDocumentos();
                var container = new BlobContainerClient(connection_string, contenedor);
                await container.DeleteBlobIfExistsAsync(nombre_blob.Trim());
            }
            catch
            {
                // No bloquear la eliminación en base de datos si falla la limpieza del blob
            }
        }

        private string? ObtenerConnectionString()
        {
            var conn = _configuration["AzureStorage:ConnectionString"]?.Trim();
            if (string.IsNullOrWhiteSpace(conn))
            {
                conn = Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING")?.Trim();
            }

            return conn;
        }

        private string ObtenerContenedor()
        {
            var contenedor = _configuration["AzureStorage:Container"]?.Trim();
            if (string.IsNullOrWhiteSpace(contenedor))
            {
                contenedor = Environment.GetEnvironmentVariable("AZURE_STORAGE_CONTAINER")?.Trim();
            }

            return string.IsNullOrWhiteSpace(contenedor) ? "imgrever" : contenedor.ToLowerInvariant();
        }

        private string ObtenerCarpetaInmuebles()
        {
            var carpeta = _configuration["AzureStorage:CarpetaInmuebles"];
            return carpeta == null ? "imagenescasas" : carpeta.Trim().Trim('/');
        }

        private string ObtenerContenedorDocumentos()
        {
            var contenedor = _configuration["AzureStorage:DocumentosContainer"]?.Trim();
            if (string.IsNullOrWhiteSpace(contenedor))
            {
                contenedor = Environment.GetEnvironmentVariable("AZURE_STORAGE_DOCUMENTS_CONTAINER")?.Trim();
            }

            return string.IsNullOrWhiteSpace(contenedor) ? "documentosrever" : contenedor.ToLowerInvariant();
        }

        private static string ObtenerExtensionDesdeMime(string? content_type)
        {
            var mime = (content_type ?? string.Empty).Trim().ToLowerInvariant();
            return mime switch
            {
                "image/jpeg" or "image/jpg" => ".jpg",
                "image/png" => ".png",
                "image/webp" => ".webp",
                "image/gif" => ".gif",
                "image/bmp" => ".bmp",
                "application/pdf" => ".pdf",
                _ => ".png"
            };
        }

        private static string ObtenerMimeDesdeExtension(string extension)
        {
            return extension.ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".pdf" => "application/pdf",
                _ => "application/octet-stream"
            };
        }
    }
}
