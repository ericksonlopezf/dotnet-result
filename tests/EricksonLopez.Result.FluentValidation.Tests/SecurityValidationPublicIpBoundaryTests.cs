// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using FluentValidation;
using FluentValidation.Results;
using Xunit;

namespace EricksonLopez.Result.FluentValidation.Tests;

public sealed class SecurityValidationPublicIpBoundaryTests
{
    private sealed record PublicUrlModel(string? Url, string? Text);
    private sealed record EnumIntModel(int Value);
    private sealed record EnumNameModel(string? Name);

    private enum ByteEnum : byte { Min = byte.MinValue, Max = byte.MaxValue }
    private enum SByteEnum : sbyte { Min = sbyte.MinValue, Max = sbyte.MaxValue }
    private enum ShortEnum : short { Min = short.MinValue, Max = short.MaxValue }
    private enum UShortEnum : ushort { Min = ushort.MinValue, Max = ushort.MaxValue }
    private enum UIntEnum : uint { Zero = 0 }
    private enum ULongEnum : ulong { Zero = 0 }
    private enum NonFlagsEnum { Alpha = 1, Beta = 2 }

    [Flags]
    private enum TestFlagsEnum { Alpha = 1, Beta = 2 }

    private sealed class PublicUrlValidator : AbstractValidator<PublicUrlModel>
    {
        public PublicUrlValidator(bool requireHttps = false)
        {
            RuleFor(static x => x.Url).MustBePublicUrl(requireHttps);
            RuleFor(static x => x.Text).MustNotContainHtml().MustNotContainNullBytes();
        }
    }

    private sealed class EnumIntValidator<TEnum> : AbstractValidator<EnumIntModel>
        where TEnum : struct, Enum
    {
        public EnumIntValidator()
        {
            RuleFor(static x => x.Value).MustBeValidEnum<EnumIntModel, TEnum>();
        }
    }

    private sealed class EnumNameValidator<TEnum> : AbstractValidator<EnumNameModel>
        where TEnum : struct, Enum
    {
        public EnumNameValidator()
        {
            RuleFor(static x => x.Name).MustBeValidEnumName<EnumNameModel, TEnum>();
        }
    }

    [Theory]
    [InlineData("http://1.0.0.1/ok")]
    [InlineData("http://8.8.8.8/dns")]
    [InlineData("http://9.255.255.255/before-rfc1918-10")]
    [InlineData("http://11.0.0.1/after-rfc1918-10")]
    [InlineData("http://100.63.255.255/before-cgnat")]
    [InlineData("http://100.128.0.1/after-cgnat")]
    [InlineData("http://126.255.255.254/before-loopback")]
    [InlineData("http://128.0.0.1/after-loopback")]
    [InlineData("http://169.253.255.255/before-linklocal")]
    [InlineData("http://169.255.0.1/after-linklocal")]
    [InlineData("http://172.15.255.255/before-172-16")]
    [InlineData("http://172.32.0.1/after-172-31")]
    [InlineData("http://192.0.1.1/between-192-0-0-and-test-net-1")]
    [InlineData("http://192.0.3.1/after-test-net-1")]
    [InlineData("http://192.167.255.255/before-192-168")]
    [InlineData("http://192.169.0.1/after-192-168")]
    [InlineData("http://198.17.255.255/before-benchmark")]
    [InlineData("http://198.20.0.1/after-benchmark")]
    [InlineData("http://198.51.99.1/before-test-net-2")]
    [InlineData("http://198.51.101.1/after-test-net-2")]
    [InlineData("http://203.0.112.1/before-test-net-3")]
    [InlineData("http://203.0.114.1/after-test-net-3")]
    [InlineData("http://223.255.255.254/last-unicast-before-multicast")]
    [InlineData("http://[2001:4860:4860::8888]/google-v6")]
    [InlineData("http://[2606:4700:4700::1111]/cloudflare-v6")]
    [InlineData("http://[0101::1]/outside-discard")]
    [InlineData("http://[2001:0001::1]/outside-teredo")]
    [InlineData("http://[2001:0002:0001::1]/outside-bmwg")]
    [InlineData("http://[2001:0db9::1]/outside-docs")]
    [InlineData("http://[64:ff9b:0002::1]/outside-nat64")]
    [InlineData("http://[fbff::1]/before-ula")]
    [InlineData("http://[fe00::1]/between-ula-and-linklocal")]
    [InlineData("http://[fe7f::1]/before-linklocal-v6")]
    [InlineData("https://[2003:0000:0000:0000:ffff:0000:127.0.0.1]/outside-siit")]
    [InlineData("https://[2401:0002:0000::1]/outside-bmwg-prefix")]
    [InlineData("https://[2401:0db8::1]/outside-docs-prefix")]
    [InlineData("https://[2064:ff9b:0001::1]/outside-nat64-local")]
    [InlineData("https://[2064:ff9b::127.0.0.1]/outside-nat64-prefix")]
    public void MustBePublicUrl_AllowsNonReservedPublicIpv4AndIpv6BoundaryAddresses(string publicUrl)
    {
        var validator = new PublicUrlValidator();
        var result = validator.Validate(new PublicUrlModel(publicUrl, "safe text"));
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Theory]
    [InlineData("http://[fec0::1]/site-local-v6")]
    [InlineData("http://[feff::1]/site-local-v6-top")]
    [InlineData("http://[::]/ipv6-any")]
    [InlineData("http://240.0.0.1/reserved-v4")]
    [InlineData("http://255.255.255.254/reserved-v4-top")]
    [InlineData("https://localhost/path")]
    [InlineData("https://sub.localhost/path")]
    [InlineData("https://printer.local/path")]
    [InlineData("https://service.internal/path")]
    [InlineData("https://metadata.google.internal/computeMetadata/v1/")]
    [InlineData("https://./empty-host-after-trim")]
    [InlineData("https://example.com/\x01control")]
    public void MustBePublicUrl_RejectsSiteLocalReservedAndBlockedHosts(string privateUrl)
    {
        var validator = new PublicUrlValidator();
        var result = validator.Validate(new PublicUrlModel(privateUrl, "safe text"));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void IsPublicHttpOrHttpsUrl_DirectCalls_RejectWhitespaceNullByteControlAndDotHost()
    {
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("   "));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://example.com/\0"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://example.com/\x01"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://./"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://sub.localhost"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://printer.local"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://service.internal"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://metadata.google.internal"));
    }

