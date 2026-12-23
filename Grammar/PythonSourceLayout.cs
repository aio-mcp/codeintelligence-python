using System.Text;

namespace AioMcp.Plugins.CodeIntelligence.Python
{
    /// <summary>
    /// Source-offset helpers used by Python grammar node builders and indentation guards. Python
    /// block boundaries are indentation-based while the shared Code Intelligence token stream omits
    /// whitespace and newlines, so grammar builders consult the original source span to determine
    /// suite extents and nesting levels without implementing a separate parser.
    /// </summary>
    internal static class PythonSourceLayout
    {
        internal static int FindSuiteEnd(ReadOnlySpan<char> source, int afterColonOffset, int headerIndent)
        {
            var lineEnd = FindLineEnd(source, afterColonOffset);
            var trailing = afterColonOffset;
            while (trailing < lineEnd && (source[trailing] == ' ' || source[trailing] == '\t'))
            {
                trailing++;
            }

            if (trailing < lineEnd && source[trailing] != '#')
            {
                return TrimTrailingWhitespace(source, lineEnd, afterColonOffset);
            }

            var lastEnd = afterColonOffset;
            var cursor = lineEnd;
            while (cursor < source.Length)
            {
                if (source[cursor] == '\r')
                {
                    cursor++;
                }

                if (cursor < source.Length && source[cursor] == '\n')
                {
                    cursor++;
                }

                if (cursor >= source.Length)
                {
                    break;
                }

                var lineStart = cursor;
                var contentEnd = FindLineEnd(source, lineStart);
                var lineTrim = source.Slice(lineStart, contentEnd - lineStart).Trim();
                if (lineTrim.IsEmpty)
                {
                    cursor = contentEnd;
                    continue;
                }

                var indent = CountIndent(source, lineStart, contentEnd);
                if (lineTrim[0] == '#')
                {
                    if (indent > headerIndent)
                    {
                        lastEnd = TrimTrailingWhitespace(source, contentEnd, lineStart);
                    }
                    else
                    {
                        break;
                    }
                }
                else if (indent > headerIndent)
                {
                    lastEnd = TrimTrailingWhitespace(source, contentEnd, lineStart);
                }
                else
                {
                    break;
                }

                cursor = contentEnd;
            }

            return Math.Max(lastEnd, afterColonOffset);
        }

        internal static int FindLogicalLineEnd(ReadOnlySpan<char> source, int startOffset)
        {
            var depth = 0;
            var index = startOffset;
            while (index < source.Length)
            {
                var c = source[index];
                if (c == '#')
                {
                    while (index < source.Length && source[index] != '\n' && source[index] != '\r')
                    {
                        index++;
                    }

                    return depth > 0 ? index : TrimTrailingWhitespace(source, index, startOffset);
                }

                if (c == '\'' || c == '"')
                {
                    var quote = c;
                    var triple = index + 2 < source.Length && source[index + 1] == quote && source[index + 2] == quote;
                    index += triple ? 3 : 1;
                    while (index < source.Length)
                    {
                        if (source[index] == '\\')
                        {
                            index += index + 1 < source.Length ? 2 : 1;
                            continue;
                        }

                        if (triple)
                        {
                            if (index + 2 < source.Length && source[index] == quote &&
                                source[index + 1] == quote && source[index + 2] == quote)
                            {
                                index += 3;
                                break;
                            }
                        }
                        else if (source[index] == quote)
                        {
                            index++;
                            break;
                        }

                        index++;
                    }

                    continue;
                }

                if (c is '(' or '[' or '{')
                {
                    depth++;
                    index++;
                    continue;
                }

                if (c is ')' or ']' or '}')
                {
                    depth = Math.Max(0, depth - 1);
                    index++;
                    continue;
                }

                if (c is '\n' or '\r')
                {
                    if (depth > 0)
                    {
                        index++;
                        continue;
                    }

                    var previous = index - 1;
                    while (previous >= startOffset && (source[previous] == ' ' || source[previous] == '\t'))
                    {
                        previous--;
                    }

                    if (previous >= startOffset && source[previous] == '\\')
                    {
                        index++;
                        continue;
                    }

                    return TrimTrailingWhitespace(source, index, startOffset);
                }

                index++;
            }

            return TrimTrailingWhitespace(source, source.Length, startOffset);
        }

