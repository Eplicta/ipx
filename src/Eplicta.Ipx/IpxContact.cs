using System.Text.Json.Nodes;

namespace Eplicta.Ipx;

/// <summary>A role or functional address or page. Never a person.</summary>
public sealed class IpxContact : IpxObject
{
    public IpxContact() : base(new JsonObject())
    {
    }

    public IpxContact(JsonObject node) : base(node)
    {
    }

    /// <summary>A functional address such as a registry mailbox.</summary>
    public string Address
    {
        get => GetString("address");
        set => SetString("address", value);
    }

    /// <summary>A page that tells how to make a request.</summary>
    public string Uri
    {
        get => GetString("uri");
        set => SetString("uri", value);
    }

    public IpxExt Ext => GetExt();

    public IpxExt EnsureExt() => EnsureExtension();
}
