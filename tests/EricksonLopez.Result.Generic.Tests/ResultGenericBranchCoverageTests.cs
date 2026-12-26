// Copyright © Erickson Lopez. MIT License.
using System;
using Xunit;

namespace EricksonLopez.Result.Generic.Tests;

public sealed class ResultGenericBranchCoverageTests
{
    [Fact]
    public void AllCombinators_TStateOverloads_And_Guards_ExecuteAllBranches()
    {
        var ok = Result<int, string>.Success(10);
        var fail = Result<int, string>.Failure("ERR");
        Result<int, string> uninit = default;

        Assert.True(ok.TryGetValue(out int v) && v == 10);
        Assert.False(fail.TryGetValue(out _));
        Assert.False(ok.TryGetError(out _));
        Assert.True(fail.TryGetError(out string? e) && e == "ERR");
        Assert.Equal(10, ok.GetValueOrDefault(99));
        Assert.Equal(99, fail.GetValueOrDefault(99));

        Assert.Equal(10, ok.GetValueOrFallback(static err => err.Length));
        Assert.Equal(3, fail.GetValueOrFallback(static err => err.Length));
        Assert.Equal(10, ok.GetValueOrFallback(5, static (s, err) => s + err.Length));
        Assert.Equal(8, fail.GetValueOrFallback(5, static (s, err) => s + err.Length));

        Assert.Equal(25, ok.Map(5, static (s, x) => (x * 2) + s).Value);
        Assert.Equal("ERR", fail.Map(5, static (s, x) => (x * 2) + s).Error);

        Assert.Equal(10, ok.MapError(static err => err + "!").Value);
        Assert.Equal("ERR!", fail.MapError(static err => err + "!").Error);
        Assert.Equal(10, ok.MapError("!", static (s, err) => err + s).Value);
        Assert.Equal("ERR!", fail.MapError("!", static (s, err) => err + s).Error);

        Assert.Equal(15, ok.Bind(5, static (s, x) => Result<int, string>.Success(x + s)).Value);
        Assert.Equal("ERR", fail.Bind(5, static (s, x) => Result<int, string>.Success(x + s)).Error);
        Assert.Throws<InvalidOperationException>(() => ok.Bind(static _ => default(Result<int, string>)));
        Assert.Throws<InvalidOperationException>(() => ok.Bind(1, static (_, _) => default(Result<int, string>)));

        Assert.True(ok.Ensure(static x => x > 5, "SMALL").IsSuccess);
        Assert.Equal("SMALL", ok.Ensure(static x => x > 50, "SMALL").Error);
        Assert.Equal("ERR", fail.Ensure(static x => x > 5, "SMALL").Error);

        Assert.True(ok.Ensure(5, static (s, x) => x > s, static (s, x) => $"<{s}").IsSuccess);
        Assert.Equal("<50", ok.Ensure(50, static (s, x) => x > s, static (s, x) => $"<{s}").Error);
        Assert.Equal("ERR", fail.Ensure(5, static (s, x) => x > s, static (s, x) => $"<{s}").Error);

        Assert.Equal(10, ok.Recover(static _ => Result<int, string>.Success(0)).Value);
        Assert.Equal(77, fail.Recover(static _ => Result<int, string>.Success(77)).Value);
        Assert.Equal(10, ok.Recover(7, static (s, _) => Result<int, string>.Success(s)).Value);
        Assert.Equal(7, fail.Recover(7, static (s, _) => Result<int, string>.Success(s)).Value);
        Assert.Throws<InvalidOperationException>(() => fail.Recover(static _ => default));
        Assert.Throws<InvalidOperationException>(() => fail.Recover(1, static (_, _) => default));

        int tapped = 0;
        ok.TapOnSuccess(x => tapped += x).TapOnSuccess(5, (s, x) => tapped += s + x);
        fail.TapOnSuccess(_ => tapped += 1000).TapOnSuccess(5, (_, _) => tapped += 1000);
        Assert.Equal(25, tapped);

        int failTapped = 0;
        ok.TapOnFailure(_ => failTapped += 1000).TapOnFailure(5, (_, _) => failTapped += 1000);
        fail.TapOnFailure(err => failTapped += err.Length).TapOnFailure(5, (s, err) => failTapped += s + err.Length);
        Assert.Equal(11, failTapped);

        Assert.Equal(15, ok.Match(5, static (s, x) => x + s, static (s, _) => -s));
        Assert.Equal(-5, fail.Match(5, static (s, x) => x + s, static (s, _) => -s));

        Assert.True(ok.ToResult(static e => Error.Failure(e, e)).IsSuccess);
        Assert.Equal("ERR", fail.ToResult(static e => Error.Failure(e, e)).Error.Code);
        Assert.True(ok.ToResult("P.", static (p, e) => Error.Failure(p + e, e)).IsSuccess);
        Assert.Equal("P.ERR", fail.ToResult("P.", static (p, e) => Error.Failure(p + e, e)).Error.Code);

        // Equality, operators, GetHashCode, ToString, and uninitialized throws
        Assert.True(ok == Result<int, string>.Success(10));
        Assert.True(ok != fail);
        Assert.True(uninit.Equals((object)default(Result<int, string>)));
        Assert.False(ok.Equals("not-a-result"));
        Assert.Equal(0, uninit.GetHashCode());
        Assert.NotEqual(ok.GetHashCode(), fail.GetHashCode());
        Assert.Equal("Uninitialized", uninit.ToString());

        Assert.Throws<InvalidOperationException>(() => _ = uninit.Value);
        Assert.Throws<InvalidOperationException>(() => _ = uninit.Error);
        Assert.Throws<InvalidOperationException>(() => uninit.GetValueOrFallback(static _ => 0));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(static _ => true, "E"));
        Assert.Throws<InvalidOperationException>(() => uninit.Recover(static _ => Result<int, string>.Success(1)));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnSuccess(static _ => { }));
        Assert.Throws<InvalidOperationException>(() => uninit.TapOnFailure(static _ => { }));
    }

    [Fact]
    public void AllCombinators_NullArgumentsAndHashCodes_ThrowExpectedParameterNames()
    {
        var ok = Result<string, string>.Success("val");
        var okOther = Result<string, string>.Success("other");
        var fail = Result<string, string>.Failure("err");
        var failOther = Result<string, string>.Failure("otherErr");

        Assert.NotEqual(ok.GetHashCode(), okOther.GetHashCode());
        Assert.NotEqual(fail.GetHashCode(), failOther.GetHashCode());
        Assert.NotEqual(HashCode.Combine(true, 0), ok.GetHashCode());
        Assert.NotEqual(HashCode.Combine(false, 0), fail.GetHashCode());

        var exBindUninit = Assert.Throws<InvalidOperationException>(() => ok.Bind(static _ => default(Result<int, string>)));
        Assert.Contains("uninitialized", exBindUninit.Message, StringComparison.OrdinalIgnoreCase);

        Assert.Throws<ArgumentNullException>("fallback", () => ok.GetValueOrFallback((Func<string, string>)null!));
        Assert.Throws<ArgumentNullException>("fallback", () => ok.GetValueOrFallback(1, (Func<int, string, string>)null!));
        Assert.Throws<ArgumentNullException>("mapper", () => ok.Map((Func<string, int>)null!));
        Assert.Throws<ArgumentNullException>("mapper", () => ok.Map(1, (Func<int, string, int>)null!));
        Assert.Throws<ArgumentNullException>("errorMapper", () => ok.MapError((Func<string, string>)null!));
        Assert.Throws<ArgumentNullException>("errorMapper", () => ok.MapError(1, (Func<int, string, string>)null!));
        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind((Func<string, Result<int, string>>)null!));
        Assert.Throws<ArgumentNullException>("bind", () => ok.Bind(1, (Func<int, string, Result<int, string>>)null!));
        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure((Func<string, bool>)null!, "E"));
        Assert.Throws<ArgumentNullException>("error", () => ok.Ensure(static _ => true, (string)null!));
        Assert.Throws<ArgumentNullException>("predicate", () => ok.Ensure(1, (Func<int, string, bool>)null!, static (_, _) => "E"));
        Assert.Throws<ArgumentNullException>("errorFactory", () => ok.Ensure(1, static (_, _) => true, (Func<int, string, string>)null!));
        Assert.Throws<ArgumentNullException>("recovery", () => ok.Recover((Func<string, Result<string, string>>)null!));
        Assert.Throws<ArgumentNullException>("recovery", () => ok.Recover(1, (Func<int, string, Result<string, string>>)null!));
        Assert.Throws<ArgumentNullException>("action", () => ok.TapOnSuccess((Action<string>)null!));
        Assert.Throws<ArgumentNullException>("action", () => ok.TapOnSuccess(1, (Action<int, string>)null!));
        Assert.Throws<ArgumentNullException>("action", () => ok.TapOnFailure((Action<string>)null!));
        Assert.Throws<ArgumentNullException>("action", () => ok.TapOnFailure(1, (Action<int, string>)null!));
        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Match((Func<string, int>)null!, static _ => 0));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Match(static _ => 0, (Func<string, int>)null!));
        Assert.Throws<ArgumentNullException>("onSuccess", () => ok.Match(1, (Func<int, string, int>)null!, static (_, _) => 0));
        Assert.Throws<ArgumentNullException>("onFailure", () => ok.Match(1, static (_, _) => 0, (Func<int, string, int>)null!));
        Assert.Throws<ArgumentNullException>("errorMapper", () => ok.ToResult((Func<string, Error>)null!));
        Assert.Throws<ArgumentNullException>("errorMapper", () => ok.ToResult(1, (Func<int, string, Error>)null!));

        // Exhaustive uninitialized default Result<TValue, TError> checks across every combinator and message
        Result<int, string> uninit = default;
        void AssertUninit(Action act)
        {
            var ex = Assert.Throws<InvalidOperationException>(act);
            Assert.Contains("uninitialized", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        AssertUninit(() => _ = uninit.Value);
        AssertUninit(() => _ = uninit.Error);
        AssertUninit(() => uninit.GetValueOrFallback(static _ => 0));
        AssertUninit(() => uninit.GetValueOrFallback(1, static (_, _) => 0));
        AssertUninit(() => uninit.Map(static x => x));
        AssertUninit(() => uninit.Map(1, static (_, x) => x));
        AssertUninit(() => uninit.MapError(static e => e));
        AssertUninit(() => uninit.MapError(1, static (_, e) => e));
        AssertUninit(() => uninit.Bind(static x => Result<int, string>.Success(x)));
        AssertUninit(() => uninit.Bind(1, static (_, x) => Result<int, string>.Success(x)));
        AssertUninit(() => uninit.Ensure(static _ => true, "E"));
        AssertUninit(() => uninit.Ensure(1, static (_, _) => true, static (_, _) => "E"));
        AssertUninit(() => uninit.Recover(static _ => Result<int, string>.Success(1)));
        AssertUninit(() => uninit.Recover(1, static (_, _) => Result<int, string>.Success(1)));
        AssertUninit(() => uninit.TapOnSuccess(static _ => { }));
        AssertUninit(() => uninit.TapOnSuccess(1, static (_, _) => { }));
        AssertUninit(() => uninit.TapOnFailure(static _ => { }));
        AssertUninit(() => uninit.TapOnFailure(1, static (_, _) => { }));
        AssertUninit(() => uninit.Match(static x => x, static _ => 0));
        AssertUninit(() => uninit.Match(1, static (_, x) => x, static (_, _) => 0));
        AssertUninit(() => uninit.ToResult(static e => Error.Failure(e, e)));
        AssertUninit(() => uninit.ToResult(1, static (_, e) => Error.Failure(e, e)));

        var failRes = Result<int, string>.Failure("ERR");
        var exRec = Assert.Throws<InvalidOperationException>(() => failRes.Recover(1, static (_, _) => default));
        Assert.Contains("uninitialized", exRec.Message, StringComparison.OrdinalIgnoreCase);
        var exRec1 = Assert.Throws<InvalidOperationException>(() => failRes.Recover(static _ => default));
        Assert.Contains("uninitialized", exRec1.Message, StringComparison.OrdinalIgnoreCase);
        var exBindS = Assert.Throws<InvalidOperationException>(() => Result<int, string>.Success(1).Bind(1, static (_, _) => default(Result<int, string>)));
        Assert.Contains("uninitialized", exBindS.Message, StringComparison.OrdinalIgnoreCase);
    }
}