        internal static bool IsTopLevel(ReadOnlySpan<char> source, int offset)
        {
            return IsFirstTokenOnLine(source, offset) && GetLineIndent(source, offset) == 0;
        }

        internal static bool IsFirstTokenOnLine(ReadOnlySpan<char> source, int offset)
        {
            var lineStart = FindLineStart(source, offset);
            for (var i = lineStart; i < offset && i < source.Length; i++)
            {
                if (!char.IsWhiteSpace(source[i]))
                {
                    return false;
                }
            }

            return true;
        }

        internal static bool IsDirectClassMember(ReadOnlySpan<char> source, int offset)
        {
            if (!IsFirstTokenOnLine(source, offset))
            {
                return false;
            }

            var lineStart = FindLineStart(source, offset);
            var lineEnd = FindLineEnd(source, offset);
            var indent = CountIndent(source, lineStart, lineEnd);
            if (indent <= 0)
            {
                return false;
            }

            var cursor = lineStart;
            while (cursor > 0)
            {
                var previousEnd = cursor - 1;
                if (source[previousEnd] == '\n')
                {
                    previousEnd--;
                }

                if (previousEnd >= 0 && source[previousEnd] == '\r')
                {
                    previousEnd--;
                }

                if (previousEnd < 0)
                {
                    break;
                }

                var previousStart = FindLineStart(source, previousEnd);
                var previousContentEnd = previousEnd + 1;
                var trimmed = source.Slice(previousStart, previousContentEnd - previousStart).Trim();
                if (!trimmed.IsEmpty && trimmed[0] != '#')
                {
                    var previousIndent = CountIndent(source, previousStart, previousContentEnd);
                    if (previousIndent < indent && IsBlockHeader(source, previousStart, previousContentEnd))
                    {
                        return IsClassHeader(source, previousStart, previousContentEnd);
                    }
                }

                cursor = previousStart;
            }

            return false;
        }

        internal static bool IsInsideClass(ReadOnlySpan<char> source, int offset)
        {
            var lineStart = FindLineStart(source, offset);
            var lineEnd = FindLineEnd(source, offset);
            var lineIndent = CountIndent(source, lineStart, lineEnd);

            if (IsClassHeader(source, lineStart, lineEnd))
            {
                var colon = FindHeaderColon(source, lineStart, lineEnd);
                if (colon >= 0 && offset > colon)
                {
                    return offset < FindSuiteEnd(source, colon + 1, lineIndent);
                }
            }

            var cursor = lineStart;
            while (cursor > 0)
            {
                var previousEnd = cursor - 1;
                if (source[previousEnd] == '\n')
                {
                    previousEnd--;
                }

                if (previousEnd >= 0 && source[previousEnd] == '\r')
                {
                    previousEnd--;
                }

                if (previousEnd < 0)
                {
                    break;
                }

                var previousStart = FindLineStart(source, previousEnd);
                var previousContentEnd = previousEnd + 1;
                var trimmed = source.Slice(previousStart, previousContentEnd - previousStart).Trim();
                if (!trimmed.IsEmpty && trimmed[0] != '#')
                {
                    var previousIndent = CountIndent(source, previousStart, previousContentEnd);
                    if (previousIndent < lineIndent && IsClassHeader(source, previousStart, previousContentEnd))
                    {
                        var colon = FindHeaderColon(source, previousStart, previousContentEnd);
                        if (colon >= 0 && offset > colon &&
                            offset < FindSuiteEnd(source, colon + 1, previousIndent))
                        {
                            return true;
                        }
                    }
                }

                cursor = previousStart;
            }

            return false;
        }

        internal static int GetLineIndent(ReadOnlySpan<char> source, int offset)
        {
            var lineStart = FindLineStart(source, offset);
            var lineEnd = FindLineEnd(source, offset);
            return CountIndent(source, lineStart, lineEnd);
        }

