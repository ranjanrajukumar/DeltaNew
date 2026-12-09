using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SchoolERP.Application.Modules.Reports.Designer;

/// <summary>A formula that cannot be read or does not fit the data.</summary>
internal sealed class FormulaException(string message) : Exception(message);

/// <summary>
/// Report formulas (designer/formula.js): a small language parsed by hand into a tree and evaluated by walking it, never run as code.
/// Arithmetic + - * / %, comparisons, &amp;&amp; || !, 'text', and if, round, abs, upper, lower, len, concat, percent, sum, avg, min, max, count.
/// </summary>
internal static partial class Formula
{
    public const int MaxLength = 300;
    private const int MaxNodes = 120;
    private const int MaxDepth = 24;

    public abstract record Node;
    public sealed record Num(double V) : Node;
    public sealed record Str(string V) : Node;
    public sealed record Name(string V) : Node;
    public sealed record Unary(string Op, Node A) : Node;
    public sealed record Bin(string Op, Node A, Node B) : Node;
    public sealed record Call(string Fn, List<Node> Args) : Node;

    private sealed record Token(string Type, string Text, double Number, int At);

    private static FormulaException Fail(string message) => new(message);

    private static readonly string[] Operators = ["&&", "||", ">=", "<=", "==", "!=", "+", "-", "*", "/", "%", ">", "<", "!", "(", ")", ","];

    [GeneratedRegex(@"\G(?:\d+\.?\d*|\.\d+)")]
    private static partial Regex NumberRx();

