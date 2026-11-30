using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Eplicta.Ipx.Validation;

internal static class IpxSemanticRules
{
    private const int SupportedMinorVersion = 1;

    private static readonly HashSet<string> DateProperties = new(StringComparer.Ordinal)
    {
        "createdOn", "updatedOn", "validFrom", "validTo", "publishedDate", "lastFetchedAt", "decidedDate", "proposedValidFrom", "lastKnownPlanDate", "on", "retrievedOn", "requestedOn", "reviewedOn"
    };

    private static readonly Regex DrivePath = new(@"^[A-Za-z]:[\\/]", RegexOptions.CultureInvariant);

    public static IpxValidationResult Check(JsonObject root, IpxValidationOptions options)
    {
        var errors = new List<IpxIssue>();
        var warnings = new List<IpxIssue>();

        var provenance = root["provenance"] as JsonObject;
        var nodes = Items(root, "nodes");
        var rows = Items(root, "rows");
        var systems = Items(root, "systems");
        var sources = Items(provenance, "sources");
        var plans = Items(provenance, "plans");
        var missing = Items(provenance, "missing");

        CheckDuplicates("/nodes", nodes, errors);
        CheckDuplicates("/rows", rows, errors);
        CheckDuplicates("/systems", systems, errors);
        CheckDuplicates("/provenance/sources", sources, errors);
        CheckDuplicates("/provenance/plans", plans, errors);
        CheckDuplicates("/provenance/missing", missing, errors);
        var rowIds = Ids(rows);

        if (Text(root, "kind") == "taxonomy" && rows.Count > 0)
        {
            errors.Add(new IpxIssue(IpxIssueCodes.TaxonomyHasRows, "/rows", "A taxonomy document has no rows."));
        }

        var nodeIds = Ids(nodes);
        var systemIds = Ids(systems);
        var sourceIds = Ids(sources);
        var planIds = Ids(plans);
        var taxonomyIds = options?.TaxonomyNodeIds is null ? null : new HashSet<string>(options.TaxonomyNodeIds, StringComparer.Ordinal);

        CheckNodes(nodes, nodeIds, systemIds, sourceIds, errors);
        CheckRows(rows, rowIds, nodeIds, systemIds, planIds, sourceIds, taxonomyIds, errors, warnings);
        CheckPlans(plans, planIds, sourceIds, errors, warnings);
        CheckSupersedes(plans, planIds, errors);
        CheckHoldings(Items(provenance, "holdings"), planIds, errors);
        CheckLocalPaths(sources, warnings);
        CheckPupilTotal(root, sourceIds, errors);
        CheckDates(root, string.Empty, errors);
        CheckVersion(root, warnings);

        return new IpxValidationResult(errors, warnings);
    }

