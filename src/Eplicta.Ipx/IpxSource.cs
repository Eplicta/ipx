using System.Text.Json.Nodes;

namespace Eplicta.Ipx;

/// <summary>A document the content was read from. What the typed properties do not cover is reachable through Node.</summary>
public sealed class IpxSource : IpxObject
{
    public IpxSource() : base(new JsonObject())
    {
    }

    public IpxSource(JsonObject node) : base(node)
    {
    }

    public string Id
    {
        get => GetString("id");
        set => SetString("id", value);
    }

    /// <summary>Where the source can be found, such as an address on the web. Never a path on one machine.</summary>
    public string Uri
    {
        get => GetString("uri");
        set => SetString("uri", value);
    }

    public string Title
    {
        get => GetString("title");
        set => SetString("title", value);
    }

    /// <summary>One of plan-pdf, plan-html, decision, protocol, page, recommendation-pdf or other.</summary>
    public string Kind
    {
        get => GetString("kind");
        set => SetString("kind", value);
    }

    public string Publisher
    {
        get => GetString("publisher");
        set => SetString("publisher", value);
    }

    public string Edition
    {
        get => GetString("edition");
        set => SetString("edition", value);
    }

    /// <summary>A year, a year and month, or a date. Null when absent or not known.</summary>
    public string PublishedDate
    {
        get => GetString("publishedDate");
        set => SetString("publishedDate", value);
    }

    /// <summary>The last time the source was checked, yyyy-MM-dd. The date of this copy is in Acquisition.</summary>
    public string LastFetchedAt
    {
        get => GetString("lastFetchedAt");
        set => SetString("lastFetchedAt", value);
    }

    /// <summary>One of verified, file-timestamp, report-date or user-supplied-copy.</summary>
    public string FetchedBasis
    {
        get => GetString("fetchedBasis");
        set => SetString("fetchedBasis", value);
    }

    /// <summary>How the copy that Sha256 describes was obtained.</summary>
    public IpxAcquisition Acquisition
    {
        get => GetObject("acquisition", node => new IpxAcquisition(node));
        set => SetObject("acquisition", value);
    }

    /// <summary>How the text of the source was extracted.</summary>
    public IpxExtraction Extraction
    {
        get => GetObject("extraction", node => new IpxExtraction(node));
        set => SetObject("extraction", value);
    }

    public string Sha256
    {
        get => GetString("sha256");
        set => SetString("sha256", value);
    }

    public string Note
    {
        get => GetString("note");
        set => SetString("note", value);
    }

    public IpxExt Ext => GetExt();

    public IpxExt EnsureExt() => EnsureExtension();
}
