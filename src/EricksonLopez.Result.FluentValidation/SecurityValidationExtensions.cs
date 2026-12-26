// Copyright © Erickson Lopez. MIT License.
using System;
using System.Buffers.Binary;
using System.Collections.Frozen;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using FluentValidation;

namespace EricksonLopez.Result.FluentValidation;

/// <summary>
/// Provides reusable, NativeAOT-compatible FluentValidation security rules protecting against
/// stored XSS HTML injection, PostgreSQL UTF-8 null-byte (<c>0x00</c>) crashes, invalid enum casts,
/// and Server-Side Request Forgery (SSRF) against loopback, RFC1918, CGNAT, link-local, and cloud metadata endpoints.
/// </summary>
public static partial class SecurityValidationExtensions
{
    /// <summary>
    /// Rejects strings containing HTML or XML markup tags (<c>&lt;...&gt;</c>) to prevent stored XSS.
    /// Null or empty strings pass so <c>NotEmpty()</c> controls requiredness independently.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, string?> MustNotContainHtml<T>(
        this IRuleBuilder<T, string?> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder
            .Must(static value => string.IsNullOrEmpty(value) || !ContainsHtmlMarkup(value))
            .WithErrorCode("Security.HtmlNotAllowed")
            .WithMessage("'{PropertyName}' must not contain HTML tags.");
    }

    /// <summary>
    /// Rejects strings containing HTML or XML markup tags when a value is present.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, string?> MustNotContainHtmlWhenPresent<T>(
        this IRuleBuilder<T, string?> ruleBuilder)
        => MustNotContainHtml(ruleBuilder);

    /// <summary>
    /// Rejects strings containing embedded null bytes (<c>\0</c>), preventing PostgreSQL <c>22021</c> UTF-8 encoding failures and C-string truncation attacks.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, string?> MustNotContainNullBytes<T>(
        this IRuleBuilder<T, string?> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder
            .Must(static value => string.IsNullOrEmpty(value) || !value.Contains('\0'))
            .WithErrorCode("Security.NullByteNotAllowed")
            .WithMessage("'{PropertyName}' contains invalid null-byte characters.");
    }

    /// <summary>
    /// Validates that a non-empty URL string is an absolute <c>http</c> or <c>https</c> URI targeting a public routable host
    /// (blocking loopback, RFC1918 private networks, RFC6598 CGNAT, cloud link-local metadata <c>169.254.0.0/16</c>, IPv6 ULA/link-local, and IPv4-mapped IPv6).
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="requireHttps">When <see langword="true"/>, rejects <c>http://</c> URLs and requires <c>https://</c>.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, string?> MustBePublicUrl<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        bool requireHttps = false)
        => MustBePublicHttpsOrHttpUrl(ruleBuilder, requireHttps);

    /// <summary>
    /// Validates that a non-empty URL string is an absolute <c>http</c> or <c>https</c> URI targeting a public routable host.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="requireHttps">When <see langword="true"/>, strictly requires the <c>https</c> scheme.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, string?> MustBePublicHttpsOrHttpUrl<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        bool requireHttps = false)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder
            .Must(value => string.IsNullOrWhiteSpace(value) || IsPublicHttpOrHttpsUrl(value, requireHttps))
            .WithErrorCode("Security.UnsafeOrPrivateUrl")
            .WithMessage(requireHttps
                ? "'{PropertyName}' must be a valid public HTTPS URL and must not target private or internal network addresses."
                : "'{PropertyName}' must be a valid public HTTP/HTTPS URL and must not target private or internal network addresses.");
    }

    /// <summary>
    /// Validates that an enum value is a defined member of <typeparamref name="TEnum"/> using NativeAOT-safe generic checks.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <typeparam name="TEnum">The target enum type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, TEnum> MustBeDefinedEnum<T, TEnum>(
        this IRuleBuilder<T, TEnum> ruleBuilder)
        where TEnum : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder
            .Must(static value => Enum.IsDefined(value))
            .WithErrorCode("Security.InvalidEnumValue")
            .WithMessage($"'{{PropertyName}}' must be a defined {typeof(TEnum).Name} value.");
    }

    /// <summary>
    /// Validates that a 32-bit integer corresponds to a defined member of <typeparamref name="TEnum"/>.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <typeparam name="TEnum">The target enum type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, int> MustBeValidEnum<T, TEnum>(
        this IRuleBuilder<T, int> ruleBuilder)
        where TEnum : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder
            .Must(static value => IsDefinedEnumUnderlyingInt32<TEnum>(value))
            .WithErrorCode("Security.InvalidEnumValue")
            .WithMessage($"'{{PropertyName}}' must be a valid {typeof(TEnum).Name} value.");
    }

    /// <summary>
    /// Validates that a nullable 32-bit integer, when present, corresponds to a defined member of <typeparamref name="TEnum"/>.
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <typeparam name="TEnum">The target enum type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, int?> MustBeValidEnumWhenPresent<T, TEnum>(
        this IRuleBuilder<T, int?> ruleBuilder)
        where TEnum : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder
            .Must(static value => !value.HasValue || IsDefinedEnumUnderlyingInt32<TEnum>(value.Value))
            .WithErrorCode("Security.InvalidEnumValue")
            .WithMessage($"'{{PropertyName}}' must be a valid {typeof(TEnum).Name} value.");
    }

    /// <summary>
    /// Validates that a non-empty string parses to a defined member name of <typeparamref name="TEnum"/> (rejecting raw numeric strings and unauthorized flag combinations).
    /// </summary>
    /// <typeparam name="T">The validated model type.</typeparam>
    /// <typeparam name="TEnum">The target enum type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <returns>FluentValidation rule options for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ruleBuilder"/> is <see langword="null"/>.</exception>
    public static IRuleBuilderOptions<T, string?> MustBeValidEnumName<T, TEnum>(
        this IRuleBuilder<T, string?> ruleBuilder)
        where TEnum : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        return ruleBuilder
            .Must(static value => string.IsNullOrEmpty(value) || IsValidEnumMemberName<TEnum>(value))
            .WithErrorCode("Security.InvalidEnumName")
            .WithMessage($"'{{PropertyName}}' must be a valid {typeof(TEnum).Name} name.");
    }

    /// <summary>
    /// Evaluates whether <paramref name="rawUrl"/> is a syntactically valid, public routable HTTP(S) URL.
    /// </summary>
    /// <param name="rawUrl">The candidate URL string.</param>
    /// <param name="requireHttps">Whether <c>https</c> is mandatory.</param>
    /// <returns><see langword="true"/> if safe and public; otherwise <see langword="false"/>.</returns>
    public static bool IsPublicHttpOrHttpsUrl(string rawUrl, bool requireHttps = false)
    {
        if (string.IsNullOrWhiteSpace(rawUrl) || rawUrl.Contains('\0'))
        {
            return false;
        }

        string trimmedUrl = rawUrl.Trim();
        for (int i = 0; i < trimmedUrl.Length; i++)
        {
            if (char.IsControl(trimmedUrl[i]) || char.IsWhiteSpace(trimmedUrl[i]))
            {
                return false;
            }
        }

        if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        bool isHttps = string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        bool isHttp = string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
        if (!isHttps && (requireHttps || !isHttp))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        string host = uri.DnsSafeHost.TrimEnd('.');
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".nip.io", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".sslip.io", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".xip.io", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".localtest.me", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".lvh.me", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(host, "metadata.google.internal", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (IPAddress.TryParse(host, out IPAddress? ipAddress))
        {
            return IsPublicRoutableIp(ipAddress);
        }

        // Reject single-label hosts (e.g., intranet hostnames without a public TLD dot)
        if (!host.Contains('.'))
        {
            return false;
        }

        return true;
    }

    private static bool IsPublicRoutableIp(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return false;
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            Span<byte> bytes = stackalloc byte[4];
            if (!address.TryWriteBytes(bytes, out _))
            {
                return false;
            }

            uint ipv4 = BinaryPrimitives.ReadUInt32BigEndian(bytes);

            // 0.0.0.0/8 (Current network / unspecified)
            if ((ipv4 & 0xFF00_0000u) == 0x0000_0000u) return false;
            // 10.0.0.0/8 (RFC 1918 Private)
            if ((ipv4 & 0xFF00_0000u) == 0x0A00_0000u) return false;
            // 100.64.0.0/10 (RFC 6598 Carrier-Grade NAT)
            if ((ipv4 & 0xFFC0_0000u) == 0x6440_0000u) return false;
            // 127.0.0.0/8 (Loopback)
            if ((ipv4 & 0xFF00_0000u) == 0x7F00_0000u) return false;
            // 169.254.0.0/16 (Link-Local / Cloud Metadata 169.254.169.254)
            if ((ipv4 & 0xFFFF_0000u) == 0xA9FE_0000u) return false;
            // 172.16.0.0/12 (RFC 1918 Private)
            if ((ipv4 & 0xFFF0_0000u) == 0xAC10_0000u) return false;
            // 192.0.0.0/24 (IETF Protocol Assignments)
            if ((ipv4 & 0xFFFF_FF00u) == 0xC000_0000u) return false;
            // 192.0.2.0/24 (TEST-NET-1)
            if ((ipv4 & 0xFFFF_FF00u) == 0xC000_0200u) return false;
            // 192.168.0.0/16 (RFC 1918 Private)
            if ((ipv4 & 0xFFFF_0000u) == 0xC0A8_0000u) return false;
            // 198.18.0.0/15 (Benchmarking)
            if ((ipv4 & 0xFFFE_0000u) == 0xC612_0000u) return false;
            // 198.51.100.0/24 (TEST-NET-2)
            if ((ipv4 & 0xFFFF_FF00u) == 0xC633_6400u) return false;
            // 203.0.113.0/24 (TEST-NET-3)
            if ((ipv4 & 0xFFFF_FF00u) == 0xCB00_7100u) return false;
            // 224.0.0.0/4 (Multicast) & 240.0.0.0/4 (Reserved / Broadcast)
            if ((ipv4 & 0xE000_0000u) == 0xE000_0000u || (ipv4 & 0xF000_0000u) == 0xF000_0000u) return false;

            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.Equals(IPAddress.IPv6None) ||
                address.Equals(IPAddress.IPv6Any) ||
                address.IsIPv6LinkLocal ||
                address.IsIPv6SiteLocal ||
                address.IsIPv6Multicast)
            {
                return false;
            }

            Span<byte> bytes = stackalloc byte[16];
            if (!address.TryWriteBytes(bytes, out _))
            {
                return false;
            }

            // ::/96 (Deprecated RFC 4291 IPv4-compatible IPv6, e.g. [::169.254.169.254] or [::127.0.0.1])
            if (bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0 && bytes[3] == 0 &&
                bytes[4] == 0 && bytes[5] == 0 && bytes[6] == 0 && bytes[7] == 0 &&
                bytes[8] == 0 && bytes[9] == 0 && bytes[10] == 0 && bytes[11] == 0)
            {
                return false;
            }

            // ::ffff:0:0:0/96 (RFC 2765 SIIT IPv4-translated IPv6)
            if (bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0 && bytes[3] == 0 &&
                bytes[4] == 0 && bytes[5] == 0 && bytes[6] == 0 && bytes[7] == 0 &&
                bytes[8] == 0xFF && bytes[9] == 0xFF && bytes[10] == 0 && bytes[11] == 0)
            {
                return IsPublicRoutableIp(new IPAddress(bytes.Slice(12, 4)));
            }

            // 0100::/64 (RFC 6666 Discard-Only prefix)
            if (bytes[0] == 0x01 && bytes[1] == 0x00 &&
                bytes[2] == 0 && bytes[3] == 0 && bytes[4] == 0 && bytes[5] == 0 && bytes[6] == 0 && bytes[7] == 0)
            {
                return false;
            }

            // fc00::/7 (RFC 4193 Unique Local Addresses)
            if ((bytes[0] & 0xFE) == 0xFC) return false;
            // 2001:0000::/32 (RFC 4380 Teredo tunneling)
            if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x00 && bytes[3] == 0x00) return false;
            // 2001:0002::/48 (RFC 5180 Benchmarking)
            if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x00 && bytes[3] == 0x02 && bytes[4] == 0x00 && bytes[5] == 0x00) return false;
            // 2001:db8::/32 (Documentation)
            if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0D && bytes[3] == 0xB8) return false;
            // 2002::/16 (RFC 3056 6to4 embedded IPv4 in bytes[2..5])
            if (bytes[0] == 0x20 && bytes[1] == 0x02)
            {
                return IsPublicRoutableIp(new IPAddress(bytes.Slice(2, 4)));
            }
            // 64:ff9b:1::/48 (RFC 8215 Local-Use IPv4/IPv6 Translation)
            if (bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xFF && bytes[3] == 0x9B &&
                bytes[4] == 0x00 && bytes[5] == 0x01)
            {
                return false;
            }
            // 64:ff9b::/96 (NAT64 embedded IPv4 check)
            if (bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xFF && bytes[3] == 0x9B &&
                bytes[4] == 0 && bytes[5] == 0 && bytes[6] == 0 && bytes[7] == 0 &&
                bytes[8] == 0 && bytes[9] == 0 && bytes[10] == 0 && bytes[11] == 0)
            {
                var embeddedV4 = new IPAddress(bytes.Slice(12, 4));
                return IsPublicRoutableIp(embeddedV4);
            }

            return true;
        }

        return false;
    }

    private static bool IsDefinedEnumUnderlyingInt32<TEnum>(int value)
        where TEnum : struct, Enum
    {
        Type underlying = Enum.GetUnderlyingType(typeof(TEnum));
        if (underlying == typeof(int))
        {
            return Enum.IsDefined(typeof(TEnum), value);
        }
        if (underlying == typeof(byte))
        {
            return value is >= byte.MinValue and <= byte.MaxValue && Enum.IsDefined(typeof(TEnum), (byte)value);
        }
        if (underlying == typeof(sbyte))
        {
            return value is >= sbyte.MinValue and <= sbyte.MaxValue && Enum.IsDefined(typeof(TEnum), (sbyte)value);
        }
        if (underlying == typeof(short))
        {
            return value is >= short.MinValue and <= short.MaxValue && Enum.IsDefined(typeof(TEnum), (short)value);
        }
        if (underlying == typeof(ushort))
        {
            return value is >= ushort.MinValue and <= ushort.MaxValue && Enum.IsDefined(typeof(TEnum), (ushort)value);
        }
        if (underlying == typeof(uint))
        {
            return value >= 0 && Enum.IsDefined(typeof(TEnum), (uint)value);
        }
        if (underlying == typeof(long))
        {
            return Enum.IsDefined(typeof(TEnum), (long)value);
        }
        if (underlying == typeof(ulong))
        {
            return value >= 0 && Enum.IsDefined(typeof(TEnum), (ulong)value);
        }

        return false;
    }

    private static bool IsValidEnumMemberName<TEnum>(string value)
        where TEnum : struct, Enum
    {
        ReadOnlySpan<char> trimmed = value.AsSpan().Trim();
        var lookup = EnumMetadataCache<TEnum>.Names.GetAlternateLookup<ReadOnlySpan<char>>();
        if (!trimmed.Contains(','))
        {
            return lookup.Contains(trimmed);
        }

        if (!EnumMetadataCache<TEnum>.IsFlags)
        {
            return false;
        }

        foreach (Range segment in trimmed.Split(','))
        {
            if (!lookup.Contains(trimmed[segment].Trim()))
            {
                return false;
            }
        }

        return true;
    }

    private static class EnumMetadataCache<TEnum>
        where TEnum : struct, Enum
    {
        public static readonly bool IsFlags = typeof(TEnum).IsDefined(typeof(FlagsAttribute), inherit: false);

        public static readonly FrozenSet<string> Names =
            Enum.GetNames<TEnum>().ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    }

    private static bool ContainsHtmlMarkup(string value)
        => HtmlTagRegex().IsMatch(value);

    [GeneratedRegex(@"<\s*(?:/\s*[a-zA-Z]|[a-zA-Z][a-zA-Z0-9:-]*\b|!--|!DOCTYPE)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex HtmlTagRegex();
}