        internal static int FindLineStart(ReadOnlySpan<char> source, int offset)
        {
            var index = Math.Clamp(offset, 0, source.Length);
            while (index > 0 && source[index - 1] != '\n' && source[index - 1] != '\r')
            {
                index--;
            }

            return index;
        }

        internal static int FindLineEnd(ReadOnlySpan<char> source, int offset)
        {
            var index = Math.Clamp(offset, 0, source.Length);
            while (index < source.Length && source[index] != '\n' && source[index] != '\r')
            {
                index++;
            }

            return index;
        }

        private static int CountIndent(ReadOnlySpan<char> source, int lineStart, int lineEnd)
        {
            var indent = 0;
            for (var i = lineStart; i < lineEnd; i++)
            {
                if (source[i] == ' ')
                {
                    indent++;
                }
                else if (source[i] == '\t')
                {
                    indent += 4;
                }
                else
                {
                    break;
                }
            }

            return indent;
        }

        private static int TrimTrailingWhitespace(ReadOnlySpan<char> source, int end, int minimum)
        {
            var index = Math.Min(end, source.Length);
            while (index > minimum && char.IsWhiteSpace(source[index - 1]))
            {
                index--;
            }

            return index;
        }

        private static bool IsBlockHeader(ReadOnlySpan<char> source, int lineStart, int lineEnd)
        {
            var start = lineStart;
            while (start < lineEnd && (source[start] == ' ' || source[start] == '\t'))
            {
                start++;
            }

            var span = source.Slice(start, lineEnd - start);
            return HasKeywordPrefix(span, "async def") ||
                   HasKeywordPrefix(span, "async for") ||
                   HasKeywordPrefix(span, "async with") ||
                   HasKeywordPrefix(span, "class") ||
                   HasKeywordPrefix(span, "def") ||
                   HasKeywordPrefix(span, "if") ||
                   HasKeywordPrefix(span, "elif") ||
                   HasKeywordPrefix(span, "else") ||
                   HasKeywordPrefix(span, "for") ||
                   HasKeywordPrefix(span, "while") ||
                   HasKeywordPrefix(span, "with") ||
                   HasKeywordPrefix(span, "try") ||
                   HasKeywordPrefix(span, "except") ||
                   HasKeywordPrefix(span, "finally") ||
                   HasKeywordPrefix(span, "match") ||
                   HasKeywordPrefix(span, "case");
        }

        private static bool IsClassHeader(ReadOnlySpan<char> source, int lineStart, int lineEnd)
        {
            var start = lineStart;
            while (start < lineEnd && (source[start] == ' ' || source[start] == '\t'))
            {
                start++;
            }

            return HasKeywordPrefix(source.Slice(start, lineEnd - start), "class");
        }

        private static bool HasKeywordPrefix(ReadOnlySpan<char> line, string keyword)
        {
            if (line.Length < keyword.Length || !line.StartsWith(keyword.AsSpan(), StringComparison.Ordinal))
            {
                return false;
            }

            if (line.Length == keyword.Length)
            {
                return true;
            }

            var next = line[keyword.Length];
            return char.IsWhiteSpace(next) || next == ':' || next == '(' || next == '[' || next == '.';
        }

        private static int FindHeaderColon(ReadOnlySpan<char> source, int lineStart, int lineEnd)
        {
            var depth = 0;
            var colon = -1;
            var inString = '\0';
            for (var i = lineStart; i < lineEnd; i++)
            {
                var c = source[i];
                if (inString != '\0')
                {
                    if (c == '\\')
                    {
                        i++;
                    }
                    else if (c == inString)
                    {
                        inString = '\0';
                    }

                    continue;
                }

                if (c is '\'' or '"')
                {
                    inString = c;
                    continue;
                }

                if (c == '#')
                {
                    break;
                }

                if (c is '(' or '[' or '{')
                {
                    depth++;
                }
                else if (c is ')' or ']' or '}')
                {
                    depth = Math.Max(0, depth - 1);
                }
                else if (c == ':' && depth == 0)
                {
                    colon = i;
                }
            }

            return colon;
        }
    }
}
