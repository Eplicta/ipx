using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;

namespace Eplicta.Ipx.Validation;

internal static class IpxSchema
{
    private const string ResourcePrefix = "Eplicta.Ipx.ipx-";
    private const string ResourceSuffix = ".schema.json";

    private static readonly Lazy<JsonSchema> Schema10 = new(() => Load("1.0.0", false));
    private static readonly Lazy<JsonSchema> Schema11 = new(() => Load("1.1.0", false));
    private static readonly Lazy<JsonSchema> Lenient11 = new(() => Load("1.1.0", true));

    /// <summary>Checks the instance against the schema of the version it declares: 1.0.x against 1.0.0, and 1.1.x or a later minor version against 1.1.0.</summary>
    public static List<IpxIssue> Check(JsonNode instance) => Check(instance, MinorVersionOf(instance) == 0 ? Schema10.Value : Schema11.Value);

    /// <summary>Checks the instance against the newest schema with closed enumerations and the ban on unknown properties lifted. Used for a document of a newer minor version, which may add both.</summary>
    public static List<IpxIssue> CheckLenient(JsonNode instance) => Check(instance, Lenient11.Value);

    /// <summary>The minor version a document declares, or the newest the library knows when the declaration is missing or malformed, so that the schema reports it.</summary>
    internal static int MinorVersionOf(JsonNode instance)
    {
        var parts = (instance?["formatVersion"] is JsonValue value && value.TryGetValue<string>(out var text) ? text : "").Split('.');
        return parts.Length == 3 && parts[0] == "1" && int.TryParse(parts[1], out var minor) ? minor : int.MaxValue;
    }

    private static List<IpxIssue> Check(JsonNode instance, JsonSchema schema)
    {
        var results = schema.Evaluate(JsonSerializer.SerializeToElement(instance), new EvaluationOptions { OutputFormat = OutputFormat.List });
        var issues = new List<IpxIssue>();
        if (results.IsValid) return issues;

        Collect(results, issues);
        if (issues.Count == 0) issues.Add(new IpxIssue(IpxIssueCodes.Schema, "/", "The document does not match the schema."));
        return issues;
    }

    private static void Collect(EvaluationResults results, List<IpxIssue> issues)
    {
        if (results.Errors is not null)
        {
            var path = results.InstanceLocation.ToString();
            foreach (var error in results.Errors)
            {
                issues.Add(new IpxIssue(IpxIssueCodes.Schema, path.Length == 0 ? "/" : path, $"{error.Key}: {error.Value}"));
            }
        }

        if (results.Details is null) return;

        foreach (var detail in results.Details)
        {
            Collect(detail, issues);
        }
    }

    private static JsonSchema Load(string version, bool lenient)
    {
        var resourceName = ResourcePrefix + version + ResourceSuffix;
        using var stream = typeof(IpxSchema).Assembly.GetManifestResourceStream(resourceName) ?? throw new InvalidOperationException($"The schema {resourceName} is not embedded in the assembly.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var text = reader.ReadToEnd();
        if (!lenient) return JsonSchema.FromText(text);

        var node = JsonNode.Parse(text);
        if (node is JsonObject root && root["$id"] is JsonValue id && id.TryGetValue<string>(out var uri)) root["$id"] = uri.Replace(".json", "-lenient.json");
        Relax(node);
        return JsonSchema.FromText(node.ToJsonString());
    }

    private static void Relax(JsonNode node)
    {
        switch (node)
        {
            case JsonObject obj:
                obj.Remove("enum");
                if (obj["additionalProperties"] is JsonValue value && value.TryGetValue<bool>(out var allowed) && !allowed) obj.Remove("additionalProperties");
                foreach (var child in obj.Select(x => x.Value).ToList())
                {
                    if (child is not null) Relax(child);
                }

                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    if (child is not null) Relax(child);
                }

                break;
        }
    }
}
