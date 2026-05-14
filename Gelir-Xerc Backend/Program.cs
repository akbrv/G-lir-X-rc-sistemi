using Gelir_Xerc_Backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// 1. DİQQƏT: Telefonun API-ni görə bilməsi üçün bütün şəbəkələrdən (0.0.0.0) gələn HTTP sorğularını dinləyirik.
builder.WebHost.UseUrls("http://0.0.0.0:7143");

// 2. CORS Ayarı
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// 3. Verilənlər bazası bağlantısı
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 4. JWT Authentication — Hardcoded default açar silindi, açar konfiqurasiyadan oxunmalıdır
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("XƏTA: 'Jwt:Key' konfiqurasiyada tapılmadı! appsettings.json-a əlavə edin.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "GelirXercApp",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "GelirXercUsers",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 5. DİQQƏT: Https yönləndirməsini bağladıq ki, telefonda "SSL xətası" çıxmasın.
// app.UseHttpsRedirection(); 

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();