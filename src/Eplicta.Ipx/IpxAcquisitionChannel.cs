namespace Eplicta.Ipx;

/// <summary>Through which channel a copy of a source was obtained.</summary>
public enum IpxAcquisitionChannel
{
    [IpxWire("web")] Web,
    [IpxWire("records-request-email")] RecordsRequestEmail,
    [IpxWire("records-request-post")] RecordsRequestPost,
    [IpxWire("in-person")] InPerson,
    [IpxWire("api")] Api,
    [IpxWire("user-supplied")] UserSupplied,
    [IpxWire("other")] Other
}
