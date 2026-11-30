using System.Text.Json.Nodes;

namespace Eplicta.Ipx;

/// <summary>Where the content came from and what is known about it. The checks are reachable through Node and are kept as they are.</summary>
public sealed class IpxProvenance : IpxObject
{
    public IpxProvenance() : base(new JsonObject())
    {
    }

    public IpxProvenance(JsonObject node) : base(node)
    {
    }

    public IpxList<IpxOrigin> Origins => GetList("origins", node => new IpxOrigin(node));

    public IpxList<IpxConversion> Conversions => GetList("conversions", node => new IpxConversion(node));

    public IpxList<IpxSource> Sources => GetList("sources", node => new IpxSource(node));

    public IpxList<IpxPlan> Plans => GetList("plans", node => new IpxPlan(node));

    /// <summary>Per school form, whether the published plan is held and read. One entry per form.</summary>
    public IpxList<IpxHolding> Holdings => GetList("holdings", node => new IpxHolding(node));

    public IpxList<IpxMissing> Missing => GetList("missing", node => new IpxMissing(node));
}
