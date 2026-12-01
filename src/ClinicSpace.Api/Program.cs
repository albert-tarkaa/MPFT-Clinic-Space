using Microsoft.OpenApi;
using System.Text;
using ClinicSpace.Api.Data;
using ClinicSpace.Api.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using ClinicSpace.Api.Infrastructure;
using ClinicSpace.Api.Services;
using ClinicSpace.Api.Email;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

//Auth
var jwt = config.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;   // keep claim names as issued ("sub", "role")
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
        RequireSignedTokens = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        NameClaimType = "name", RoleClaimType = "role",

    };

// The token comes ONLY from the HttpOnly cookie. NoResult() stops the handler from accepting an Authorization header, so there is exactly one way to sign in (one thing to secure).
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            if (ctx.Request.Cookies.TryGetValue(SessionCookie.Name, out var token) && !string.IsNullOrEmpty(token))
                ctx.Token = token;
            else
                ctx.NoResult();
            return Task.CompletedTask;
        },
    };
});

//Db
var connectionString = config.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not set. See README.");

//Data
builder.Services.AddDbContext<ClinicSpaceDbContext>(o => o.UseSqlServer(connectionString, sql =>
    sql.EnableRetryOnFailure(3)));   // transient-fault retry (e.g. DB may still starting)


// Add services to the container.
builder.Services.AddOptions<JwtOptions>().Bind(config.GetSection("Jwt"))
    .ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<RequestService>();
builder.Services.AddOptions<EmailOptions>().Bind(config.GetSection("Email"));
if (string.Equals(config["Email:Mode"], "Smtp", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
else
    builder.Services.AddScoped<IEmailSender, FileEmailSender>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

//builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(o => o.AddDocumentTransformer((doc, _, _) =>
{
    // Declares X-Requested-With as an API-key header so Scalar can send it on every request.
    doc.Components ??= new OpenApiComponents();
    doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    doc.Components.SecuritySchemes["CsrfHeader"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = CsrfProtectionMiddleware.HeaderName
    };
    doc.Security ??= new List<OpenApiSecurityRequirement>();
    doc.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("CsrfHeader", doc)] = [] });
    return Task.CompletedTask;
}));

var allowedOrigins = config.GetSection("Security:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"];

var app = builder.Build();
app.UseExceptionHandler(); 

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .AddApiKeyAuthentication("CsrfHeader", scheme => scheme.Value = CsrfProtectionMiddleware.HeaderValue));
}

app.UseHttpsRedirection();

app.UseCsrfProtection(allowedOrigins);   // before authentication: forged requests are rejected without even reading the cookie
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;   // lets the test project start the app in-process
