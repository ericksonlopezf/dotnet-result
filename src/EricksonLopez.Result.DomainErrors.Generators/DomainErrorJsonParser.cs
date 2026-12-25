// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace EricksonLopez.Result.DomainErrors.Generators;

/// <summary>
/// Provides zero-dependency RFC 8259 recursive-descent JSON parsing for domain error declarations.
/// </summary>
internal static class DomainErrorJsonParser
{
    internal const int MaxJsonLength = 1_048_576;
    private const int MaxDepth = 32;

    /// <summary>
    /// Parses a domain error JSON document into a structured <see cref="DomainErrorClassModel"/>.
    /// </summary>
    /// <param name="json">The JSON text content.</param>
    /// <returns>A populated model, or <c>null</c> if parsing fails.</returns>
    public static DomainErrorClassModel? TryParse(string json)
    {
        return TryParseCore(json, out _);
    }

    internal static DomainErrorClassModel? TryParseCore(string json, out bool hasInvalidErrorsProperty)
    {
        hasInvalidErrorsProperty = false;
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxJsonLength)
        {
            return null;
        }

        var reader = new JsonCursor(json);
        reader.SkipWhitespace();
        if (!reader.TryConsume('{'))
        {
            return null;
        }

        string ns = "Domain.Errors";
        string className = "DomainErrors";
        var errors = ImmutableArray<DomainErrorModel>.Empty;

        reader.SkipWhitespace();
        if (!reader.TryConsume('}'))
        {
            while (true)
            {
                reader.SkipWhitespace();
                if (!reader.TryReadString(out string? key))
                {
                    return null;
                }

                reader.SkipWhitespace();
                if (!reader.TryConsume(':'))
                {
                    return null;
                }

                reader.SkipWhitespace();
                if (string.Equals(key, "namespace", StringComparison.OrdinalIgnoreCase))
                {
                    if (!reader.TryReadNullableString(out string? parsedNs))
                    {
                        return null;
                    }

                    if (parsedNs is not null)
                    {
                        ns = parsedNs;
                    }
                }
                else if (string.Equals(key, "className", StringComparison.OrdinalIgnoreCase))
                {
                    if (!reader.TryReadNullableString(out string? parsedClass))
                    {
                        return null;
                    }

                    if (parsedClass is not null)
                    {
                        className = parsedClass;
                    }
                }
                else if (string.Equals(key, "errors", StringComparison.OrdinalIgnoreCase))
                {
                    if (reader.Peek() != '[')
                    {
                        if (!reader.TrySkipValue(depth: 1))
                        {
                            return null;
                        }

                        hasInvalidErrorsProperty = true;
                    }
                    else if (!reader.TryReadErrorsArray(out errors))
                    {
                        return null;
                    }
                }
                else
                {
                    if (!reader.TrySkipValue(depth: 1))
                    {
                        return null;
                    }
                }

                reader.SkipWhitespace();
                if (reader.TryConsume(','))
                {
                    continue;
                }

                if (reader.TryConsume('}'))
                {
                    break;
                }

                return null;
            }
        }

        reader.SkipWhitespace();
        if (!reader.IsAtEnd)
        {
            return null;
        }

