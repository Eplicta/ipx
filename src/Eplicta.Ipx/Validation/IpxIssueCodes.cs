namespace Eplicta.Ipx.Validation;

/// <summary>The codes an <see cref="IpxIssue"/> can have. They are part of the conformance corpus and do not change within a major version.</summary>
public static class IpxIssueCodes
{
    /// <summary>Error: a structural error found by the JSON Schema.</summary>
    public const string Schema = "schema";

    /// <summary>Error: two items in one list have the same id.</summary>
    public const string DuplicateId = "duplicate-id";

    /// <summary>Error: an id refers to something that does not exist.</summary>
    public const string MissingReference = "missing-reference";

    /// <summary>Error: the parent chain of a node loops.</summary>
    public const string ParentLoop = "parent-loop";

    /// <summary>Error: a taxonomy document has rows.</summary>
    public const string TaxonomyHasRows = "taxonomy-has-rows";

    /// <summary>Error: a date is not a real calendar date, such as 2026-02-30 or 2026-13.</summary>
    public const string InvalidDate = "invalid-date";

    /// <summary>Error: a row refers to itself, or a plan supersedes itself. Added in 1.1.</summary>
    public const string SelfReference = "self-reference";

    /// <summary>Error: the chain of superseded plans loops. Added in 1.1.</summary>
    public const string SupersedesLoop = "supersedes-loop";

    /// <summary>Error: the last day of a plan is before its first day. Added in 1.1.</summary>
    public const string DateOrder = "date-order";

    /// <summary>Error: two holdings are for the same school form. Added in 1.1.</summary>
    public const string DuplicateHolding = "duplicate-holding";

    /// <summary>Warning: the months of a retention entry are not the period converted to months.</summary>
    public const string MonthsMismatch = "months-mismatch";

    /// <summary>Warning: a retain entry has a period.</summary>
    public const string RetainWithPeriod = "retain-with-period";

    /// <summary>Warning: a mapping points at a node that is not in the taxonomy that was given.</summary>
    public const string MappingNotInTaxonomy = "mapping-not-in-taxonomy";

    /// <summary>Warning: a plan hands topics to a plan that is not listed.</summary>
    public const string DelegatesToUnknownPlan = "delegates-to-unknown-plan";

    /// <summary>Warning: a retention entry has an unclear reason but is not unclear. Added in 1.1.</summary>
    public const string UnclearReasonWithoutUnclear = "unclear-reason-without-unclear";

    /// <summary>Warning: a string in a source looks like a path on one machine, which is never part of a document. Added in 1.1.</summary>
    public const string LocalPath = "local-path";

    /// <summary>Warning: the document is of a newer minor version than the validator knows, so properties it added are not checked.</summary>
    public const string NewerMinorVersion = "newer-minor-version";
}
