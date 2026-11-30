using System.Text.Json.Nodes;

namespace Eplicta.Ipx;

/// <summary>Something that is not usable yet, and how to get it. What the typed properties do not cover is reachable through Node.</summary>
public sealed class IpxMissing : IpxObject
{
    public IpxMissing() : base(new JsonObject())
    {
    }

    public IpxMissing(JsonObject node) : base(node)
    {
    }

    public string Id
    {
        get => GetString("id");
        set => SetString("id", value);
    }

    /// <summary>What is missing, such as plan-not-public or text-unreadable.</summary>
    public string Kind
    {
        get => GetString("kind");
        set => SetString("kind", value);
    }

    public IpxStringList Forms => GetStringList("forms");

    public string Detail
    {
        get => GetString("detail");
        set => SetString("detail", value);
    }

    /// <summary>How many rows, handling types or documents the item concerns.</summary>
    public int? Count
    {
        get => GetInt("count");
        set => SetInt("count", value);
    }

    /// <summary>Whether a request to the authority could resolve the item.</summary>
    public bool? Requestable
    {
        get => GetBool("requestable");
        set => SetBool("requestable", value);
    }

    public string Request
    {
        get => GetString("request");
        set => SetString("request", value);
    }

    public IpxExt Ext => GetExt();

    public IpxExt EnsureExt() => EnsureExtension();
}
