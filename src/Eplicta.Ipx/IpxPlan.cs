using System.Text.Json.Nodes;

namespace Eplicta.Ipx;

/// <summary>A plan or decision that rows are attributed to. What the typed properties do not cover is reachable through Node.</summary>
public sealed class IpxPlan : IpxObject
{
    public IpxPlan() : base(new JsonObject())
    {
    }

    public IpxPlan(JsonObject node) : base(node)
    {
    }

    public string Id
    {
        get => GetString("id");
        set => SetString("id", value);
    }

    public string Name
    {
        get => GetString("name");
        set => SetString("name", value);
    }

    /// <summary>The body that decided the plan.</summary>
    public string Body
    {
        get => GetString("body");
        set => SetString("body", value);
    }

    /// <summary>Whose plan it is. Null when absent or a value this library does not know; the original stays in the document.</summary>
    public IpxPlanScope? Scope
    {
        get => GetEnumOrNull<IpxPlanScope>("scope");
        set => SetEnum("scope", value);
    }

    public IpxStringList Forms => GetStringList("forms");

    /// <summary>The ids of the plans this plan replaces.</summary>
    public IpxStringList Supersedes => GetStringList("supersedes");

    /// <summary>The first day the plan applies, yyyy-MM-dd.</summary>
    public string ValidFrom
    {
        get => GetString("validFrom");
        set => SetString("validFrom", value);
    }

    /// <summary>The last day the plan applies, inclusive, yyyy-MM-dd.</summary>
    public string ValidTo
    {
        get => GetString("validTo");
        set => SetString("validTo", value);
    }

    /// <summary>One of text-public, draft-only, not-public, not-found, unreachable or not-researched.</summary>
    public string Status
    {
        get => GetString("status");
        set => SetString("status", value);
    }

    /// <summary>The ids of the sources the plan was read from.</summary>
    public IpxStringList SourceIds => GetStringList("sourceIds");

    public IpxExt Ext => GetExt();

    public IpxExt EnsureExt() => EnsureExtension();
}
