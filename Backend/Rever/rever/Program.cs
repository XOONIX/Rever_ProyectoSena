using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using rever;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Rever API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingresa el token JWT con el formato: Bearer {tu_token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Registrar DbContext + Repositorios
builder.Services.AddExternal(builder.Configuration);

// Registrar autenticación JWT
var jwt_settings = builder.Configuration.GetSection("Jwt");
var jwt_key = jwt_settings["Key"];
if (string.IsNullOrWhiteSpace(jwt_key) || Encoding.UTF8.GetByteCount(jwt_key) < 32)
{
    throw new InvalidOperationException("Falta configurar 'Jwt:Key' (mínimo 32 bytes). Usa User Secrets en local o la variable 'Jwt__Key' en Azure.");
}
var key = Encoding.UTF8.GetBytes(jwt_key);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt_settings["Issuer"],
            ValidAudience = jwt_settings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });

builder.Services.AddAuthorization();

var allowed_origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                      ?? ["http://localhost:5500", "http://127.0.0.1:5500"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontend", policy =>
    {
        policy.WithOrigins(allowed_origins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseForwardedHeaders();

app.UseCors("PermitirFrontend");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (Environment.GetEnvironmentVariable("CODESPACES") != "true")
{
    app.UseHttpsRedirection();
}

var frontend_path = new[]
{
    Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "..", "Frontend")),
    Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "Frontend"))
}.FirstOrDefault(Directory.Exists);

if (frontend_path is not null)
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(frontend_path)
    });

    app.MapGet("/", () => Results.Redirect("/html/index.html"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
