using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.IO;

namespace Extensions
{
    public sealed record ResultadoValidacionArchivo(
        bool EsValido,
        string? Error,
        string? ExtensionCanonica,
        string? ContentTypeCanonico);

    public static class ArchivoValidador
    {
        private enum FormatoBinario
        {
            Desconocido = 0,
            Jpeg,
            Png,
            Webp,
            Pdf
        }

        private static readonly HashSet<string> ExtensionesImagenPermitidas = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private static readonly HashSet<string> MimesImagenPermitidos = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg", "image/jpg", "image/png", "image/webp"
        };

        private static readonly HashSet<string> ExtensionesDocumentoPermitidas = new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".jpg", ".jpeg", ".png"
        };

        private static readonly HashSet<string> MimesDocumentoPermitidos = new(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf", "image/jpeg", "image/jpg", "image/png"
        };

        public static ResultadoValidacionArchivo ValidarImagenEstandar(
            IFormFile? archivo,
            long tamano_maximo_bytes,
            string mensaje_vacio = "Debes adjuntar un archivo de imagen válido.")
        {
            if (archivo == null || archivo.Length == 0)
            {
                return Fallo(mensaje_vacio);
            }

            if (archivo.Length > tamano_maximo_bytes)
            {
                var tamano_mb = Math.Max(1, tamano_maximo_bytes / (1024 * 1024));
                return Fallo($"La imagen supera el tamaño máximo permitido de {tamano_mb} MB.");
            }

            var extension = Path.GetExtension(archivo.FileName ?? string.Empty).ToLowerInvariant();
            var tipo_mime = NormalizarMime(archivo.ContentType);

            if (!string.IsNullOrEmpty(extension) && !ExtensionesImagenPermitidas.Contains(extension))
            {
                return Fallo("Formato no permitido. Usa imágenes JPG, JPEG, PNG o WEBP.");
            }

            if (string.IsNullOrEmpty(extension) && (string.IsNullOrEmpty(tipo_mime) || !MimesImagenPermitidos.Contains(tipo_mime)))
            {
                return Fallo("Formato no permitido. Usa imágenes JPG, JPEG, PNG o WEBP.");
            }

            if (!string.IsNullOrEmpty(tipo_mime) && !MimesImagenPermitidos.Contains(tipo_mime))
            {
                return Fallo("Formato no permitido. Usa imágenes JPG, JPEG, PNG o WEBP.");
            }

            var formato = DetectarFormatoBinario(archivo);
            if (formato is not (FormatoBinario.Jpeg or FormatoBinario.Png or FormatoBinario.Webp))
            {
                return Fallo("El contenido del archivo no corresponde a una imagen válida (JPG, JPEG, PNG o WEBP).");
            }

            if (!CoincideExtensionConFormato(extension, formato) || !CoincideMimeConFormato(tipo_mime, formato))
            {
                return Fallo("La extensión o el tipo de archivo no coincide con su contenido real. Usa imágenes JPG, JPEG, PNG o WEBP.");
            }

            var (ext_canonica, mime_canonico) = ObtenerMetadataCanonica(formato);
            return new ResultadoValidacionArchivo(true, null, ext_canonica, mime_canonico);
        }

        public static ResultadoValidacionArchivo ValidarDocumentoEstandar(
            IFormFile? archivo,
            long tamano_maximo_bytes)
        {
            if (archivo == null || archivo.Length == 0)
            {
                return Fallo("Debes adjuntar un archivo válido (PDF, JPG, JPEG o PNG).");
            }

            if (archivo.Length > tamano_maximo_bytes)
            {
                var tamano_mb = Math.Max(1, tamano_maximo_bytes / (1024 * 1024));
                return Fallo($"El documento supera el tamaño máximo permitido de {tamano_mb} MB.");
            }

            var extension = Path.GetExtension(archivo.FileName ?? string.Empty).ToLowerInvariant();
            var tipo_mime = NormalizarMime(archivo.ContentType);

            if (string.IsNullOrEmpty(extension) || !ExtensionesDocumentoPermitidas.Contains(extension))
            {
                return Fallo("Formato no permitido. Usa archivos PDF, JPG, JPEG o PNG.");
            }

            if (!string.IsNullOrEmpty(tipo_mime) && !MimesDocumentoPermitidos.Contains(tipo_mime))
            {
                return Fallo("Formato no permitido. Usa archivos PDF, JPG, JPEG o PNG.");
            }

            var formato = DetectarFormatoBinario(archivo);
            if (formato is not (FormatoBinario.Pdf or FormatoBinario.Jpeg or FormatoBinario.Png))
            {
                return Fallo("El contenido del archivo no corresponde a un documento válido (PDF, JPG, JPEG o PNG).");
            }

            if (!CoincideExtensionConFormato(extension, formato) || !CoincideMimeConFormato(tipo_mime, formato))
            {
                return Fallo("La extensión o el tipo de archivo no coincide con su contenido real. Usa archivos PDF, JPG, JPEG o PNG.");
            }

            var (ext_canonica, mime_canonico) = ObtenerMetadataCanonica(formato);
            return new ResultadoValidacionArchivo(true, null, ext_canonica, mime_canonico);
        }

        private static ResultadoValidacionArchivo Fallo(string mensaje) =>
            new(false, mensaje, null, null);

        private static string NormalizarMime(string? content_type)
        {
            if (string.IsNullOrWhiteSpace(content_type))
            {
                return string.Empty;
            }

            var indice_punto_y_coma = content_type.IndexOf(';');
            var limpio = indice_punto_y_coma >= 0
                ? content_type[..indice_punto_y_coma]
                : content_type;

            return limpio.Trim().ToLowerInvariant();
        }

        private static FormatoBinario DetectarFormatoBinario(IFormFile archivo)
        {
            try
            {
                using var stream = archivo.OpenReadStream();
                var buffer = new byte[12];
                var leidos = 0;

                while (leidos < buffer.Length)
                {
                    var n = stream.Read(buffer, leidos, buffer.Length - leidos);
                    if (n == 0)
                    {
                        break;
                    }
                    leidos += n;
                }

                if (stream.CanSeek)
                {
                    stream.Position = 0;
                }

                if (leidos >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF)
                {
                    return FormatoBinario.Jpeg;
                }

                if (leidos >= 8
                    && buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47
                    && buffer[4] == 0x0D && buffer[5] == 0x0A && buffer[6] == 0x1A && buffer[7] == 0x0A)
                {
                    return FormatoBinario.Png;
                }

                if (leidos >= 12
                    && buffer[0] == 0x52 && buffer[1] == 0x49 && buffer[2] == 0x46 && buffer[3] == 0x46
                    && buffer[8] == 0x57 && buffer[9] == 0x45 && buffer[10] == 0x42 && buffer[11] == 0x50)
                {
                    return FormatoBinario.Webp;
                }

                if (leidos >= 5
                    && buffer[0] == 0x25 && buffer[1] == 0x50 && buffer[2] == 0x44 && buffer[3] == 0x46
                    && buffer[4] == 0x2D)
                {
                    return FormatoBinario.Pdf;
                }

                return FormatoBinario.Desconocido;
            }
            catch
            {
                return FormatoBinario.Desconocido;
            }
        }

        private static bool CoincideExtensionConFormato(string extension, FormatoBinario formato)
        {
            if (string.IsNullOrEmpty(extension))
            {
                return true;
            }

            return formato switch
            {
                FormatoBinario.Jpeg => extension is ".jpg" or ".jpeg",
                FormatoBinario.Png => extension == ".png",
                FormatoBinario.Webp => extension == ".webp",
                FormatoBinario.Pdf => extension == ".pdf",
                _ => false
            };
        }

        private static bool CoincideMimeConFormato(string tipo_mime, FormatoBinario formato)
        {
            if (string.IsNullOrEmpty(tipo_mime))
            {
                return true;
            }

            return formato switch
            {
                FormatoBinario.Jpeg => tipo_mime is "image/jpeg" or "image/jpg",
                FormatoBinario.Png => tipo_mime == "image/png",
                FormatoBinario.Webp => tipo_mime == "image/webp",
                FormatoBinario.Pdf => tipo_mime == "application/pdf",
                _ => false
            };
        }

        private static (string Extension, string ContentType) ObtenerMetadataCanonica(FormatoBinario formato)
        {
            return formato switch
            {
                FormatoBinario.Jpeg => (".jpg", "image/jpeg"),
                FormatoBinario.Png => (".png", "image/png"),
                FormatoBinario.Webp => (".webp", "image/webp"),
                FormatoBinario.Pdf => (".pdf", "application/pdf"),
                _ => (string.Empty, "application/octet-stream")
            };
        }
    }
}
