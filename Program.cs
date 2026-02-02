using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SmartLeaveManagement.API.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SmartLeaveManagement.API.Services;
using System.IdentityModel.Tokens.Jwt;

// Clear default JWT claim type mappings to preserve original claim types
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Smart Leave Management API", Version = "v1" });
    // Swagger Bearer setup
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer {token}'",
    };
    c.AddSecurityDefinition("Bearer", securityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, new string[] { } }
    });
});

// CORS configuration for Angular frontend
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Database context (SQL Server)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT Auth
var jwtKey = builder.Configuration["Jwt:Key"]!;
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = key,
        // Map JWT standard claims to ClaimTypes
        NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
        RoleClaimType = System.Security.Claims.ClaimTypes.Role
    };
});

builder.Services.AddAuthorization();

// DI
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<ILeaveService, LeaveService>();
builder.Services.AddScoped<IManagerService, ManagerService>();

var app = builder.Build();

// Seed Database - Robust seeding with proper error handling
await SeedDatabaseAsync(app);

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Enable CORS before authentication
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

/// <summary>
/// Seeds the database with default data after ensuring the database is available.
/// This method is idempotent and will not crash if seed data already exists.
/// </summary>
async Task SeedDatabaseAsync(WebApplication app)
{
    try
    {
        // Create a new scope for database operations
        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Verify database is available before seeding
            // This ensures the database exists and is accessible
            if (!await dbContext.Database.CanConnectAsync())
            {
                Console.WriteLine("??  Warning: Database is not available. Seeding skipped.");
                return;
            }

            // Run seeding - idempotent and crash-proof
            // Won't crash if seed data already exists
            await SeedData.EnsureSeedAsync(dbContext);

            Console.WriteLine("? Database seeding completed successfully.");
        }
    }
    catch (InvalidOperationException ex)
    {
        // DbContext not available - likely a DI configuration issue
        Console.WriteLine($"??  Warning: Could not seed database - {ex.Message}");
    }
    catch (Exception ex)
    {
        // Log the error but don't crash the application
        // Seeding failures should not prevent the API from starting
        Console.WriteLine($"??  Warning: Database seeding failed - {ex.Message}");
        Console.WriteLine($"   The application will continue, but default users may not exist.");
    }
}
