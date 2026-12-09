using HelpDesk.API.DependencyInjection;
using Scalar.AspNetCore;
using HelpDesk.Application.Common.Interfaces;
using HelpDesk.Infrastructure.Notifications;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration.ReadFrom.Configuration(context.Configuration);
});

builder.Services.AddOpenApi();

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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseSerilogRequestLogging();

app.UseExceptionHandler();

// HTTPS is terminated by the host or the reverse proxy in front of the API.
// Redirecting here only produces a warning when the API runs over plain HTTP in Docker.

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

