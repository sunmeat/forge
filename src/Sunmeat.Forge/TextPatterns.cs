using System.Text;
using System.Text.RegularExpressions;

namespace Sunmeat.Forge;

public static partial class Forge
{
    /// <summary>Generates text from a fixture mask.</summary>
    public static string Pattern(string mask) => Shared.Pattern(mask);
    /// <summary>Generates a full match from a supported regular expression.</summary>
    public static string Regex(string expression) => Shared.Regex(expression);
}

public sealed partial class ForgeGenerator
{
    /// <summary>Generates text from a fixture mask.</summary>
    public string Pattern(string mask) => Sample(TextPatterns.CompileMask(mask));
    /// <summary>Generates a full match from a supported regular expression.</summary>
    public string Regex(string expression) => Sample(TextPatterns.CompileRegex(expression));
}

public sealed partial class ForgeContext
{
    /// <summary>Generates text from a fixture mask using the current row stream.</summary>
    public string Pattern(string mask) => TextPatterns.CompileMask(mask)(this);
    /// <summary>Generates a full regular-expression match using the current row stream.</summary>
    public string Regex(string expression) => TextPatterns.CompileRegex(expression)(this);
}

public static partial class ForgeRules
{
    /// <summary>Generates strings from a fixture mask compiled once for the rule.</summary>
    public static ForgeMemberRule<T, string> Pattern<T>(this ForgeMemberRule<T, string> rule, string mask) =>
        rule.Use(TextPatterns.CompileMask(mask));
    /// <summary>Generates full regular-expression matches from an expression compiled once for the rule.</summary>
    public static ForgeMemberRule<T, string> Regex<T>(this ForgeMemberRule<T, string> rule, string expression) =>
        rule.Use(TextPatterns.CompileRegex(expression));
}

internal static class TextPatterns
{
    private const int MaxInput = 2048;
    private const int MaxOutput = 4096;
    private const int MaxWork = 100_000;
    private const int MaxRepeat = 256;
    private const string Digits = "0123456789";
    private const string Upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Lower = "abcdefghijklmnopqrstuvwxyz";
    private const string Word = Upper + Lower + Digits + "_";
    private static readonly string Printable = new(Enumerable.Range(32, 95).Select(i => (char)i).ToArray());

    internal static Func<ForgeContext, string> CompileMask(string mask)
    {
        CheckInput(mask, nameof(mask));
        var parts = new List<Node>(mask.Length);
        for (var i = 0; i < mask.Length; i++)
        {
            var value = mask[i];
            if (value == '\\')
            {
                if (++i == mask.Length) throw new ArgumentException("An escape requires a following character.", nameof(mask));
                parts.Add(new Characters(mask[i].ToString()));
            }
            else parts.Add(new Characters(value switch
            {
                '#' => Digits,
                '?' => Upper,
                '@' => Lower,
                '*' => Upper + Digits,
                _ => value.ToString()
            }));
        }
        var root = new Sequence(parts.ToArray());
        return row => Render(root, row);
    }

