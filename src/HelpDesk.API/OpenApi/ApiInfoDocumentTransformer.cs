using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace HelpDesk.API.OpenApi;

/// <summary>
/// Fills in the parts of the document a reader meets first: what the API is for, who may call what,
/// how authentication and errors work, and what each group of endpoints covers. The descriptions of
/// the operations themselves come from the comments on the controllers and their contracts, so this
/// transformer only carries what belongs to the document as a whole.
/// </summary>
public sealed class ApiInfoDocumentTransformer : IOpenApiDocumentTransformer
{
    private const string Description = """
        HelpDesk is a ticketing API. A customer opens a ticket, an agent picks it up from the
        unassigned queue, works it, and closes it once it is resolved.

        **Roles.** Every account is a Customer, an Agent or an Admin, and the role decides what the
        token can reach.

        - Customer: sees and changes only the tickets they opened.
        - Agent: sees the unassigned queue plus the tickets assigned to them, and may change only
          the tickets that are theirs.
        - Admin: sees and changes everything, and owns the categories and the user list.

        A ticket that the caller may not see is answered with `404`, never `403`, so the API does
        not confirm that someone else's ticket exists.

        **Authentication.** `POST /api/Auth/login` answers with a JWT. Send it as
        `Authorization: Bearer {token}`. The token expires after 60 minutes by default
        (`Jwt:ExpirationInMinutes`). The Authorize button in this UI asks for the bare token.

        **Errors.** Every failure is an RFC 9457 `ProblemDetails`. Business failures also carry an
        `errors` array of `[code, description]`, for example
        `["Tickets.CannotStart", "Only open tickets can be started."]`.

        **Paging.** The endpoints that return a list take `page` and `pageSize` (defaults `1` and
        `10`) and answer with `items`, `page`, `pageSize`, `totalCount` and `totalPages`.

        **Enums.** They travel as numbers, and every enum schema lists the names next to the values.
        """;

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "HelpDesk API",
            Version = "v1",
            Summary = "Ticketing API with customers, agents and admins.",
            Description = Description,
            License = new OpenApiLicense
            {
                Name = "MIT",
                Identifier = "MIT"
            },
            Contact = new OpenApiContact
            {
                Name = "Mohammed Elkashef",
                Url = new Uri("https://github.com/davinci70")
            }
        };

        // The controllers name their own tags; this is what the reader sees when the tag is opened.
        document.Tags = new HashSet<OpenApiTag>
        {
            new()
            {
                Name = "Auth",
                Description = "Register a customer account, sign in for a token, and read who the token belongs to."
            },
            new()
            {
                Name = "Tickets",
                Description = "Open a ticket, list and filter them, move it through its workflow, and comment on it."
            },
            new()
            {
                Name = "Categories",
                Description = "The categories a ticket is filed under. Every signed-in user may list them; only an admin may change them."
            },
            new()
            {
                Name = "Users",
                Description = "The accounts in the system, used to find the agent a ticket is assigned to. Admin only."
            },
            new()
            {
                Name = "NotificationDevices",
                Description = "The Firebase device tokens that receive push notifications about a ticket."
            }
        };

        return Task.CompletedTask;
    }
}
