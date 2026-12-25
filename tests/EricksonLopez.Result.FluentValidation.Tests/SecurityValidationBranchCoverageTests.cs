// Copyright © Erickson Lopez. MIT License.
using System;
using FluentValidation;
using Xunit;

namespace EricksonLopez.Result.FluentValidation.Tests;

public sealed class SecurityValidationBranchCoverageTests
{
    private enum ByteEnum : byte { A = 1 }
    private enum SByteEnum : sbyte { A = 1 }
    private enum ShortEnum : short { A = 1 }
    private enum UShortEnum : ushort { A = 1 }
    private enum UIntEnum : uint { A = 1 }
    private enum LongEnum : long { A = 1 }
    private enum ULongEnum : ulong { A = 1 }

    [Flags]
    private enum SampleFlags { None = 0, Read = 1, Write = 2 }

    private sealed class EnumDto
    {
        public int B { get; set; }
        public int Sb { get; set; }
        public int S { get; set; }
        public int Us { get; set; }
        public int Ui { get; set; }
        public int L { get; set; }
        public int Ul { get; set; }
        public int? NullableEnum { get; set; }
        public ByteEnum DefinedEnum { get; set; } = ByteEnum.A;
        public string? HtmlOpt { get; set; }
        public string? NullBytes { get; set; }
        public string? PublicUrl { get; set; }
        public string? Name { get; set; }
        public string? FlagsName { get; set; }
    }

    private sealed class AllUnderlyingEnumsValidator : AbstractValidator<EnumDto>
    {
        public AllUnderlyingEnumsValidator()
        {
            RuleFor(x => x.B).MustBeValidEnum<EnumDto, ByteEnum>();
            RuleFor(x => x.Sb).MustBeValidEnum<EnumDto, SByteEnum>();
            RuleFor(x => x.S).MustBeValidEnum<EnumDto, ShortEnum>();
            RuleFor(x => x.Us).MustBeValidEnum<EnumDto, UShortEnum>();
            RuleFor(x => x.Ui).MustBeValidEnum<EnumDto, UIntEnum>();
            RuleFor(x => x.L).MustBeValidEnum<EnumDto, LongEnum>();
            RuleFor(x => x.Ul).MustBeValidEnum<EnumDto, ULongEnum>();
            RuleFor(x => x.NullableEnum).MustBeValidEnumWhenPresent<EnumDto, ByteEnum>();
            RuleFor(x => x.DefinedEnum).MustBeDefinedEnum<EnumDto, ByteEnum>();
            RuleFor(x => x.HtmlOpt).MustNotContainHtmlWhenPresent();
            RuleFor(x => x.NullBytes).MustNotContainNullBytes();
            RuleFor(x => x.PublicUrl).MustBePublicUrl(requireHttps: true);
            RuleFor(x => x.Name).MustBeValidEnumName<EnumDto, ByteEnum>();
            RuleFor(x => x.FlagsName).MustBeValidEnumName<EnumDto, SampleFlags>();
        }
    }

    [Fact]
    public void AllEnumUnderlyingTypes_And_Ipv6TranslationRanges_AreCovered()
    {
        var v = new AllUnderlyingEnumsValidator();

        Assert.True(v.Validate(new EnumDto { B = 1, Sb = 1, S = 1, Us = 1, Ui = 1, L = 1, Ul = 1, NullableEnum = null, Name = "A", FlagsName = "Read, Write", PublicUrl = "https://example.com" }).IsValid);
        Assert.True(v.Validate(new EnumDto { B = 1, Sb = 1, S = 1, Us = 1, Ui = 1, L = 1, Ul = 1, NullableEnum = 1, Name = "A", FlagsName = "Read", PublicUrl = "" }).IsValid);
        Assert.False(v.Validate(new EnumDto { B = -1, Sb = 999, S = 70000, Us = -1, Ui = -1, L = 99, Ul = -1, NullableEnum = 99, DefinedEnum = (ByteEnum)99, HtmlOpt = "<b>x</b>", NullBytes = "a\0b", PublicUrl = "http://127.0.0.1", Name = "UnknownMember", FlagsName = "Read, UnknownFlag" }).IsValid);
        Assert.False(v.Validate(new EnumDto { B = 300, Sb = -200, S = -70000, Us = 70000, Ui = 99, L = 1, Ul = 99, Name = "1", FlagsName = "Read, 1" }).IsValid);
        Assert.False(v.Validate(new EnumDto { B = 1, Sb = 1, S = 1, Us = 1, Ui = 1, L = 1, Ul = 1, Name = "A, B", FlagsName = "Read, " }).IsValid);
        Assert.False(v.Validate(new EnumDto { B = 1, Sb = 1, S = 1, Us = 1, Ui = 1, L = 1, Ul = 1, Name = "   ", FlagsName = "Read" }).IsValid);

        // URL, IPv4 reserved CIDRs, IPv6 special prefixes, and null-guard branches
        IRuleBuilder<EnumDto, string?> nullStrRule = null!;
        IRuleBuilder<EnumDto, ByteEnum> nullEnumRule = null!;
        IRuleBuilder<EnumDto, int> nullIntRule = null!;
        IRuleBuilder<EnumDto, int?> nullNullableIntRule = null!;
        Assert.Throws<ArgumentNullException>(() => nullStrRule.MustNotContainHtml());
        Assert.Throws<ArgumentNullException>(() => nullStrRule.MustNotContainNullBytes());
        Assert.Throws<ArgumentNullException>(() => nullStrRule.MustBePublicHttpsOrHttpUrl());
        Assert.Throws<ArgumentNullException>(() => nullEnumRule.MustBeDefinedEnum());
        Assert.Throws<ArgumentNullException>(() => nullIntRule.MustBeValidEnum<EnumDto, ByteEnum>());
        Assert.Throws<ArgumentNullException>(() => nullNullableIntRule.MustBeValidEnumWhenPresent<EnumDto, ByteEnum>());
        Assert.Throws<ArgumentNullException>(() => nullStrRule.MustBeValidEnumName<EnumDto, ByteEnum>());

        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("   "));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://example.com/\0"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://0.0.0.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://10.0.0.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://100.64.0.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://127.0.0.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://169.254.169.254"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://172.16.0.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://192.0.0.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://192.0.2.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://192.168.1.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://198.18.0.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://198.51.100.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://203.0.113.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://224.0.0.1"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://240.0.0.1"));
        Assert.True(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://8.8.8.8/dns"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("://not-a-valid-uri"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://example.com/bad\tpath"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("http://example.com", requireHttps: true));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("ftp://example.com"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://user:pass@example.com"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://intranethost/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[0100::1]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[2001:0000::1]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[2001:0002::1]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[2001:db8::1]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[2002:0a00:0001::1]/api"));
        Assert.True(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[2002:0808:0808::1]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[64:ff9b:1::1]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[64:ff9b::10.0.0.1]/api"));
        Assert.True(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[64:ff9b::8.8.8.8]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[::ffff:0:10.0.0.1]/api"));
        Assert.True(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[::ffff:0:8.8.8.8]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[::169.254.169.254]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[fd00::1]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[fe80::1]/api"));
        Assert.False(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[ff02::1]/api"));
        Assert.True(SecurityValidationExtensions.IsPublicHttpOrHttpsUrl("https://[2606:4700:4700::1111]/api"));
    }
}
