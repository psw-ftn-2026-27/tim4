using System.Text;
using System.Text.Json.Serialization;
using CodeMap.Api;
using CodeMap.Infrastructure;
using Exploration.Api;
using Exploration.Infrastructure;
using Games.Api;
using Games.Infrastructure;
using Host.Api;
using Identity.Api;
using Identity.Infrastructure;
using Jobs.Api;
using Jobs.Infrastructure;
using Mail.Api;
using Mail.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Notifications.Api;
using Notifications.Infrastructure;
using Payment.Api;
using Payment.Infrastructure;
using Positions.Api;
using Positions.Infrastructure;
using Scalar.AspNetCore;
using Shared.Infrastructure.Images;
using Shared.Infrastructure.Speech;
using Social.Api;
using Social.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Slightly above the 5 MB image limit, so a larger request is cut off before it is fully received.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 6 * 1024 * 1024);

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddIdentityControllers()
    .AddExplorationControllers()
    .AddGamesControllers()
    .AddSocialControllers()
    .AddPaymentControllers()
    .AddPositionsControllers()
    .AddJobsControllers()
    .AddMailControllers()
    .AddNotificationsControllers()
    .AddCodeMapControllers();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!))
        };
        // A browser cannot set a header on a WebSocket connection, so the live notifications hub
        // takes the token from the query string. Only that path does; every other request still
        // needs the Authorization header.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) && context.Request.Path.StartsWithSegments(NotificationsHub.Path))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSignalR();

builder.Services
    .AddIdentityModule(builder.Configuration)
    .AddExplorationModule(builder.Configuration)
    .AddGamesModule(builder.Configuration)
    .AddSocialModule(builder.Configuration)
    .AddPaymentModule(builder.Configuration)
    .AddPositionsModule(builder.Configuration)
    .AddMailModule(builder.Configuration)
    .AddNotificationsModule(builder.Configuration)
    .AddCodeMapModule()
    // Last, so every module's migrations have run before the job worker's first tick.
    .AddJobsModule(builder.Configuration);

var imageFolder = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["ImageStorage:Folder"]!);
var imageRequestPath = builder.Configuration["ImageStorage:RequestPath"]!;
Directory.CreateDirectory(imageFolder);
builder.Services.AddImageStorage(imageFolder, imageRequestPath);
builder.Services.AddSpeechSynthesis(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.AddPreferredSecuritySchemes("Bearer"));
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(imageFolder),
    RequestPath = imageRequestPath
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationsHub>(NotificationsHub.Path);

app.Run();

public partial class Program;
