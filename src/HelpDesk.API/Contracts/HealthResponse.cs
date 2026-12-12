namespace HelpDesk.API.Contracts;

/// <summary>
/// The answer of <c>GET /health</c>.
/// </summary>
/// <param name="Status">Healthy when the database answered, Unhealthy when it did not.</param>
public sealed record HealthResponse(string Status);
