using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchoolERP.Application.Common.Exceptions;

namespace SchoolERP.Application.Modules.Reports.Designer;

/// <summary>
/// The report design format, version 1 (designer/templateSchema.js): what the visual designer saves and the renderer reads.
/// { version: 1, title, dataset, page: { size, orientation, margins }, filters, sort, groupBy, bands: { name: { height, elements } } }
/// </summary>
internal static partial class TemplateSchema
{
    public static readonly string[] BandNames = ["reportHeader", "pageHeader", "groupHeader", "detail", "groupFooter", "reportFooter", "pageFooter"];
    private static readonly string[] ElementTypes = ["text", "field", "summary", "formula", "pageNumber", "line", "box", "image"];
    private static readonly string[] SummaryFuncs = ["sum", "count", "avg", "min", "max"];
    private static readonly string[] Formats = ["text", "number", "currency", "date"];
    private static readonly string[] FilterOps = ["contains", "equals", "not_equals", "greater", "less", "empty", "not_empty", "on_or_after", "on_or_before"];

    public static readonly Dictionary<string, (double W, double H)> PageSizes = new()
    {
        ["A3"] = (841.89, 1190.55),
        ["A4"] = (595.28, 841.89),
        ["A5"] = (419.53, 595.28),
        ["Letter"] = (612, 792),
        ["Legal"] = (612, 1008),
    };

    private const int MaxElementsPerBand = 120;
    private const int MaxBandHeight = 600;
    private const int MaxImageBytes = 400 * 1024;

    [GeneratedRegex(@"^data:image/(png|jpeg|jpg);base64,[A-Za-z0-9+/=]+$")]
    private static partial Regex ImageDataUrl();

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex Color();

    private static HttpException Fail(string path, string message) => HttpException.BadRequest($"{path}: {message}");

    public sealed record Geometry(double Width, double Height, double[] Margins, double ContentWidth);

    /// <summary>Page size in points, with the orientation applied.</summary>
    public static Geometry PageGeometry(JsonObject? page)
    {
        var size = JsValues.Str(page?["size"]);
        var (w, h) = size is not null && PageSizes.TryGetValue(size, out var s) ? s : PageSizes["A4"];
        var (width, height) = JsValues.Str(page?["orientation"]) == "landscape" ? (h, w) : (w, h);
        var margins = page?["margins"] is JsonArray m ? Enumerable.Range(0, 4).Select(i => i < m.Count ? JsValues.Coerce(m[i]) : double.NaN).ToArray() : [28, 28, 28, 28];
        return new Geometry(width, height, margins, width - margins[0] - margins[2]);
    }

    private static bool Has(JsonObject o, string key) => o.ContainsKey(key);

