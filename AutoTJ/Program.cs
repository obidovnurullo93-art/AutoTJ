using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AutoTJ.Data;
using AutoTJ.Entities;
using AutoTJ.Hubs;
using AutoTJ.Repositories;
using AutoTJ.Services;
using AutoTJ.Services.Cars;
using AutoTJ.Services.Contacts;
using AutoTJ.Services.Favorites;
using AutoTJ.Services.Messages;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<User, IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"]
    ?? throw new InvalidOperationException("Jwt:Key is not configured.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSection["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        // Браузерные транспорты SignalR (WebSocket/SSE) не могут выставить заголовок
        // Authorization, поэтому клиент передаёт тот же JWT через query-параметр
        // access_token — здесь забираем его оттуда только для запросов к хабу чата.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/chat"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<ICarRepository, CarRepository>();
builder.Services.AddScoped<ICarService, CarService>();
builder.Services.AddScoped<IFavoriteRepository, FavoriteRepository>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IContactMessageRepository, ContactMessageRepository>();
builder.Services.AddScoped<IContactService, ContactService>();
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Защита формы "Напишите нам" от спама: не более 3 обращений в минуту с одного IP.
    options.AddPolicy("contact", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            // В разработке фронтенд открывают по-разному: через Vite (5173),
            // Live Server (5500) или просто двойным кликом по файлу (Origin: null).
            // Разрешаем любой источник, чтобы это не зависело от способа запуска.
            policy.SetIsOriginAllowed(_ => true)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else
        {
            // Список разрешённых источников для продакшена задаётся конфигурацией
            // (Cors:AllowedOrigins в appsettings.json или переменной окружения
            // Cors__AllowedOrigins__0, __1, ...), а не зашит в код.
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "AutoTJ API", Version = "v1" });

    // JWT приходит как "Authorization: Bearer {token}" — кнопка "Authorize" в Swagger UI
    // подставляет его во все запросы, иначе защищённые [Authorize]-эндпоинты пришлось бы
    // тестировать через сторонний клиент.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Введите JWT-токен (без префикса \"Bearer \")"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "AutoTJ API v1");
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// wwwroot отсутствовал до первого запуска, поэтому WebRootFileProvider на старте
// хоста был инициализирован как NullFileProvider. Создаём папку для фото объявлений
// и пересобираем провайдер — иначе UseStaticFiles не отдаст то, что сюда загрузят.
var webRootPath = app.Environment.WebRootPath;
if (string.IsNullOrEmpty(webRootPath))
{
    webRootPath = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
}

Directory.CreateDirectory(Path.Combine(webRootPath, "uploads", "cars"));
Directory.CreateDirectory(Path.Combine(webRootPath, "uploads", "avatars"));
Directory.CreateDirectory(Path.Combine(webRootPath, "uploads", "messages", "images"));
Directory.CreateDirectory(Path.Combine(webRootPath, "uploads", "messages", "voice"));
app.Environment.WebRootPath = webRootPath;
app.Environment.WebRootFileProvider = new PhysicalFileProvider(webRootPath);

app.UseStaticFiles();

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");

// Роль Admin нужна для доступа к просмотру обращений с формы "Напишите нам" (api/contact).
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    if (!await roleManager.RoleExistsAsync("Admin"))
    {
        await roleManager.CreateAsync(new IdentityRole<Guid>("Admin"));
    }

    // Однократный бутстрап первого администратора по e-mail из конфигурации
    // (Smtp:AdminEmail). Выполняется только если в системе ещё нет ни одного
    // администратора — после этого назначение больше никогда не происходит
    // автоматически (в т.ч. при входе/регистрации других пользователей с этим же
    // e-mail), поэтому обычный пользователь не может самостоятельно получить Admin.
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
    var existingAdmins = await userManager.GetUsersInRoleAsync("Admin");
    if (existingAdmins.Count == 0)
    {
        var adminEmail = app.Configuration["Smtp:AdminEmail"];
        if (!string.IsNullOrWhiteSpace(adminEmail))
        {
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser is not null)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }
    }
}

app.Run();
