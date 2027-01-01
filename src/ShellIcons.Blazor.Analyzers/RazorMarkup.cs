using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ShellIcons.Blazor.Analyzers;

/* Finds the literal Name of every <ShellIcon> in a .razor file. Works on the text, because Razor gives
   analyzers no syntax tree; anything that isn't a plain literal (Name="@icon") is left alone. */
internal static class RazorMarkup
{
    private static readonly Regex Tag = new(@"<(?:ShellIcons\.)?ShellIcon(?=[\s/>])", RegexOptions.Compiled);
    private static readonly Regex Comment = new(@"@\*.*?\*@|<!--.*?-->", RegexOptions.Compiled | RegexOptions.Singleline);

    public static IEnumerable<(int Start, string Name)> LiteralNames(string razor)
    {
        // Blanked, not removed, so positions stay right.
        var text = Comment.Replace(razor, m => new string(' ', m.Length));

        foreach (Match tag in Tag.Matches(text))
        {
            var i = tag.Index + tag.Length;
            while (i < text.Length && text[i] != '>')
            {
                if (char.IsWhiteSpace(text[i]) || text[i] == '/') { i++; continue; }

                var nameStart = i;
                while (i < text.Length && text[i] != '=' && text[i] != '>' && text[i] != '/' && !char.IsWhiteSpace(text[i])) i++;
                var attribute = text.Substring(nameStart, i - nameStart);

                while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
                if (i >= text.Length || text[i] != '=') continue; // no value
                i++;
                while (i < text.Length && char.IsWhiteSpace(text[i])) i++;

                var (start, end) = ReadValue(text, ref i);
                if (attribute != "Name" || end <= start) continue;

                var value = text.Substring(start, end - start);
                if (value.IndexOf('@') < 0) yield return (start, value);
            }
        }
    }

    private static (int Start, int End) ReadValue(string text, ref int i)
    {
        if (i >= text.Length) return (i, i);

        var quote = text[i];
        if (quote != '"' && quote != '\'')
        {
            var from = i;
            while (i < text.Length && text[i] != '>' && !char.IsWhiteSpace(text[i]))
            {
                if (text[i] == '(') SkipParentheses(text, ref i); else i++;
            }
            return (from, i);
        }

        var start = ++i;
        while (i < text.Length && text[i] != quote)
        {
            // @(…) may hold quotes of its own: Name="@(open ? "x" : "menu")"
            if (text[i] == '(' && i > start) SkipParentheses(text, ref i); else i++;
        }
        var end = i;
        if (i < text.Length) i++;
        return (start, end);
    }

    private static void SkipParentheses(string text, ref int i)
    {
        var depth = 0;
        for (; i < text.Length; i++)
        {
            if (text[i] == '(') depth++;
            else if (text[i] == ')' && --depth == 0) { i++; return; }
        }
    }
}
