using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;

namespace Extensions
{
    public sealed record GoogleUserInfo(
        string Email,
        bool EmailVerified,
        string Nombre,
        string? FotoUrl,
        string Subject);

    public interface IGoogleTokenValidator
    {
        string ObtenerClientId();
        Task<GoogleUserInfo?> ValidarAsync(string? id_token, string? access_token);
    }

    public class GoogleTokenValidator : IGoogleTokenValidator
    {
        private static readonly ConfigurationManager<OpenIdConnectConfiguration> _oidc_config_manager =
            new(
                "https://accounts.google.com/.well-known/openid-configuration",
                new OpenIdConnectConfigurationRetriever());

        private static readonly string[] _valid_issuers =
            ["https://accounts.google.com", "accounts.google.com"];

        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _http_client_factory;

        public GoogleTokenValidator(IConfiguration configuration, IHttpClientFactory http_client_factory)
        {
            _configuration = configuration;
            _http_client_factory = http_client_factory;
        }

        public string ObtenerClientId()
        {
            return (_configuration["Google:ClientId"]
                    ?? Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID")
                    ?? string.Empty).Trim();
        }

        public async Task<GoogleUserInfo?> ValidarAsync(string? id_token, string? access_token)
        {
            var client_id = ObtenerClientId();
            if (string.IsNullOrWhiteSpace(client_id))
            {
                throw new InvalidOperationException(
                    "El acceso con Google no está configurado en el servidor (falta Google:ClientId).");
            }

            if (!string.IsNullOrWhiteSpace(id_token))
            {
                return await ValidarIdTokenAsync(id_token.Trim(), client_id);
            }

            if (!string.IsNullOrWhiteSpace(access_token))
            {
                return await ValidarAccessTokenAsync(access_token.Trim(), client_id);
            }

            return null;
        }

        private static async Task<GoogleUserInfo?> ValidarIdTokenAsync(string id_token, string client_id)
        {
            try
            {
                var oidc_config = await _oidc_config_manager.GetConfigurationAsync(CancellationToken.None);
                var validation_parameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuers = _valid_issuers,
                    ValidateAudience = true,
                    ValidAudience = client_id,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKeys = oidc_config.SigningKeys
                };

                var handler = new JwtSecurityTokenHandler();
                var principal = handler.ValidateToken(id_token, validation_parameters, out _);

                var email = principal.FindFirstValue(ClaimTypes.Email)
                            ?? principal.FindFirstValue("email");
                var verified_raw = principal.FindFirstValue("email_verified");
                var email_verified = string.Equals(verified_raw, "true", StringComparison.OrdinalIgnoreCase);

                if (string.IsNullOrWhiteSpace(email) || !email_verified)
                {
                    return null;
                }

                var nombre = principal.FindFirstValue(ClaimTypes.Name)
                             ?? principal.FindFirstValue("name")
                             ?? email.Split('@')[0];
                var foto = principal.FindFirstValue("picture");
                var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                              ?? principal.FindFirstValue("sub")
                              ?? string.Empty;

                return new GoogleUserInfo(email, email_verified, nombre, foto, subject);
            }
            catch
            {
                return null;
            }
        }

        private async Task<GoogleUserInfo?> ValidarAccessTokenAsync(string access_token, string client_id)
        {
            try
            {
                var client = _http_client_factory.CreateClient();

                using var token_info_resp = await client.GetAsync(
                    $"https://oauth2.googleapis.com/tokeninfo?access_token={Uri.EscapeDataString(access_token)}");
                if (!token_info_resp.IsSuccessStatusCode)
                {
                    return null;
                }

                using (var token_info_stream = await token_info_resp.Content.ReadAsStreamAsync())
                using (var token_info_doc = await JsonDocument.ParseAsync(token_info_stream))
                {
                    var root = token_info_doc.RootElement;
                    var aud = ObtenerStringOpcional(root, "aud");
                    var azp = ObtenerStringOpcional(root, "azp");
                    if (!string.Equals(aud, client_id, StringComparison.Ordinal) &&
                        !string.Equals(azp, client_id, StringComparison.Ordinal))
                    {
                        return null;
                    }
                }

                using var user_info_req = new HttpRequestMessage(
                    HttpMethod.Get,
                    "https://openidconnect.googleapis.com/v1/userinfo");
                user_info_req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access_token);

                using var user_info_resp = await client.SendAsync(user_info_req);
                if (!user_info_resp.IsSuccessStatusCode)
                {
                    return null;
                }

                using var user_info_stream = await user_info_resp.Content.ReadAsStreamAsync();
                using var user_info_doc = await JsonDocument.ParseAsync(user_info_stream);
                var user_root = user_info_doc.RootElement;

                var email = ObtenerStringOpcional(user_root, "email");
                var email_verified = ObtenerBooleanOpcional(user_root, "email_verified");

                if (string.IsNullOrWhiteSpace(email) || !email_verified)
                {
                    return null;
                }

                var nombre = ObtenerStringOpcional(user_root, "name") ?? email.Split('@')[0];
                var foto = ObtenerStringOpcional(user_root, "picture");
                var subject = ObtenerStringOpcional(user_root, "sub") ?? string.Empty;

                return new GoogleUserInfo(email, email_verified, nombre, foto, subject);
            }
            catch
            {
                return null;
            }
        }

        private static string? ObtenerStringOpcional(JsonElement element, string property_name)
        {
            return element.TryGetProperty(property_name, out var prop) && prop.ValueKind == JsonValueKind.String
                ? prop.GetString()
                : null;
        }

        private static bool ObtenerBooleanOpcional(JsonElement element, string property_name)
        {
            if (!element.TryGetProperty(property_name, out var prop))
            {
                return false;
            }

            return prop.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.String => string.Equals(prop.GetString(), "true", StringComparison.OrdinalIgnoreCase),
                _ => false
            };
        }
    }
}