    [Fact]
    public void MustBePublicUrl_Message_ReflectsRequireHttpsFlag()
    {
        var httpOrHttps = new PublicUrlValidator(requireHttps: false).Validate(new PublicUrlModel("http://localhost", "ok"));
        var httpsOnly = new PublicUrlValidator(requireHttps: true).Validate(new PublicUrlModel("http://8.8.8.8", "ok"));

        Assert.False(httpOrHttps.IsValid);
        Assert.Equal("'Url' must be a valid public HTTP/HTTPS URL and must not target private or internal network addresses.", httpOrHttps.Errors[0].ErrorMessage);
        Assert.False(httpsOnly.IsValid);
        Assert.Equal("'Url' must be a valid public HTTPS URL and must not target private or internal network addresses.", httpsOnly.Errors[0].ErrorMessage);
    }

    [Fact]
    public void MustBeValidEnum_UnderlyingIntegerTypes_EnforceExactMinAndMaxBoundaries()
    {
        var byteVal = new EnumIntValidator<ByteEnum>();
        Assert.True(byteVal.Validate(new EnumIntModel(byte.MinValue)).IsValid);
        Assert.True(byteVal.Validate(new EnumIntModel(byte.MaxValue)).IsValid);
        Assert.False(byteVal.Validate(new EnumIntModel(-1)).IsValid);
        Assert.False(byteVal.Validate(new EnumIntModel(256)).IsValid);

        var sbyteVal = new EnumIntValidator<SByteEnum>();
        Assert.True(sbyteVal.Validate(new EnumIntModel(sbyte.MinValue)).IsValid);
        Assert.True(sbyteVal.Validate(new EnumIntModel(sbyte.MaxValue)).IsValid);
        Assert.False(sbyteVal.Validate(new EnumIntModel(-129)).IsValid);
        Assert.False(sbyteVal.Validate(new EnumIntModel(128)).IsValid);

        var shortVal = new EnumIntValidator<ShortEnum>();
        Assert.True(shortVal.Validate(new EnumIntModel(short.MinValue)).IsValid);
        Assert.True(shortVal.Validate(new EnumIntModel(short.MaxValue)).IsValid);
        Assert.False(shortVal.Validate(new EnumIntModel(-32769)).IsValid);
        Assert.False(shortVal.Validate(new EnumIntModel(32768)).IsValid);

        var ushortVal = new EnumIntValidator<UShortEnum>();
        Assert.True(ushortVal.Validate(new EnumIntModel(ushort.MinValue)).IsValid);
        Assert.True(ushortVal.Validate(new EnumIntModel(ushort.MaxValue)).IsValid);
        Assert.False(ushortVal.Validate(new EnumIntModel(-1)).IsValid);
        Assert.False(ushortVal.Validate(new EnumIntModel(65536)).IsValid);

        var uintVal = new EnumIntValidator<UIntEnum>();
        Assert.True(uintVal.Validate(new EnumIntModel(0)).IsValid);
        Assert.False(uintVal.Validate(new EnumIntModel(-1)).IsValid);

        var ulongVal = new EnumIntValidator<ULongEnum>();
        Assert.True(ulongVal.Validate(new EnumIntModel(0)).IsValid);
        Assert.False(ulongVal.Validate(new EnumIntModel(-1)).IsValid);
    }

