namespace Eplicta.Ipx;

/// <summary>How the text was taken out of a source.</summary>
public enum IpxExtractionMethod
{
    [IpxWire("text-layer")] TextLayer,
    [IpxWire("ocr")] Ocr,
    [IpxWire("manual-transcription")] ManualTranscription,
    [IpxWire("converted")] Converted,
    [IpxWire("mixed")] Mixed
}
