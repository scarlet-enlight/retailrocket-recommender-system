using System.Text;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using RetailRocket.API.Middleware;
using RetailRocket.Application.Interfaces.ML;
using RetailRocket.Application.Interfaces.Services.Mail;
using RetailRocket.Application.Interfaces.Services.PasswordResetTokens;
using RetailRocket.Application.Interfaces.Services.Security;
using RetailRocket.Application.Interfaces.Shop;
using RetailRocket.Application.Services.JWT;
using RetailRocket.Application.Services.ML;
using RetailRocket.Application.Services.Shop;
using RetailRocket.Application.Mappings.ML;
using RetailRocket.Application.Mappings.Shop;
using RetailRocket.Application.Mappings.Short;
using RetailRocket.Application.Services.HashGen;
using RetailRocket.Application.Services.Mail;
using RetailRocket.Application.Services.PasswordReset;
using RetailRocket.Application.Services.Security;
using RetailRocket.Application.Services.WebAccess;
using RetailRocket.Infrastructure.Persistence;
using RetailRocket.Infrastructure.Repositories.ML;
using RetailRocket.Infrastructure.Repositories.Services;
using RetailRocket.Infrastructure.Repositories.Shop;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IRecommendationRuleRepository, RecommendationRuleRepository>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

// Services
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<RecommendationRuleService>();
builder.Services.AddScoped<PasswordResetService>();

// Singletons
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IMailerService, MailerService>();
builder.Services.AddSingleton<HashGeneratorService>();
builder.Services.AddSingleton<IPasswordHasherService, PasswordHasherService>();

// AutoMapper Configurations
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(RecommendationRuleMappingProfile).Assembly);
    cfg.AddMaps(typeof(CartMappingProfile).Assembly);
    cfg.AddMaps(typeof(OrderMappingProfile).Assembly);
    cfg.AddMaps(typeof(ProductMappingProfile).Assembly);
    cfg.AddMaps(typeof(UserMappingProfile).Assembly);
    cfg.AddMaps(typeof(CategoryShortMappingProfile).Assembly);
    cfg.AddMaps(typeof(ItemShortMappingProfile).Assembly);
    cfg.AddMaps(typeof(ProductShortMappingProfile).Assembly);
    cfg.AddMaps(typeof(UserShortMappingProfile).Assembly);
});

// Settings download
builder.Services.AddOptions<JwtSettings>().BindConfiguration(JwtSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<SmtpSettings>().BindConfiguration(SmtpSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<WebAccessSettings>().BindConfiguration(WebAccessSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();


// CORS Policy
builder.Services.AddCors(options =>
    options.AddPolicy("AllowSpecificOrigin", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .WithMethods("GET", "POST", "PUT", "DELETE")
            .AllowAnyHeader()
            .AllowCredentials();
    })
);

// JWT Authentification
var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
          ?? throw new InvalidOperationException("Missing 'Jwt' configuration section.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                ctx.Token = ctx.Request.Cookies["access_token"];
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = ctx =>
            {
                Console.WriteLine($"JWT failed: {ctx.Exception.Message}");
                return Task.CompletedTask;
            }
        };
    });

// Rate Limiter
// we could add rate limiter settings into appsettings.json
builder.Services.AddRateLimiter(options =>
{
    // global
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.User.Identity?.Name ?? httpContext.Request.Headers.Host.ToString(),
            factory: partition => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 10,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));
    
    // explicit endpoints
    options.AddFixedWindowLimiter("mail-service", opt =>
    {
        opt.PermitLimit = 1;
        opt.Window = TimeSpan.FromSeconds(60);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 1;
    });
    options.AddFixedWindowLimiter("login", opt =>
    {
        opt.PermitLimit = 3;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 1;
    });
    options.AddFixedWindowLimiter("register", opt =>
    {
        opt.PermitLimit = 1;
        opt.Window = TimeSpan.FromMinutes(5);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 1;
    });
});

var app = builder.Build();

// Add exception handler for web errors
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Database connection initiation
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // Seed database with example entities
    // Mustn't go into production
    
    // var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasherService>()
    // if (app.Environment.IsDevelopment())
    // { 
    //     await AppDbContextSeeder.SeedAsync(context, hasher);
    // }
    // Console.WriteLine(await context.Database.CanConnectAsync() ? "DB OK" : "DB unreachable");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

// End appliances
app.UseRateLimiter();
app.UseHttpsRedirection();
app.UseCors("AllowSpecificOrigin");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();