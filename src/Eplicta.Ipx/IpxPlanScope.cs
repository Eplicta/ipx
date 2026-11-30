namespace Eplicta.Ipx;

/// <summary>Whose plan it is: one committee, the whole municipality or one organisation.</summary>
public enum IpxPlanScope
{
    [IpxWire("namnd")] Namnd,
    [IpxWire("kommunovergripande")] Kommunovergripande,
    [IpxWire("huvudman")] Huvudman
}
