using BCrypt.Net;
using Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using rever.Dtos;
using rever.Models;
using rever.Repositories.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Google.Apis.Auth;


namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly IUsuarioRepository _usuario_repository;
        private readonly IEmailService _email_service;
        private readonly ILogger<AuthController>? _logger;
        private readonly IGoogleTokenValidator? _google_token_validator;

        public AuthController(
            IConfiguration configuration,
            IUsuarioRepository usuario_repository,
            IEmailService email_service,
            ILogger<AuthController>? logger = null,
            IGoogleTokenValidator? google_token_validator = null)
        {
            _configuration = configuration;
            _usuario_repository = usuario_repository;
            _email_service = email_service;
            _logger = logger;
            _google_token_validator = google_token_validator;
        }

        private static bool es_url_local(string url) =>
            url.Contains("://localhost", StringComparison.OrdinalIgnoreCase) ||
            url.Contains("://127.0.0.1", StringComparison.OrdinalIgnoreCase);

        private string obtener_base_url_backend()
        {
            var app_origin = Request.Headers["X-App-Origin"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(app_origin) && !app_origin.Contains(":5500") && !es_url_local(app_origin))
            {
                return app_origin.TrimEnd('/');
            }

            var codespace_name = Environment.GetEnvironmentVariable("CODESPACE_NAME");
            if (!string.IsNullOrWhiteSpace(codespace_name))
            {
                var domain = Environment.GetEnvironmentVariable("GITHUB_CODESPACES_PORT_FORWARDING_DOMAIN") ?? "app.github.dev";
                return $"https://{codespace_name}-7015.{domain}";
            }

            var origin = Request.Headers.Origin.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(origin) && !origin.Contains(":5500") && !es_url_local(origin))
            {
                return origin.TrimEnd('/');
            }

            var referer = Request.Headers.Referer.FirstOrDefault();
            if (Uri.TryCreate(referer, UriKind.Absolute, out var referer_uri))
            {
                var referer_base = referer_uri.GetLeftPart(UriPartial.Authority);
                if (!referer_base.Contains(":5500") && !es_url_local(referer_base))
                {
                    return referer_base.TrimEnd('/');
                }
            }

            var forwarded_host = Request.Headers["X-Forwarded-Host"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(forwarded_host) && !forwarded_host.StartsWith("localhost", StringComparison.OrdinalIgnoreCase))
            {
                var forwarded_proto = Request.Headers["X-Forwarded-Proto"].FirstOrDefault() ?? "https";
                return $"{forwarded_proto}://{forwarded_host}";
            }

            if (!string.IsNullOrWhiteSpace(app_origin) && !app_origin.Contains(":5500"))
            {
                return app_origin.TrimEnd('/');
            }

            return $"{Request.Scheme}://{Request.Host}";
        }

        private string obtener_base_url_frontend()
        {
            var app_origin = Request.Headers["X-App-Origin"].FirstOrDefault()
                             ?? Request.Headers.Origin.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(app_origin) && app_origin.Contains(":5500"))
            {
                return $"{app_origin.TrimEnd('/')}/Frontend/html";
            }

            return $"{obtener_base_url_backend()}/html";
        }

        private object generar_respuesta_jwt(Usuario usuario)
        {
            var id_rol = (usuario.Rol?.IdRol ?? usuario.IdRol).ToString();
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
                new Claim(ClaimTypes.Name, usuario.Correo),
                new Claim(ClaimTypes.Role, id_rol),
                new Claim("nombre", usuario.Nombre),
            };

            var key_bytes = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured."));
            var secret_key = new SymmetricSecurityKey(key_bytes);
            var signing_credentials = new SigningCredentials(secret_key, SecurityAlgorithms.HmacSha256);

            var token_options = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["Jwt:DurationInMinutes"] ?? "60")),
                signingCredentials: signing_credentials
            );

            var token_string = new JwtSecurityTokenHandler().WriteToken(token_options);

            return new
            {
                Token = token_string,
                Expiration = token_options.ValidTo,
                FotoPerfilUrl = usuario.FotoPerfilUrl,
            };
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] Login login)
        {
            if (login == null || string.IsNullOrWhiteSpace(login.Correo) || string.IsNullOrWhiteSpace(login.Contraseña))
            {
                return BadRequest("Ingresa tu correo electrónico y contraseña.");
            }

            var correo = login.Correo.Trim();
            var usuario = await _usuario_repository.GetByEmailWithRolAsync(correo);
            if (usuario == null)
            {
                return Unauthorized("El correo ingresado no está registrado. Verifica el correo o crea una cuenta nueva.");
            }

            if (!usuario.Confirmado)
            {
                return Unauthorized("Debes confirmar tu cuenta desde el correo que te enviamos antes de iniciar sesión.");
            }

            if (!usuario.Activo)
            {
                return Unauthorized("Tu cuenta se encuentra desactivada. Contacta al administrador.");
            }

            bool password_valida = BCrypt.Net.BCrypt.Verify(login.Contraseña, usuario.Contraseña);
            if (!password_valida)
            {
                return Unauthorized("Contraseña incorrecta. Verifica tus datos o recupera tu acceso.");
            }

            return Ok(generar_respuesta_jwt(usuario));
        }

        [HttpGet("GoogleConfig")]
        public IActionResult GoogleConfig()
        {
            var client_id = _google_token_validator?.ObtenerClientId()
                            ?? (_configuration["Google:ClientId"] ?? Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID") ?? string.Empty).Trim();

            return Ok(new
            {
                clientId = client_id,
                habilitado = !string.IsNullOrWhiteSpace(client_id)
            });
        }

        [HttpPost("Google")]
        public async Task<IActionResult> Google([FromBody] GoogleAuthDto dto)
        {
            if (dto == null || (string.IsNullOrWhiteSpace(dto.IdToken) && string.IsNullOrWhiteSpace(dto.AccessToken)))
            {
                return BadRequest("No se recibió la credencial de Google.");
            }

            if (dto.IdRol.HasValue && dto.IdRol.Value != 2 && dto.IdRol.Value != 3)
            {
                return BadRequest("Solo se permite el registro con rol de Comprador o Vendedor.");
            }

            if (_google_token_validator == null)
            {
                return StatusCode(503, "El acceso con Google no está configurado en el servidor.");
            }

            GoogleUserInfo? info;
            try
            {
                info = await _google_token_validator.ValidarAsync(dto.IdToken, dto.AccessToken);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(503, ex.Message);
            }

            if (info == null || string.IsNullOrWhiteSpace(info.Email) || !info.EmailVerified)
            {
                return Unauthorized("No se pudo verificar tu cuenta de Google. Intenta nuevamente.");
            }

            var correo = info.Email.Trim();
            var usuario = await _usuario_repository.GetByEmailWithRolAsync(correo);

            if (usuario == null)
            {
                var nombre_crudo = string.IsNullOrWhiteSpace(info.Nombre) ? correo.Split('@')[0] : info.Nombre.Trim();
                var nombre = nombre_crudo.Length > 100 ? nombre_crudo[..100] : nombre_crudo;
                var telefono_crudo = string.IsNullOrWhiteSpace(dto.Telefono) ? "Pendiente" : dto.Telefono.Trim();
                var telefono = telefono_crudo.Length > 20 ? telefono_crudo[..20] : telefono_crudo;
                var foto_url = !string.IsNullOrWhiteSpace(info.FotoUrl) && info.FotoUrl.Length <= 500
                    ? info.FotoUrl
                    : null;

                var nuevo_usuario = new Usuario
                {
                    Nombre = nombre,
                    Correo = correo,
                    Contraseña = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N") + "Aa1*"),
                    Telefono = telefono,
                    IdRol = dto.IdRol ?? 3,
                    Confirmado = true,
                    Activo = true,
                    FotoPerfilUrl = foto_url
                };

                var guardado = await _usuario_repository.PostUsuario(nuevo_usuario);
                if (!guardado)
                {
                    return StatusCode(500, "Error interno al crear el usuario con Google.");
                }

                usuario = await _usuario_repository.GetByEmailWithRolAsync(correo) ?? nuevo_usuario;
            }
            else
            {
                if (!usuario.Activo)
                {
                    return Unauthorized("Tu cuenta se encuentra desactivada. Contacta al administrador.");
                }

                bool requiere_actualizacion = false;
                if (!usuario.Confirmado)
                {
                    usuario.Confirmado = true;
                    usuario.TokenConfirmacion = null;
                    requiere_actualizacion = true;
                }

                if (string.IsNullOrWhiteSpace(usuario.FotoPerfilUrl) &&
                    !string.IsNullOrWhiteSpace(info.FotoUrl) &&
                    info.FotoUrl.Length <= 500)
                {
                    usuario.FotoPerfilUrl = info.FotoUrl;
                    requiere_actualizacion = true;
                }

                if (requiere_actualizacion)
                {
                    await _usuario_repository.PutUsuario(usuario);
                }
            }

            return Ok(generar_respuesta_jwt(usuario));
        }

        [HttpPost("Register")]
        public async Task<IActionResult> Register([FromBody] Usuario nuevo_usuario)
        {
            if (nuevo_usuario == null || string.IsNullOrWhiteSpace(nuevo_usuario.Correo) || string.IsNullOrWhiteSpace(nuevo_usuario.Contraseña))
            {
                return BadRequest("Datos de usuario inválidos.");
            }

            nuevo_usuario.Correo = nuevo_usuario.Correo.Trim();
            var existente = await _usuario_repository.GetByEmailWithRolAsync(nuevo_usuario.Correo);
            if (existente != null && !existente.Confirmado)
            {
                return BadRequest("Este correo ya se encuentra registrado, pero aún no ha sido validado. Revisa tu bandeja de entrada o spam para confirmar tu cuenta.");
            }

            if (existente != null)
            {
                return BadRequest("El correo ya se encuentra registrado.");
            }

            // Solo se permite auto-registrar comprador (2) o vendedor (3); rol 1 (admin) solo lo crea otro admin
            bool es_administrador = User.EsAdministrador();
            if (!es_administrador && (nuevo_usuario.IdRol != 2 && nuevo_usuario.IdRol != 3))
            {
                return BadRequest("Solo se permite la creación de usuarios con rol 2 o 3.");
            }

            string confirmation_token = Guid.NewGuid().ToString();

            nuevo_usuario.Contraseña = BCrypt.Net.BCrypt.HashPassword(nuevo_usuario.Contraseña);
            nuevo_usuario.Confirmado = false;
            nuevo_usuario.TokenConfirmacion = confirmation_token;
            nuevo_usuario.TokenExpiracion = DateTime.UtcNow.AddMinutes(15);

            var guardado = await _usuario_repository.PostUsuario(nuevo_usuario);
            if (!guardado)
            {
                return StatusCode(500, "Error interno al crear el usuario.");
            }

            var base_url_backend = obtener_base_url_backend();
            _logger?.LogInformation("Generando enlace de confirmacion con base URL: {BaseUrl}", base_url_backend);
            string confirmation_link = $"{base_url_backend}/api/Auth/ConfirmEmail?email={Uri.EscapeDataString(nuevo_usuario.Correo)}&token={Uri.EscapeDataString(confirmation_token)}";

            string email_body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px;'>
                    <h2>¡Bienvenido a Rever!</h2>
                    <p>Hola <b>{nuevo_usuario.Nombre}</b>, gracias por registrarte.</p>
                    <p>Por favor confirma tu cuenta haciendo clic en el siguiente botón:</p>
                    <a href='{confirmation_link}' style='display: inline-block; padding: 10px 20px; background-color: #007bff; color: white; text-decoration: none; border-radius: 5px; font-weight: bold;'>Confirmar mi Cuenta</a>
                    <br/><br/>
                    <p><small>Si no creaste esta cuenta, puedes ignorar este mensaje.</small></p>
                </div>
            ";

            try
            {
                await _email_service.SendEmailAsync(nuevo_usuario.Correo, "Confirma tu cuenta de Rever", email_body);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error al enviar correo de confirmación a {Correo}", nuevo_usuario.Correo);
                return StatusCode(500, "Tu cuenta fue registrada, pero no se pudo enviar el correo de confirmación. Intenta más tarde o contacta soporte.");
            }

            return Ok(new { message = "Registro exitoso. Revisa tu correo para activar la cuenta." });
        }

        [HttpGet("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmail([FromQuery] string email, [FromQuery] string token)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                return Redirect("/html/login.html?error=invalid_token");
            }

            var usuario = await _usuario_repository.GetByEmailWithRolAsync(email.Trim());

            if (usuario == null)
            {
                return Redirect("/html/login.html?error=invalid_token");
            }

            if (usuario.Confirmado)
            {
                return Redirect("/html/login.html?already_confirmed=true");
            }

            if (usuario.TokenConfirmacion != token)
            {
                return Redirect("/html/login.html?error=invalid_token");
            }

            if (usuario.TokenExpiracion.HasValue && usuario.TokenExpiracion.Value < DateTime.UtcNow)
            {
                usuario.TokenConfirmacion = null;
                usuario.TokenExpiracion = null;
                await _usuario_repository.PutUsuario(usuario);
                return Redirect("/html/login.html?error=expired_token");
            }

            usuario.Confirmado = true;
            usuario.TokenConfirmacion = null;
            usuario.TokenExpiracion = null;
            await _usuario_repository.PutUsuario(usuario);

            return Redirect("/html/login.html?confirmed=true");
        }

        public class GoogleLoginRequest
{
    public string Credential { get; set; } = string.Empty;
    public int? IdRol { get; set; } // Opcional: si no llega, por defecto usará 2
}

[HttpPost("google")]
public async Task<IActionResult> LoginConGoogle([FromBody] GoogleLoginRequest request)
{
    if (request == null || string.IsNullOrWhiteSpace(request.Credential))
        return BadRequest("Token de Google requerido.");

    GoogleJsonWebSignature.Payload payload;
    try
    {
        var client_id_google = _configuration["Google:ClientId"];
        var settings = new GoogleJsonWebSignature.ValidationSettings
        {
            Audience = new[] { client_id_google }
        };

        payload = await GoogleJsonWebSignature.ValidateAsync(request.Credential, settings);
    }
    catch (InvalidJwtException)
    {
        return Unauthorized("El token de Google no es válido.");
    }

    if (string.IsNullOrWhiteSpace(payload.Email))
        return BadRequest("La cuenta de Google no proporcionó un correo electrónico.");

    var correo = payload.Email.Trim();
    var usuario = await _usuario_repository.GetByEmailWithRolAsync(correo);

    if (usuario == null)
    {
        int rol_asignado = (request.IdRol == 2 || request.IdRol == 3) ? request.IdRol.Value : 2;
        string clave_aleatoria = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");

        var nuevo_usuario = new Usuario
        {
            Nombre = !string.IsNullOrWhiteSpace(payload.Name) ? payload.Name : correo.Split('@')[0],
            Correo = correo,
            Telefono = string.Empty,
            Contraseña = BCrypt.Net.BCrypt.HashPassword(clave_aleatoria),
            IdRol = rol_asignado,
            Confirmado = true,
            Activo = true,
            FotoPerfilUrl = payload.Picture
        };

        var guardado = await _usuario_repository.PostUsuario(nuevo_usuario);
        if (!guardado)
            return StatusCode(500, "Error interno al registrar el usuario de Google.");

        // Volvemos a consultar con rol para asegurar que usuario.Rol venga poblado igual que en Login
        usuario = await _usuario_repository.GetByEmailWithRolAsync(correo);
        if (usuario == null)
            return StatusCode(500, "No se pudo cargar el usuario recién creado.");
    }

    if (!usuario.Confirmado)
        return Unauthorized("Debes confirmar tu cuenta desde el correo que te enviamos antes de iniciar sesión.");

    if (!usuario.Activo)
        return Unauthorized("Tu cuenta se encuentra desactivada. Contacta al administrador.");

    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
        new Claim(ClaimTypes.Name, usuario.Correo),
        new Claim(ClaimTypes.Role, usuario.Rol?.IdRol.ToString() ?? usuario.IdRol.ToString()),
        new Claim("nombre", usuario.Nombre ?? payload.Name ?? correo)
    };

    var key_bytes = System.Text.Encoding.UTF8.GetBytes(
        _configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured."));
    var secret_key = new SymmetricSecurityKey(key_bytes);
    var signing_credentials = new SigningCredentials(secret_key, SecurityAlgorithms.HmacSha256);

    var token_options = new JwtSecurityToken(
        issuer: _configuration["Jwt:Issuer"],
        audience: _configuration["Jwt:Audience"],
        claims: claims,
        expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["Jwt:DurationInMinutes"] ?? "60")),
        signingCredentials: signing_credentials
    );

    var token_string = new JwtSecurityTokenHandler().WriteToken(token_options);

    return Ok(new
    {
        Token = token_string,
        Expiration = token_options.ValidTo,
        FotoPerfilUrl = usuario.FotoPerfilUrl ?? payload.Picture
    });
}

        [HttpPost("ForgotPassword")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Correo))
            {
                return BadRequest("El correo es obligatorio.");
            }

            var correo = dto.Correo.Trim();
            var usuario = await _usuario_repository.GetByEmailWithRolAsync(correo);
            if (usuario == null)
            {
                return NotFound("El correo ingresado no está registrado.");
            }

            if (!usuario.Confirmado)
            {
                return BadRequest("Tu cuenta aún no ha sido activada. Por favor, revisa tu correo y confirma tu cuenta antes de solicitar un cambio de contraseña.");
            }

            string reset_token = Guid.NewGuid().ToString();
            usuario.TokenConfirmacion = reset_token;
            usuario.TokenRecuperacion = reset_token;
            usuario.TokenExpiracion = DateTime.UtcNow.AddMinutes(15);

            var actualizado = await _usuario_repository.PutUsuario(usuario);
            if (!actualizado)
            {
                return StatusCode(500, "Error interno al procesar la solicitud.");
            }

            var base_url_frontend = obtener_base_url_frontend();
            _logger?.LogInformation("Generando enlace de recuperacion con base URL: {BaseUrl}", base_url_frontend);
            string reset_link = $"{base_url_frontend}/login.html?reset=true&email={Uri.EscapeDataString(usuario.Correo)}&token={Uri.EscapeDataString(reset_token)}";

            string email_body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px;'>
                    <h2>Recuperación de Contraseña - Rever</h2>
                    <p>Hola <b>{usuario.Nombre}</b>, recibimos una solicitud para restablecer tu contraseña.</p>
                    <p>Haz clic en el siguiente botón para crear una nueva contraseña:</p>
                    <a href='{reset_link}' style='display: inline-block; padding: 10px 20px; background-color: #007bff; color: white; text-decoration: none; border-radius: 5px; font-weight: bold;'>Restablecer mi Contraseña</a>
                    <br/><br/>
                    <p><small>Si no solicitaste este cambio, puedes ignorar este mensaje.</small></p>
                </div>
            ";

            try
            {
                await _email_service.SendEmailAsync(usuario.Correo, "Recuperación de contraseña - Rever", email_body);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error al enviar correo de recuperación a {Correo}", usuario.Correo);
                return StatusCode(500, "No se pudo enviar el correo de recuperación en este momento. Intenta nuevamente más tarde.");
            }

            return Ok(new { message = "Hemos enviado un enlace de recuperación a tu correo." });
        }

        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Correo) || string.IsNullOrWhiteSpace(dto.Token) || string.IsNullOrWhiteSpace(dto.NuevaContraseña))
            {
                return BadRequest("Datos de recuperación inválidos.");
            }

            var correo = dto.Correo.Trim();
            var usuario = await _usuario_repository.GetByEmailWithRolAsync(correo);
            if (usuario == null)
            {
                return NotFound("El correo ingresado no está registrado.");
            }

            if (!usuario.Confirmado)
            {
                return BadRequest("Tu cuenta aún no ha sido activada. Por favor, confirma tu correo antes de cambiar la contraseña.");
            }

            var token_esperado = !string.IsNullOrEmpty(usuario.TokenRecuperacion)
                ? usuario.TokenRecuperacion
                : usuario.TokenConfirmacion;

            if (string.IsNullOrEmpty(token_esperado) || token_esperado != dto.Token)
            {
                return BadRequest("El enlace de recuperación no es válido o ya fue utilizado.");
            }

            if (usuario.TokenExpiracion.HasValue && usuario.TokenExpiracion.Value < DateTime.UtcNow)
            {
                usuario.TokenConfirmacion = null;
                usuario.TokenRecuperacion = null;
                usuario.TokenExpiracion = null;
                await _usuario_repository.PutUsuario(usuario);
                return BadRequest("El enlace de recuperación ha expirado. Solicita uno nuevo.");
            }

            usuario.Contraseña = BCrypt.Net.BCrypt.HashPassword(dto.NuevaContraseña);
            usuario.TokenConfirmacion = null;
            usuario.TokenRecuperacion = null;
            usuario.TokenExpiracion = null;

            var actualizado = await _usuario_repository.PutUsuario(usuario);
            if (!actualizado)
            {
                return StatusCode(500, "Error interno al actualizar la contraseña.");
            }

            return Ok(new { message = "Contraseña restablecida con éxito. Ya puedes iniciar sesión." });
        }
    }
}