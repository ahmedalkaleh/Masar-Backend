
using Masar.API.Hubs;
using Masar.API.Services;
using Masar.Application;
using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Trips.Services;
using Masar.Infrastructure.Context;
using Masar.Infrastructure.Identity;
using Masar.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ============================================================
// 1. Database
// ============================================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<MasarDbContext>(options =>
{
    options.UseSqlServer(connectionString);
    options.LogTo(Console.WriteLine, LogLevel.Information);
});

builder.Services.AddScoped<IAppDbContext>(provider =>
    provider.GetRequiredService<MasarDbContext>());


// ============================================================
// 2. Authentication / Token Services
// ============================================================

builder.Services.AddScoped<ITokenProvider, TokenProvider>();

builder.Services.AddHttpContextAccessor();

// ============================================================
// 3. ASP.NET Identity
// ============================================================

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 6;

    options.User.RequireUniqueEmail = false;
})
.AddEntityFrameworkStores<MasarDbContext>()
.AddDefaultTokenProviders();


// ============================================================
// 4. JWT Authentication
// ============================================================

var jwtSection = builder.Configuration.GetSection("Jwt");

var secret = jwtSection["Secret"]
    ?? throw new InvalidOperationException("Jwt:SecretKey is not configured.");

var issuer = jwtSection["Issuer"]
    ?? throw new InvalidOperationException("Jwt:Issuer is not configured.");

var audience = jwtSection["Audience"]
    ?? throw new InvalidOperationException("Jwt:Audience is not configured.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false; // Development
        options.SaveToken = true;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(secret)),

            ValidateIssuer = true,
            ValidIssuer = issuer,

            ValidateAudience = true,
            ValidAudience = audience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });


// ============================================================
// 5. Identity Service
// ============================================================

builder.Services.AddScoped<IIdentityService, IdentityService>();


// ============================================================
// 6. Controllers
// ============================================================

builder.Services.AddControllers();


// ============================================================
// 7. Application Services
// ============================================================

builder.Services.AddApplicationServices();


// ============================================================
// 8. SignalR - Live Train Tracking
// ============================================================

builder.Services.AddSignalR();

builder.Services.AddScoped<
    ITrainLiveLocationNotifier,
    TrainLiveLocationNotifier>();


// ============================================================
// 9. Current User
// ============================================================

builder.Services.AddScoped<IUser, CurrentUser>();


// ============================================================
// 10. Trip Collision Checker & Seat Availability & Trip Rescheduling 
// ============================================================

builder.Services.AddScoped<ITripCollisionChecker, TripCollisionChecker>();

builder.Services.AddScoped<ISeatAvailabilityService, SeatAvailabilityService>();

builder.Services.AddScoped<ITripReschedulingService,TripReschedulingService>();

// ============================================================
// 11. API Explorer
// ============================================================

builder.Services.AddEndpointsApiExplorer();


// ============================================================
// 12. Swagger / OpenAPI
// ============================================================

builder.Services.AddSwaggerGen(options =>
{
    // --------------------------------------------------------
    // JWT Bearer Authentication
    // --------------------------------------------------------

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT Access Token"
    });

    // Apply Bearer authentication to Swagger operations
    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });


    // --------------------------------------------------------
    // Masar.API XML Documentation
    // --------------------------------------------------------

    var apiXmlFile =
        $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";

    var apiXmlPath =
        Path.Combine(AppContext.BaseDirectory, apiXmlFile);

    if (File.Exists(apiXmlPath))
    {
        options.IncludeXmlComments(apiXmlPath);
    }


    // --------------------------------------------------------
    // Masar.Application XML Documentation
    // --------------------------------------------------------

    var applicationXmlPath =
        Path.Combine(AppContext.BaseDirectory, "Masar.Application.xml");

    if (File.Exists(applicationXmlPath))
    {
        options.IncludeXmlComments(applicationXmlPath);
    }
});


// ============================================================
// 13. CORS
// ============================================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });

    options.AddPolicy("AllowPassengerFlutterWebDev", policy =>
    {
        policy.WithOrigins("http://localhost:53232")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });

    options.AddPolicy("AllowStaffFlutterWebDev", policy =>
    {
        policy.WithOrigins("http://localhost:53235")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});


// ============================================================
// 14. Build Application
// ============================================================

var app = builder.Build();


// ============================================================
// 15. Seed Identity Roles
// ============================================================

using (var scope = app.Services.CreateScope())
{
    var roleManager =
        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    await IdentityRoleSeeder.SeedRolesAsync(roleManager);
}


// ============================================================
// 16. Swagger Middleware
// ============================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    app.UseExceptionHandler("/error-development");
}
else
{
    app.UseExceptionHandler("/error");
}


// ============================================================
// 17. HTTPS
// ============================================================

app.UseHttpsRedirection();


// ============================================================
// 18. CORS
// ============================================================

app.UseCors("AllowFrontend");
app.UseCors("AllowPassengerFlutterWebDev");
app.UseCors("AllowStaffFlutterWebDev");


// ============================================================
// 19. Authentication & Authorization
// ============================================================

app.UseAuthentication();

app.UseAuthorization();


// ============================================================
// 20. Controllers & SignalR Hubs
// ============================================================

app.MapControllers();

app.MapHub<TrainLiveLocationHub>(
    "/hubs/train-live-location");


// ============================================================
// 21. Run
// ============================================================

app.Run();
