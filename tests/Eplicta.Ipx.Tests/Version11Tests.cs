using System.Text.Json.Nodes;
using Eplicta.Ipx.Validation;

namespace Eplicta.Ipx.Tests;

public class Version11Tests
{
    private const string Base = """
        {
          "format": "ipx",
          "formatVersion": "1.1.0",
          "kind": "reference",
          "document": { "id": "55555555-5555-4555-8555-555555555590", "name": { "en": "Unit test document" }, "language": "sv" },
          "rows": [
            { "id": "r1", "plan": "p1", "forms": ["shared"], "retention": [ { "disposition": "retain" } ], "source": { "ref": "s1" } },
            { "id": "r2", "forms": ["shared"], "retention": [ { "disposition": "unclear" } ] }
          ],
          "provenance": {
            "sources": [ { "id": "s1", "title": "Plan" } ],
            "plans": [ { "id": "p1", "name": "One" }, { "id": "p2", "name": "Two" } ]
          }
        }
        """;

    private static IpxValidationResult Validate(Action<JsonObject> change)
    {
        var node = (JsonObject)JsonNode.Parse(Base);
        change(node);
        return IpxValidator.Validate(new IpxDocument(node));
    }

    private static JsonNode Parse(string json) => JsonNode.Parse(json);

    [Fact]
    public void The_base_document_is_valid_and_has_no_warnings()
    {
        var result = Validate(_ => { });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void The_library_writes_version_1_1_0()
    {
        Assert.Equal("1.1.0", IpxDocument.CurrentVersion);
        Assert.Equal("1.1.0", new IpxBuilder(IpxKind.Plan).SetName("en", "Plan").SetLanguage("en").Build().FormatVersion);
    }

    [Fact]
    public void An_acquisition_needs_a_channel_and_the_date_the_copy_was_obtained()
    {
        var withoutDate = Validate(n => n["provenance"]["sources"][0]["acquisition"] = Parse("""{ "channel": "web" }"""));
        var withoutChannel = Validate(n => n["provenance"]["sources"][0]["acquisition"] = Parse("""{ "retrievedOn": "2026-11-18" }"""));

        Assert.Contains(withoutDate.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path == "/provenance/sources/0/acquisition");
        Assert.Contains(withoutChannel.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path == "/provenance/sources/0/acquisition");
    }

    [Theory]
    [InlineData("web")]
    [InlineData("records-request-email")]
    [InlineData("records-request-post")]
    [InlineData("in-person")]
    [InlineData("api")]
    [InlineData("user-supplied")]
    [InlineData("other")]
    public void Every_acquisition_channel_is_accepted(string channel)
    {
        var result = Validate(n => n["provenance"]["sources"][0]["acquisition"] = new JsonObject { ["channel"] = channel, ["retrievedOn"] = "2026-11-18" });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void An_unknown_acquisition_channel_is_an_error()
    {
        var result = Validate(n => n["provenance"]["sources"][0]["acquisition"] = Parse("""{ "channel": "telepathy", "retrievedOn": "2026-11-18" }"""));

        Assert.Contains(result.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path == "/provenance/sources/0/acquisition/channel");
    }

    [Theory]
    [InlineData("retrievedOn")]
    [InlineData("requestedOn")]
    public void The_dates_of_an_acquisition_are_real_calendar_dates(string property)
    {
        var result = Validate(n =>
        {
            var acquisition = Parse("""{ "channel": "web", "retrievedOn": "2026-11-18" }""");
            acquisition[property] = "2026-02-30";
            n["provenance"]["sources"][0]["acquisition"] = acquisition;
        });

        Assert.Contains(result.Errors, e => e.Code == IpxIssueCodes.InvalidDate && e.Path == "/provenance/sources/0/acquisition/" + property);
    }

    [Fact]
    public void An_acquisition_contact_is_an_address_or_a_page_and_nothing_else()
    {
        var result = Validate(n => n["provenance"]["sources"][0]["acquisition"] = Parse("""{ "channel": "records-request-email", "retrievedOn": "2026-11-18", "contact": { "address": "registrator@example.org", "uri": "https://example.org/begar", "name": "Not a person" } }"""));

        Assert.Contains(result.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path == "/provenance/sources/0/acquisition/contact");
    }

    [Theory]
    [InlineData("text-layer")]
    [InlineData("ocr")]
    [InlineData("manual-transcription")]
    [InlineData("converted")]
    [InlineData("mixed")]
    public void Every_extraction_method_is_accepted_on_a_source_and_on_a_source_reference(string method)
    {
        var result = Validate(n =>
        {
            n["provenance"]["sources"][0]["extraction"] = new JsonObject { ["method"] = method };
            n["rows"][0]["source"]["extraction"] = new JsonObject { ["method"] = method, ["pages"] = "3-5" };
        });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void An_extraction_needs_a_known_method()
    {
        var without = Validate(n => n["provenance"]["sources"][0]["extraction"] = Parse("""{ "tool": "x" }"""));
        var unknown = Validate(n => n["rows"][0]["source"]["extraction"] = Parse("""{ "method": "divination" }"""));

        Assert.Contains(without.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path == "/provenance/sources/0/extraction");
        Assert.Contains(unknown.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path == "/rows/0/source/extraction/method");
    }

    [Fact]
    public void A_node_source_reference_can_carry_an_extraction()
    {
        var result = Validate(n =>
        {
            n["nodes"] = Parse("""[ { "id": "n1", "title": { "en": "Pupils" }, "source": { "ref": "s1", "extraction": { "method": "ocr" } } } ]""");
        });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void Every_reference_of_a_row_source_list_must_be_in_the_sources()
    {
        var result = Validate(n => n["rows"][0]["sources"] = Parse("""[ { "ref": "s1", "page": 2 }, { "ref": "s9" } ]"""));

        var error = Assert.Single(result.Errors);
        Assert.Equal(IpxIssueCodes.MissingReference, error.Code);
        Assert.Equal("/rows/0/sources/1/ref", error.Path);
    }

    [Fact]
    public void A_row_can_defer_to_other_rows_of_the_document()
    {
        var result = Validate(n => n["rows"][1]["refersTo"] = Parse("""["r1"]"""));

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void A_row_that_defers_to_a_row_that_does_not_exist_is_an_error()
    {
        var result = Validate(n => n["rows"][1]["refersTo"] = Parse("""["r1", "ghost"]"""));

        var error = Assert.Single(result.Errors);
        Assert.Equal(IpxIssueCodes.MissingReference, error.Code);
        Assert.Equal("/rows/1/refersTo/1", error.Path);
    }

    [Fact]
    public void A_row_cannot_defer_to_itself()
    {
        var result = Validate(n => n["rows"][1]["refersTo"] = Parse("""["r2"]"""));

        var error = Assert.Single(result.Errors);
        Assert.Equal(IpxIssueCodes.SelfReference, error.Code);
        Assert.Equal("/rows/1/refersTo/0", error.Path);
    }

    [Theory]
    [InlineData("blank")]
    [InlineData("under-investigation")]
    [InlineData("refers-elsewhere")]
    [InlineData("unreadable")]
    [InlineData("conflicting")]
    public void Every_unclear_reason_is_accepted_with_an_unclear_entry_without_a_warning(string reason)
    {
        var result = Validate(n => n["rows"][1]["retention"][0]["unclearReason"] = reason);

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void An_unknown_unclear_reason_is_an_error()
    {
        var result = Validate(n => n["rows"][1]["retention"][0]["unclearReason"] = "boredom");

        Assert.Contains(result.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path == "/rows/1/retention/0/unclearReason");
    }

    [Theory]
    [InlineData("retain")]
    [InlineData("dispose")]
    [InlineData("handover")]
    [InlineData("review")]
    public void An_unclear_reason_on_an_entry_that_is_not_unclear_is_a_warning(string disposition)
    {
        var result = Validate(n =>
        {
            n["rows"][0]["retention"][0]["disposition"] = disposition;
            n["rows"][0]["retention"][0]["unclearReason"] = "blank";
        });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        var warning = Assert.Single(result.Warnings);
        Assert.Equal(IpxIssueCodes.UnclearReasonWithoutUnclear, warning.Code);
        Assert.Equal("/rows/0/retention/0/unclearReason", warning.Path);
    }

    [Fact]
    public void A_plan_can_supersede_other_plans_and_have_a_period_of_validity()
    {
        var result = Validate(n =>
        {
            n["provenance"]["plans"][1]["supersedes"] = Parse("""["p1"]""");
            n["provenance"]["plans"][1]["validFrom"] = "2025-07-01";
            n["provenance"]["plans"][1]["validTo"] = "2025-07-01";
        });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void A_plan_that_supersedes_a_plan_that_is_not_listed_is_an_error()
    {
        var result = Validate(n => n["provenance"]["plans"][0]["supersedes"] = Parse("""["p9"]"""));

        var error = Assert.Single(result.Errors);
        Assert.Equal(IpxIssueCodes.MissingReference, error.Code);
        Assert.Equal("/provenance/plans/0/supersedes/0", error.Path);
    }

    [Fact]
    public void A_plan_cannot_supersede_itself()
    {
        var result = Validate(n => n["provenance"]["plans"][0]["supersedes"] = Parse("""["p1"]"""));

        var error = Assert.Single(result.Errors);
        Assert.Equal(IpxIssueCodes.SelfReference, error.Code);
        Assert.Equal("/provenance/plans/0/supersedes/0", error.Path);
    }

    [Fact]
    public void Plans_that_supersede_each_other_in_a_circle_are_an_error_that_is_reported_once()
    {
        var result = Validate(n =>
        {
            n["provenance"]["plans"][0]["supersedes"] = Parse("""["p2"]""");
            n["provenance"]["plans"][1]["supersedes"] = Parse("""["p1"]""");
        });

        var error = Assert.Single(result.Errors);
        Assert.Equal(IpxIssueCodes.SupersedesLoop, error.Code);
    }

    [Fact]
    public void A_plan_that_supersedes_two_plans_which_share_a_predecessor_is_not_a_loop()
    {
        var result = Validate(n =>
        {
            n["provenance"]["plans"] = Parse("""
                [
                  { "id": "p1", "name": "Oldest" },
                  { "id": "p2", "name": "Middle one", "supersedes": ["p1"] },
                  { "id": "p3", "name": "Middle two", "supersedes": ["p1"] },
                  { "id": "p4", "name": "Newest", "supersedes": ["p2", "p3"] }
                ]
                """);
        });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void A_plan_that_ends_before_it_begins_is_an_error()
    {
        var result = Validate(n =>
        {
            n["provenance"]["plans"][0]["validFrom"] = "2025-07-01";
            n["provenance"]["plans"][0]["validTo"] = "2025-06-30";
        });

        var error = Assert.Single(result.Errors);
        Assert.Equal(IpxIssueCodes.DateOrder, error.Code);
        Assert.Equal("/provenance/plans/0/validTo", error.Path);
    }

    [Fact]
    public void The_dates_of_a_plan_are_real_calendar_dates_and_not_partial()
    {
        var notReal = Validate(n => n["provenance"]["plans"][0]["validTo"] = "2025-02-30");
        var partial = Validate(n => n["provenance"]["plans"][0]["validFrom"] = "2025-07");

        Assert.Contains(notReal.Errors, e => e.Code == IpxIssueCodes.InvalidDate && e.Path == "/provenance/plans/0/validTo");
        Assert.Contains(partial.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path == "/provenance/plans/0/validFrom");
    }

    [Fact]
    public void A_missing_item_can_say_how_many_it_concerns_and_whether_it_can_be_requested()
    {
        var result = Validate(n => n["provenance"]["missing"] = Parse("""[ { "id": "m1", "kind": "plan-not-public", "count": 0, "requestable": false } ]"""));

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Theory]
    [InlineData("""{ "id": "m1", "kind": "other", "count": -1 }""")]
    [InlineData("""{ "id": "m1", "kind": "other", "count": 1.5 }""")]
    [InlineData("""{ "id": "m1", "kind": "other", "count": "many" }""")]
    [InlineData("""{ "id": "m1", "kind": "other", "requestable": "yes" }""")]
    public void A_count_is_a_whole_number_of_zero_or_more_and_requestable_is_a_boolean(string item)
    {
        var result = Validate(n => n["provenance"]["missing"] = Parse("[" + item + "]"));

        Assert.Contains(result.Errors, e => e.Code == IpxIssueCodes.Schema && e.Path.StartsWith("/provenance/missing/0", StringComparison.Ordinal));
    }

    [Fact]
    public void Holdings_have_one_entry_per_school_form()
    {
        var ok = Validate(n => n["provenance"]["holdings"] = Parse("""[ { "form": "preschool", "grade": "complete", "plans": ["p1"], "reviewedOn": "2026-11-20" }, { "form": "compulsory-school", "grade": "none" } ]"""));
        var twice = Validate(n => n["provenance"]["holdings"] = Parse("""[ { "form": "preschool", "grade": "complete" }, { "form": "preschool", "grade": "none" } ]"""));

        Assert.True(ok.IsValid, string.Join("; ", ok.Errors));
        var error = Assert.Single(twice.Errors);
        Assert.Equal(IpxIssueCodes.DuplicateHolding, error.Code);
        Assert.Equal("/provenance/holdings/1/form", error.Path);
    }

    [Fact]
    public void A_holding_needs_a_form_and_a_grade_from_the_vocabulary()
    {
        var withoutGrade = Validate(n => n["provenance"]["holdings"] = Parse("""[ { "form": "preschool" } ]"""));
        var unknownGrade = Validate(n => n["provenance"]["holdings"] = Parse("""[ { "form": "preschool", "grade": "good" } ]"""));
        var unknownForm = Validate(n => n["provenance"]["holdings"] = Parse("""[ { "form": "university", "grade": "none" } ]"""));

        Assert.False(withoutGrade.IsValid);
        Assert.False(unknownGrade.IsValid);
        Assert.False(unknownForm.IsValid);
    }

    [Fact]
    public void The_plans_of_a_holding_must_be_listed()
    {
        var result = Validate(n => n["provenance"]["holdings"] = Parse("""[ { "form": "preschool", "grade": "partial", "plans": ["p1", "p9"] } ]"""));

        var error = Assert.Single(result.Errors);
        Assert.Equal(IpxIssueCodes.MissingReference, error.Code);
        Assert.Equal("/provenance/holdings/0/plans/1", error.Path);
    }

    [Fact]
    public void The_document_coverage_is_not_derived_from_the_holdings()
    {
        var result = Validate(n =>
        {
            n["document"]["coverage"] = "complete";
            n["provenance"]["holdings"] = Parse("""[ { "form": "preschool", "grade": "none" } ]""");
        });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.Empty(result.Warnings);
    }

    [Theory]
    [InlineData(@"C:\Users\exempel\plan.pdf")]
    [InlineData("c:/exempel/plan.pdf")]
    [InlineData(@"\\server\share\plan.pdf")]
    [InlineData("file:///home/exempel/plan.pdf")]
    [InlineData("FILE://host/plan.pdf")]
    public void A_source_string_that_looks_like_a_local_path_is_a_warning(string text)
    {
        var result = Validate(n => n["provenance"]["sources"][0]["uri"] = text);

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        var warning = Assert.Single(result.Warnings);
        Assert.Equal(IpxIssueCodes.LocalPath, warning.Code);
        Assert.Equal("/provenance/sources/0/uri", warning.Path);
    }

    [Theory]
    [InlineData("https://example.org/plan.pdf")]
    [InlineData("Plan: 2026/27")]
    [InlineData("See C:\\ in the middle")]
    [InlineData("ab:/not a drive")]
    [InlineData("a single \\ backslash")]
    public void A_source_string_that_is_not_a_local_path_is_not_warned_about(string text)
    {
        var result = Validate(n => n["provenance"]["sources"][0]["note"] = text);

        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void A_local_path_inside_ext_of_a_source_is_found_with_an_escaped_pointer()
    {
        var result = Validate(n => n["provenance"]["sources"][0]["ext"] = Parse("""{ "app.example": { "a/b": [ "D:\\exempel" ], "c~d": "ok" } }"""));

        var warning = Assert.Single(result.Warnings);
        Assert.Equal(IpxIssueCodes.LocalPath, warning.Code);
        Assert.Equal("/provenance/sources/0/ext/app.example/a~1b/0", warning.Path);
    }

    [Fact]
    public void A_path_outside_the_sources_is_not_looked_for()
    {
        var result = Validate(n => n["document"]["description"] = new JsonObject { ["en"] = @"C:\Users\exempel" });

        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void A_document_that_declares_1_0_cannot_use_what_1_1_added()
    {
        var result = Validate(n =>
        {
            n["formatVersion"] = "1.0.0";
            n["provenance"]["sources"][0]["acquisition"] = Parse("""{ "channel": "web", "retrievedOn": "2026-11-18" }""");
        });

        Assert.Contains(result.Errors, e => e.Code == IpxIssueCodes.Schema);
    }

    [Fact]
    public void A_document_that_declares_1_0_is_valid_without_a_version_warning()
    {
        var result = Validate(n => n["formatVersion"] = "1.0.3");

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.DoesNotContain(result.Warnings, w => w.Code == IpxIssueCodes.NewerMinorVersion);
    }

    [Fact]
    public void A_document_that_declares_1_1_is_not_newer_but_1_2_is()
    {
        var current = Validate(_ => { });
        var newer = Validate(n => n["formatVersion"] = "1.2.0");

        Assert.DoesNotContain(current.Warnings, w => w.Code == IpxIssueCodes.NewerMinorVersion);
        Assert.Contains(newer.Warnings, w => w.Code == IpxIssueCodes.NewerMinorVersion);
    }

    [Fact]
    public void Version_1_1_stays_strict_about_unknown_properties_and_values()
    {
        var property = Validate(n => n["provenance"]["sources"][0]["acquisition"] = Parse("""{ "channel": "web", "retrievedOn": "2026-11-18", "invented": 1 }"""));
        var value = Validate(n => n["provenance"]["holdings"] = Parse("""[ { "form": "preschool", "grade": "excellent" } ]"""));

        Assert.False(property.IsValid);
        Assert.False(value.IsValid);
    }

    [Fact]
    public void A_newer_minor_version_may_add_to_what_1_1_added()
    {
        var result = Validate(n =>
        {
            n["formatVersion"] = "1.2.0";
            n["provenance"]["sources"][0]["acquisition"] = Parse("""{ "channel": "carrier-pigeon", "retrievedOn": "2026-11-18", "addedInOneTwo": true }""");
        });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.Contains(result.Warnings, w => w.Code == IpxIssueCodes.NewerMinorVersion);
    }

    [Fact]
    public void A_newer_minor_version_is_still_checked_for_the_rules_of_1_1()
    {
        var result = Validate(n =>
        {
            n["formatVersion"] = "1.2.0";
            n["rows"][1]["refersTo"] = Parse("""["ghost"]""");
        });

        Assert.Contains(result.Errors, e => e.Code == IpxIssueCodes.MissingReference);
    }

    [Fact]
    public void A_complete_1_1_document_is_valid_and_survives_a_round_trip_in_canonical_form()
    {
        var text = TestFiles.Read("conformance/valid/source-with-acquisition-and-extraction.ipx.json");
        var document = IpxSerializer.Parse(text);

        var written = IpxSerializer.ToJson(document);
        var again = IpxSerializer.Parse(written);

        Assert.True(IpxValidator.Validate(document).IsValid);
        Assert.Equal(IpxCanonicalJson.Serialize(JsonNode.Parse(text)), IpxCanonicalJson.Serialize(again.Node));
        Assert.Equal(written, IpxSerializer.ToJson(again));
    }

    [Theory]
    [InlineData("conformance/valid/version-1-0-document-without-additions.ipx.json")]
    [InlineData("conformance/valid/reference-with-provenance.ipx.json")]
    [InlineData("conformance/valid/minimal-plan.ipx.json")]
    [InlineData("examples/school-plan.ipx.json")]
    public void A_1_0_document_is_unchanged_by_reading_and_writing_and_stays_1_0(string file)
    {
        var text = TestFiles.Read(file);

        var document = IpxSerializer.Parse(text);
        var written = IpxSerializer.ToJson(document);

        Assert.Equal("1.0.0", document.FormatVersion);
        Assert.Equal("1.0.0", (string)JsonNode.Parse(written)["formatVersion"]);
        Assert.Equal(IpxCanonicalJson.Serialize(JsonNode.Parse(text)), IpxCanonicalJson.Serialize(JsonNode.Parse(written)));
        Assert.Equal(IpxCanonicalJson.Sha256(JsonNode.Parse(text)), IpxCanonicalJson.Sha256(JsonNode.Parse(written)));
        Assert.Equal(written, IpxSerializer.ToJson(IpxSerializer.Parse(written)));
    }

    [Theory]
    [InlineData("conformance/valid/version-1-0-document-without-additions.ipx.json")]
    [InlineData("conformance/valid/reference-with-provenance.ipx.json")]
    [InlineData("examples/school-plan.ipx.json")]
    public void A_1_0_document_validates_without_warnings_about_its_version(string file)
    {
        var result = IpxValidator.Validate(IpxSerializer.Parse(TestFiles.Read(file)));

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.DoesNotContain(result.Warnings, w => w.Code == IpxIssueCodes.NewerMinorVersion);
    }

    [Fact]
    public void Typed_access_reads_what_1_1_added()
    {
        var document = IpxSerializer.Parse(TestFiles.Read("conformance/valid/source-with-acquisition-and-extraction.ipx.json"));

        var source = document.Provenance.Sources[0];
        Assert.Equal(IpxAcquisitionChannel.RecordsRequestEmail, source.Acquisition.Channel);
        Assert.Equal("2026-10-02", source.Acquisition.RetrievedOn);
        Assert.Equal("2026-09-28", source.Acquisition.RequestedOn);
        Assert.Equal("UN 2026/0123", source.Acquisition.RequestRef);
        Assert.Equal("registrator@example.org", source.Acquisition.Contact.Address);
        Assert.Equal(IpxExtractionMethod.Mixed, source.Extraction.Method);
        Assert.Equal("3-5", source.Extraction.Pages);
        Assert.Equal("2026-11-20", source.LastFetchedAt);
        Assert.Equal(IpxPlanScope.Namnd, document.Provenance.Plans[0].Scope);
    }

    [Fact]
    public void Typed_access_reads_rows_retention_holdings_and_missing_items()
    {
        var refers = IpxSerializer.Parse(TestFiles.Read("conformance/valid/row-refers-to-another-row.ipx.json"));
        var holdings = IpxSerializer.Parse(TestFiles.Read("conformance/valid/holdings-per-school-form.ipx.json"));
        var missing = IpxSerializer.Parse(TestFiles.Read("conformance/valid/missing-with-count-and-requestable.ipx.json"));
        var plans = IpxSerializer.Parse(TestFiles.Read("conformance/valid/plans-with-supersedes-and-validity.ipx.json"));
        var references = IpxSerializer.Parse(TestFiles.Read("conformance/valid/source-reference-with-extraction-and-row-sources.ipx.json"));

        Assert.Equal(["pupil-file", "pupil-record"], refers.Rows[2].RefersTo);
        Assert.Equal(IpxUnclearReason.RefersElsewhere, refers.Rows[1].Retention[0].UnclearReason);
        Assert.Null(refers.Rows[0].Retention[0].UnclearReason);
        Assert.Equal(IpxForm.CompulsorySchool, holdings.Provenance.Holdings[1].Form);
        Assert.Equal(IpxHoldingGrade.Partial, holdings.Provenance.Holdings[1].Grade);
        Assert.Equal(["p1"], holdings.Provenance.Holdings[0].Plans);
        Assert.Equal(214, missing.Provenance.Missing[1].Count);
        Assert.False(missing.Provenance.Missing[1].Requestable);
        Assert.Null(missing.Provenance.Missing[2].Requestable);
        Assert.Equal(["p2"], plans.Provenance.Plans[2].Supersedes);
        Assert.Equal("2025-07-01", plans.Provenance.Plans[2].ValidFrom);
        Assert.Null(plans.Provenance.Plans[2].ValidTo);
        Assert.Equal(2, references.Rows[0].Sources.Count);
        Assert.Equal(IpxExtractionMethod.Ocr, references.Rows[0].Source.Extraction.Method);
        Assert.Equal(IpxExtractionMethod.ManualTranscription, references.Rows[0].Sources[1].Extraction.Method);
    }

    private static IpxBuilder Builder() => new IpxBuilder(IpxKind.Reference).SetId("55555555-5555-4555-8555-555555555591").SetName("en", "Built").SetLanguage("sv");

    [Fact]
    public void The_builder_writes_what_1_1_added_in_the_order_of_the_schema_and_validates()
    {
        var builder = Builder()
            .AddSource("s1", "Plan", s =>
            {
                s.Extraction = new IpxExtraction { Method = IpxExtractionMethod.TextLayer };
                s.Acquisition = new IpxAcquisition { Channel = IpxAcquisitionChannel.Web, RetrievedOn = "2026-11-18" };
                s.LastFetchedAt = "2026-11-20";
                s.Uri = "https://example.org/plan.pdf";
            })
            .AddPlan("p1", "Old plan", p => p.ValidTo = "2022-12-31")
            .AddPlan("p2", "New plan", p =>
            {
                p.Supersedes.Add("p1");
                p.ValidFrom = "2023-01-01";
                p.Scope = IpxPlanScope.Namnd;
            })
            .AddHolding(IpxForm.Preschool, IpxHoldingGrade.Complete, h => h.Plans.Add("p2"))
            .AddHolding(IpxForm.CompulsorySchool, IpxHoldingGrade.None)
            .AddMissing("m1", "plan-not-public", m =>
            {
                m.Requestable = true;
                m.Count = 12;
            })
            .AddRow("r1", IpxRowKind.Rule, r =>
            {
                r.Plan = "p2";
                r.Retention.Add(IpxRetention.Retain());
                r.Source = new IpxSourceRef { Ref = "s1", Extraction = new IpxExtraction { Method = IpxExtractionMethod.Ocr } };
                r.Sources.Add(new IpxSourceRef { Ref = "s1", Page = 3 });
            })
            .AddRow("r2", IpxRowKind.Rule, r =>
            {
                r.Retention.Add(new IpxRetention { Disposition = IpxDisposition.Unclear, UnclearReason = IpxUnclearReason.RefersElsewhere });
                r.RefersTo.Add("r1");
            });

        var document = builder.BuildValidated();

        var json = JsonNode.Parse(IpxSerializer.ToJson(document));
        Assert.Equal("1.1.0", (string)json["formatVersion"]);
        Assert.Equal(["id", "uri", "title", "lastFetchedAt", "acquisition", "extraction"], ((JsonObject)json["provenance"]["sources"][0]).Select(x => x.Key));
        Assert.Equal(["id", "name", "scope", "supersedes", "validFrom"], ((JsonObject)json["provenance"]["plans"][1]).Select(x => x.Key));
        Assert.Equal(["id", "kind", "count", "requestable"], ((JsonObject)json["provenance"]["missing"][0]).Select(x => x.Key));
        Assert.Equal(["sources", "plans", "holdings", "missing"], ((JsonObject)json["provenance"]).Select(x => x.Key));
        Assert.Equal(["id", "rowKind", "plan", "forms", "retention", "source", "sources"], ((JsonObject)json["rows"][0]).Select(x => x.Key));
        Assert.Equal(["id", "rowKind", "forms", "retention", "refersTo"], ((JsonObject)json["rows"][1]).Select(x => x.Key));
        Assert.Equal(["form", "grade", "plans"], ((JsonObject)json["provenance"]["holdings"][0]).Select(x => x.Key));
    }

    [Fact]
    public void The_builder_rejects_a_second_source_plan_holding_form_or_missing_item_with_the_same_key()
    {
        var builder = Builder()
            .AddSource("s1", "Plan")
            .AddPlan("p1", "Plan")
            .AddHolding(IpxForm.Preschool, IpxHoldingGrade.None)
            .AddMissing("m1", "other");

        Assert.Throws<ArgumentException>(() => builder.AddSource("s1", "Again"));
        Assert.Throws<ArgumentException>(() => builder.AddPlan("p1", "Again"));
        Assert.Throws<ArgumentException>(() => builder.AddHolding(IpxForm.Preschool, IpxHoldingGrade.Partial));
        Assert.Throws<ArgumentException>(() => builder.AddMissing("m1", "other"));
        Assert.Throws<ArgumentException>(() => builder.AddSource(null, "No id"));
        Assert.Throws<ArgumentException>(() => builder.AddHolding(new IpxHolding { Grade = IpxHoldingGrade.None }));
    }

    [Fact]
    public void The_builder_adds_copies_of_what_it_is_given()
    {
        var source = new IpxSource { Id = "s1", Title = "Plan" };
        var holding = new IpxHolding { Form = IpxForm.Preschool, Grade = IpxHoldingGrade.None };
        var builder = Builder().AddSource(source).AddHolding(holding);

        source.Title = "Changed";
        holding.Grade = IpxHoldingGrade.Complete;
        var document = builder.Build();

        Assert.Equal("Plan", document.Provenance.Sources[0].Title);
        Assert.Equal(IpxHoldingGrade.None, document.Provenance.Holdings[0].Grade);
    }

    [Fact]
    public void BuildValidated_refuses_what_the_validator_refuses()
    {
        var builder = Builder()
            .AddPlan("p1", "Plan", p => p.Supersedes.Add("p1"))
            .AddRow("r1", IpxRowKind.Rule, r =>
            {
                r.Retention.Add(IpxRetention.Retain());
                r.RefersTo.Add("r1");
            });

        var exception = Assert.Throws<IpxValidationException>(() => builder.BuildValidated());

        Assert.Equal(2, exception.Result.Errors.Count(e => e.Code == IpxIssueCodes.SelfReference));
    }

    [Fact]
    public void The_wire_names_of_the_new_enumerations_round_trip()
    {
        foreach (var value in Enum.GetValues<IpxAcquisitionChannel>()) Assert.True(IpxWire.TryParse<IpxAcquisitionChannel>(IpxWire.ToWire(value), out var parsed) && parsed == value);
        foreach (var value in Enum.GetValues<IpxExtractionMethod>()) Assert.True(IpxWire.TryParse<IpxExtractionMethod>(IpxWire.ToWire(value), out var parsed) && parsed == value);
        foreach (var value in Enum.GetValues<IpxUnclearReason>()) Assert.True(IpxWire.TryParse<IpxUnclearReason>(IpxWire.ToWire(value), out var parsed) && parsed == value);
        foreach (var value in Enum.GetValues<IpxHoldingGrade>()) Assert.True(IpxWire.TryParse<IpxHoldingGrade>(IpxWire.ToWire(value), out var parsed) && parsed == value);
        foreach (var value in Enum.GetValues<IpxPlanScope>()) Assert.True(IpxWire.TryParse<IpxPlanScope>(IpxWire.ToWire(value), out var parsed) && parsed == value);
    }

    [Fact]
    public void A_value_the_library_does_not_know_reads_as_null_and_stays_in_the_document()
    {
        var node = (JsonObject)JsonNode.Parse(Base);
        node["formatVersion"] = "1.2.0";
        node["rows"][1]["retention"][0]["unclearReason"] = "added-in-one-two";
        var document = new IpxDocument(node);

        Assert.Null(document.Rows[1].Retention[0].UnclearReason);
        Assert.Contains("added-in-one-two", IpxSerializer.ToJson(document), StringComparison.Ordinal);
    }
}
