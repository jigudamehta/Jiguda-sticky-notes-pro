using System;
using System.Globalization;

namespace StickiesClone
{
    /// <summary>
    /// Safe arithmetic evaluator for the "type an expression and press ="
    /// feature. Supports + - * /, parentheses, decimals and unary signs.
    /// A missing closing bracket is tolerated so a half-typed line still
    /// calculates, e.g. 1000+(350*3)-(500*2)+(100+(20*2) =
    /// </summary>
    public static class ExpressionEvaluator
    {
        public static bool TryEvaluate(string text, out double result)
        {
            result = 0;
            if (string.IsNullOrEmpty(text)) return false;
            Parser p = new Parser(text);
            double value = p.Expression();
            if (!p.Ok || p.Pos < text.Length || double.IsNaN(value) || double.IsInfinity(value)) return false;
            result = value;
            return true;
        }

        private class Parser
        {
            private readonly string s;
            public int Pos;
            public bool Ok = true;

            public Parser(string text) { s = text; }

            private void Space()
            {
                while (Pos < s.Length && char.IsWhiteSpace(s[Pos])) Pos++;
            }

            public double Expression()
            {
                double v = Term();
                while (Ok)
                {
                    Space();
                    if (Pos >= s.Length || (s[Pos] != '+' && s[Pos] != '-')) break;
                    char op = s[Pos++];
                    double r = Term();
                    if (!Ok) break;
                    v = op == '+' ? v + r : v - r;
                }
                return v;
            }

            private double Term()
            {
                double v = Factor();
                while (Ok)
                {
                    Space();
                    if (Pos >= s.Length || (s[Pos] != '*' && s[Pos] != '/')) break;
                    char op = s[Pos++];
                    double r = Factor();
                    if (!Ok) break;
                    if (op == '/' && Math.Abs(r) < 0.0000000001) { Ok = false; return 0; }
                    v = op == '*' ? v * r : v / r;
                }
                return v;
            }

            private double Factor()
            {
                Space();
                if (Pos >= s.Length) { Ok = false; return 0; }
                if (s[Pos] == '+') { Pos++; return Factor(); }
                if (s[Pos] == '-') { Pos++; return -Factor(); }
                if (s[Pos] == '(')
                {
                    Pos++;
                    double v = Expression();
                    Space();
                    if (Pos < s.Length && s[Pos] == ')') Pos++; // missing ")" is fine
                    return v;
                }

                int start = Pos;
                while (Pos < s.Length && (char.IsDigit(s[Pos]) || s[Pos] == '.')) Pos++;
                if (start == Pos) { Ok = false; return 0; }
                double number;
                if (!double.TryParse(s.Substring(start, Pos - start), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out number))
                {
                    Ok = false;
                    return 0;
                }
                return number;
            }
        }
    }
}