    [GeneratedRegex(@"\G[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex NameRx();

    private static List<Token> Tokenize(string? text)
    {
        if (text is null || text.Trim() == "") throw Fail("The formula is empty");
        if (text.Length > MaxLength) throw Fail($"The formula is too long ({MaxLength} characters at most)");
        var tokens = new List<Token>();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c))
            {
                i += 1;
                continue;
            }
            if (c == '\'')
            {
                var j = text.IndexOf('\'', i + 1);
                if (j < 0) throw Fail("A piece of text is missing its closing quote (')");
                tokens.Add(new Token("string", text[(i + 1)..j], 0, i));
                i = j + 1;
                continue;
            }
            if (char.IsAsciiDigit(c) || c == '.')
            {
                var m = NumberRx().Match(text, i);
                if (m.Success)
                {
                    tokens.Add(new Token("number", m.Value, double.Parse(m.Value, CultureInfo.InvariantCulture), i));
                    i += m.Length;
                    continue;
                }
            }
            if (char.IsAsciiLetter(c) || c == '_')
            {
                var m = NameRx().Match(text, i);
                tokens.Add(new Token("name", m.Value, 0, i));
                i += m.Length;
                continue;
            }
            var op = Operators.FirstOrDefault(o => string.CompareOrdinal(text, i, o, 0, o.Length) == 0);
            if (op is null) throw Fail($"Unexpected “{c}” at position {i + 1}");
            tokens.Add(new Token("op", op, 0, i));
            i += op.Length;
        }
        return tokens;
    }

    private static readonly Dictionary<string, int> Precedence = new()
    {
        ["||"] = 1, ["&&"] = 2, ["=="] = 3, ["!="] = 3, ["<"] = 4, [">"] = 4, ["<="] = 4, [">="] = 4,
        ["+"] = 5, ["-"] = 5, ["*"] = 6, ["/"] = 6, ["%"] = 6,
    };

    public static Node Parse(string? text)
    {
        var tokens = Tokenize(text);
        var pos = 0;
        var nodes = 0;
        Token? Peek() => pos < tokens.Count ? tokens[pos] : null;
        Token? Take() => pos < tokens.Count ? tokens[pos++] : null;
        bool IsOp(string v) => Peek() is { Type: "op" } t && t.Text == v;
        void Count()
        {
            if (++nodes > MaxNodes) throw Fail("The formula is too complicated");
        }

        Node Primary(int depth)
        {
            if (depth > MaxDepth) throw Fail("The formula is nested too deeply");
            var t = Take() ?? throw Fail("The formula ends too soon");
            Count();
            if (t.Type == "number") return new Num(t.Number);
            if (t.Type == "string") return new Str(t.Text);
            if (t is { Type: "op", Text: "(" })
            {
                var inner = Expression(0, depth + 1);
                if (!IsOp(")")) throw Fail("A bracket is not closed");
                Take();
                return inner;
            }
            if (t is { Type: "op", Text: "-" or "!" }) return new Unary(t.Text, Primary(depth + 1));
            if (t.Type == "name")
            {
                if (IsOp("("))
                {
                    Take();
                    var args = new List<Node>();
                    if (!IsOp(")"))
                    {
                        do args.Add(Expression(0, depth + 1));
                        while (IsOp(",") && Take() is not null);
                    }
                    if (!IsOp(")")) throw Fail($"The brackets of {t.Text}( ) are not closed");
                    Take();
                    return new Call(t.Text, args);
                }
                return new Name(t.Text);
            }
            throw Fail($"Unexpected “{t.Text}” at position {t.At + 1}");
        }

        Node Expression(int min, int depth)
        {
            var left = Primary(depth);
            for (;;)
            {
                var t = Peek();
                if (t is not { Type: "op" } || !Precedence.TryGetValue(t.Text, out var p) || p < min) return left;
                Take();
                Count();
                left = new Bin(t.Text, left, Expression(p + 1, depth + 1));
            }
        }

        var tree = Expression(0, 0);
        if (pos < tokens.Count) throw Fail($"Unexpected “{tokens[pos].Text}” at position {tokens[pos].At + 1}");
        return tree;
    }

    private static readonly HashSet<string> Aggregates = ["sum", "avg", "min", "max", "count"];

    private static readonly Dictionary<string, (int Min, int Max)> Functions = new()
    {
        ["if"] = (3, 3), ["round"] = (1, 2), ["abs"] = (1, 1), ["upper"] = (1, 1), ["lower"] = (1, 1), ["len"] = (1, 1),
        ["concat"] = (1, 10), ["percent"] = (2, 2), ["sum"] = (1, 1), ["avg"] = (1, 1), ["min"] = (1, 1), ["max"] = (1, 1),
        ["count"] = (0, 0),
    };

    /// <summary>Checks a parsed formula: known functions with the right number of values, and only real columns.</summary>
    public static Node Check(Node tree, IEnumerable<string> columns, bool rowContext)
    {
        var known = columns.ToHashSet();
        void Walk(Node n, bool insideAggregate)
        {
            switch (n)
            {
                case Num or Str:
                    return;
                case Name name:
                    if (!known.Contains(name.V)) throw Fail($"“{name.V}” is not a field of this data");
                    if (!rowContext && !insideAggregate)
                        throw Fail($"“{name.V}” has no single value here. Use sum({name.V}), avg({name.V}), min({name.V}) or max({name.V})");
                    return;
                case Unary u:
                    Walk(u.A, insideAggregate);
                    return;
                case Bin b:
                    Walk(b.A, insideAggregate);
                    Walk(b.B, insideAggregate);
                    return;
                case Call call:
                    if (!Functions.TryGetValue(call.Fn, out var spec))
                        throw Fail($"“{call.Fn}” is not a function. Available: {string.Join(", ", Functions.Keys)}");
                    if (call.Args.Count < spec.Min || call.Args.Count > spec.Max)
                        throw Fail($"{call.Fn}( ) takes {(spec.Min == spec.Max ? $"{spec.Min}" : $"{spec.Min} to {spec.Max}")} value(s), not {call.Args.Count}");
                    if (Aggregates.Contains(call.Fn) && call.Fn != "count")
                    {
                        if (call.Args[0] is not Name) throw Fail($"{call.Fn}( ) works on a field, for example {call.Fn}(amount)");
                        Walk(call.Args[0], true);
                        return;
                    }
                    foreach (var a in call.Args) Walk(a, insideAggregate);
                    return;
                default:
                    throw Fail("Unknown formula part");
            }
        }
        Walk(tree, false);
        return tree;
    }

    /// <summary>Where a formula is evaluated: the current row, the group's rows, all rows, and whether it sits in a group band.</summary>
    public sealed record Context(IReadOnlyDictionary<string, object?>? Row, IReadOnlyList<IReadOnlyDictionary<string, object?>>? GroupRows,
        IReadOnlyList<IReadOnlyDictionary<string, object?>> All, bool InGroupBand);

    /// <summary>Evaluates a checked tree: a number, text or bool; what cannot be worked out gives ''.</summary>
    public static object? Evaluate(Node tree, Context ctx)
    {
        var rowsForAggregate = ctx.InGroupBand ? ctx.GroupRows ?? ctx.All : ctx.All;
        object Aggregate(string name, string? field)
        {
            if (name == "count") return (double)rowsForAggregate.Count;
            var values = rowsForAggregate.Select(r => field is not null && r.TryGetValue(field, out var v) ? v : "")
                .Where(JsValues.IsNumeric).Select(JsValues.ToNumber).ToList();
            if (values.Count == 0) return "";
            return name switch
            {
                "sum" => values.Sum(),
                "avg" => values.Sum() / values.Count,
                "min" => values.Min(),
                _ => values.Max(),
            };
        }
        static object Clean(double v) => double.IsFinite(v) ? v : "";

        object? Go(Node n)
        {
            switch (n)
            {
                case Num num:
                    return num.V;
                case Str s:
                    return s.V;
                case Name name:
                    return ctx.Row is not null && ctx.Row.TryGetValue(name.V, out var rv) ? rv ?? "" : "";
                case Unary u:
                {
                    var a = Go(u.A);
                    if (u.Op == "!") return !JsValues.Truthy(a);
                    return JsValues.IsNumeric(a) ? -JsValues.ToNumber(a) : "";
                }
                case Bin b:
                {
                    var a = Go(b.A);
                    if (b.Op == "&&") return JsValues.Truthy(a) && JsValues.Truthy(Go(b.B));
                    if (b.Op == "||") return JsValues.Truthy(a) || JsValues.Truthy(Go(b.B));
                    var c = Go(b.B);
                    if (b.Op == "+" && (!JsValues.IsNumeric(a) || !JsValues.IsNumeric(c)) && (a is string || c is string))
                        return JsValues.Text(a) + JsValues.Text(c);
                    if (b.Op is "==" or "!=")
                    {
                        var same = JsValues.IsNumeric(a) && JsValues.IsNumeric(c)
                            ? JsValues.ToNumber(a) == JsValues.ToNumber(c)
                            : string.Equals(JsValues.Text(a).ToLowerInvariant(), JsValues.Text(c).ToLowerInvariant(), StringComparison.Ordinal);
                        return b.Op == "==" ? same : !same;
                    }
                    if (b.Op is "<" or ">" or "<=" or ">=")
                    {
                        int cmp;
                        if (JsValues.IsNumeric(a) && JsValues.IsNumeric(c))
                        {
                            double x0 = JsValues.ToNumber(a), y0 = JsValues.ToNumber(c);
                            cmp = x0 < y0 ? -1 : x0 > y0 ? 1 : 0;
                        }
                        else cmp = string.CompareOrdinal(JsValues.Text(a), JsValues.Text(c));
                        return b.Op switch { "<" => cmp < 0, ">" => cmp > 0, "<=" => cmp <= 0, _ => cmp >= 0 };
                    }
                    var x = JsValues.IsNumeric(a) ? JsValues.ToNumber(a) : double.NaN;
                    var y = JsValues.IsNumeric(c) ? JsValues.ToNumber(c) : double.NaN;
                    if (double.IsNaN(x) || double.IsNaN(y)) return "";
                    return b.Op switch
                    {
                        "+" => Clean(x + y),
                        "-" => Clean(x - y),
                        "*" => Clean(x * y),
                        "/" => y == 0 ? "" : Clean(x / y),
                        _ => y == 0 ? "" : Clean(x % y),
                    };
                }
                case Call call:
                {
                    var f = call.Fn;
                    if (Aggregates.Contains(f)) return Aggregate(f, call.Args.Count > 0 && call.Args[0] is Name nm ? nm.V : null);
                    if (f == "if") return JsValues.Truthy(Go(call.Args[0])) ? Go(call.Args[1]) : Go(call.Args[2]);
                    var a = call.Args.Select(Go).ToList();
                    double N(int i) => i < a.Count && JsValues.IsNumeric(a[i]) ? JsValues.ToNumber(a[i]) : double.NaN;
                    switch (f)
                    {
                        case "round":
                        {
                            var x = N(0);
                            if (double.IsNaN(x)) return "";
                            var dRaw = a.Count > 1 ? N(1) : 0;
                            var d = (int)Math.Min(8, Math.Max(0, double.IsNaN(dRaw) ? 0 : Math.Truncate(dRaw)));
                            var k = Math.Pow(10, d);
                            return Math.Floor((x + 2.220446049250313e-16) * k + 0.5) / k;
                        }
                        case "abs":
                            return JsValues.IsNumeric(a[0]) ? Math.Abs(JsValues.ToNumber(a[0])) : "";
                        case "upper":
                            return JsValues.Text(a[0]).ToUpperInvariant();
                        case "lower":
                            return JsValues.Text(a[0]).ToLowerInvariant();
                        case "len":
                            return (double)JsValues.Text(a[0]).Length;
                        case "concat":
                            return string.Concat(a.Select(JsValues.Text));
                        case "percent":
                        {
                            double x = N(0), y = N(1);
                            return double.IsNaN(x) || double.IsNaN(y) || y == 0 ? "" : x / y * 100;
                        }
                        default:
                            return "";
                    }
                }
                default:
                    return "";
            }
        }
        return Go(tree);
    }

    private static readonly ConcurrentDictionary<string, Node> Parsed = new();

    /// <summary>Parses once per distinct formula.</summary>
    public static Node Compile(string? text)
    {
        if (text is not null && Parsed.TryGetValue(text, out var tree)) return tree;
        tree = Parse(text);
        if (Parsed.Count > 500) Parsed.Clear();
        Parsed[text!] = tree;
        return tree;
    }

    /// <summary>The field names a formula reads.</summary>
    public static HashSet<string> FieldsOf(Node tree, HashSet<string>? found = null)
    {
        found ??= [];
        switch (tree)
        {
            case Name n:
                found.Add(n.V);
                break;
            case Unary u:
                FieldsOf(u.A, found);
                break;
            case Bin b:
                FieldsOf(b.A, found);
                FieldsOf(b.B, found);
                break;
            case Call c:
                foreach (var a in c.Args) FieldsOf(a, found);
                break;
        }
        return found;
    }
}
