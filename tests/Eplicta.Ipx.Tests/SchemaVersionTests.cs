using System.Text.Json.Nodes;

namespace Eplicta.Ipx.Tests;

public class SchemaVersionTests
{
    private static JsonObject Schema(string version) => (JsonObject)JsonNode.Parse(TestFiles.Read($"schema/ipx-{version}.schema.json"));

    [Fact]
    public void The_schemas_have_their_own_ids_and_titles()
    {
        Assert.Equal("https://eplicta.github.io/ipx/schema/1.0.0/ipx.schema.json", (string)Schema("1.0.0")["$id"]);
        Assert.Equal("https://eplicta.github.io/ipx/schema/1.1.0/ipx.schema.json", (string)Schema("1.1.0")["$id"]);
        Assert.StartsWith("IPX 1.1.0", (string)Schema("1.1.0")["title"], StringComparison.Ordinal);
    }

    [Fact]
    public void Version_1_1_only_adds_to_version_1_0()
    {
        var problems = new List<string>();
        Compare(Schema("1.0.0"), Schema("1.1.0"), "#", problems);

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Everything_new_in_1_1_is_optional()
    {
        var old = Schema("1.0.0")["$defs"].AsObject();
        var current = Schema("1.1.0")["$defs"].AsObject();

        foreach (var definition in old)
        {
            var before = Required(definition.Value);
            var after = Required(current[definition.Key]);
            Assert.True(before.SequenceEqual(after), $"The required properties of {definition.Key} changed.");
        }

        Assert.Equal(["format", "formatVersion", "kind", "document"], Required(Schema("1.1.0")));
    }

    private static string[] Required(JsonNode schema) => schema["required"] is JsonArray array ? array.Select(x => (string)x).ToArray() : [];

    private static void Compare(JsonNode before, JsonNode after, string path, List<string> problems)
    {
        switch (before)
        {
            case JsonObject old:
                if (after is not JsonObject current)
                {
                    problems.Add($"{path} is no longer an object.");
                    return;
                }

                foreach (var pair in old)
                {
                    if (!current.ContainsKey(pair.Key)) problems.Add($"{path}/{pair.Key} was removed.");
                    else if (pair.Key is "$id" or "title" or "description") continue;
                    else if (pair.Value is not null) Compare(pair.Value, current[pair.Key], $"{path}/{pair.Key}", problems);
                }

                break;
            case JsonArray oldArray:
                if (after is not JsonArray newArray || !oldArray.Select(x => x?.ToJsonString()).SequenceEqual(newArray.Select(x => x?.ToJsonString())))
                {
                    problems.Add($"{path} changed.");
                }

                break;
            default:
                if (before?.ToJsonString() != after?.ToJsonString()) problems.Add($"{path} changed from {before?.ToJsonString()} to {after?.ToJsonString()}.");
                break;
        }
    }
}