    [Fact]
    public void MustBeValidEnumName_WhitespaceAndNonFlagsCommaList_AreRejected()
    {
        var nonFlags = new EnumNameValidator<NonFlagsEnum>();
        Assert.False(nonFlags.Validate(new EnumNameModel("   ")).IsValid);
        Assert.False(nonFlags.Validate(new EnumNameModel("Alpha, Beta")).IsValid);
        Assert.True(nonFlags.Validate(new EnumNameModel("Alpha")).IsValid);

        var flags = new EnumNameValidator<TestFlagsEnum>();
        Assert.True(flags.Validate(new EnumNameModel("Alpha, Beta")).IsValid);
        Assert.False(flags.Validate(new EnumNameModel("Alpha, 0")).IsValid);
        Assert.False(flags.Validate(new EnumNameModel("Alpha, 9")).IsValid);
        Assert.False(flags.Validate(new EnumNameModel("Alpha, ")).IsValid);
    }

    [Fact]
    public void ToValidationResult_NullGuardAndSensitivePlaceholderRedaction_CoverAllBranches()
    {
        Assert.Throws<ArgumentNullException>("validationResult", () => ((ValidationResult)null!).ToValidationResult());
        Assert.Throws<ArgumentNullException>("validationResult", () => ((ValidationResult)null!).ToValidationResult(42));

        var sensitiveComparisonFailure = new ValidationFailure("DisplayName", "Must match", "userVisible")
        {
            FormattedMessagePlaceholderValues = new Dictionary<string, object>
            {
                ["ComparisonProperty"] = "Password",
                ["ComparisonValue"] = "secret123",
                ["pwd"] = "rawPwd",
                [""] = "emptyKeyShouldNotRedact",
                ["MinLength"] = 8
            }
        };

        var insensitiveComparisonFailure = new ValidationFailure("DisplayName", "Must match", "userVisible")
        {
            FormattedMessagePlaceholderValues = new Dictionary<string, object>
            {
                ["ComparisonProperty"] = "ConfirmName",
                ["ComparisonValue"] = "publicVal"
            }
        };

        var sensitivePropertyNoComparisonProp = new ValidationFailure("Password", "Mismatch", "s3cr3t")
        {
            FormattedMessagePlaceholderValues = new Dictionary<string, object>
            {
                ["ComparisonValue"] = "alsoSecret"
            }
        };

        var nullPropFailure = new ValidationFailure(null, "Model invalid");

        var vr = new ValidationResult(new[]
        {
            sensitiveComparisonFailure,
            insensitiveComparisonFailure,
            sensitivePropertyNoComparisonProp,
            nullPropFailure
        });

        var result = vr.ToValidationResult();
        Assert.True(result.IsFailure);
        Assert.Equal("DisplayName", result.Error.InnerErrors[0].Metadata["propertyName"]);
        Assert.Equal("[REDACTED]", result.Error.InnerErrors[0].Metadata["placeholder.ComparisonValue"]);
        Assert.Equal("[REDACTED]", result.Error.InnerErrors[0].Metadata["placeholder.pwd"]);
        Assert.Equal("emptyKeyShouldNotRedact", result.Error.InnerErrors[0].Metadata["placeholder."]);
        Assert.Equal(8, result.Error.InnerErrors[0].Metadata["placeholder.MinLength"]);

        Assert.Equal("publicVal", result.Error.InnerErrors[1].Metadata["placeholder.ComparisonValue"]);
        Assert.Equal("[REDACTED]", result.Error.InnerErrors[2].Metadata["placeholder.ComparisonValue"]);
        Assert.Equal(string.Empty, result.Error.InnerErrors[3].Metadata["propertyName"]);
    }
}