    private static void CheckElement(JsonNode? node, JsonObject band, string bandName, HashSet<string> columns, Geometry geo, string path)
    {
        if (node is not JsonObject el) throw Fail(path, "must be an object");
        var type = JsValues.Str(el["type"]);
        if (type is null || !ElementTypes.Contains(type)) throw Fail(path, $"unknown element type “{JsValues.Text(JsValues.FromNode(el["type"]))}”");
        foreach (var k in new[] { "x", "y", "width", "height" })
            if (double.IsNaN(JsValues.Num(el[k]))) throw Fail(path, $"{k} must be a number");
        double x = JsValues.Num(el["x"]), y = JsValues.Num(el["y"]), width = JsValues.Num(el["width"]), height = JsValues.Num(el["height"]);
        if (x < 0 || y < 0 || width < 0 || height < 0) throw Fail(path, "position and size cannot be negative");
        if (x + width > geo.ContentWidth + 0.5) throw Fail(path, "sticks out past the right margin of the page");
        var bandHeight = JsValues.Coerce(band["height"]);
        if (type != "line" && y + height > bandHeight + 0.5)
            throw Fail(path, $"does not fit inside the {bandName} band ({JsValues.Text(JsValues.FromNode(band["height"]))} pt high)");
        if (Has(el, "color") && !Color().IsMatch(JsValues.Str(el["color"]) ?? "")) throw Fail(path, "color must look like #1a2b3c");
        if (Has(el, "fill") && !Color().IsMatch(JsValues.Str(el["fill"]) ?? "")) throw Fail(path, "fill must look like #1a2b3c");
        if (Has(el, "size") && !(JsValues.Coerce(el["size"]) is var size && size >= 5 && size <= 72)) throw Fail(path, "font size must be between 5 and 72");
        if (Has(el, "align") && JsValues.Str(el["align"]) is not ("left" or "center" or "right")) throw Fail(path, "align must be left, center or right");
        if (Has(el, "format") && !Formats.Contains(JsValues.Str(el["format"]))) throw Fail(path, $"format must be one of {string.Join(", ", Formats)}");

        if (type == "text")
        {
            var text = JsValues.Str(el["text"]) ?? throw Fail(path, "text needs a text value");
            if (text.Length > 500) throw Fail(path, "text is too long (500 characters at most)");
        }
        if (type is "field" or "summary")
        {
            var field = JsValues.Str(el["field"]);
            if (field is null || !columns.Contains(field)) throw Fail(path, $"unknown field “{JsValues.Text(JsValues.FromNode(el["field"]))}”");
        }
        if (type == "summary")
        {
            if (!SummaryFuncs.Contains(JsValues.Str(el["func"]))) throw Fail(path, $"func must be one of {string.Join(", ", SummaryFuncs)}");
            var scope = JsValues.Str(el["scope"]);
            if (scope is not ("group" or "report")) throw Fail(path, "scope must be group or report");
            if (scope == "group" && bandName is not ("groupHeader" or "groupFooter"))
                throw Fail(path, "a group total can only sit in the group header or footer");
        }
        if (type == "formula")
        {
            var expr = JsValues.Str(el["expr"]) ?? throw Fail(path, "a formula needs its expression");
            try
            {
                // a bare field means something only in the detail band, where there is one row
                Formula.Check(Formula.Parse(expr), columns, bandName == "detail");
            }
            catch (FormulaException e)
            {
                throw Fail(path, e.Message);
            }
        }
        if (type == "pageNumber" && bandName is not ("pageHeader" or "pageFooter"))
            throw Fail(path, "page numbers can only sit in the page header or page footer");
        if (type == "field" && bandName is "pageHeader" or "pageFooter" or "reportHeader" or "reportFooter")
            throw Fail(path, "a data field belongs in the detail or group bands");
        if (type == "image")
        {
            if (JsValues.Str(el["source"]) == "schoolLogo") return;
            var data = JsValues.Str(el["data"]);
            if (data is null || !ImageDataUrl().IsMatch(data))
                throw Fail(path, "an image must be a PNG or JPEG pasted in (a data: URL), not a link or a file path");
            if (data.Length * 0.75 > MaxImageBytes) throw Fail(path, $"image is larger than {MaxImageBytes / 1024} KB");
        }
    }

