using Extensions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using rever.Controllers;
using rever.Dtos;
using rever.Models;
using rever.Repositories.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Xunit;

namespace rever.Tests.Controllers
{
    public class AuthControllerTest
    {
        private readonly Mock<IConfiguration> _configurationMock;
        private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock;
        private readonly Mock<IEmailService> _emailServiceMock;
        private readonly AuthController _sut; // System Under Test

        public AuthControllerTest()
        {
            _configurationMock = new Mock<IConfiguration>();
            _usuarioRepositoryMock = new Mock<IUsuarioRepository>();
            _emailServiceMock = new Mock<IEmailService>();

            // Configurar claves JWT necesarias
            _configurationMock.Setup(c => c["Jwt:Key"]).Returns("SuperSecretKeyConMasDe32CaracteresLongitud123!");
            _configurationMock.Setup(c => c["Jwt:Issuer"]).Returns("ReverApi");
            _configurationMock.Setup(c => c["Jwt:Audience"]).Returns("ReverApp");
            _configurationMock.Setup(c => c["Jwt:DurationInMinutes"]).Returns("60");

            _sut = new AuthController(
                _configurationMock.Object,
                _usuarioRepositoryMock.Object,
                _emailServiceMock.Object
            );

            // Simular el contexto HTTP para Request.Scheme y Request.Host
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Scheme = "http";
            httpContext.Request.Host = new HostString("localhost", 5000);
            _sut.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
        }

        #region Pruebas de Login

        [Fact]
        public async Task Login_LoginInvalidoONulo_RetornaBadRequest()
        {
            // Act
            var result = await _sut.Login(null!);

            // Assert
            var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequest.Value.Should().Be("Ingresa tu correo electrónico y contraseña.");
        }

        [Fact]
        public async Task Login_UsuarioNoExiste_RetornaUnauthorized()
        {
            // Arrange
            var loginDto = new Login { Correo = "noexiste@test.com", Contraseña = "Password123" };
            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(loginDto.Correo))
                .ReturnsAsync((Usuario?)null);

            // Act
            var result = await _sut.Login(loginDto);

            // Assert
            var unauthorized = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
            unauthorized.Value.Should().Be("El correo ingresado no está registrado. Verifica el correo o crea una cuenta nueva.");
        }

        [Fact]
        public async Task Login_ContrasenaIncorrecta_RetornaUnauthorized()
        {
            // Arrange
            var passwordEncriptada = BCrypt.Net.BCrypt.HashPassword("Password123");
            var usuarioDb = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Usuario Test",
                Telefono = "3001234567",
                Correo = "test@test.com",
                Contraseña = passwordEncriptada,
                Confirmado = true,
                IdRol = 2
            };

