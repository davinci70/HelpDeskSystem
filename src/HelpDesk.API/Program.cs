using HelpDesk.API.DependencyInjection;
using HelpDesk.API.OpenApi;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Infrastructure.Notifications;
using HelpDesk.Infrastructure.Persistence;
using HelpDesk.Infrastructure.Persistence.DbContext;
using Microsoft.EntityFrameworkCore;

const string CorsPolicyName = "PublicDemo";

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
    // The title, the description, the license and the tag descriptions belong to the document as a
    // whole, so they are set once here instead of on every controller.
    options.AddDocumentTransformer<ApiInfoDocumentTransformer>();

    // The enums stay numeric on the wire; the transformer only publishes their names.
    options.AddSchemaTransformer<EnumValuesSchemaTransformer>();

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

// The demo is called from the Scalar UI and from whatever page a reviewer opens it from, so it
// allows any origin. There are no cookies to protect: the API authenticates with a bearer token.
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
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

app.UseCors(CorsPolicyName);

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

// The root used to answer with an empty 404, and it is the URL in the repository's Website field.
app.MapGet("/", () => Results.Redirect(exposeApiDocs ? "/scalar/v1" : "/health"))
    .Produces(StatusCodes.Status302Found);

// A health check that returns a constant tells a monitor nothing, so this one asks the database.
// It answers 503 the moment the database cannot be reached, which is what a probe needs to see.
app.MapGet("/health", async (
        ApplicationDbContext dbContext,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken) =>
    {
        try
        {
            if (await dbContext.Database.CanConnectAsync(cancellationToken))
                return Results.Ok(new HealthResponse("Healthy"));
        }
        catch (Exception exception)
        {
            loggerFactory.CreateLogger("Health").LogError(exception, "The health check could not reach the database.");
        }

        return Results.Json(
            new HealthResponse("Unhealthy"),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    })
    .Produces<HealthResponse>(StatusCodes.Status200OK)
    .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable);

app.Run();
