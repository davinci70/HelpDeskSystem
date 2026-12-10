using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace HelpDesk.API.OpenApi;

/// <summary>
/// Publishes the allowed values of every enum with their names, so a client reading the document
/// knows what 0, 1 and 2 mean. The wire format stays numeric on purpose: switching to
/// <c>JsonStringEnumConverter</c> would change the API shape and break every existing client.
/// </summary>
public sealed class EnumValuesSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo?.Type ?? context.ParameterDescription?.Type;

        if (type is null)
            return Task.CompletedTask;

        type = Nullable.GetUnderlyingType(type) ?? type;

        if (!type.IsEnum)
            return Task.CompletedTask;

        var names = Enum.GetNames(type);
        var values = Enum.GetValues(type);

        var documented = string.Join(", ", names.Select((name, index) => $"{Convert.ToInt32(values.GetValue(index))} = {name}"));

        // Publish the numbers as the allowed set too, so a generated client can enumerate them.
        if (schema.Enum is null || schema.Enum.Count == 0)
        {
            schema.Enum = [];

            foreach (var value in values)
                schema.Enum.Add(JsonValue.Create(Convert.ToInt32(value)));
        }

        var note = $"Values: {documented}.";

        if (schema.Description?.Contains("Values: ", StringComparison.Ordinal) == true)
            return Task.CompletedTask;

        schema.Description = string.IsNullOrWhiteSpace(schema.Description)
            ? note
            : $"{schema.Description.TrimEnd('.')}. {note}";

        return Task.CompletedTask;
    }
}