            var loginDto = new Login { Correo = "test@test.com", Contraseña = "Incorrecta123" };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(loginDto.Correo))
                .ReturnsAsync(usuarioDb);

            // Act
            var result = await _sut.Login(loginDto);

            // Assert
            var unauthorized = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
            unauthorized.Value.Should().Be("Contraseña incorrecta. Verifica tus datos o recupera tu acceso.");
        }

        [Fact]
        public async Task Login_UsuarioNoConfirmadoConContrasenaIncorrecta_RetornaMensajeDeConfirmacion()
        {
            // Arrange
            var passwordEncriptada = BCrypt.Net.BCrypt.HashPassword("Password123");
            var usuarioDb = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Usuario Test",
                Telefono = "3001234567",
                Correo = "test@test.com",
                Contraseña = passwordEncriptada,
                Confirmado = false,
                IdRol = 2
            };

            var loginDto = new Login { Correo = "test@test.com", Contraseña = "OtraPassword" };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(loginDto.Correo))
                .ReturnsAsync(usuarioDb);

            // Act
            var result = await _sut.Login(loginDto);

            // Assert
            var unauthorized = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
            unauthorized.Value.Should().Be("Debes confirmar tu cuenta desde el correo que te enviamos antes de iniciar sesión.");
        }

        [Fact]
        public async Task Login_UsuarioNoConfirmado_RetornaUnauthorized()
        {
            // Arrange
            var passwordEncriptada = BCrypt.Net.BCrypt.HashPassword("Password123");
            var usuarioDb = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Usuario Test",
                Telefono = "3001234567",
                Correo = "test@test.com",
                Contraseña = passwordEncriptada,
                Confirmado = false,
                IdRol = 2
            };

            var loginDto = new Login { Correo = "test@test.com", Contraseña = "Password123" };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(loginDto.Correo))
                .ReturnsAsync(usuarioDb);

            // Act
            var result = await _sut.Login(loginDto);

            // Assert
            var unauthorized = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
            unauthorized.Value.Should().Be("Debes confirmar tu cuenta desde el correo que te enviamos antes de iniciar sesión.");
        }

        [Fact]
        public async Task Login_CredencialesValidasYConfirmado_RetornaOkConToken()
        {
            // Arrange
            var passwordEncriptada = BCrypt.Net.BCrypt.HashPassword("Password123");
            var usuarioDb = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Usuario Test",
                Telefono = "3001234567",
                Correo = "test@test.com",
                Contraseña = passwordEncriptada,
                Confirmado = true,
                IdRol = 2,
                Rol = new Rol { IdRol = 2, Nombre = "Comprador" }
            };

            var loginDto = new Login { Correo = "test@test.com", Contraseña = "Password123" };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(loginDto.Correo))
                .ReturnsAsync(usuarioDb);

            // Act
            var result = await _sut.Login(loginDto);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().NotBeNull();
        }

        #endregion

        #region Pruebas de Register

        [Fact]
        public async Task Register_CorreoYaExiste_RetornaBadRequest()
        {
            // Arrange
            var nuevoUsuario = new Usuario
            {
                Nombre = "Test",
                Telefono = "3001234567",
                Correo = "existente@test.com",
                Contraseña = "123",
                IdRol = 2
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(nuevoUsuario.Correo))
                .ReturnsAsync(new Usuario
                {
                    IdUsuario = 1,
                    Nombre = "Existente",
                    Telefono = "3001234567",
                    Correo = "existente@test.com",
                    Contraseña = "123",
                    Confirmado = true,
                    IdRol = 2
                });

            // Act
            var result = await _sut.Register(nuevoUsuario);

            // Assert
            var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequest.Value.Should().Be("El correo ya se encuentra registrado.");
        }

        [Fact]
        public async Task Register_CorreoYaExisteNoConfirmado_RetornaBadRequest()
        {
            // Arrange
            var nuevoUsuario = new Usuario
            {
                Nombre = "Test",
                Telefono = "3001234567",
                Correo = "pendiente@test.com",
                Contraseña = "Password123",
                IdRol = 2
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(nuevoUsuario.Correo))
                .ReturnsAsync(new Usuario
                {
                    IdUsuario = 2,
                    Nombre = "Pendiente",
                    Telefono = "3001234567",
                    Correo = "pendiente@test.com",
                    Contraseña = "hash",
                    Confirmado = false,
                    IdRol = 2
                });

            // Act
            var result = await _sut.Register(nuevoUsuario);

            // Assert
            var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequest.Value.Should().Be("Este correo ya se encuentra registrado, pero aún no ha sido validado. Revisa tu bandeja de entrada o spam para confirmar tu cuenta.");
        }

        [Fact]
        public async Task Register_UsuarioValido_GuardaUsuarioYEnviaCorreo()
        {
            // Arrange
            var nuevoUsuario = new Usuario
            {
                Nombre = "Nuevo Usuario",
                Telefono = "3001234567",
                Correo = "nuevo@test.com",
                Contraseña = "Password123",
                IdRol = 2
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(nuevoUsuario.Correo))
                .ReturnsAsync((Usuario?)null);

            _usuarioRepositoryMock
                .Setup(r => r.PostUsuario(It.IsAny<Usuario>()))
                .ReturnsAsync(true);

            // Act
            var result = await _sut.Register(nuevoUsuario);

            // Assert
            result.Should().BeOfType<OkObjectResult>();

            // Verificar inserción y envío de email
            _usuarioRepositoryMock.Verify(r => r.PostUsuario(It.Is<Usuario>(u => u.Confirmado == false && u.TokenConfirmacion != null)), Times.Once);
            _emailServiceMock.Verify(e => e.SendEmailAsync(nuevoUsuario.Correo, "Confirma tu cuenta de Rever", It.IsAny<string>()), Times.Once);
        }

        #endregion

        #region Pruebas de ConfirmEmail

        [Fact]
        public async Task ConfirmEmail_TokenInvalido_RedirigeConError()
        {
            // Arrange
            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync("test@test.com"))
                .ReturnsAsync(new Usuario
                {
                    Nombre = "Test",
                    Telefono = "3001234567",
                    Correo = "test@test.com",
                    Contraseña = "123",
                    IdRol = 2,
                    TokenConfirmacion = "token_correcto"
                });

            // Act
            var result = await _sut.ConfirmEmail("test@test.com", "token_incorrecto");

            // Assert
            var redirect = result.Should().BeOfType<RedirectResult>().Subject;
            redirect.Url.Should().Contain("error=invalid_token");
        }

        [Fact]
        public async Task ConfirmEmail_UsuarioYaConfirmado_RedirigeAlreadyConfirmed()
        {
            // Arrange
            var usuario = new Usuario
            {
                Nombre = "Test",
                Telefono = "3001234567",
                Correo = "test@test.com",
                Contraseña = "123",
                IdRol = 2,
                TokenConfirmacion = null,
                Confirmado = true
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync("test@test.com"))
                .ReturnsAsync(usuario);

            // Act
            var result = await _sut.ConfirmEmail("test@test.com", "cualquier_token");

            // Assert
            _usuarioRepositoryMock.Verify(r => r.PutUsuario(It.IsAny<Usuario>()), Times.Never);

            var redirect = result.Should().BeOfType<RedirectResult>().Subject;
            redirect.Url.Should().Contain("already_confirmed=true");
        }

        [Fact]
        public async Task ConfirmEmail_TokenValido_ConfirmaUsuarioYRedirigeExitoso()
        {
            // Arrange
            var usuario = new Usuario
            {
                Nombre = "Test",
                Telefono = "3001234567",
                Correo = "test@test.com",
                Contraseña = "123",
                IdRol = 2,
                TokenConfirmacion = "valid_token",
                Confirmado = false
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync("test@test.com"))
                .ReturnsAsync(usuario);

            // Act
            var result = await _sut.ConfirmEmail("test@test.com", "valid_token");

            // Assert
            usuario.Confirmado.Should().BeTrue();
            usuario.TokenConfirmacion.Should().BeNull();

            _usuarioRepositoryMock.Verify(r => r.PutUsuario(usuario), Times.Once);

            var redirect = result.Should().BeOfType<RedirectResult>().Subject;
            redirect.Url.Should().Contain("confirmed=true");
        }

        #endregion

        #region Pruebas de ForgotPassword y ResetPassword

        [Fact]
        public async Task ForgotPassword_CorreoNoExiste_RetornaNotFoundSinEnviarCorreo()
        {
            // Arrange
            var dto = new ForgotPasswordDto { Correo = "noexiste@test.com" };
            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(dto.Correo))
                .ReturnsAsync((Usuario?)null);

            // Act
            var result = await _sut.ForgotPassword(dto);

            // Assert
            var notFound = result.Should().BeOfType<NotFoundObjectResult>().Subject;
            notFound.Value.Should().Be("El correo ingresado no está registrado.");
            _emailServiceMock.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task ForgotPassword_UsuarioNoConfirmado_RetornaBadRequestYNoEnviaCorreo()
        {
            // Arrange
            var dto = new ForgotPasswordDto { Correo = "pendiente@test.com" };
            var usuario = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Pendiente",
                Telefono = "3001234567",
                Correo = dto.Correo,
                Contraseña = "hash",
                IdRol = 2,
                Confirmado = false,
                TokenConfirmacion = "token_original"
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(dto.Correo))
                .ReturnsAsync(usuario);

            // Act
            var result = await _sut.ForgotPassword(dto);

            // Assert
            var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequest.Value.Should().Be("Tu cuenta aún no ha sido activada. Por favor, revisa tu correo y confirma tu cuenta antes de solicitar un cambio de contraseña.");
            usuario.TokenConfirmacion.Should().Be("token_original");
            _emailServiceMock.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task ForgotPassword_UsuarioConfirmado_GeneraTokenYEnviaCorreo()
        {
            // Arrange
            var dto = new ForgotPasswordDto { Correo = "activo@test.com" };
            var usuario = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Activo",
                Telefono = "3001234567",
                Correo = dto.Correo,
                Contraseña = "hash",
                IdRol = 2,
                Confirmado = true,
                TokenConfirmacion = null
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(dto.Correo))
                .ReturnsAsync(usuario);
            _usuarioRepositoryMock
                .Setup(r => r.PutUsuario(usuario))
                .ReturnsAsync(true);

            // Act
            var result = await _sut.ForgotPassword(dto);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
            usuario.TokenConfirmacion.Should().NotBeNullOrEmpty();
            _usuarioRepositoryMock.Verify(r => r.PutUsuario(usuario), Times.Once);
            _emailServiceMock.Verify(e => e.SendEmailAsync(dto.Correo, "Recuperación de contraseña - Rever", It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task ResetPassword_UsuarioNoConfirmado_RetornaBadRequest()
        {
            // Arrange
            var dto = new ResetPasswordDto
            {
                Correo = "pendiente@test.com",
                Token = "token_123",
                NuevaContraseña = "NuevaPassword123"
            };

            var usuario = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Pendiente",
                Telefono = "3001234567",
                Correo = dto.Correo,
                Contraseña = "hash",
                IdRol = 2,
                Confirmado = false,
                TokenConfirmacion = "token_123"
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(dto.Correo))
                .ReturnsAsync(usuario);

            // Act
            var result = await _sut.ResetPassword(dto);

            // Assert
            var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequest.Value.Should().Be("Tu cuenta aún no ha sido activada. Por favor, confirma tu correo antes de cambiar la contraseña.");
        }

        [Fact]
        public async Task ResetPassword_TokenInvalido_RetornaBadRequest()
        {
            // Arrange
            var dto = new ResetPasswordDto
            {
                Correo = "activo@test.com",
                Token = "token_incorrecto",
                NuevaContraseña = "NuevaPassword123"
            };

            var usuario = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Activo",
                Telefono = "3001234567",
                Correo = dto.Correo,
                Contraseña = "hash",
                IdRol = 2,
                Confirmado = true,
                TokenConfirmacion = "token_valido"
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(dto.Correo))
                .ReturnsAsync(usuario);

            // Act
            var result = await _sut.ResetPassword(dto);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
            _usuarioRepositoryMock.Verify(r => r.PutUsuario(It.IsAny<Usuario>()), Times.Never);
        }

        [Fact]
        public async Task ResetPassword_DatosValidos_ActualizaContrasenaYLimpiaToken()
        {
            // Arrange
            var dto = new ResetPasswordDto
            {
                Correo = "activo@test.com",
                Token = "token_valido",
                NuevaContraseña = "NuevaPassword123"
            };

            var usuario = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Activo",
                Telefono = "3001234567",
                Correo = dto.Correo,
                Contraseña = BCrypt.Net.BCrypt.HashPassword("ViejaPassword123"),
                IdRol = 2,
                Confirmado = true,
                TokenConfirmacion = "token_valido"
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(dto.Correo))
                .ReturnsAsync(usuario);
            _usuarioRepositoryMock
                .Setup(r => r.PutUsuario(usuario))
                .ReturnsAsync(true);

            // Act
            var result = await _sut.ResetPassword(dto);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
            usuario.TokenConfirmacion.Should().BeNull();
            BCrypt.Net.BCrypt.Verify("NuevaPassword123", usuario.Contraseña).Should().BeTrue();
            _usuarioRepositoryMock.Verify(r => r.PutUsuario(usuario), Times.Once);
        }

        [Fact]
        public async Task Register_NoAdminIntentaCrearAdmin_RetornaBadRequest()
        {
            var nuevoAdmin = new Usuario
            {
                Nombre = "No Permitido",
                Correo = "nopermitido@rever.com",
                Telefono = "3001234567",
                Contraseña = "Password123",
                IdRol = 1
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(nuevoAdmin.Correo))
                .ReturnsAsync((Usuario?)null);

            var result = await _sut.Register(nuevoAdmin);

            var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequest.Value.Should().Be("Solo se permite la creación de usuarios con rol 2 o 3.");
            _usuarioRepositoryMock.Verify(r => r.PostUsuario(It.IsAny<Usuario>()), Times.Never);
        }

        [Fact]
        public async Task Register_AdminAutenticadoCreaOtroAdmin_GuardaPendienteDeVerificacionYEnviaCorreo()
        {
            _sut.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "1"),
                new Claim(ClaimTypes.Name, "admin@rever.com")
            }, "TestAuth"));

            var nuevoAdmin = new Usuario
            {
                Nombre = "Nuevo Admin",
                Correo = "nuevo.admin@rever.com",
                Telefono = "3001234567",
                Contraseña = "Password123",
                IdRol = 1
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(nuevoAdmin.Correo))
                .ReturnsAsync((Usuario?)null);
            _usuarioRepositoryMock
                .Setup(r => r.PostUsuario(It.IsAny<Usuario>()))
                .ReturnsAsync(true);

            var result = await _sut.Register(nuevoAdmin);

            result.Should().BeOfType<OkObjectResult>();
            nuevoAdmin.IdRol.Should().Be(1);
            nuevoAdmin.Confirmado.Should().BeFalse();
            nuevoAdmin.TokenConfirmacion.Should().NotBeNullOrWhiteSpace();
            _usuarioRepositoryMock.Verify(r => r.PostUsuario(nuevoAdmin), Times.Once);
            _emailServiceMock.Verify(
                e => e.SendEmailAsync(nuevoAdmin.Correo, "Confirma tu cuenta de Rever", It.IsAny<string>()),
                Times.Once);
        }

        [Fact]
        public async Task Login_UsuarioInactivo_RetornaUnauthorized()
        {
            var usuario = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Inactivo",
                Telefono = "3001234567",
                Correo = "inactivo@rever.com",
                Contraseña = BCrypt.Net.BCrypt.HashPassword("Password123"),
                IdRol = 3,
                Confirmado = true,
                Activo = false
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(usuario.Correo))
                .ReturnsAsync(usuario);

            var result = await _sut.Login(new Login { Correo = usuario.Correo, Contraseña = "Password123" });

            var unauthorized = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
            unauthorized.Value.Should().Be("Tu cuenta se encuentra desactivada. Contacta al administrador.");
        }

        [Fact]
        public async Task ResetPassword_TokenExpirado_RetornaBadRequest()
        {
            var dto = new ResetPasswordDto
            {
                Correo = "activo@test.com",
                Token = "token_expirado",
                NuevaContraseña = "NuevaPassword123"
            };

            var usuario = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Activo",
                Telefono = "3001234567",
                Correo = dto.Correo,
                Contraseña = "hash",
                IdRol = 2,
                Confirmado = true,
                TokenRecuperacion = "token_expirado",
                TokenExpiracion = DateTime.UtcNow.AddMinutes(-5)
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync(dto.Correo))
                .ReturnsAsync(usuario);

            var result = await _sut.ResetPassword(dto);

            var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequest.Value.Should().Be("El enlace de recuperación ha expirado. Solicita uno nuevo.");
            usuario.TokenConfirmacion.Should().BeNull();
            usuario.TokenRecuperacion.Should().BeNull();
            usuario.TokenExpiracion.Should().BeNull();
            _usuarioRepositoryMock.Verify(r => r.PutUsuario(usuario), Times.Once);
        }

        [Fact]
        public async Task ConfirmEmail_TokenExpirado_LimpiaTokenYRedirigeConError()
        {
            var usuario = new Usuario
            {
                Nombre = "Test",
                Telefono = "3001234567",
                Correo = "expirado@test.com",
                Contraseña = "123",
                IdRol = 3,
                TokenConfirmacion = "tok_15m",
                TokenExpiracion = DateTime.UtcNow.AddMinutes(-1),
                Confirmado = false
            };

            _usuarioRepositoryMock
                .Setup(r => r.GetByEmailWithRolAsync("expirado@test.com"))
                .ReturnsAsync(usuario);

            var result = await _sut.ConfirmEmail("expirado@test.com", "tok_15m");

            var redirect = result.Should().BeOfType<RedirectResult>().Subject;
            redirect.Url.Should().Contain("error=expired_token");
            usuario.Confirmado.Should().BeFalse();
            usuario.TokenConfirmacion.Should().BeNull();
            usuario.TokenExpiracion.Should().BeNull();
            _usuarioRepositoryMock.Verify(r => r.PutUsuario(usuario), Times.Once);
        }

        [Fact]
        public async Task ForgotPassword_AsignaExpiracionDe15Minutos()
        {
            var dto = new ForgotPasswordDto { Correo = "activo15@test.com" };
            var usuario = new Usuario
            {
                IdUsuario = 1,
                Nombre = "Activo",
                Telefono = "3001234567",
                Correo = dto.Correo,
                Contraseña = "hash",
                IdRol = 2,
                Confirmado = true
            };

            _usuarioRepositoryMock.Setup(r => r.GetByEmailWithRolAsync(dto.Correo)).ReturnsAsync(usuario);
            _usuarioRepositoryMock.Setup(r => r.PutUsuario(usuario)).ReturnsAsync(true);

            var antes = DateTime.UtcNow;
            var result = await _sut.ForgotPassword(dto);

            result.Should().BeOfType<OkObjectResult>();
            usuario.TokenExpiracion.Should().NotBeNull();
            usuario.TokenExpiracion!.Value.Should().BeAfter(antes.AddMinutes(14));
            usuario.TokenExpiracion!.Value.Should().BeBefore(antes.AddMinutes(16));
        }

        #endregion

        #region Pruebas de Google Auth

        [Fact]
        public void GoogleConfig_ConClientIdConfigurado_RetornaHabilitadoTrue()
        {
            var googleMock = new Mock<IGoogleTokenValidator>();
            googleMock.Setup(g => g.ObtenerClientId()).Returns("client-123.apps.googleusercontent.com");
            var sut = new AuthController(_configurationMock.Object, _usuarioRepositoryMock.Object, _emailServiceMock.Object, google_token_validator: googleMock.Object);

            var result = sut.GoogleConfig();

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            ok.Value.Should().BeEquivalentTo(new { clientId = "client-123.apps.googleusercontent.com", habilitado = true });
        }

        [Fact]
        public async Task Google_SinCredencial_RetornaBadRequest()
        {
            var googleMock = new Mock<IGoogleTokenValidator>();
            var sut = new AuthController(_configurationMock.Object, _usuarioRepositoryMock.Object, _emailServiceMock.Object, google_token_validator: googleMock.Object);

            var result = await sut.Google(new GoogleAuthDto());

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task Google_RolAdministradorNoPermitido_RetornaBadRequest()
        {
            var googleMock = new Mock<IGoogleTokenValidator>();
            var sut = new AuthController(_configurationMock.Object, _usuarioRepositoryMock.Object, _emailServiceMock.Object, google_token_validator: googleMock.Object);

            var result = await sut.Google(new GoogleAuthDto { AccessToken = "tok", IdRol = 1 });

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task Google_UsuarioNuevo_CreaUsuarioConfirmadoYRetornaJwtConRolSolicitado()
        {
            var googleMock = new Mock<IGoogleTokenValidator>();
            googleMock.Setup(g => g.ValidarAsync(null, "tok-valido"))
                      .ReturnsAsync(new GoogleUserInfo("nuevo.google@test.com", true, "Nuevo Google", "https://foto.test/a.jpg", "sub-1"));

            Usuario? usuarioCreado = null;
            _usuarioRepositoryMock.SetupSequence(r => r.GetByEmailWithRolAsync("nuevo.google@test.com"))
                                  .ReturnsAsync((Usuario?)null)
                                  .ReturnsAsync(() => usuarioCreado);
            _usuarioRepositoryMock.Setup(r => r.PostUsuario(It.IsAny<Usuario>()))
                                  .Callback<Usuario>(u => { u.IdUsuario = 42; usuarioCreado = u; })
                                  .ReturnsAsync(true);

            var sut = new AuthController(_configurationMock.Object, _usuarioRepositoryMock.Object, _emailServiceMock.Object, google_token_validator: googleMock.Object);

            var result = await sut.Google(new GoogleAuthDto { AccessToken = "tok-valido", IdRol = 2 });

            result.Should().BeOfType<OkObjectResult>();
            usuarioCreado.Should().NotBeNull();
            usuarioCreado!.Confirmado.Should().BeTrue();
            usuarioCreado.Activo.Should().BeTrue();
            usuarioCreado.IdRol.Should().Be(2);
            usuarioCreado.FotoPerfilUrl.Should().Be("https://foto.test/a.jpg");
        }

        [Fact]
        public async Task Google_UsuarioInactivo_RetornaUnauthorized()
        {
            var googleMock = new Mock<IGoogleTokenValidator>();
            googleMock.Setup(g => g.ValidarAsync(null, "tok-valido"))
                      .ReturnsAsync(new GoogleUserInfo("inactivo.google@test.com", true, "Inactivo", null, "sub-2"));

            _usuarioRepositoryMock.Setup(r => r.GetByEmailWithRolAsync("inactivo.google@test.com"))
                                  .ReturnsAsync(new Usuario
                                  {
                                      IdUsuario = 10,
                                      Nombre = "Inactivo",
                                      Correo = "inactivo.google@test.com",
                                      Contraseña = "hash",
                                      Telefono = "3000000000",
                                      IdRol = 3,
                                      Confirmado = true,
                                      Activo = false
                                  });

            var sut = new AuthController(_configurationMock.Object, _usuarioRepositoryMock.Object, _emailServiceMock.Object, google_token_validator: googleMock.Object);

            var result = await sut.Google(new GoogleAuthDto { AccessToken = "tok-valido" });

            result.Should().BeOfType<UnauthorizedObjectResult>();
        }

        [Fact]
        public async Task Google_ConCredentialDeGis_ValidaIdTokenYRetornaJwt()
        {
            var googleMock = new Mock<IGoogleTokenValidator>();
            googleMock.Setup(g => g.ValidarAsync("gis-credential-jwt", null))
                      .ReturnsAsync(new GoogleUserInfo("gis.google@test.com", true, "GIS User", "https://foto.test/gis.jpg", "sub-gis"));

            Usuario? usuarioCreado = null;
            _usuarioRepositoryMock.SetupSequence(r => r.GetByEmailWithRolAsync("gis.google@test.com"))
                                  .ReturnsAsync((Usuario?)null)
                                  .ReturnsAsync(() => usuarioCreado);
            _usuarioRepositoryMock.Setup(r => r.PostUsuario(It.IsAny<Usuario>()))
                                  .Callback<Usuario>(u => { u.IdUsuario = 77; usuarioCreado = u; })
                                  .ReturnsAsync(true);

            var sut = new AuthController(_configurationMock.Object, _usuarioRepositoryMock.Object, _emailServiceMock.Object, google_token_validator: googleMock.Object);

            var result = await sut.Google(new GoogleAuthDto { Credential = "gis-credential-jwt" });

            result.Should().BeOfType<OkObjectResult>();
            usuarioCreado.Should().NotBeNull();
            usuarioCreado!.IdRol.Should().Be(3);
            usuarioCreado.Confirmado.Should().BeTrue();
        }

        #endregion
    }
}