    /// <summary>Checks a design against its dataset's columns; a 400 names the path of the first problem.</summary>
    public static JsonObject Validate(JsonNode? node, IEnumerable<string> columnList)
    {
        if (node is not JsonObject tpl) throw Fail("design", "is missing");
        if (JsValues.Num(tpl["version"]) != 1) throw Fail("version", "must be 1");
        var columns = columnList.ToHashSet();
        if (!JsValues.TruthyNode(tpl["dataset"]) || columns.Count == 0) throw Fail("dataset", "choose a dataset");

        var page = tpl["page"] as JsonObject ?? [];
        if (Has(page, "size") && !(JsValues.Str(page["size"]) is { } ps && PageSizes.ContainsKey(ps)))
            throw Fail("page.size", $"must be one of {string.Join(", ", PageSizes.Keys)}");
        if (Has(page, "orientation") && JsValues.Str(page["orientation"]) is not ("portrait" or "landscape"))
            throw Fail("page.orientation", "must be portrait or landscape");
        if (Has(page, "margins") && !(page["margins"] is JsonArray m && m.Count == 4 && m.All(v => JsValues.Coerce(v) is var d && d >= 0 && d <= 150)))
            throw Fail("page.margins", "must be four numbers from 0 to 150");
        var geo = PageGeometry(page);

        var groupBy = tpl["groupBy"];
        if (JsValues.TruthyNode(groupBy) && !columns.Contains(JsValues.Str(groupBy) ?? "\0"))
            throw Fail("groupBy", $"unknown field “{JsValues.Text(JsValues.FromNode(groupBy))}”");
        var sort = tpl["sort"] as JsonArray ?? [];
        for (var i = 0; i < sort.Count; i++)
        {
            var s = sort[i] as JsonObject ?? [];
            if (!columns.Contains(JsValues.Str(s["field"]) ?? "\0")) throw Fail($"sort[{i}]", $"unknown field “{JsValues.Text(JsValues.FromNode(s["field"]))}”");
            if (Has(s, "dir") && JsValues.Str(s["dir"]) is not ("asc" or "desc")) throw Fail($"sort[{i}]", "dir must be asc or desc");
        }
        if (sort.Count > 3) throw Fail("sort", "use at most 3 sort fields");
        var filters = tpl["filters"] as JsonArray ?? [];
        for (var i = 0; i < filters.Count; i++)
        {
            var f = filters[i] as JsonObject ?? [];
            if (!columns.Contains(JsValues.Str(f["column"]) ?? "\0")) throw Fail($"filters[{i}]", $"unknown column “{JsValues.Text(JsValues.FromNode(f["column"]))}”");
            if (!FilterOps.Contains(JsValues.Str(f["op"]))) throw Fail($"filters[{i}]", "unknown filter type");
        }
        if (filters.Count > 10) throw Fail("filters", "use at most 10 filters");

        var bands = tpl["bands"] as JsonObject ?? [];
        foreach (var (name, _) in bands)
            if (!BandNames.Contains(name)) throw Fail($"bands.{name}", "unknown band");
        if (!JsValues.TruthyNode(bands["detail"])) throw Fail("bands.detail", "a report needs a detail band, the one repeated for every row");
        if ((JsValues.TruthyNode(bands["groupHeader"]) || JsValues.TruthyNode(bands["groupFooter"])) && !JsValues.TruthyNode(groupBy))
            throw Fail("groupBy", "choose a group field to use group bands");

        foreach (var name in BandNames)
        {
            if (!JsValues.TruthyNode(bands[name])) continue;
            var band = bands[name] as JsonObject ?? [];
            var height = JsValues.Coerce(band["height"]);
            if (!(height > 0 && height <= MaxBandHeight)) throw Fail($"bands.{name}.height", $"must be between 1 and {MaxBandHeight}");
            if (band["elements"] is not JsonArray elements) throw Fail($"bands.{name}.elements", "must be a list");
            if (elements.Count > MaxElementsPerBand) throw Fail($"bands.{name}.elements", $"at most {MaxElementsPerBand} items per band");
            for (var i = 0; i < elements.Count; i++) CheckElement(elements[i], band, name, columns, geo, $"bands.{name}.elements[{i}]");
        }
        return tpl;
    }

    /// <summary>Every column a design reads: the data it shows, groups by or sorts on.</summary>
    public static List<string> ColumnsUsed(JsonObject tpl)
    {
        var used = new List<string>();
        void Add(string? f)
        {
            if (!string.IsNullOrEmpty(f) && !used.Contains(f)) used.Add(f);
        }
        if (JsValues.TruthyNode(tpl["groupBy"])) Add(JsValues.Str(tpl["groupBy"]));
        foreach (var s in tpl["sort"] as JsonArray ?? []) Add(JsValues.Str(s?["field"]));
        foreach (var (_, band) in tpl["bands"] as JsonObject ?? [])
            foreach (var el in band?["elements"] as JsonArray ?? [])
            {
                if (JsValues.Str(el?["field"]) is { } f) Add(f);
                if (JsValues.Str(el?["type"]) == "formula") foreach (var x in Formula.FieldsOf(Formula.Parse(JsValues.Str(el?["expr"])))) Add(x);
            }
        return used;
    }
}
