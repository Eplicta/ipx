using System.Text.Json.Nodes;

namespace Eplicta.Ipx;

/// <summary>How the copy of a source that its hash describes was obtained.</summary>
public sealed class IpxAcquisition : IpxObject
{
    public IpxAcquisition() : base(new JsonObject())
    {
    }

    public IpxAcquisition(JsonObject node) : base(node)
    {
    }

    /// <summary>Null when the property is missing or is a channel this library does not know; the original stays in the document.</summary>
    public IpxAcquisitionChannel? Channel
    {
        get => GetEnumOrNull<IpxAcquisitionChannel>("channel");
        set => SetEnum("channel", value);
    }

    /// <summary>The date this copy was obtained, yyyy-MM-dd. Required when an acquisition is present.</summary>
    public string RetrievedOn
    {
        get => GetString("retrievedOn");
        set => SetString("retrievedOn", value);
    }

    /// <summary>The date the copy was asked for, when it was obtained on request.</summary>
    public string RequestedOn
    {
        get => GetString("requestedOn");
        set => SetString("requestedOn", value);
    }

    /// <summary>The authority's own reference for the request or the answer.</summary>
    public string RequestRef
    {
        get => GetString("requestRef");
        set => SetString("requestRef", value);
    }

    public IpxContact Contact
    {
        get => GetObject("contact", node => new IpxContact(node));
        set => SetObject("contact", value);
    }

    public string Note
    {
        get => GetString("note");
        set => SetString("note", value);
    }

    public IpxExt Ext => GetExt();

    public IpxExt EnsureExt() => EnsureExtension();
}
