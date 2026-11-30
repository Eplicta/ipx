using System.Text.Json.Nodes;

namespace Eplicta.Ipx;

/// <summary>Whether the published plan covering one school form is held and read.</summary>
public sealed class IpxHolding : IpxObject
{
    public IpxHolding() : base(new JsonObject())
    {
    }

    public IpxHolding(JsonObject node) : base(node)
    {
    }

    /// <summary>The school form. Null when the property is missing or is a form this library does not know; the original stays in the document.</summary>
    public IpxForm? Form
    {
        get => GetEnumOrNull<IpxForm>("form");
        set => SetEnum("form", value);
    }

    /// <summary>Whether the plan is held and read. It does not say whether the plan is good.</summary>
    public IpxHoldingGrade? Grade
    {
        get => GetEnumOrNull<IpxHoldingGrade>("grade");
        set => SetEnum("grade", value);
    }

    /// <summary>The ids of the plans in the provenance that the grade rests on.</summary>
    public IpxStringList Plans => GetStringList("plans");

    public string Basis
    {
        get => GetString("basis");
        set => SetString("basis", value);
    }

    /// <summary>The date the grade was last set, yyyy-MM-dd.</summary>
    public string ReviewedOn
    {
        get => GetString("reviewedOn");
        set => SetString("reviewedOn", value);
    }

    public IpxExt Ext => GetExt();

    public IpxExt EnsureExt() => EnsureExtension();
}
