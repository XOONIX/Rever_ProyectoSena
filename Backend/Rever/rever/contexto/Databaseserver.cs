using Microsoft.EntityFrameworkCore;
using rever.Models;

namespace rever.contexto
{
    public class DatabaseService : DbContext
    {
        public DatabaseService(DbContextOptions<DatabaseService> options) : base(options)
        {
        }
        public DbSet<Rol> Rol { get; set; }
        public DbSet<Usuario> Usuario { get; set; }
        public DbSet<Ciudad> Ciudad { get; set; }
        public DbSet<Localidad> Localidad { get; set; }
        public DbSet<TipoInmueble> TipoInmueble { get; set; }
        public DbSet<EstadoPublicacion> EstadoPublicacion { get; set; }
        public DbSet<Inmueble> Inmueble { get; set; }
        public DbSet<Imagen> Imagen { get; set; }
        public DbSet<Caracteristica> Caracteristica { get; set; }
        public DbSet<InmuebleCaracteristica> InmuebleCaracteristica { get; set; }
        public DbSet<Contacto> Contacto { get; set; }
        public DbSet<ModoTransaccion> ModoTransaccion { get; set; }
        public DbSet<Favorito> Favorito { get; set; }
        public DbSet<TipoDocumento> TipoDocumento { get; set; }
        public DbSet<DocumentoInmueble> DocumentoInmueble { get; set; }

        protected override void OnModelCreating(ModelBuilder model_builder)
        {
            base.OnModelCreating(model_builder);
            entity_configuration(model_builder);
        }

