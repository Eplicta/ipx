# Validation

`IpxValidator.Validate` follows the order in section 10 of the specification.

1. **Schema.** The embedded JSON Schema of the version the document declares (1.0.x against the schema of 1.0.0, 1.1.x against that of 1.1.0) checks types, required properties, enumeration values, patterns, and that no unknown property sits outside `ext`.
2. **The rules a schema cannot check.** Unique ids, references that must resolve, parent chains that must not loop, a taxonomy that must not have rows, and, since 1.1, rows that refer to rows, plans that supersede plans, the order of the days of a plan and one holding per school form.

The second step runs only on a document that passed the first, so a result never mixes the two kinds of error.

```csharp
var result = IpxValidator.Validate(document);

if (!result.IsValid)
{
    foreach (var error in result.Errors) Console.WriteLine($"{error.Code} {error.Path}: {error.Message}");
}
```

Errors make a document invalid. Warnings never do. `Path` is a JSON Pointer such as `/rows/3/retention/0/months`.

## Codes

The codes are constants of `IpxIssueCodes` and do not change within a major version.

| Code | Kind | Meaning |
|---|---|---|
| `schema` | error | A structural error found by the JSON Schema. |
| `duplicate-id` | error | Two items in one list have the same id. |
| `missing-reference` | error | An id refers to something that does not exist: a parent, a system, a node, a plan in the provenance, a source, and since 1.1 a row in `refersTo`, a plan in `supersedes` or in a holding, a source in `row.sources`. |
| `parent-loop` | error | The parent chain of a node loops. |
| `taxonomy-has-rows` | error | A taxonomy document has rows. |
| `invalid-date` | error | A date is not a real calendar date, such as `2026-02-30` or the month `2027-13`. |
| `self-reference` | error | A row refers to itself in `refersTo`, or a plan supersedes itself. Since 1.1. |
| `supersedes-loop` | error | The chain of `supersedes` of the plans loops. Reported once, at the plan whose `supersedes` closes the loop. Since 1.1. |
| `date-order` | error | The `validTo` of a plan is before its `validFrom`. Since 1.1. |
| `duplicate-holding` | error | Two entries of `provenance.holdings` are for the same school form. Since 1.1. |
| `months-mismatch` | warning | The months of a retention entry are not its period converted to months, counting a day as one thirtieth of a month and rounding up. |
| `retain-with-period` | warning | A `retain` entry has a period, in `period` or in `months`. |
| `mapping-not-in-taxonomy` | warning | A mapping points at a node that is not in the taxonomy you gave. |
| `delegates-to-unknown-plan` | warning | A plan hands topics to a plan that is not listed. |
| `unclear-reason-without-unclear` | warning | `unclearReason` on a retention entry whose disposition is not `unclear`. Since 1.1. |
| `local-path` | warning | A string in `provenance.sources[]`, `ext` included, looks like a path on one machine: a drive path such as `C:\`, a UNC path or `file://`. Since 1.1. |
| `newer-minor-version` | warning | The document is of a newer minor version than this validator knows, so properties and enumeration values it added are not checked. Such a document is checked against the schema without the ban on unknown properties and without the closed enumerations, and every other error is still reported. |

## Checking mappings against a taxonomy

Rows of a `reference` or a `plan` point into a taxonomy with `mappings`. The taxonomy is a separate document, so the validator can only check the mappings if you tell it which nodes exist:

```csharp
var taxonomy = IpxSerializer.Parse(File.ReadAllText("taxonomy.ipx.json"));
var options = new IpxValidationOptions { TaxonomyNodeIds = taxonomy.Nodes.Select(n => n.Id).ToList() };

var result = IpxValidator.Validate(document, options);
```

## A newer minor version

The library embeds the schemas of 1.0.0 and 1.1.0 and picks the one the document declares. A document of 1.0.x is checked against the schema of 1.0.0, so it cannot use what 1.1 added, and it gets no warning about its version. A document of 1.1.x is checked against the schema of 1.1.0. Both schemas forbid unknown properties on purpose, so that a misspelt property is found.

A document of a later minor version, such as 1.3.0, may have properties that 1.1.0 does not define. It is checked against the schema of 1.1.0 with the ban on unknown properties and the closed enumerations lifted, and gets the warning `newer-minor-version`; every other error is still reported.
