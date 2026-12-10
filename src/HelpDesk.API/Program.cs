using HelpDesk.API.DependencyInjection;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Infrastructure.Notifications;
using HelpDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Container hosts and PaaS platforms hand the app the port to listen on through PORT.
var port = Environment.GetEnvironmentVariable("PORT");

if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration.ReadFrom.Configuration(context.Configuration);
});

// The document declares the bearer scheme the API actually uses, so a client generated from it,
// and the Scalar UI, can authenticate instead of only calling the anonymous endpoints.
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "The access token returned by POST /api/auth/login."
        };

        document.Security ??= new List<OpenApiSecurityRequirement>();
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });

        return Task.CompletedTask;
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddDependencies();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    if (scope.ServiceProvider.GetRequiredService<INotificationSender>() is NullNotificationSender)
    {
        app.Logger.LogWarning(
            "Firebase credentials were not found. Push notifications are disabled and the API runs without them.");
    }
}

if (!EF.IsDesignTime)
{
    await DatabaseInitializer.InitializeAsync(app.Services, app.Configuration, app.Logger);
}

// Configure the HTTP request pipeline.
var exposeApiDocs = app.Environment.IsDevelopment()
    || string.Equals(app.Configuration["Api:ExposeApiDocs"], "true", StringComparison.OrdinalIgnoreCase);

if (exposeApiDocs)
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.AddPreferredSecuritySchemes("Bearer");
        options.EnablePersistentAuthentication();
    });
}

app.UseSerilogRequestLogging();

app.UseExceptionHandler();

// HTTPS is terminated by the host or the reverse proxy in front of the API.
// Redirecting here only produces a warning when the API runs over plain HTTP in Docker.

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

// The root used to answer with an empty 404, and it is the URL in the repository's Website field.
app.MapGet("/", () => Results.Redirect(exposeApiDocs ? "/scalar/v1" : "/health"));

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
