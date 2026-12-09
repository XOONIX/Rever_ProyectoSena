using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using rever.contexto;
using rever.Repositories;
using rever.Repositories.Interfaces;
using Extensions;
using System;


namespace rever
{
    public static class AdministradoresInjectionService
    {
        public static IServiceCollection AddExternal(this IServiceCollection services, IConfiguration configuration)
        {
            string connection_string = configuration.GetConnectionString("SQLConnectionStrings")
                                       ?? Environment.GetEnvironmentVariable("SQL_CONNECTION_STRING")
                                       ?? string.Empty;

            services.AddDbContext<DatabaseService>(options =>
                options.UseSqlServer(connection_string, sql_options =>
                    sql_options.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorNumbersToAdd: null)));

            services.AddScoped<IUsuarioRepository, UsuarioRepository>();
            services.AddScoped<ICiudadRepository, CiudadRepository>();
            services.AddScoped<ILocalidadRepository, LocalidadRepository>();
            services.AddScoped<IModoTransaccionRepository, ModoTransaccionRepository>();
            services.AddScoped<IInmuebleCaracteristicaRepository, InmuebleCaracteristicaRepository>();
            services.AddScoped<ITipoInmuebleRepository, TipoInmuebleRepository>();
            services.AddScoped<IEstadoPublicacionRepository, EstadoPublicacionRepository>();
            services.AddScoped<IInmuebleRepository, InmuebleRepository>();
            services.AddScoped<IImagenRepository, ImagenRepository>();
            services.AddScoped<ICaracteristicaRepository, CaracteristicaRepository>();
            services.AddScoped<IContactoRepository, ContactoRepository>();
            services.AddScoped<IRolRepository, RolRepository>();
            services.AddScoped<IFavoritoRepository, FavoritoRepository>();
            services.AddScoped<ITipoDocumentoRepository, TipoDocumentoRepository>();
            services.AddScoped<IDocumentoInmuebleRepository, DocumentoInmuebleRepository>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IBlobStorageService, BlobStorageService>();
            services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
            services.AddHttpClient();

            return services;
        }
    }
}