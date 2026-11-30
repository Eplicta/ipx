namespace Eplicta.Ipx.Comparison;

/// <summary>What a comparison includes.</summary>
public sealed class IpxCompareOptions
{
    /// <summary>Only the taxonomy nodes of this school form. Null includes every form.</summary>
    public IpxForm? Form { get; set; }

    /// <summary>Leave out the rows of a plan with the scope kommunovergripande, which is tagged with every school form and is not the committee's own coverage (section 7.4 of the specification). Rows whose plan or scope is not known are kept. False by default, so that the results are those of 1.0.</summary>
    public bool ExcludeCityWideRows { get; set; }

    /// <summary>Only the lines where at least one document has a rule and at least one document differs from the base.</summary>
    public bool OnlyDifferences { get; set; }
}
