namespace Eplicta.Ipx;

/// <summary>Why a retention entry is unclear. Meaningful only with the disposition unclear.</summary>
public enum IpxUnclearReason
{
    [IpxWire("blank")] Blank,
    [IpxWire("under-investigation")] UnderInvestigation,
    [IpxWire("refers-elsewhere")] RefersElsewhere,
    [IpxWire("unreadable")] Unreadable,
    [IpxWire("conflicting")] Conflicting
}