        return new DomainErrorClassModel(ns, className, errors);
    }

    internal static bool HasInvalidErrorsProperty(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        _ = TryParseCore(json, out bool invalidErrors);
        return invalidErrors;
    }

    private struct JsonCursor
    {
        private readonly string _text;
        private int _index;

        public JsonCursor(string text)
        {
            _text = text;
            _index = 0;
        }

        public readonly bool IsAtEnd => _index >= _text.Length;

        public readonly char Peek() => _index < _text.Length ? _text[_index] : '\0';

        public void SkipWhitespace()
        {
            while (_index < _text.Length)
            {
                char c = _text[_index];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                {
                    _index++;
                }
                else
                {
                    break;
                }
            }
        }

        public bool TryConsume(char expected)
        {
            if (_index < _text.Length && _text[_index] == expected)
            {
                _index++;
                return true;
            }

            return false;
        }

        public bool TryReadNullableString(out string? value)
        {
            if (TryConsumeLiteral("null"))
            {
                value = null;
                return true;
            }

            return TryReadString(out value);
        }

        public bool TryReadString(out string? value)
        {
            value = null;
            if (!TryConsume('"'))
            {
                return false;
            }

            int start = _index;
            StringBuilder? sb = null;

            while (_index < _text.Length)
            {
                char c = _text[_index];
                if (c < 0x20)
                {
                    return false;
                }

                if (c == '"')
                {
                    string result = sb is null
                        ? _text.Substring(start, _index - start)
                        : sb.ToString();
                    _index++;
                    value = result;
                    return true;
                }

                if (c == '\\')
                {
                    sb ??= new StringBuilder(_text.Substring(start, _index - start));
                    _index++;
                    if (_index >= _text.Length)
                    {
                        return false;
                    }

                    char esc = _text[_index++];
                    switch (esc)
                    {
                        case '"':
                            sb.Append('"');
                            break;
                        case '\\':
                            sb.Append('\\');
                            break;
                        case '/':
                            sb.Append('/');
                            break;
                        case 'b':
                            sb.Append('\b');
                            break;
                        case 'f':
                            sb.Append('\f');
                            break;
                        case 'n':
                            sb.Append('\n');
                            break;
                        case 'r':
                            sb.Append('\r');
                            break;
                        case 't':
                            sb.Append('\t');
                            break;
                        case 'u':
                            if (_index + 4 > _text.Length ||
                                !ushort.TryParse(
                                    _text.Substring(_index, 4),
                                    NumberStyles.AllowHexSpecifier,
                                    CultureInfo.InvariantCulture,
                                    out ushort codeUnit))
                            {
                                return false;
                            }

                            sb.Append((char)codeUnit);
                            _index += 4;
                            break;
                        default:
                            return false;
                    }

                    continue;
                }

                sb?.Append(c);
                _index++;
            }

            return false;
        }

        public bool TryReadErrorsArray(out ImmutableArray<DomainErrorModel> errors)
        {
            errors = ImmutableArray<DomainErrorModel>.Empty;
            if (!TryConsume('['))
            {
                return false;
            }

            SkipWhitespace();
            if (TryConsume(']'))
            {
                return true;
            }

            var builder = ImmutableArray.CreateBuilder<DomainErrorModel>();
            while (true)
            {
                SkipWhitespace();
                if (Peek() == '{')
                {
                    if (!TryReadErrorObject(out DomainErrorModel? item, out bool validJson))
                    {
                        return false;
                    }

                    if (!validJson)
                    {
                        return false;
                    }

                    if (item is not null)
                    {
                        builder.Add(item);
                    }
                }
                else
                {
                    if (!TrySkipValue(depth: 2))
                    {
                        return false;
                    }
                }

                SkipWhitespace();
                if (TryConsume(','))
                {
                    continue;
                }

                if (TryConsume(']'))
                {
                    errors = builder.ToImmutable();
                    return true;
                }

                return false;
            }
        }

        private bool TryReadErrorObject(out DomainErrorModel? model, out bool validJson)
        {
            model = null;
            validJson = false;

            if (!TryConsume('{'))
            {
                return false;
            }

            string? name = null;
            string? code = null;
            string? description = null;
            string? type = null;
            string? severity = null;
            string? retryability = null;
            string? descriptionKey = null;
            var parameters = ImmutableArray<DomainErrorParameterModel>.Empty;

            SkipWhitespace();
            if (TryConsume('}'))
            {
                validJson = true;
                return true;
            }

            while (true)
            {
                SkipWhitespace();
                if (!TryReadString(out string? key))
                {
                    return false;
                }

                SkipWhitespace();
                if (!TryConsume(':'))
                {
                    return false;
                }

                SkipWhitespace();
                if (string.Equals(key, "name", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out name)) return false;
                }
                else if (string.Equals(key, "code", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out code)) return false;
                }
                else if (string.Equals(key, "description", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out description)) return false;
                }
                else if (string.Equals(key, "type", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out type)) return false;
                }
                else if (string.Equals(key, "severity", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out severity)) return false;
                }
                else if (string.Equals(key, "retryability", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out retryability)) return false;
                }
                else if (string.Equals(key, "descriptionKey", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out descriptionKey)) return false;
                }
                else if (string.Equals(key, "parameters", StringComparison.OrdinalIgnoreCase))
                {
                    if (Peek() == '[')
                    {
                        if (!TryReadParametersArray(out parameters)) return false;
                    }
                    else
                    {
                        if (!TrySkipValue(depth: 3)) return false;
                    }
                }
                else
                {
                    if (!TrySkipValue(depth: 3)) return false;
                }

                SkipWhitespace();
                if (TryConsume(','))
                {
                    continue;
                }

                if (TryConsume('}'))
                {
                    validJson = true;
                    if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(code))
                    {
                        model = new DomainErrorModel(
                            name!,
                            code!,
                            description ?? string.Empty,
                            type,
                            severity,
                            retryability,
                            descriptionKey,
                            parameters);
                    }

                    return true;
                }

                return false;
            }
        }

        private bool TryReadParametersArray(out ImmutableArray<DomainErrorParameterModel> parameters)
        {
            parameters = ImmutableArray<DomainErrorParameterModel>.Empty;
            if (!TryConsume('['))
            {
                return false;
            }

            SkipWhitespace();
            if (TryConsume(']'))
            {
                return true;
            }

            var builder = ImmutableArray.CreateBuilder<DomainErrorParameterModel>();
            while (true)
            {
                SkipWhitespace();
                if (Peek() == '{')
                {
                    if (!TryReadParameterObject(out DomainErrorParameterModel? param))
                    {
                        return false;
                    }

                    if (param is not null)
                    {
                        builder.Add(param);
                    }
                }
                else
                {
                    if (!TrySkipValue(depth: 4))
                    {
                        return false;
                    }
                }

                SkipWhitespace();
                if (TryConsume(','))
                {
                    continue;
                }

                if (TryConsume(']'))
                {
                    parameters = builder.ToImmutable();
                    return true;
                }

                return false;
            }
        }

        private bool TryReadParameterObject(out DomainErrorParameterModel? parameter)
        {
            parameter = null;
            if (!TryConsume('{'))
            {
                return false;
            }

            string? pName = null;
            string? pType = null;

            SkipWhitespace();
            if (TryConsume('}'))
            {
                return true;
            }

            while (true)
            {
                SkipWhitespace();
                if (!TryReadString(out string? key))
                {
                    return false;
                }

                SkipWhitespace();
                if (!TryConsume(':'))
                {
                    return false;
                }

                SkipWhitespace();
                if (string.Equals(key, "name", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out pName)) return false;
                }
                else if (string.Equals(key, "type", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryReadNullableString(out pType)) return false;
                }
                else
                {
                    if (!TrySkipValue(depth: 5)) return false;
                }

                SkipWhitespace();
                if (TryConsume(','))
                {
                    continue;
                }

                if (TryConsume('}'))
                {
                    if (!string.IsNullOrWhiteSpace(pName))
                    {
                        parameter = new DomainErrorParameterModel(
                            pName!,
                            string.IsNullOrWhiteSpace(pType) ? "string" : pType!);
                    }

                    return true;
                }

                return false;
            }
        }

        public bool TrySkipValue(int depth)
        {
            if (depth > MaxDepth)
            {
                return false;
            }

            SkipWhitespace();
            if (IsAtEnd)
            {
                return false;
            }

            char c = Peek();
            switch (c)
            {
                case '"':
                    return TryReadString(out _);
                case '{':
                    _index++;
                    SkipWhitespace();
                    if (TryConsume('}'))
                    {
                        return true;
                    }

                    while (true)
                    {
                        SkipWhitespace();
                        if (!TryReadString(out _)) return false;
                        SkipWhitespace();
                        if (!TryConsume(':')) return false;
                        if (!TrySkipValue(depth + 1)) return false;
                        SkipWhitespace();
                        if (TryConsume(',')) continue;
                        return TryConsume('}');
                    }

                case '[':
                    _index++;
                    SkipWhitespace();
                    if (TryConsume(']'))
                    {
                        return true;
                    }

                    while (true)
                    {
                        if (!TrySkipValue(depth + 1)) return false;
                        SkipWhitespace();
                        if (TryConsume(',')) continue;
                        return TryConsume(']');
                    }

                case 't':
                    return TryConsumeLiteral("true");
                case 'f':
                    return TryConsumeLiteral("false");
                case 'n':
                    return TryConsumeLiteral("null");
                default:
                    if (c == '-' || (c >= '0' && c <= '9'))
                    {
                        return TrySkipNumber();
                    }

                    return false;
            }
        }

        private bool TryConsumeLiteral(string literal)
        {
            if (_index + literal.Length > _text.Length)
            {
                return false;
            }

            for (int i = 0; i < literal.Length; i++)
            {
                if (_text[_index + i] != literal[i])
                {
                    return false;
                }
            }

            _index += literal.Length;
            return true;
        }

        private bool TrySkipNumber()
        {
            if (TryConsume('-'))
            {
                if (IsAtEnd) return false;
            }

            if (TryConsume('0'))
            {
                if (!IsAtEnd && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    return false;
                }
            }
            else if (!IsAtEnd && _text[_index] >= '1' && _text[_index] <= '9')
            {
                while (!IsAtEnd && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    _index++;
                }
            }
            else
            {
                return false;
            }

            if (TryConsume('.'))
            {
                if (IsAtEnd || _text[_index] < '0' || _text[_index] > '9')
                {
                    return false;
                }

                while (!IsAtEnd && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    _index++;
                }
            }

            if (!IsAtEnd && (_text[_index] == 'e' || _text[_index] == 'E'))
            {
                _index++;
                if (!IsAtEnd && (_text[_index] == '+' || _text[_index] == '-'))
                {
                    _index++;
                }

                if (IsAtEnd || _text[_index] < '0' || _text[_index] > '9')
                {
                    return false;
                }

                while (!IsAtEnd && _text[_index] >= '0' && _text[_index] <= '9')
                {
                    _index++;
                }
            }

            return true;
        }
    }
}
