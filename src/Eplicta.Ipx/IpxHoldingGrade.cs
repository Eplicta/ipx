namespace Eplicta.Ipx;

/// <summary>Whether the published plan covering a school form is held and read. It does not say whether the plan is good.</summary>
public enum IpxHoldingGrade
{
    [IpxWire("complete")] Complete,
    [IpxWire("partial")] Partial,
    [IpxWire("none")] None
}
