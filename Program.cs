using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using PetMatchApi.Dtos;
using PetMatchApi.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// --- Scalar / OpenAPI ---
// AddDocumentTransformer agrega el botón de "Authorize" con Bearer en Scalar.
// Ya está resuelto, no necesitan tocar esto.
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<PetMatchApi.Services.BearerSecuritySchemeTransformer>();
});

// --- Autenticación JWT ---
// Esto ya está configurado. El token que genera JwtService.GenerarToken()
// se valida automáticamente en cualquier endpoint que tenga RequireAuthorization().
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Falta Jwt:Key en appsettings.json");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// --- Servicios propios (ya registrados, no hay que tocar esto) ---
builder.Services.AddSingleton<FirestoreService>();
builder.Services.AddSingleton<JwtService>();

var app = builder.Build();

// --- Scalar UI ---
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();

// POST /api/auth/register
app.MapPost("/api/auth/register", async (RegistroDto dto, FirestoreService firestore) =>
{
    var usuarios = firestore.Db.Collection("usuarios");

 
    var existe = await usuarios.WhereEqualTo("Email", dto.Email).GetSnapshotAsync();
    if (existe.Count > 0)
    {
        return Results.Conflict();
    }

    
    string hash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
    var datos = new Dictionary<string, object>
    {
        { "Nombre", dto.Nombre },
        { "Email", dto.Email },
        { "Password", hash },
        { "Telefono", dto.Telefono },
        { "Ciudad", dto.Ciudad },
        { "TipoUsuario", dto.TipoUsuario }
    };
    var doc = await usuarios.AddAsync(datos);
  
    return Results.Created("/api/auth/register", new { id = doc.Id });
});

// POST /api/auth/login
app.MapPost("/api/auth/login", async (LoginDto dto, FirestoreService firestore, JwtService jwt) =>
{

    var query = await firestore.Db.Collection("usuarios").WhereEqualTo("Email", dto.Email).GetSnapshotAsync();
    if (query.Count == 0)
    {
        return Results.Unauthorized();
    }

    var usuario = query.Documents[0];

   
    if (!BCrypt.Net.BCrypt.Verify(dto.Password, usuario.GetValue<string>("Password")))
    {
        return Results.Unauthorized();
    }

    
    if (dto.TipoUsuario != usuario.GetValue<string>("TipoUsuario"))
    {
        return Results.Json(new { mensaje = "El tipo de usuario no coincide" }, statusCode: 403);
    }


    string token = jwt.GenerarToken(usuario.Id, dto.Email);
    return Results.Ok(new { token = token });
});

app.Run();