    private static void CheckDuplicates(string path, List<JsonObject> items, List<IpxIssue> errors)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < items.Count; index++)
        {
            var id = Text(items[index], "id");
            if (id is not null && !seen.Add(id)) errors.Add(new IpxIssue(IpxIssueCodes.DuplicateId, $"{path}/{index}/id", $"The id '{id}' is used twice."));
        }
    }

    private static void CheckNodes(List<JsonObject> nodes, HashSet<string> nodeIds, HashSet<string> systemIds, HashSet<string> sourceIds, List<IpxIssue> errors)
    {
        var parents = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < nodes.Count; index++)
        {
            var id = Text(nodes[index], "id");
            var parent = Text(nodes[index], "parent");
            if (id is not null) parents[id] = parent;

            if (parent is not null && !nodeIds.Contains(parent)) errors.Add(new IpxIssue(IpxIssueCodes.MissingReference, $"/nodes/{index}/parent", $"The parent '{parent}' does not exist."));

            var system = Text(nodes[index], "system");
            if (system is not null && !systemIds.Contains(system)) errors.Add(new IpxIssue(IpxIssueCodes.MissingReference, $"/nodes/{index}/system", $"The system '{system}' does not exist."));

            if (nodes[index]["source"] is JsonObject source) Require(source, "ref", sourceIds, $"/nodes/{index}/source", errors, "is not in provenance.sources");
        }

        CheckParentLoops(nodes, parents, errors);
    }

    private static void CheckParentLoops(List<JsonObject> nodes, Dictionary<string, string> parents, List<IpxIssue> errors)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < nodes.Count; index++)
        {
            var current = Text(nodes[index], "id");
            var path = new List<string>();
            while (current is not null && parents.ContainsKey(current) && !visited.Contains(current))
            {
                if (path.Contains(current))
                {
                    errors.Add(new IpxIssue(IpxIssueCodes.ParentLoop, $"/nodes/{index}/parent", $"The parent chain of '{current}' loops."));
                    break;
                }

                path.Add(current);
                current = parents[current];
            }

            visited.UnionWith(path);
        }
    }

    private static void CheckRows(List<JsonObject> rows, HashSet<string> rowIds, HashSet<string> nodeIds, HashSet<string> systemIds, HashSet<string> planIds, HashSet<string> sourceIds, HashSet<string> taxonomyIds, List<IpxIssue> errors, List<IpxIssue> warnings)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var path = $"/rows/{index}";

            Require(row, "node", nodeIds, path, errors);
            Require(row, "system", systemIds, path, errors);
            Require(row, "plan", planIds, path, errors, "is not in provenance.plans");
            if (row["source"] is JsonObject source) Require(source, "ref", sourceIds, path + "/source", errors, "is not in provenance.sources");

            var further = Items(row, "sources");
            for (var position = 0; position < further.Count; position++)
            {
                Require(further[position], "ref", sourceIds, $"{path}/sources/{position}", errors, "is not in provenance.sources");
            }

            CheckRefersTo(row, path, rowIds, errors);

            if (taxonomyIds is not null) CheckMappings(row, path, taxonomyIds, warnings);
            CheckRetention(row, path, warnings);
        }
    }

    private static void CheckRefersTo(JsonObject row, string path, HashSet<string> rowIds, List<IpxIssue> errors)
    {
        if (row["refersTo"] is not JsonArray targets) return;

        var own = Text(row, "id");
        for (var position = 0; position < targets.Count; position++)
        {
            if (targets[position] is not JsonValue value || !value.TryGetValue<string>(out var target)) continue;

            var targetPath = $"{path}/refersTo/{position}";
            if (target == own) errors.Add(new IpxIssue(IpxIssueCodes.SelfReference, targetPath, "A row does not refer to itself."));
            else if (!rowIds.Contains(target)) errors.Add(new IpxIssue(IpxIssueCodes.MissingReference, targetPath, $"The row '{target}' does not exist."));
        }
    }

    private static void CheckMappings(JsonObject row, string path, HashSet<string> taxonomyIds, List<IpxIssue> warnings)
    {
        var mappings = Items(row, "mappings");
        for (var index = 0; index < mappings.Count; index++)
        {
            var node = Text(mappings[index], "node");
            if (node is not null && !taxonomyIds.Contains(node)) warnings.Add(new IpxIssue(IpxIssueCodes.MappingNotInTaxonomy, $"{path}/mappings/{index}/node", $"The node '{node}' is not in the taxonomy."));
        }
    }

    private static void CheckRetention(JsonObject row, string path, List<IpxIssue> warnings)
    {
        var entries = Items(row, "retention");
        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];
            var entryPath = $"{path}/retention/{index}";
            var months = Whole(entry, "months");

            if (entry["period"] is JsonObject period && months is not null && IpxPeriod.MonthsOf(period) is { } expected && expected != months)
            {
                warnings.Add(new IpxIssue(IpxIssueCodes.MonthsMismatch, entryPath + "/months", $"The period is {expected} months, not {months}."));
            }

            if (Text(entry, "disposition") == "retain" && (months is not null || entry["period"] is JsonObject))
            {
                var property = entry["period"] is JsonObject ? "period" : "months";
                warnings.Add(new IpxIssue(IpxIssueCodes.RetainWithPeriod, $"{entryPath}/{property}", "A retain entry has a period."));
            }

            if (entry["unclearReason"] is not null && Text(entry, "disposition") != "unclear")
            {
                warnings.Add(new IpxIssue(IpxIssueCodes.UnclearReasonWithoutUnclear, entryPath + "/unclearReason", "An unclear reason is meaningful only with the disposition unclear."));
            }
        }
    }

    private static void CheckPlans(List<JsonObject> plans, HashSet<string> planIds, HashSet<string> sourceIds, List<IpxIssue> errors, List<IpxIssue> warnings)
    {
        for (var index = 0; index < plans.Count; index++)
        {
            var plan = plans[index];
            var path = $"/provenance/plans/{index}";

            if (plan["sourceIds"] is JsonArray ids)
            {
                for (var position = 0; position < ids.Count; position++)
                {
                    var id = (string)ids[position];
                    if (!sourceIds.Contains(id)) errors.Add(new IpxIssue(IpxIssueCodes.MissingReference, $"{path}/sourceIds/{position}", $"The source '{id}' is not in provenance.sources."));
                }
            }

            if (DateOnly.TryParseExact(Text(plan, "validFrom"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var first)
                && DateOnly.TryParseExact(Text(plan, "validTo"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var last)
                && last < first)
            {
                errors.Add(new IpxIssue(IpxIssueCodes.DateOrder, path + "/validTo", "The last day of a plan is not before its first day."));
            }

            var delegations = Items(plan, "delegatesTo");
            for (var position = 0; position < delegations.Count; position++)
            {
                var target = Text(delegations[position], "planId");
                if (target is not null && !planIds.Contains(target)) warnings.Add(new IpxIssue(IpxIssueCodes.DelegatesToUnknownPlan, $"{path}/delegatesTo/{position}/planId", $"The plan '{target}' is not in provenance.plans."));
            }
        }
    }

    private static void CheckSupersedes(List<JsonObject> plans, HashSet<string> planIds, List<IpxIssue> errors)
    {
        var graph = new Dictionary<string, List<(string Target, string Path)>>(StringComparer.Ordinal);
        var order = new List<string>();

        for (var index = 0; index < plans.Count; index++)
        {
            var id = Text(plans[index], "id");
            if (plans[index]["supersedes"] is not JsonArray targets) continue;

            for (var position = 0; position < targets.Count; position++)
            {
                if (targets[position] is not JsonValue value || !value.TryGetValue<string>(out var target)) continue;

                var path = $"/provenance/plans/{index}/supersedes/{position}";
                if (target == id)
                {
                    errors.Add(new IpxIssue(IpxIssueCodes.SelfReference, path, "A plan does not supersede itself."));
                }
                else if (!planIds.Contains(target))
                {
                    errors.Add(new IpxIssue(IpxIssueCodes.MissingReference, path, $"The plan '{target}' is not in provenance.plans."));
                }
                else if (id is not null)
                {
                    if (!graph.TryGetValue(id, out var edges))
                    {
                        edges = [];
                        graph[id] = edges;
                        order.Add(id);
                    }

                    edges.Add((target, path));
                }
            }
        }

        var done = new HashSet<string>(StringComparer.Ordinal);
        foreach (var start in order)
        {
            Descend(start, graph, done, new HashSet<string>(StringComparer.Ordinal), errors);
        }
    }

    private static void Descend(string id, Dictionary<string, List<(string Target, string Path)>> graph, HashSet<string> done, HashSet<string> onPath, List<IpxIssue> errors)
    {
        if (done.Contains(id) || !graph.TryGetValue(id, out var edges)) return;

        onPath.Add(id);
        foreach (var (target, path) in edges)
        {
            if (onPath.Contains(target)) errors.Add(new IpxIssue(IpxIssueCodes.SupersedesLoop, path, $"The plan '{id}' supersedes '{target}', which leads back to it."));
            else Descend(target, graph, done, onPath, errors);
        }

        onPath.Remove(id);
        done.Add(id);
    }

    private static void CheckHoldings(List<JsonObject> holdings, HashSet<string> planIds, List<IpxIssue> errors)
    {
        var forms = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < holdings.Count; index++)
        {
            var form = Text(holdings[index], "form");
            if (form is not null && !forms.Add(form)) errors.Add(new IpxIssue(IpxIssueCodes.DuplicateHolding, $"/provenance/holdings/{index}/form", $"The school form '{form}' has more than one holding."));

            if (holdings[index]["plans"] is not JsonArray plans) continue;

            for (var position = 0; position < plans.Count; position++)
            {
                if (plans[position] is JsonValue value && value.TryGetValue<string>(out var id) && !planIds.Contains(id))
                {
                    errors.Add(new IpxIssue(IpxIssueCodes.MissingReference, $"/provenance/holdings/{index}/plans/{position}", $"The plan '{id}' is not in provenance.plans."));
                }
            }
        }
    }

    private static void CheckLocalPaths(List<JsonObject> sources, List<IpxIssue> warnings)
    {
        for (var index = 0; index < sources.Count; index++)
        {
            FindLocalPaths(sources[index], $"/provenance/sources/{index}", warnings);
        }
    }

    private static void FindLocalPaths(JsonNode node, string path, List<IpxIssue> warnings)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var pair in obj)
                {
                    if (pair.Value is not null) FindLocalPaths(pair.Value, $"{path}/{Escape(pair.Key)}", warnings);
                }

                break;
            case JsonArray array:
                for (var index = 0; index < array.Count; index++)
                {
                    if (array[index] is { } item) FindLocalPaths(item, $"{path}/{index}", warnings);
                }

                break;
            case JsonValue value when value.TryGetValue<string>(out var text) && LooksLikeLocalPath(text):
                warnings.Add(new IpxIssue(IpxIssueCodes.LocalPath, path, "This looks like a path on one machine, which is never part of a document."));
                break;
        }
    }

    internal static bool LooksLikeLocalPath(string text) => DrivePath.IsMatch(text) || text.StartsWith(@"\\", StringComparison.Ordinal) || text.StartsWith("file://", StringComparison.OrdinalIgnoreCase);

    private static string Escape(string key) => key.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    private static void CheckPupilTotal(JsonObject root, HashSet<string> sourceIds, List<IpxIssue> errors)
    {
        if (root["organisation"]?["pupilTotal"] is JsonObject total) Require(total, "source", sourceIds, "/organisation/pupilTotal", errors, "is not in provenance.sources");
    }

    private static void CheckVersion(JsonObject root, List<IpxIssue> warnings)
    {
        if (IsNewerMinor(root))
        {
            warnings.Add(new IpxIssue(IpxIssueCodes.NewerMinorVersion, "/formatVersion", $"Version {Text(root, "formatVersion")} is newer than this validator knows; properties and values it added are not checked."));
        }
    }

    private static void CheckDates(JsonNode node, string path, List<IpxIssue> errors)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var pair in obj)
                {
                    if (pair.Key == "ext" || pair.Value is null) continue;

                    var childPath = $"{path}/{pair.Key}";
                    if (DateProperties.Contains(pair.Key) && pair.Value is JsonValue value && value.TryGetValue<string>(out var text) && !IsCalendarDate(text))
                    {
                        errors.Add(new IpxIssue(IpxIssueCodes.InvalidDate, childPath, $"'{text}' is not a real calendar date."));
                    }

                    CheckDates(pair.Value, childPath, errors);
                }

                break;
            case JsonArray array:
                for (var index = 0; index < array.Count; index++)
                {
                    if (array[index] is { } item) CheckDates(item, $"{path}/{index}", errors);
                }

                break;
        }
    }

    private static bool IsCalendarDate(string text)
    {
        var parts = text.Split('-');
        if (parts.Length == 0 || parts.Length > 3 || !int.TryParse(parts[0], out var year)) return false;
        if (parts.Length == 1) return true;
        if (!int.TryParse(parts[1], out var month) || month is < 1 or > 12) return false;
        if (parts.Length == 2) return true;

        return int.TryParse(parts[2], out var day) && day >= 1 && day <= DateTime.DaysInMonth(Math.Max(year, 1), month);
    }

    public static bool IsNewerMinor(JsonObject root)
    {
        var parts = (Text(root, "formatVersion") ?? "").Split('.');
        return parts.Length == 3 && parts[0] == "1" && int.TryParse(parts[1], out var minor) && minor > SupportedMinorVersion;
    }

    private static void Require(JsonObject owner, string property, HashSet<string> ids, string path, List<IpxIssue> errors, string reason = "does not exist")
    {
        var value = Text(owner, property);
        if (value is not null && !ids.Contains(value)) errors.Add(new IpxIssue(IpxIssueCodes.MissingReference, $"{path}/{property}", $"'{value}' {reason}."));
    }

    private static int? Whole(JsonObject owner, string property) => owner[property] is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;

    private static string Text(JsonNode owner, string property) => owner?[property] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static HashSet<string> Ids(List<JsonObject> items) => items.Select(x => Text(x, "id")).Where(x => x is not null).ToHashSet(StringComparer.Ordinal);

    private static List<JsonObject> Items(JsonNode owner, string property) => owner?[property] is JsonArray array ? array.OfType<JsonObject>().ToList() : [];
}