        private static void entity_configuration(ModelBuilder model_builder)
        {
            // ROLES
            model_builder.Entity<Rol>(entity =>
            {
                entity.ToTable("roles");
                entity.HasKey(u => u.IdRol);
                entity.Property(u => u.IdRol).HasColumnName("id_rol");
                entity.Property(u => u.Nombre).HasColumnName("nombre").HasMaxLength(100);
            });

            // USUARIOS
            model_builder.Entity<Usuario>(entity =>
            {
                entity.ToTable("usuarios");
                entity.HasKey(u => u.IdUsuario);

                entity.Property(u => u.IdUsuario).HasColumnName("id_usuario").ValueGeneratedOnAdd();
                entity.Property(u => u.Nombre).HasColumnName("nombre").HasMaxLength(100);
                entity.Property(u => u.Correo).HasColumnName("correo").IsRequired().HasMaxLength(100);
                entity.Property(u => u.Contraseña).HasColumnName("contraseña").IsRequired().HasMaxLength(255);
                entity.Property(u => u.Telefono).HasColumnName("telefono").HasMaxLength(20);
                entity.Property(u => u.IdRol).HasColumnName("id_rol");
                entity.Property(u => u.FechaRegistro).HasColumnName("fecha_registro").HasDefaultValueSql("CURRENT_TIMESTAMP");
                entity.Property(u => u.Confirmado).HasColumnName("confirmado").HasDefaultValue(false);
                entity.Property(u => u.TokenConfirmacion).HasColumnName("token_confirmacion");
                entity.Property(u => u.FotoPerfilUrl).HasColumnName("foto_perfil_url").HasMaxLength(500);
                entity.Property(u => u.TokenRecuperacion).HasColumnName("token_recuperacion").HasMaxLength(100);
                entity.Property(u => u.TokenExpiracion).HasColumnName("token_expiracion");
                entity.Property(u => u.Activo).HasColumnName("activo").HasDefaultValue(true);

                entity.HasIndex(u => u.Correo).IsUnique();
                entity.HasOne(u => u.Rol).WithMany().HasForeignKey(u => u.IdRol);
            });

            // UBICACIONES
            model_builder.Entity<Ciudad>(entity =>
            {
                entity.ToTable("ciudades");
                entity.HasKey(u => u.IdCiudad);
                entity.Property(u => u.IdCiudad).HasColumnName("id_ciudad").ValueGeneratedOnAdd();
                entity.Property(u => u.Nombre).HasColumnName("nombre").HasMaxLength(100);
            });
            // LOCALIDADES
            model_builder.Entity<Localidad>(entity =>
            {
                entity.ToTable("localidad");
                entity.HasKey(u => u.IdLocalidad);
                entity.Property(u => u.IdLocalidad).HasColumnName("id_localidad").ValueGeneratedOnAdd();
                entity.Property(u => u.Nombre).HasColumnName("nombre").HasMaxLength(100);
                entity.Property(u => u.IdCiudad).HasColumnName("id_ciudad");

                entity.HasOne(u => u.Ciudad).WithMany().HasForeignKey(u => u.IdCiudad);
            });

            // MODO TRANSACCIÓN
            model_builder.Entity<ModoTransaccion>(entity =>
            {
                entity.ToTable("modo_transaccion");
                entity.HasKey(u => u.IdModo);
                entity.Property(u => u.IdModo).HasColumnName("id_modo").ValueGeneratedOnAdd();
                entity.Property(u => u.Nombre).HasColumnName("nombre").HasMaxLength(100);
            });

            // TIPO DE INMUEBLE
            model_builder.Entity<TipoInmueble>(entity =>
            {
                entity.ToTable("tipos_inmueble");
                entity.HasKey(u => u.IdTipo);
                entity.Property(u => u.IdTipo).HasColumnName("id_tipo").ValueGeneratedOnAdd();
                entity.Property(u => u.Nombre).HasColumnName("nombre").HasMaxLength(50);
            });

            // ESTADO DE PUBLICACIÓN
            model_builder.Entity<EstadoPublicacion>(entity =>
            {
                entity.ToTable("estados_publicacion");
                entity.HasKey(u => u.IdEstado);
                entity.Property(u => u.IdEstado).HasColumnName("id_estado").ValueGeneratedOnAdd();
                entity.Property(u => u.Nombre).HasColumnName("nombre").HasMaxLength(50);
            });

            // INMUEBLE
            model_builder.Entity<Inmueble>(entity =>
            {
                entity.ToTable("inmuebles");
                entity.HasKey(u => u.IdInmueble);

                entity.Property(u => u.IdInmueble).HasColumnName("id_inmueble").ValueGeneratedOnAdd();
                entity.Property(u => u.Titulo).HasColumnName("titulo").HasMaxLength(150);
                entity.Property(u => u.Descripcion).HasColumnName("descripcion");
                entity.Property(u => u.Precio).HasColumnName("precio").HasPrecision(18, 2);
                entity.Property(u => u.IdTipo).HasColumnName("id_tipo");
                entity.Property(u => u.IdModo).HasColumnName("id_modo");
                entity.Property(u => u.Direccion).HasColumnName("direccion").HasMaxLength(200);
                entity.Property(u => u.IdLocalidad).HasColumnName("id_localidad");
                entity.Property(u => u.Habitaciones).HasColumnName("habitaciones");
                entity.Property(u => u.Baños).HasColumnName("baños"); 
                entity.Property(u => u.MetrosCuadrados).HasColumnName("metros_cuadrados");
                entity.Property(u => u.Pisos).HasColumnName("pisos");
                entity.Property(u => u.Estrato).HasColumnName("estrato");
                entity.Property(u => u.Latitud).HasColumnName("latitud").HasPrecision(10, 8);
                entity.Property(u => u.Longitud).HasColumnName("longitud").HasPrecision(11, 8);
                entity.Property(u => u.IdUsuario).HasColumnName("id_usuario");
                entity.Property(u => u.IdEstado).HasColumnName("id_estado").HasDefaultValue(1);
                entity.Property(u => u.FechaPublicacion).HasColumnName("fecha_publicacion").HasDefaultValueSql("CURRENT_TIMESTAMP");
                entity.Property(u => u.ObservacionRechazo).HasColumnName("observacion_rechazo").HasMaxLength(500);
                entity.Property(u => u.Activo).HasColumnName("activo").HasDefaultValue(true);

                entity.HasOne(u => u.TipoInmueble).WithMany().HasForeignKey(u => u.IdTipo);
                entity.HasOne(u => u.ModoTransaccion).WithMany().HasForeignKey(u => u.IdModo);
                entity.HasOne(u => u.Localidad).WithMany().HasForeignKey(u => u.IdLocalidad);
                entity.HasOne(u => u.Usuario).WithMany().HasForeignKey(u => u.IdUsuario);
                entity.HasOne(u => u.EstadoPublicacion).WithMany().HasForeignKey(u => u.IdEstado);
            });

            // IMAGEN
            model_builder.Entity<Imagen>(entity =>
            {
                entity.ToTable("imagenes");
                entity.HasKey(u => u.IdImagen);

                entity.Property(u => u.IdImagen).HasColumnName("id_imagen").ValueGeneratedOnAdd();
                entity.Property(u => u.Url).HasColumnName("url").HasMaxLength(500);
                entity.Property(u => u.IdInmueble).HasColumnName("id_inmueble");
                entity.Property(u => u.Portada).HasColumnName("portada").HasDefaultValue(false);

                entity.HasOne(u => u.Inmueble)
                    .WithMany(i => i.Imagenes) // <-- Se vincula a la propiedad de Inmueble
                    .HasForeignKey(u => u.IdInmueble);
            });

            // CARACTERÍSTICA
            model_builder.Entity<Caracteristica>(entity =>
            {
                entity.ToTable("caracteristicas");
                entity.HasKey(u => u.IdCaracteristica);
                entity.Property(u => u.IdCaracteristica).HasColumnName("id_caracteristica").ValueGeneratedOnAdd();
                entity.Property(u => u.Nombre).HasColumnName("nombre").HasMaxLength(100);
            });

            // RELACIÓN N:M (Inmueble <-> Caracteristica)
            model_builder.Entity<InmuebleCaracteristica>(entity =>
            {
                entity.ToTable("inmueble_caracteristica");
                entity.HasKey(e => new { e.IdInmueble, e.IdCaracteristica });

                entity.Property(u => u.IdInmueble).HasColumnName("id_inmueble");
                entity.Property(u => u.IdCaracteristica).HasColumnName("id_caracteristica");

                entity.HasOne(u => u.Inmueble)
                      .WithMany(i => i.InmuebleCaracteristicas) // <-- Se vincula a la propiedad de Inmueble
                      .HasForeignKey(u => u.IdInmueble);
                entity.HasOne(u => u.Caracteristica).WithMany().HasForeignKey(u => u.IdCaracteristica);
            });

            // CONTACTO
            model_builder.Entity<Contacto>(entity =>
            {
                entity.ToTable("contactos");
                entity.HasKey(u => u.IdContacto);

                entity.Property(u => u.IdContacto).HasColumnName("id_contacto").ValueGeneratedOnAdd();
                entity.Property(u => u.IdComprador).HasColumnName("id_comprador");
                entity.Property(u => u.IdVendedor).HasColumnName("id_vendedor");
                entity.Property(u => u.IdInmueble).HasColumnName("id_inmueble");
                entity.Property(u => u.Mensaje).HasColumnName("mensaje");
                entity.Property(u => u.Fecha).HasColumnName("fecha").HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.HasOne(u => u.Comprador).WithMany().HasForeignKey(u => u.IdComprador).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(u => u.Vendedor).WithMany().HasForeignKey(u => u.IdVendedor).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(u => u.Inmueble).WithMany().HasForeignKey(u => u.IdInmueble);
            });

            // FAVORITOS
            model_builder.Entity<Favorito>(entity =>
            {
                entity.ToTable("favoritos");
                entity.HasKey(f => new { f.IdUsuario, f.IdInmueble });

                entity.Property(f => f.IdUsuario).HasColumnName("id_usuario");
                entity.Property(f => f.IdInmueble).HasColumnName("id_inmueble");
                entity.Property(f => f.FechaAgregado).HasColumnName("fecha_agregado").HasDefaultValueSql("SYSDATETIME()");

                entity.HasOne(f => f.Usuario).WithMany().HasForeignKey(f => f.IdUsuario).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(f => f.Inmueble).WithMany(i => i.Favoritos).HasForeignKey(f => f.IdInmueble).OnDelete(DeleteBehavior.Cascade);
            });

            // TIPOS DE DOCUMENTO
            model_builder.Entity<TipoDocumento>(entity =>
            {
                entity.ToTable("tipos_documento");
                entity.HasKey(t => t.IdTipoDocumento);

                entity.Property(t => t.IdTipoDocumento).HasColumnName("id_tipo_documento").ValueGeneratedOnAdd();
                entity.Property(t => t.Nombre).HasColumnName("nombre").IsRequired().HasMaxLength(100);
                entity.Property(t => t.Descripcion).HasColumnName("descripcion").HasMaxLength(255);
                entity.Property(t => t.EsObligatorio).HasColumnName("es_obligatorio").HasDefaultValue(true);
                entity.Property(t => t.Activo).HasColumnName("activo").HasDefaultValue(true);

                entity.HasIndex(t => t.Nombre).IsUnique();
            });

            // DOCUMENTOS DE INMUEBLE
            model_builder.Entity<DocumentoInmueble>(entity =>
            {
                entity.ToTable("documentos_inmueble");
                entity.HasKey(d => d.IdDocumento);

                entity.Property(d => d.IdDocumento).HasColumnName("id_documento").ValueGeneratedOnAdd();
                entity.Property(d => d.IdInmueble).HasColumnName("id_inmueble");
                entity.Property(d => d.IdTipoDocumento).HasColumnName("id_tipo_documento");
                entity.Property(d => d.UrlArchivo).HasColumnName("url_archivo").IsRequired().HasMaxLength(500);
                entity.Property(d => d.NombreOriginal).HasColumnName("nombre_original").HasMaxLength(150);
                entity.Property(d => d.EstadoValidacion).HasColumnName("estado_validacion").IsRequired().HasMaxLength(20).HasDefaultValue("pendiente");
                entity.Property(d => d.Observacion).HasColumnName("observacion").HasMaxLength(500);
                entity.Property(d => d.IdRevisor).HasColumnName("id_revisor");
                entity.Property(d => d.FechaSubida).HasColumnName("fecha_subida").HasDefaultValueSql("SYSDATETIME()");
                entity.Property(d => d.FechaRevision).HasColumnName("fecha_revision");

                entity.HasOne(d => d.Inmueble).WithMany(i => i.Documentos).HasForeignKey(d => d.IdInmueble).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(d => d.TipoDocumento).WithMany().HasForeignKey(d => d.IdTipoDocumento).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(d => d.Revisor).WithMany().HasForeignKey(d => d.IdRevisor).OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}