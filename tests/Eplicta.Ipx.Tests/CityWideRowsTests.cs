using Eplicta.Ipx.Comparison;
using Eplicta.Ipx.Tool;

namespace Eplicta.Ipx.Tests;

public sealed class CityWideRowsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ipx-citywide-" + Guid.NewGuid().ToString("N"));

    public CityWideRowsTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, true);
    }

    private static IpxDocument Taxonomy()
    {
        var builder = new IpxBuilder(IpxKind.Taxonomy).SetName("en", "Tree").SetLanguage("en");
        builder.AddNode("leaf-a", n =>
        {
            n.NodeKind = "leaf";
            n.Form = IpxForm.CompulsorySchool;
            n.Title = IpxText.Create("en", "Admission");
        });
        builder.AddNode("leaf-b", n =>
        {
            n.NodeKind = "leaf";
            n.Form = IpxForm.CompulsorySchool;
            n.Title = IpxText.Create("en", "Grades");
        });
        builder.AddNode("leaf-c", n =>
        {
            n.NodeKind = "leaf";
            n.Form = IpxForm.CompulsorySchool;
            n.Title = IpxText.Create("en", "Attendance");
        });
        return builder.Build();
    }

    private static IpxDocument Reference()
    {
        var builder = new IpxBuilder(IpxKind.Reference).SetName("en", "Exempelkommun").SetLanguage("sv")
            .AddPlan("committee", "Utbildningsnämndens plan", p => p.Scope = IpxPlanScope.Namnd)
            .AddPlan("city", "Kommunens plan", p => p.Scope = IpxPlanScope.Kommunovergripande)
            .AddPlan("unscoped", "A plan with no stated scope");
        builder.AddRow(Row("own", "leaf-a", "committee"));
        builder.AddRow(Row("citywide", "leaf-b", "city"));
        builder.AddRow(Row("unknown", "leaf-c", "unscoped"));
        builder.AddRow(Row("noplan", "leaf-c", null));
        return builder.Build();
    }

    private static IpxRow Row(string id, string node, string plan)
    {
        var row = new IpxRow { Id = id, Plan = plan };
        row.Forms.Add(IpxForm.CompulsorySchool);
        row.Retention.Add(IpxRetention.Dispose(5, IpxPeriodUnit.Year, IpxTrigger.CaseClosed));
        row.Mappings.Add(new IpxMapping { TaxonomyNode = node, Relation = IpxRelation.Exact });
        return row;
    }

    [Fact]
    public void The_scope_of_a_row_is_the_scope_of_its_plan()
    {
        var document = Reference();

        Assert.Equal(IpxPlanScope.Namnd, document.ScopeOf(document.Rows[0]));
        Assert.Equal(IpxPlanScope.Kommunovergripande, document.ScopeOf(document.Rows[1]));
        Assert.Null(document.ScopeOf(document.Rows[2]));
        Assert.Null(document.ScopeOf(document.Rows[3]));
    }

    [Fact]
    public void Only_a_row_of_a_city_wide_plan_is_city_wide()
    {
        var document = Reference();

        Assert.Equal(["citywide"], document.Rows.Where(document.IsCityWide).Select(x => x.Id));
    }

    [Fact]
    public void Rows_excluding_city_wide_keeps_rows_whose_scope_is_not_known()
    {
        var document = Reference();

        Assert.Equal(["own", "unknown", "noplan"], document.RowsExcludingCityWide().Select(x => x.Id));
    }

    [Fact]
    public void A_document_with_no_provenance_has_no_city_wide_rows()
    {
        var document = new IpxBuilder(IpxKind.Plan).SetName("en", "Plan").SetLanguage("en").AddRow(Row("r1", "leaf-a", "p1")).Build();

        Assert.DoesNotContain(document.Rows, row => document.IsCityWide(row));
    }

    [Fact]
    public void The_comparer_counts_city_wide_rows_by_default_as_it_always_did()
    {
        var comparison = IpxComparer.Compare(Taxonomy(), [Reference()]);

        Assert.All(comparison.Lines, line => Assert.True(line.Cells[0].HasRule));
    }

    [Fact]
    public void The_comparer_can_leave_city_wide_rows_out()
    {
        var comparison = IpxComparer.Compare(Taxonomy(), [Reference()], new IpxCompareOptions { ExcludeCityWideRows = true });

        Assert.Equal([true, false, true], comparison.Lines.Select(x => x.Cells[0].HasRule));
    }

    [Fact]
    public void The_coverage_command_counts_every_row_unless_asked_to_leave_city_wide_rows_out()
    {
        var taxonomy = Save("taxonomy.ipx.json", Taxonomy());
        var reference = Save("reference.ipx.json", Reference());

        var all = Run("coverage", taxonomy, reference);
        var own = Run("coverage", taxonomy, reference, "--exclude-city-wide");

        Assert.Equal(0, all.Code);
        Assert.Contains("3/3", all.Out);
        Assert.Equal(0, own.Code);
        Assert.Contains("2/3", own.Out);
    }

    [Fact]
    public void The_coverage_usage_describes_the_flag()
    {
        var (code, output) = Run("help", "coverage");

        Assert.Equal(0, code);
        Assert.Contains("--exclude-city-wide", output);
    }

    private string Save(string name, IpxDocument document)
    {
        var path = Path.Combine(_directory, name);
        File.WriteAllText(path, IpxSerializer.ToJson(document));
        return path;
    }

    private static (int Code, string Out) Run(params string[] args)
    {
        var output = new StringWriter();
        var code = IpxCommandLine.Run(args, output, new StringWriter(), false);
        return (code, output.ToString());
    }
}
