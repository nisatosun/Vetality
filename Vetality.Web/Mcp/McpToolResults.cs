using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using Vetality.Web.Services;

namespace Vetality.Web.Mcp;

// The ONLY place where a service result becomes an MCP answer (D51, D101):
// the MCP counterpart of ApiControllerBase.ProblemFor.
public static class McpToolResults
{
    // Same JSON as the REST API (D90): camelCase (Web defaults), enums as text, Turkish letters not escaped.
    // The relaxed encoder is what MVC uses for the API too; safe here because the text is never put into HTML.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // dto: a type from DTOs/, never an entity (F17).
    public static CallToolResult Success(object dto) => Text(JsonSerializer.Serialize(dto, JsonOptions), isError: false);

    // The service's Turkish messages. IsError tells the assistant that the call failed and why.
    public static CallToolResult Error(ServiceResult result) => Text(string.Join(" ", result.Errors), isError: true);

    private static CallToolResult Text(string text, bool isError) =>
        new() { Content = [new TextContentBlock { Text = text }], IsError = isError };
}
