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

        public async Task<bool> PostInmueble(Inmueble Inmueble)
        {
            await _context.Inmueble.AddAsync(Inmueble);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> PutInmueble(Inmueble Inmueble)
        {
            var exist = await _context.Inmueble.FirstOrDefaultAsync(x => x.IdInmueble == Inmueble.IdInmueble);
            if (exist == null)
            {
                return false;
            }

            exist.Titulo = Inmueble.Titulo;
            exist.Descripcion = Inmueble.Descripcion;
            exist.Precio = Inmueble.Precio;
            exist.IdTipo = Inmueble.IdTipo;
            exist.IdModo = Inmueble.IdModo;
            exist.Direccion = Inmueble.Direccion;
            exist.IdLocalidad = Inmueble.IdLocalidad;
            exist.Habitaciones = Inmueble.Habitaciones;
            exist.Baños = Inmueble.Baños;
            exist.MetrosCuadrados = Inmueble.MetrosCuadrados;
            exist.Estrato = Inmueble.Estrato;
            exist.Pisos = Inmueble.Pisos;
            exist.Latitud = Inmueble.Latitud;
            exist.Longitud = Inmueble.Longitud;
            exist.IdUsuario = Inmueble.IdUsuario;
            exist.IdEstado = Inmueble.IdEstado;
            _context.Inmueble.Update(Inmueble);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteInmueble(Inmueble Inmueble)
        {
            var imagenes = await _context.Imagen
                .Where(img => img.IdInmueble == Inmueble.IdInmueble)
                .ToListAsync();
            if (imagenes.Count > 0)
            {
                _context.Imagen.RemoveRange(imagenes);
            }

            var caracteristicas = await _context.InmuebleCaracteristica
                .Where(ic => ic.IdInmueble == Inmueble.IdInmueble)
                .ToListAsync();
            if (caracteristicas.Count > 0)
            {
                _context.InmuebleCaracteristica.RemoveRange(caracteristicas);
            }

            var contactos = await _context.Contacto
                .Where(c => c.IdInmueble == Inmueble.IdInmueble)
                .ToListAsync();
            if (contactos.Count > 0)
            {
                _context.Contacto.RemoveRange(contactos);
            }

            _context.Inmueble.Remove(Inmueble);
            await _context.SaveChangesAsync();
            return true;
        }



        public async Task<IEnumerable<InmuebleListadoDto>> GetListadoAsync()
        {
            var idEstadoAprobado = await _context.EstadoPublicacion
                .Where(e => e.Nombre.ToLower() == "aprobado")
                .Select(e => (int?)e.IdEstado)
                .FirstOrDefaultAsync() ?? 2;

            return await _context.Inmueble
                .Include(i => i.Localidad).ThenInclude(l => l!.Ciudad)
                .Include(i => i.TipoInmueble)
                .Include(i => i.ModoTransaccion)
                .Include(i => i.Imagenes)
                .Include(i => i.InmuebleCaracteristicas).ThenInclude(ic => ic.Caracteristica)
                .Where(i => i.IdEstado == idEstadoAprobado)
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
                    ImagenUrl = i.Imagenes
                        .OrderByDescending(img => img.Portada)
                        .ThenBy(img => img.IdImagen)
                        .Select(img => img.Url)
                        .FirstOrDefault(),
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

        public async Task<bool> ActualizarEstadoAsync(int idInmueble, int idEstado)
        {
            var estadoExiste = await _context.EstadoPublicacion.AnyAsync(e => e.IdEstado == idEstado);
            if (!estadoExiste)
            {
                throw new ArgumentException($"El estado de publicación con ID {idEstado} no existe.");
            }

            var inmueble = await _context.Inmueble.FirstOrDefaultAsync(i => i.IdInmueble == idInmueble);
            if (inmueble == null)
            {
                return false;
            }

            inmueble.IdEstado = idEstado;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<Inmueble?> PostInmuebleCompleto(CrearInmuebleDto dto, int idUsuario)
        {
            var caracIds = (dto.CaracteristicasIds ?? new List<int>()).Distinct().ToList();
            var urls = (dto.ImagenesUrls ?? new List<string>())
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => u.Trim())
                .ToList();

            if (urls.Any(u => u.Length > 255))
                throw new ArgumentException("Cada URL de imagen no puede superar los 255 caracteres.");

            var nuevasCaracteristicas = (dto.NuevasCaracteristicas ?? new List<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .DistinctBy(c => c.ToLowerInvariant())
                .ToList();

            if (nuevasCaracteristicas.Any(c => c.Length > 100))
                throw new ArgumentException("El nombre de una característica no puede superar los 100 caracteres.");

            // Validar que la localidad exista (solo lectura, fuera de la transacción)
            var localidadExiste = await _context.Localidad
                .AnyAsync(l => l.IdLocalidad == dto.IdLocalidad);
            if (!localidadExiste)
                throw new ArgumentException("La localidad seleccionada no existe.");

            // Validar que las características existan
            if (caracIds.Count > 0)
            {
                var existentes = await _context.Caracteristica
                    .CountAsync(c => caracIds.Contains(c.IdCaracteristica));
                if (existentes != caracIds.Count)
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
                        IdUsuario = idUsuario,
                        IdEstado = 1,
                    };

                    _context.Inmueble.Add(inmueble);
                    await _context.SaveChangesAsync();   // aquí se genera IdInmueble

                    var idsFinalesCaracteristicas = new HashSet<int>(caracIds);

                    if (nuevasCaracteristicas.Count > 0)
                    {
                        var catalogoActual = await _context.Caracteristica.ToListAsync();
                        var porNombre = catalogoActual
                            .GroupBy(c => c.Nombre.Trim().ToLowerInvariant())
                            .ToDictionary(g => g.Key, g => g.First().IdCaracteristica);

                        var porCrear = new List<Caracteristica>();
                        foreach (var nombreRaw in nuevasCaracteristicas)
                        {
                            var clave = nombreRaw.ToLowerInvariant();
                            if (porNombre.TryGetValue(clave, out var idExistente))
                            {
                                idsFinalesCaracteristicas.Add(idExistente);
                            }
                            else
                            {
                                var capitalizado = char.ToUpper(nombreRaw[0]) + nombreRaw.Substring(1);
                                porCrear.Add(new Caracteristica { Nombre = capitalizado });
                            }
                        }

                        if (porCrear.Count > 0)
                        {
                            _context.Caracteristica.AddRange(porCrear);
                            await _context.SaveChangesAsync();
                            foreach (var creada in porCrear)
                            {
                                idsFinalesCaracteristicas.Add(creada.IdCaracteristica);
                            }
                        }
                    }

                    if (idsFinalesCaracteristicas.Count > 0)
                    {
                        _context.InmuebleCaracteristica.AddRange(
                            idsFinalesCaracteristicas.Select(id => new InmuebleCaracteristica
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