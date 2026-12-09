using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Extensions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Moq;
using rever.contexto;

namespace rever.Tests.Integration
{
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = "ReverIntegrationTestsDb_" + Guid.NewGuid().ToString();

        public const string TestJwtKey = "ThisIsA256BitKeyThatIsExactly32BytesLongAndEncodedInBase64";
        public const string TestIssuer = "https://localhost:7015/";
        public const string TestAudience = "https://localhost:7015/";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.UseSetting("Jwt:Key", TestJwtKey);
            builder.UseSetting("Jwt:Issuer", TestIssuer);
            builder.UseSetting("Jwt:Audience", TestAudience);
            builder.UseSetting("ConnectionStrings:SQLConnectionStrings", "Server=(localdb)\\mssqllocaldb;Database=ReverTest;Trusted_Connection=True;");
            builder.UseSetting("Google:ClientId", "test-google-client.apps.googleusercontent.com");

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = TestJwtKey,
                    ["Jwt:Issuer"] = TestIssuer,
                    ["Jwt:Audience"] = TestAudience,
                    ["ConnectionStrings:SQLConnectionStrings"] = "Server=(localdb)\\mssqllocaldb;Database=ReverTest;Trusted_Connection=True;",
                    ["Google:ClientId"] = "test-google-client.apps.googleusercontent.com"
                });
            });

            builder.ConfigureServices(services =>
            {
                // Remover descriptores de EF Core y SqlServer para evitar conflicto de múltiples proveedores
                var efDescriptors = services
                    .Where(d => (d.ServiceType.Namespace != null && d.ServiceType.Namespace.StartsWith("Microsoft.EntityFrameworkCore"))
                                || d.ServiceType == typeof(DatabaseService)
                                || d.ImplementationType == typeof(DatabaseService))
                    .ToList();

                foreach (var d in efDescriptors)
                {
                    services.Remove(d);
                }

                services.AddDbContext<DatabaseService>(options =>
                {
                    options.UseInMemoryDatabase(_databaseName)
                           .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning));
                });

                // Mockear IEmailService para evitar llamadas SMTP reales en tests
                var emailServiceDescriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(IEmailService));
                if (emailServiceDescriptor != null)
                {
                    services.Remove(emailServiceDescriptor);
                }

                var mockEmail = new Mock<IEmailService>();
                mockEmail.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                         .Returns(Task.CompletedTask);

                services.AddSingleton(mockEmail.Object);

                // Mockear IBlobStorageService para evitar llamadas reales a Azure Storage en tests
                var blobServiceDescriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(IBlobStorageService));
                if (blobServiceDescriptor != null)
                {
                    services.Remove(blobServiceDescriptor);
                }

                var mockBlob = new Mock<IBlobStorageService>();
                mockBlob.Setup(b => b.EstaConfigurado()).Returns(true);
                mockBlob.Setup(b => b.SubirImagenAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string?>()))
                        .ReturnsAsync("https://revertest.blob.core.windows.net/imgrever/imagenescasas/test.png");
                mockBlob.Setup(b => b.SubirImagenEnCarpetaAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>()))
                        .ReturnsAsync((Stream _, string nombre, string? _, string? carpeta) =>
                            $"https://revertest.blob.core.windows.net/imgrever/{(string.IsNullOrWhiteSpace(carpeta) ? "" : carpeta.Trim('/') + "/")}{Guid.NewGuid():N}_{nombre}");
                mockBlob.Setup(b => b.EliminarImagenPorUrlAsync(It.IsAny<string?>()))
                        .Returns(Task.CompletedTask);
                mockBlob.Setup(b => b.SubirDocumentoPrivadoAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string?>()))
                        .ReturnsAsync((Stream _, string nombre, string? _) =>
                            $"{Guid.NewGuid():N}{Path.GetExtension(nombre)}");
                mockBlob.Setup(b => b.DescargarDocumentoPrivadoAsync(It.IsAny<string>()))
                        .ReturnsAsync((string blob) =>
                            ((Stream)new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.4 test")), "application/pdf", blob));
                mockBlob.Setup(b => b.EliminarDocumentoPrivadoAsync(It.IsAny<string?>()))
                        .Returns(Task.CompletedTask);

                services.AddSingleton(mockBlob.Object);

                // Mockear IGoogleTokenValidator para evitar llamadas reales a Google en tests
                var googleValidatorDescriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(IGoogleTokenValidator));
                if (googleValidatorDescriptor != null)
                {
                    services.Remove(googleValidatorDescriptor);
                }

                var mockGoogle = new Mock<IGoogleTokenValidator>();
                mockGoogle.Setup(g => g.ObtenerClientId())
                          .Returns("test-google-client.apps.googleusercontent.com");
                mockGoogle.Setup(g => g.ValidarAsync(It.IsAny<string?>(), It.IsAny<string?>()))
                          .ReturnsAsync((string? idToken, string? accessToken) =>
                          {
                              if (accessToken == "valid-google-token" || idToken == "valid-google-id-token")
                              {
                                  return new GoogleUserInfo(
                                      Email: "google.integration@rever.com",
                                      EmailVerified: true,
                                      Nombre: "Usuario Google",
                                      FotoUrl: "https://lh3.googleusercontent.com/test-avatar",
                                      Subject: "google-sub-123");
                              }
                              return null;
                          });

                services.AddSingleton(mockGoogle.Object);
            });
        }

        public static string GenerarTokenJwt(int idUsuario = 1, string rol = "1", string correo = "test@rever.com")
        {
            var keyBytes = Encoding.UTF8.GetBytes(TestJwtKey);
            var secretKey = new SymmetricSecurityKey(keyBytes);
            var signingCredentials = new SigningCredentials(secretKey, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, idUsuario.ToString()),
                new Claim(ClaimTypes.Name, correo),
                new Claim(ClaimTypes.Role, rol),
                new Claim("nombre", "Usuario Test")
            };

            var tokenOptions = new JwtSecurityToken(
                issuer: TestIssuer,
                audience: TestAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: signingCredentials
            );

            return new JwtSecurityTokenHandler().WriteToken(tokenOptions);
        }

        public HttpClient CrearClienteAutenticado(int idUsuario = 1, string rol = "1", string correo = "test@rever.com")
        {
            var client = CreateClient();
            var token = GenerarTokenJwt(idUsuario, rol, correo);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        public async Task EjecutarEnContextoAsync(Func<DatabaseService, Task> accion)
        {
            using var scope = Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<DatabaseService>();
            await accion(context);
        }
    }
}
