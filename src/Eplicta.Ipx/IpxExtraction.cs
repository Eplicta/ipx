using System.Text.Json.Nodes;

namespace Eplicta.Ipx;

/// <summary>How the text of a source, or of one place in a source, was extracted.</summary>
public sealed class IpxExtraction : IpxObject
{
    public IpxExtraction() : base(new JsonObject())
    {
    }

    public IpxExtraction(JsonObject node) : base(node)
    {
    }

    /// <summary>How the text was taken out. Null when the property is missing or is a method this library does not know; the original stays in the document.</summary>
    public IpxExtractionMethod? Method
    {
        get => GetEnumOrNull<IpxExtractionMethod>("method");
        set => SetEnum("method", value);
    }

    /// <summary>The tool or service used, with its version when known.</summary>
    public string Tool
    {
        get => GetString("tool");
        set => SetString("tool", value);
    }

    /// <summary>The pages the extraction concerns, in the source's words, such as 3-5. Absent for the whole source.</summary>
    public string Pages
    {
        get => GetString("pages");
        set => SetString("pages", value);
    }

    public string Note
    {
        get => GetString("note");
        set => SetString("note", value);
    }

    public IpxExt Ext => GetExt();

    public IpxExt EnsureExt() => EnsureExtension();
}
