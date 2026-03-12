var builder = WebApplication.CreateBuilder(args);

// Data
builder.Services.AddSingleton<InventoryManagementApi.Data.ISqlConnectionFactory, InventoryManagementApi.Data.SqlConnectionFactory>();

// Repositories
builder.Services.AddScoped<InventoryManagementApi.Repositories.IUserRepository, InventoryManagementApi.Repositories.UserRepository>();
builder.Services.AddScoped<InventoryManagementApi.Repositories.IProductRepository, InventoryManagementApi.Repositories.ProductRepository>();
builder.Services.AddScoped<InventoryManagementApi.Repositories.IStockRepository, InventoryManagementApi.Repositories.StockRepository>();
builder.Services.AddScoped<InventoryManagementApi.Repositories.IStockTransactionRepository, InventoryManagementApi.Repositories.StockTransactionRepository>();

// Services
builder.Services.Configure<InventoryManagementApi.Services.JwtSettings>(
    builder.Configuration.GetSection(InventoryManagementApi.Services.JwtSettings.SectionName));
builder.Services.AddScoped<InventoryManagementApi.Services.IAuthService, InventoryManagementApi.Services.AuthService>();
builder.Services.AddScoped<InventoryManagementApi.Services.IProductService, InventoryManagementApi.Services.ProductService>();
builder.Services.AddScoped<InventoryManagementApi.Services.IStockService, InventoryManagementApi.Services.StockService>();

// JWT
var jwtSettings = builder.Configuration.GetSection(InventoryManagementApi.Services.JwtSettings.SectionName).Get<InventoryManagementApi.Services.JwtSettings>()
    ?? throw new InvalidOperationException("Jwt settings not configured.");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
            System.Text.Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "Inventory Management API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization: Bearer <token>",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseMiddleware<InventoryManagementApi.Middleware.ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsEnvironment("Docker"))
    app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Ensure default admin user exists (if no users in DB)
using (var scope = app.Services.CreateScope())
{
    try
    {
        var authService = scope.ServiceProvider.GetRequiredService<InventoryManagementApi.Services.IAuthService>();
        await authService.EnsureAdminUserAsync();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "Could not seed admin user. Ensure database exists and connection string is correct.");
    }
}

app.Run();
