// Copyright © Erickson Lopez. MIT License.
using FluentValidation;
using Xunit;

namespace EricksonLopez.Result.FluentValidation.Tests;

public sealed class SecurityValidationExtensionsTests
{
    private enum SampleOrderStatus
    {
        Draft = 1,
        Confirmed = 2
    }

    private sealed record SampleWebhookCommand(
        string Name,
        string? Description,
        string? CallbackUrl,
        SampleOrderStatus TypedStatus,
        int RawStatus,
        string? StatusName);

    private sealed class SampleWebhookValidator : AbstractValidator<SampleWebhookCommand>
    {
        public SampleWebhookValidator(bool requireHttps = false)
        {
            RuleFor(static x => x.Name).MustNotContainHtml().MustNotContainNullBytes();
            RuleFor(static x => x.Description).MustNotContainHtmlWhenPresent().MustNotContainNullBytes();
            RuleFor(static x => x.CallbackUrl).MustBePublicUrl(requireHttps);
            RuleFor(static x => x.TypedStatus).MustBeDefinedEnum();
            RuleFor(static x => x.RawStatus).MustBeValidEnum<SampleWebhookCommand, SampleOrderStatus>();
            RuleFor(static x => x.StatusName).MustBeValidEnumName<SampleWebhookCommand, SampleOrderStatus>();
        }
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("Hello <img src=x onerror=alert(1)>")]
    [InlineData("<!-- comment -->")]
    [InlineData("</div >")]
    public void MustNotContainHtml_RejectsMarkupVectors(string malicious)
    {
        var validator = new SampleWebhookValidator();
        var cmd = new SampleWebhookCommand(malicious, null, "https://api.example.com/hook", SampleOrderStatus.Draft, 1, "Draft");

        var result = validator.Validate(cmd);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, static e => e.ErrorCode == "Security.HtmlNotAllowed");
    }

    [Fact]
    public void MustNotContainHtml_AllowsMathematicalInequalitySymbols()
    {
        var validator = new SampleWebhookValidator();
        var cmd = new SampleWebhookCommand("Weight < 25 kg & > 5 kg", "Plain note", "https://api.example.com/hook", SampleOrderStatus.Confirmed, 2, "Confirmed");

        var result = validator.Validate(cmd);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void MustNotContainNullBytes_RejectsEmbeddedNullByte()
    {
        var validator = new SampleWebhookValidator();
        var cmd = new SampleWebhookCommand("bad\0string", null, "https://api.example.com/hook", SampleOrderStatus.Draft, 1, "Draft");

        var result = validator.Validate(cmd);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, static e => e.ErrorCode == "Security.NullByteNotAllowed");
    }

    [Theory]
    [InlineData("http://localhost:8080/hook")]
    [InlineData("http://127.0.0.1/admin")]
    [InlineData("http://[::1]/admin")]
    [InlineData("http://[::ffff:127.0.0.1]/admin")]
    [InlineData("http://[::ffff:169.254.169.254]/latest/meta-data/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("http://10.0.0.5/internal")]
    [InlineData("http://172.16.12.1/internal")]
    [InlineData("http://192.168.1.1/router")]
    [InlineData("http://100.64.0.1/cgnat")]
    [InlineData("http://0.0.0.0/zero")]
    [InlineData("http://[fd00::1]/ula")]
    [InlineData("http://[fe80::1]/linklocal")]
    [InlineData("file:///etc/passwd")]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://metadata.google.internal/computeMetadata/v1/")]
    [InlineData("http://intranet-host/api")]
    public void MustBePublicUrl_BlocksSsrfAndNonHttpSchemes(string unsafeUrl)
    {
        var validator = new SampleWebhookValidator();
        var cmd = new SampleWebhookCommand("Clean", null, unsafeUrl, SampleOrderStatus.Draft, 1, "Draft");

        var result = validator.Validate(cmd);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, static e => e.ErrorCode == "Security.UnsafeOrPrivateUrl");
    }

    [Fact]
    public void MustBePublicUrl_EnforcesRequireHttpsAndValidatesEnums()
    {
        var validator = new SampleWebhookValidator(requireHttps: true);
        var invalid = new SampleWebhookCommand(
            "Clean",
            null,
            "http://hooks.stripe.com/events",
            (SampleOrderStatus)99,
            99,
            "99");

        var res = validator.Validate(invalid);
        Assert.False(res.IsValid);
        Assert.Equal(4, res.Errors.Count);

        var valid = new SampleWebhookCommand(
            "Clean",
            null,
            "https://hooks.stripe.com/events",
            SampleOrderStatus.Confirmed,
            2,
            "confirmed");

        Assert.True(validator.Validate(valid).IsValid);
    }

    private enum ByteRole : byte
    {
        Guest = 0,
        Admin = 1
    }

    [System.Flags]
    private enum PermissionFlags
    {
        None = 0,
        Read = 1,
        Write = 2
    }

    private sealed record EnumAndSsrfEdgeCaseModel(int RawByteRole, string? RoleName, string? FlagsName, string? Url);

    private sealed class EnumAndSsrfEdgeCaseValidator : AbstractValidator<EnumAndSsrfEdgeCaseModel>
    {
        public EnumAndSsrfEdgeCaseValidator()
        {
            RuleFor(static x => x.RawByteRole).MustBeValidEnum<EnumAndSsrfEdgeCaseModel, ByteRole>();
            RuleFor(static x => x.RoleName).MustBeValidEnumName<EnumAndSsrfEdgeCaseModel, ByteRole>();
            RuleFor(static x => x.FlagsName).MustBeValidEnumName<EnumAndSsrfEdgeCaseModel, PermissionFlags>();
            RuleFor(static x => x.Url).MustBePublicUrl();
        }
    }

    [Theory]
    [InlineData("http://[::169.254.169.254]/latest/meta-data/")]
    [InlineData("http://[::127.0.0.1]/admin")]
    [InlineData("http://[2002:a9fe:a9fe::1]/6to4-meta")]
    [InlineData("http://[2001:0000:4136:e378:8000:63bf:3fff:fdd2]/teredo")]
    [InlineData("http://[64:ff9b:1::169.254.169.254]/rfc8215")]
    [InlineData("http://127.0.0.1.nip.io/admin")]
    [InlineData("http://169-254-169-254.sslip.io/latest")]
    public void MustBePublicUrl_BlocksIpv6TransitionTunnelsAndRebindingDomains(string unsafeUrl)
    {
        var validator = new EnumAndSsrfEdgeCaseValidator();
        var model = new EnumAndSsrfEdgeCaseModel(1, "Admin", "Read, Write", unsafeUrl);
        var result = validator.Validate(model);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, static e => e.ErrorCode == "Security.UnsafeOrPrivateUrl");
    }

    [Fact]
    public void MustBeValidEnum_PreventsByteTruncation_And_MustBeValidEnumName_PreventsFlagEscalation()
    {
        var validator = new EnumAndSsrfEdgeCaseValidator();

        // 256 would truncate to 0 (Guest) under (ByteRole)(byte)256; must be rejected!
        // "Guest, Admin" would parse to Admin (0 | 1 = 1) on non-[Flags] enum; must be rejected!
        var bad = new EnumAndSsrfEdgeCaseModel(256, "Guest, Admin", "Read, 2", "https://api.example.com/hook");
        var badRes = validator.Validate(bad);
        Assert.False(badRes.IsValid);
        Assert.Equal(3, badRes.Errors.Count);

        var good = new EnumAndSsrfEdgeCaseModel(1, "Admin", "Read, Write", "https://api.example.com/hook");
        Assert.True(validator.Validate(good).IsValid);
    }
}
