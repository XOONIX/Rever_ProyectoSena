using Microsoft.EntityFrameworkCore;
using rever.contexto;
using rever.Dtos;
using rever.Models;
using rever.Repositories.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;
using TuProyecto.DTOs;
using static System.Net.Mime.MediaTypeNames;

namespace rever.Repositories
{
    public class InmuebleRepository : IInmuebleRepository
    {
        private readonly DatabaseService _context;

        public InmuebleRepository(DatabaseService context)
        {
            this._context = context;
        }

        public async Task<List<Inmueble>> GetInmueble()
        {
            var data = await _context.Inmueble.ToListAsync();
            return data;
        }

        public async Task<Inmueble?> GetInmuebleById(int id)
        {
            var data = await _context.Inmueble.FirstOrDefaultAsync(x => x.IdInmueble == id);
            return data;
        }

        public async Task<bool> PostInmueble(Inmueble inmueble)
        {
            await _context.Inmueble.AddAsync(inmueble);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> PutInmueble(Inmueble inmueble)
        {
            var exist = await _context.Inmueble.FirstOrDefaultAsync(x => x.IdInmueble == inmueble.IdInmueble);
            if (exist == null)
            {
                return false;
            }

            exist.Titulo = inmueble.Titulo;
            exist.Descripcion = inmueble.Descripcion;
            exist.Precio = inmueble.Precio;
            exist.IdTipo = inmueble.IdTipo;
            exist.IdModo = inmueble.IdModo;
            exist.Direccion = inmueble.Direccion;
            exist.IdLocalidad = inmueble.IdLocalidad;
            exist.Habitaciones = inmueble.Habitaciones;
            exist.Baños = inmueble.Baños;
            exist.MetrosCuadrados = inmueble.MetrosCuadrados;
            exist.Estrato = inmueble.Estrato;
            exist.Pisos = inmueble.Pisos;
            exist.Latitud = inmueble.Latitud;
            exist.Longitud = inmueble.Longitud;
            exist.IdUsuario = inmueble.IdUsuario;
            exist.IdEstado = inmueble.IdEstado;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteInmueble(Inmueble inmueble)
        {
            var imagenes = await _context.Imagen
                .Where(img => img.IdInmueble == inmueble.IdInmueble)
                .ToListAsync();
            if (imagenes.Count > 0)
            {
                _context.Imagen.RemoveRange(imagenes);
            }

            var caracteristicas = await _context.InmuebleCaracteristica
                .Where(ic => ic.IdInmueble == inmueble.IdInmueble)
                .ToListAsync();
            if (caracteristicas.Count > 0)
            {
                _context.InmuebleCaracteristica.RemoveRange(caracteristicas);
            }

            var contactos = await _context.Contacto
                .Where(c => c.IdInmueble == inmueble.IdInmueble)
                .ToListAsync();
            if (contactos.Count > 0)
            {
                _context.Contacto.RemoveRange(contactos);
            }

            var favoritos = await _context.Favorito
                .Where(f => f.IdInmueble == inmueble.IdInmueble)
                .ToListAsync();
            if (favoritos.Count > 0)
            {
                _context.Favorito.RemoveRange(favoritos);
            }

            var documentos = await _context.DocumentoInmueble
                .Where(d => d.IdInmueble == inmueble.IdInmueble)
                .ToListAsync();
            if (documentos.Count > 0)
            {
                _context.DocumentoInmueble.RemoveRange(documentos);
            }

            _context.Inmueble.Remove(inmueble);
            await _context.SaveChangesAsync();
            return true;
        }



        public async Task<IEnumerable<InmuebleListadoDto>> GetListadoAsync()
        {
            var id_estado_aprobado = await _context.EstadoPublicacion
                .Where(e => e.Nombre.ToLower() == "aprobado")
                .Select(e => (int?)e.IdEstado)
                .FirstOrDefaultAsync() ?? 2;

            return await _context.Inmueble
                .Include(i => i.Localidad).ThenInclude(l => l!.Ciudad)
                .Include(i => i.TipoInmueble)
                .Include(i => i.ModoTransaccion)
                .Include(i => i.Imagenes)
                .Include(i => i.InmuebleCaracteristicas).ThenInclude(ic => ic.Caracteristica)
                .Where(i => i.Activo && i.IdEstado == id_estado_aprobado)
                .Select(i => new InmuebleListadoDto
                {
                    IdInmueble = i.IdInmueble,
                    Titulo = i.Titulo,
                    Precio = i.Precio,
                    Ubicacion = i.Localidad!.Nombre + ", " + i.Localidad.Ciudad!.Nombre,
                    Habitaciones = i.Habitaciones,
                    Banos = i.Baños,
                    MetrosCuadrados = i.MetrosCuadrados,
                    Pisos = i.Pisos,
                    Tipo = i.TipoInmueble!.Nombre,
                    Modo = i.ModoTransaccion!.Nombre.ToLower(),
                    Ciudad = i.Localidad!.Ciudad!.Nombre,
                    Localidad = i.Localidad!.Nombre,
                    ImagenUrl = i.Imagenes.Where(img => img.Portada).Select(img => img.Url).FirstOrDefault() ?? i.Imagenes.Select(img => img.Url).FirstOrDefault(),
                    Direccion = i.Direccion,
                    Latitud = i.Latitud,
                    Longitud = i.Longitud,
                    Caracteristicas = i.InmuebleCaracteristicas.Select(ic => ic.Caracteristica!.Nombre).ToList(),
                })
                .ToListAsync();
        }

        public async Task<InmuebleDetalleDto?> GetDetalleAsync(int id)
        {
            return await _context.Inmueble
                .Include(i => i.Localidad).ThenInclude(l => l!.Ciudad)
                .Include(i => i.TipoInmueble)
                .Include(i => i.ModoTransaccion)
                .Include(i => i.Imagenes)
                .Include(i => i.InmuebleCaracteristicas).ThenInclude(ic => ic.Caracteristica)
                .Include(i => i.Usuario)
                .Where(i => i.IdInmueble == id)
                .Select(i => new InmuebleDetalleDto
                {
                    IdInmueble = i.IdInmueble,
                    Titulo = i.Titulo,
                    Descripcion = i.Descripcion,
                    Precio = i.Precio,
                    Direccion = i.Direccion,
                    Ubicacion = i.Localidad!.Nombre + ", " + i.Localidad.Ciudad!.Nombre,
                    Habitaciones = i.Habitaciones,
                    Banos = i.Baños,
                    MetrosCuadrados = i.MetrosCuadrados,
                    Pisos = i.Pisos,
                    Estrato = i.Estrato,
                    Latitud = i.Latitud,
                    Longitud = i.Longitud,
                    Tipo = i.TipoInmueble!.Nombre,
                    Modo = i.ModoTransaccion!.Nombre.ToLower(),
                    Imagenes = i.Imagenes.Select(img => img.Url).ToList(),
                    Caracteristicas = i.InmuebleCaracteristicas.Select(ic => ic.Caracteristica!.Nombre).ToList(),
                    IdVendedor = i.IdUsuario,
                    NombreVendedor = i.Usuario!.Nombre,
                    TelefonoVendedor = i.Usuario!.Telefono,
                    CorreoVendedor = i.Usuario!.Correo,
                    FotoPerfilVendedor = i.Usuario!.FotoPerfilUrl,
                    TotalFavoritos = i.Favoritos.Count(),
                })
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<InmuebleAdminDto>> GetListadoAdminAsync()
        {
            return await _context.Inmueble
                .Include(i => i.Localidad).ThenInclude(l => l!.Ciudad)
                .Include(i => i.TipoInmueble)
                .Include(i => i.ModoTransaccion)
                .Include(i => i.EstadoPublicacion)
                .Include(i => i.Usuario)
                .Include(i => i.Imagenes)
                .Include(i => i.InmuebleCaracteristicas).ThenInclude(ic => ic.Caracteristica)
                .OrderByDescending(i => i.FechaPublicacion)
                .ThenByDescending(i => i.IdInmueble)
                .Select(i => new InmuebleAdminDto
                {
                    IdInmueble = i.IdInmueble,
                    Titulo = i.Titulo,
                    Descripcion = i.Descripcion,
                    Precio = i.Precio,
                    Direccion = i.Direccion,
                    Ciudad = i.Localidad != null && i.Localidad.Ciudad != null ? i.Localidad.Ciudad.Nombre : null,
                    Localidad = i.Localidad != null ? i.Localidad.Nombre : null,
                    Tipo = i.TipoInmueble != null ? i.TipoInmueble.Nombre : null,
                    Modo = i.ModoTransaccion != null ? i.ModoTransaccion.Nombre.ToLower() : null,
                    Habitaciones = i.Habitaciones,
                    Banos = i.Baños,
                    MetrosCuadrados = i.MetrosCuadrados,
                    Pisos = i.Pisos,
                    Estrato = i.Estrato,
                    IdEstado = i.IdEstado,
                    Estado = i.EstadoPublicacion != null ? i.EstadoPublicacion.Nombre : null,
                    FechaPublicacion = i.FechaPublicacion,
                    IdUsuario = i.IdUsuario,
                    Propietario = i.Usuario != null ? i.Usuario.Nombre : null,
                    CorreoPropietario = i.Usuario != null ? i.Usuario.Correo : null,
                    TelefonoPropietario = i.Usuario != null ? i.Usuario.Telefono : null,
                    FotoPerfilPropietario = i.Usuario != null ? i.Usuario.FotoPerfilUrl : null,
                    ImagenUrl = i.Imagenes
                        .OrderByDescending(img => img.Portada)
                        .ThenBy(img => img.IdImagen)
                        .Select(img => img.Url)
                        .FirstOrDefault(),
                    ObservacionRechazo = i.ObservacionRechazo,
                    DocumentosSubidos = i.Documentos.Count(),
                    DocumentosAprobados = i.Documentos.Count(d => d.EstadoValidacion == "aprobado"),
                    DocumentosPendientes = i.Documentos.Count(d => d.EstadoValidacion == "pendiente"),
                    Imagenes = i.Imagenes
                        .OrderByDescending(img => img.Portada)
                        .ThenBy(img => img.IdImagen)
                        .Select(img => new InmuebleImagenAdminDto
                        {
                            IdImagen = img.IdImagen,
                            Url = img.Url,
                            Portada = img.Portada
                        })
                        .ToList(),
                    Caracteristicas = i.InmuebleCaracteristicas
                        .Where(ic => ic.Caracteristica != null)
                        .Select(ic => ic.Caracteristica!.Nombre)
                        .ToList(),
                })
                .ToListAsync();
        }

        public async Task<IEnumerable<InmuebleAdminDto>> GetListadoVendedorAsync(int id_usuario)
        {
            return await _context.Inmueble
                .Where(i => i.IdUsuario == id_usuario && i.Activo)
                .Include(i => i.Localidad).ThenInclude(l => l!.Ciudad)
                .Include(i => i.TipoInmueble)
                .Include(i => i.ModoTransaccion)
                .Include(i => i.EstadoPublicacion)
                .Include(i => i.Usuario)
                .Include(i => i.Imagenes)
                .Include(i => i.InmuebleCaracteristicas).ThenInclude(ic => ic.Caracteristica)
                .OrderByDescending(i => i.FechaPublicacion)
                .ThenByDescending(i => i.IdInmueble)
                .Select(i => new InmuebleAdminDto
                {
                    IdInmueble = i.IdInmueble,
                    Titulo = i.Titulo,
                    Descripcion = i.Descripcion,
                    Precio = i.Precio,
                    Direccion = i.Direccion,
                    Ciudad = i.Localidad != null && i.Localidad.Ciudad != null ? i.Localidad.Ciudad.Nombre : null,
                    Localidad = i.Localidad != null ? i.Localidad.Nombre : null,
                    Tipo = i.TipoInmueble != null ? i.TipoInmueble.Nombre : null,
                    Modo = i.ModoTransaccion != null ? i.ModoTransaccion.Nombre.ToLower() : null,
                    Habitaciones = i.Habitaciones,
                    Banos = i.Baños,
                    MetrosCuadrados = i.MetrosCuadrados,
                    Pisos = i.Pisos,
                    Estrato = i.Estrato,
                    IdEstado = i.IdEstado,
                    Estado = i.EstadoPublicacion != null ? i.EstadoPublicacion.Nombre : null,
                    FechaPublicacion = i.FechaPublicacion,
                    IdUsuario = i.IdUsuario,
                    Propietario = i.Usuario != null ? i.Usuario.Nombre : null,
                    CorreoPropietario = i.Usuario != null ? i.Usuario.Correo : null,
                    TelefonoPropietario = i.Usuario != null ? i.Usuario.Telefono : null,
                    FotoPerfilPropietario = i.Usuario != null ? i.Usuario.FotoPerfilUrl : null,
                    ImagenUrl = i.Imagenes
                        .OrderByDescending(img => img.Portada)
                        .ThenBy(img => img.IdImagen)
                        .Select(img => img.Url)
                        .FirstOrDefault(),
                    ObservacionRechazo = i.ObservacionRechazo,
                    DocumentosSubidos = i.Documentos.Count(),
                    DocumentosAprobados = i.Documentos.Count(d => d.EstadoValidacion == "aprobado"),
                    DocumentosPendientes = i.Documentos.Count(d => d.EstadoValidacion == "pendiente"),
                    Imagenes = i.Imagenes
                        .OrderByDescending(img => img.Portada)
                        .ThenBy(img => img.IdImagen)
                        .Select(img => new InmuebleImagenAdminDto
                        {
                            IdImagen = img.IdImagen,
                            Url = img.Url,
                            Portada = img.Portada
                        })
                        .ToList(),
                    Caracteristicas = i.InmuebleCaracteristicas
                        .Where(ic => ic.Caracteristica != null)
                        .Select(ic => ic.Caracteristica!.Nombre)
                        .ToList(),
                })
                .ToListAsync();
        }

        public Task<bool> ActualizarEstadoAsync(int id_inmueble, int id_estado)
        {
            return ActualizarEstadoConObservacionAsync(id_inmueble, id_estado, null);
        }

        public async Task<bool> ActualizarEstadoConObservacionAsync(int id_inmueble, int id_estado, string? observacion_rechazo)
        {
            var estado = await _context.EstadoPublicacion.FirstOrDefaultAsync(e => e.IdEstado == id_estado);
            if (estado == null)
            {
                throw new ArgumentException($"El estado de publicación con ID {id_estado} no existe.");
            }

            var inmueble = await _context.Inmueble.FirstOrDefaultAsync(i => i.IdInmueble == id_inmueble);
            if (inmueble == null)
            {
                return false;
            }

            if (string.Equals(estado.Nombre?.Trim(), "aprobado", StringComparison.OrdinalIgnoreCase))
            {
                var tipos_obligatorios = await _context.TipoDocumento
                    .Where(t => t.Activo && t.EsObligatorio)
                    .Select(t => t.IdTipoDocumento)
                    .ToListAsync();

                if (tipos_obligatorios.Count > 0)
                {
                    var aprobados = await _context.DocumentoInmueble
                        .Where(d => d.IdInmueble == id_inmueble && d.EstadoValidacion == "aprobado")
                        .Select(d => d.IdTipoDocumento)
                        .Distinct()
                        .ToListAsync();

                    if (tipos_obligatorios.Any(id_tipo => !aprobados.Contains(id_tipo)))
                    {
                        throw new ArgumentException("No se puede aprobar el inmueble porque aún tiene documentos obligatorios pendientes o rechazados.");
                    }
                }

                inmueble.ObservacionRechazo = null;
            }
            else if (observacion_rechazo != null)
            {
                inmueble.ObservacionRechazo = string.IsNullOrWhiteSpace(observacion_rechazo)
                    ? null
                    : observacion_rechazo.Trim();
            }

            inmueble.IdEstado = id_estado;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<Inmueble?> PostInmuebleCompleto(CrearInmuebleDto dto, int id_usuario)
        {
            var carac_ids = (dto.CaracteristicasIds ?? new List<int>()).Distinct().ToList();
            var urls = (dto.ImagenesUrls ?? new List<string>())
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => u.Trim())
                .ToList();

            if (urls.Any(u => u.Length > 500))
                throw new ArgumentException("Cada URL de imagen no puede superar los 500 caracteres.");

            var nuevas_caracteristicas = (dto.NuevasCaracteristicas ?? new List<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .DistinctBy(c => c.ToLowerInvariant())
                .ToList();

            if (nuevas_caracteristicas.Any(c => c.Length > 100))
                throw new ArgumentException("El nombre de una característica no puede superar los 100 caracteres.");

            // Validar que la localidad exista (solo lectura, fuera de la transacción)
            var localidad_existe = await _context.Localidad
                .AnyAsync(l => l.IdLocalidad == dto.IdLocalidad);
            if (!localidad_existe)
                throw new ArgumentException("La localidad seleccionada no existe.");

            // Validar que las características existan
            if (carac_ids.Count > 0)
            {
                var existentes = await _context.Caracteristica
                    .CountAsync(c => carac_ids.Contains(c.IdCaracteristica));
                if (existentes != carac_ids.Count)
                    throw new ArgumentException("Una o más características no existen.");
            }

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                // Si hay un reintento, limpia lo que quedó rastreado del intento anterior
                _context.ChangeTracker.Clear();

                await using var tx = await _context.Database.BeginTransactionAsync();
                try
                {
                    var inmueble = new Inmueble
                    {
                        Titulo = dto.Titulo.Trim(),
                        Descripcion = dto.Descripcion.Trim(),
                        Precio = dto.Precio,
                        IdTipo = dto.IdTipo,
                        IdModo = dto.IdModo,
                        Direccion = dto.Direccion.Trim(),
                        IdLocalidad = dto.IdLocalidad,
                        Habitaciones = dto.Habitaciones,
                        Baños = dto.Banos,
                        Pisos = dto.Pisos,
                        MetrosCuadrados = dto.MetrosCuadrados,
                        Estrato = dto.Estrato,
                        Latitud = dto.Latitud,
                        Longitud = dto.Longitud,
                        IdUsuario = id_usuario,
                        IdEstado = 1,
                    };

                    _context.Inmueble.Add(inmueble);
                    await _context.SaveChangesAsync();   // aquí se genera IdInmueble

                    var ids_finales_caracteristicas = new HashSet<int>(carac_ids);

                    if (nuevas_caracteristicas.Count > 0)
                    {
                        var catalogo_actual = await _context.Caracteristica.ToListAsync();
                        var por_nombre = catalogo_actual
                            .GroupBy(c => c.Nombre.Trim().ToLowerInvariant())
                            .ToDictionary(g => g.Key, g => g.First().IdCaracteristica);

                        var por_crear = new List<Caracteristica>();
                        foreach (var nombre_raw in nuevas_caracteristicas)
                        {
                            var clave = nombre_raw.ToLowerInvariant();
                            if (por_nombre.TryGetValue(clave, out var id_existente))
                            {
                                ids_finales_caracteristicas.Add(id_existente);
                            }
                            else
                            {
                                var capitalizado = char.ToUpper(nombre_raw[0]) + nombre_raw.Substring(1);
                                por_crear.Add(new Caracteristica { Nombre = capitalizado });
                            }
                        }

                        if (por_crear.Count > 0)
                        {
                            _context.Caracteristica.AddRange(por_crear);
                            await _context.SaveChangesAsync();
                            foreach (var creada in por_crear)
                            {
                                ids_finales_caracteristicas.Add(creada.IdCaracteristica);
                            }
                        }
                    }

                    if (ids_finales_caracteristicas.Count > 0)
                    {
                        _context.InmuebleCaracteristica.AddRange(
                            ids_finales_caracteristicas.Select(id => new InmuebleCaracteristica
                            {
                                IdInmueble = inmueble.IdInmueble,
                                IdCaracteristica = id
                            }));
                    }

                    if (urls.Count > 0)
                    {
                        _context.Imagen.AddRange(
                            urls.Select((url, i) => new Imagen
                            {
                                IdInmueble = inmueble.IdInmueble,
                                Url = url,
                                Portada = i == 0   // la primera imagen queda como portada
                            }));
                    }

                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                    return inmueble;
                }
                catch
                {
                    await tx.RollbackAsync();
                    throw;
                }
            });
        }
    }

}