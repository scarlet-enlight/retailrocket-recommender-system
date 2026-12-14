using System.Text;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RetailRocket.API.Middleware;
using RetailRocket.Application.Interfaces.DatabaseTransactions;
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
using RetailRocket.Application.Services.Purchase;
using RetailRocket.Application.Services.Recommendation;
using RetailRocket.Application.Services.Security;
using RetailRocket.Application.Services.WebAccess;
using RetailRocket.Application.Settings.RateLimiter;
using RetailRocket.Infrastructure.Persistence;
using RetailRocket.Infrastructure.Repositories.DatabaseTransaction;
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
builder.Services.AddScoped<IDatabaseTransactionRepository, DatabaseTransactionRepository>();

// Services
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<RecommendationRuleService>();
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddScoped<ProductRecommendationService>();
builder.Services.AddScoped<CheckoutService>();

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
builder.Services.AddOptions<RateLimiterSettings>().BindConfiguration(RateLimiterSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();

var web = builder.Configuration.GetSection(WebAccessSettings.SectionName).Get<WebAccessSettings>()
          ?? throw new InvalidOperationException("Missing 'Frontend' configuration section.");
var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
          ?? throw new InvalidOperationException("Missing 'Jwt' configuration section.");
var rls = builder.Configuration.GetSection(RateLimiterSettings.SectionName).Get<RateLimiterSettings>()
          ?? throw new InvalidOperationException("Missing 'Rate Limiter' configuration section.");

// CORS Policy
builder.Services.AddCors(options =>
    options.AddPolicy("AllowSpecificOrigin", policy =>
    {
        policy
            .WithOrigins(web.BaseUrl)
            .WithMethods("GET", "POST", "PUT", "DELETE")
            .AllowAnyHeader()
            .AllowCredentials();
    })
);

// JWT Authentification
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
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    static string GetClientIP(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    
    // global
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var key = httpContext.User.Identity?.IsAuthenticated == true
            ? httpContext.User.Identity.Name!
            : GetClientIP(httpContext);

        return RateLimitPartition.GetTokenBucketLimiter(key, _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = rls.Global.TokenLimit,
            TokensPerPeriod = rls.Global.TokensPerPeriod,
            ReplenishmentPeriod = TimeSpan.FromSeconds(rls.Global.RegenTimeSeconds),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = rls.Global.QueueLimit,
            AutoReplenishment = rls.Global.AutoRegen
        });
    });
    
    // explicit endpoints
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetSlidingWindowLimiter(GetClientIP(httpContext), _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = rls.Login.Limit,
            Window = TimeSpan.FromMinutes(rls.Login.WindowTimeMinutes),
            SegmentsPerWindow = rls.Login.SegmentPerWindow,
            QueueLimit = rls.Login.QueueLimit
        }));
    
    options.AddPolicy("register", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(GetClientIP(httpContext), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rls.Register.Limit,
            Window = TimeSpan.FromMinutes(rls.Register.WindowTimeMinutes),
            QueueLimit = rls.Register.QueueLimit
        }));
    
    options.AddPolicy("mail-service", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(GetClientIP(httpContext), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rls.Mail.Limit,
            Window = TimeSpan.FromMinutes(rls.Mail.WindowTimeMinutes),
            QueueLimit = rls.Mail.QueueLimit
        }));
    
    // code 429 throw error
    options.OnRejected = async (ctx, ct) =>
    {
        var http = ctx.HttpContext;

        int? retryAfterSeconds = null;
        if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retryAfterSeconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            http.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
        }

        http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RateLimiter")
            .LogWarning("Rate limit hit on {Path}", http.Request.Path);

        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await http.Response.WriteAsJsonAsync(new
        {
            statusCode = 429,
            message = "Too many requests. Please try again later.",
            retryAfterSeconds
        }, ct);
    };
});

var app = builder.Build();

var smtp = app.Services.GetRequiredService<IOptions<SmtpSettings>>().Value;
app.Logger.LogInformation("SMTP target: {Host}:{Port} security={Security} user set={HasUser}",
    smtp.Server, smtp.Port, smtp.Security, !string.IsNullOrEmpty(smtp.Username));

// Add exception handler for web errors
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Database connection initiation
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // Seed database with example entities
    // Mustn't go into production
    
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // if (app.Environment.IsDevelopment())
    // {
    //     var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
    //     await AppDbContextSeeder.SeedAsync(context, hasher);
    // }
    Console.WriteLine(await context.Database.CanConnectAsync() ? "DB OK" : "DB unreachable");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

// End appliances
app.UseHttpsRedirection();
app.UseCors("AllowSpecificOrigin");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();

app.Run();