    internal static Func<ForgeContext, string> CompileRegex(string expression)
    {
        CheckInput(expression, nameof(expression));
        var root = new Parser(expression).Parse();
        // Validate against the original .NET expression, including full-match semantics.
        var validator = new Regex(@"\A(?:" + expression + @")\z", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
        return row =>
        {
            var result = Render(root, row);
            try
            {
                if (!validator.IsMatch(result))
                    throw new ForgeException("FORGE_REGEX_MATCH", "$", "The generated value did not match the expression.");
            }
            catch (RegexMatchTimeoutException)
            {
                throw new ForgeException("FORGE_REGEX_TIMEOUT", "$", "Regular-expression verification exceeded its time budget.");
            }
            return result;
        };
    }

    private static void CheckInput(string input, string name)
    {
        ArgumentNullException.ThrowIfNull(input, name);
        if (input.Length > MaxInput) throw new ArgumentOutOfRangeException(name, "Pattern exceeds the input length limit.");
    }

    private static string Render(Node node, ForgeContext row)
    {
        var builder = new StringBuilder(node.Width);
        node.Append(builder, row);
        return builder.ToString();
    }

    private abstract class Node(int width, int work)
    {
        internal int Width { get; } = width;
        internal int Work { get; } = work;
        internal abstract void Append(StringBuilder builder, ForgeContext row);
    }

    private sealed class Characters(string choices) : Node(1, 1)
    {
        internal override void Append(StringBuilder builder, ForgeContext row) =>
            builder.Append(choices.Length == 1 ? choices[0] : choices[row.Int(0, choices.Length - 1)]);
    }

    private sealed class Sequence(Node[] parts) : Node(Limit(parts.Sum(x => (long)x.Width), MaxOutput), Limit(1L + parts.Sum(x => (long)x.Work), MaxWork))
    {
        internal override void Append(StringBuilder builder, ForgeContext row)
        {
            foreach (var part in parts) part.Append(builder, row);
        }
    }

    private sealed class Choice(Node[] parts) : Node(parts.Max(x => x.Width), Limit(1L + parts.Max(x => x.Work), MaxWork))
    {
        internal override void Append(StringBuilder builder, ForgeContext row) => parts[row.Int(0, parts.Length - 1)].Append(builder, row);
    }

    private sealed class Repeat(Node part, int min, int max) : Node(Limit((long)part.Width * max, MaxOutput), Limit(1L + (long)part.Work * max, MaxWork))
    {
        internal override void Append(StringBuilder builder, ForgeContext row)
        {
            var count = min == max ? min : row.Int(min, max);
            for (var i = 0; i < count; i++) part.Append(builder, row);
        }
    }

    private static int Limit(long value, int maximum) => value <= maximum ? (int)value :
        throw new ArgumentException("Pattern exceeds the output or expansion budget.");

    private sealed class Parser(string expression)
    {
        private int index;
        private int end = expression.Length;
        private char Current => index < end ? expression[index] : '\0';

        internal Node Parse()
        {
            // Only outer anchors are supported. Escaped dollars remain literals.
            if (Current == '^') index++;
            if (end > index && expression[end - 1] == '$')
            {
                var slashes = 0;
                for (var i = end - 2; i >= index && expression[i] == '\\'; i--) slashes++;
                if (slashes % 2 == 0) end--;
            }
            var node = Alternatives(0);
            if (index != end) throw Error("Unexpected token.");
            return node;
        }

        private Node Alternatives(int depth)
        {
            if (depth > 32) throw Error("Group nesting exceeds 32.");
            var alternatives = new List<Node> { SequenceOf(depth) };
            while (index < end && Current == '|')
            {
                index++;
                alternatives.Add(SequenceOf(depth));
            }
            return alternatives.Count == 1 ? alternatives[0] : new Choice(alternatives.ToArray());
        }

        private Node SequenceOf(int depth)
        {
            var parts = new List<Node>();
            while (index < end && Current is not ')' and not '|')
            {
                var atom = Atom(depth);
                parts.Add(Quantified(atom));
            }
            return new Sequence(parts.ToArray());
        }

        private Node Atom(int depth)
        {
            var value = expression[index++];
            if (value == '(')
            {
                if (Current == '?')
                {
                    index++;
                    if (Current != ':') throw Error("Only capturing and noncapturing groups are supported.");
                    index++;
                }
                var group = Alternatives(depth + 1);
                Expect(')');
                return group;
            }
            if (value == '[') return new Characters(Class());
            if (value == '.') return new Characters(Printable);
            if (value == '\\') return new Characters(Escape());
            if (value is '^' or '$' or '*' or '+' or '?' or '{' or '}' or ']')
                throw Error("Unsupported anchor or misplaced metacharacter.");
            return new Characters(value.ToString());
        }

        private Node Quantified(Node atom)
        {
            if (index >= end) return atom;
            int min, max;
            switch (Current)
            {
                case '?': index++; min = 0; max = 1; break;
                case '*': index++; min = 0; max = 8; break;
                case '+': index++; min = 1; max = 8; break;
                case '{':
                    index++;
                    min = Number();
                    max = min;
                    if (Current == ',')
                    {
                        index++;
                        max = Current == '}' ? Math.Min(MaxRepeat, min + 8) : Number();
                    }
                    Expect('}');
                    break;
                default: return atom;
            }
            if (min > max || max > MaxRepeat) throw Error("Repeat bounds must be ordered and at most 256.");
            if (Current == '?') index++; // Lazy and greedy quantifiers have the same language.
            return new Repeat(atom, min, max);
        }

        private int Number()
        {
            if (Current is < '0' or > '9') throw Error("Expected a repetition count.");
            var value = 0;
            while (Current is >= '0' and <= '9')
            {
                value = value * 10 + expression[index++] - '0';
                if (value > MaxRepeat) throw Error("Repeat count exceeds 256.");
            }
            return value;
        }

        private string Class()
        {
            var negate = Current == '^';
            if (negate) index++;
            var characters = new HashSet<char>();
            while (index < end && Current != ']')
            {
                var first = ClassItem();
                if (Current == '-' && index + 1 < end && expression[index + 1] != ']')
                {
                    index++;
                    var last = ClassItem();
                    if (first.Length != 1 || last.Length != 1 || first[0] > last[0] || last[0] - first[0] > 1024)
                        throw Error("Unsupported or oversized character range.");
                    for (var code = (int)first[0]; code <= last[0]; code++) characters.Add((char)code);
                }
                else foreach (var item in first) characters.Add(item);
            }
            Expect(']');
            var result = negate ? new string(Printable.Where(c => !characters.Contains(c)).ToArray()) :
                new string(characters.Order().ToArray());
            if (result.Length == 0) throw Error("Character class has no supported choices.");
            return result;
        }

        private string ClassItem()
        {
            if (index >= end || Current == '[' || Current == ']') throw Error("Unsupported character-class syntax.");
            var value = expression[index++];
            return value == '\\' ? Escape() : value.ToString();
        }

        private string Escape()
        {
            if (index >= end) throw Error("Incomplete escape.");
            var value = expression[index++];
            return value switch
            {
                'd' => Digits,
                'w' => Word,
                's' => " \t\r\n",
                'D' => new string(Printable.Where(c => !Digits.Contains(c)).ToArray()),
                'W' => new string(Printable.Where(c => !Word.Contains(c)).ToArray()),
                'S' => Printable[1..],
                't' => "\t",
                'r' => "\r",
                'n' => "\n",
                'f' => "\f",
                'v' => "\v",
                '\\' or '.' or '-' or '+' or '*' or '?' or '{' or '}' or '[' or ']' or '(' or ')' or '|' or '^' or '$' => value.ToString(),
                _ => throw Error("Unsupported escape, backreference or Unicode category.")
            };
        }

        private void Expect(char expected)
        {
            if (index >= end || Current != expected) throw Error("Missing closing delimiter.");
            index++;
        }

        private ArgumentException Error(string message) => new(message + " Position: " + index.ToString(System.Globalization.CultureInfo.InvariantCulture), "expression");
    }
}
