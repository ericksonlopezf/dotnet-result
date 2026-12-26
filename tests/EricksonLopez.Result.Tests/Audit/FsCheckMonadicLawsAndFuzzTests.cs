// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using EricksonLopez.Result;
using EricksonLopez.Result.Generic;
using EricksonLopez.Result.Maybe;
using EricksonLopez.Result.Serialization;
using FsCheck.Xunit;
using Xunit;

namespace EricksonLopez.Result.Tests.Audit;

public class FsCheckMonadicLawsAndFuzzTests
{
    [Property(MaxTest = 1000)]
    public bool Monad_LeftIdentity_Holds(int value, int delta)
    {
        Func<int, Result<int>> f = x => unchecked(x % 7 == 0)
            ? Result.Failure<int>(Error.Validation("V.Div7", "Divisible by 7"))
            : Result.Success(unchecked(x + delta));

        var left = Result.Success(value).Bind(f);
        var right = f(value);
        return ResultsSemanticallyEqual(left, right);
    }

    [Property(MaxTest = 1000)]
    public bool Monad_RightIdentity_Holds(bool isSuccess, int value, int codeSeed)
    {
        var m = isSuccess
            ? Result.Success(value)
            : Result.Failure<int>(Error.Failure($"E.{Math.Abs(codeSeed % 1000) + 1}", "Generated error"));

        var bound = m.Bind(static x => Result.Success(x));
        return ResultsSemanticallyEqual(bound, m);
    }

    [Property(MaxTest = 1000)]
    public bool Monad_Associativity_Holds(bool isSuccess, int value, int a, int b)
    {
        var m = isSuccess
            ? Result.Success(value)
            : Result.Failure<int>(Error.Failure("E.Init", "Initial failure"));

        Func<int, Result<int>> f = x => (x & 1) == 0
            ? Result.Success(unchecked(x + a))
            : Result.Failure<int>(Error.Validation("E.Odd", "Odd input"));

        Func<int, Result<long>> g = x => x == 0
            ? Result.Failure<long>(Error.Conflict("E.Zero", "Zero input"))
            : Result.Success(unchecked((long)x * b));

        var left = m.Bind(f).Bind(g);
        var right = m.Bind(x => f(x).Bind(g));
        return ResultsSemanticallyEqual(left, right);
    }

    [Property(MaxTest = 1000)]
    public bool Functor_Identity_And_Composition_Hold_Including_Nullable_And_NaN(bool isSuccess, bool useNaN, double rawValue, short addend)
    {
        double payload = useNaN ? double.NaN : rawValue;
        var r = isSuccess
            ? Result.Success(payload)
            : Result.Failure<double>(Error.NotFound("E.Missing", "Not found"));

        Func<double, double> f = x => x + addend;
        Func<double, string?> g = x => double.IsNaN(x) ? null : x.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

        var idMapped = r.Map(static x => x);
        var composedLeft = r.Map(f).Map(g);
        var composedRight = r.Map(x => g(f(x)));

        return r.Equals(idMapped) &&
               idMapped.GetHashCode() == r.GetHashCode() &&
               ResultsSemanticallyEqual(composedLeft, composedRight);
    }

    [Property(MaxTest = 1000)]
    public bool NonGenericResult_MonadicLaws_And_Equivalence_Hold(bool isSuccess, int seed, bool nextOk)
    {
        var r = isSuccess
            ? Result.Success()
            : Result.Failure(Error.Validation($"V.{Math.Abs(seed % 500) + 1}", "Invalid"));

        Func<Result> f = () => nextOk
            ? Result.Success()
            : Result.Failure(Error.Conflict("C.Next", "Conflict"));

        var leftId = Result.Success().Bind(f);
        var rightId = r.Bind(static () => Result.Success());

        return leftId.Equals(f()) &&
               rightId.Equals(r) &&
               r.Equals(r) &&
               (r.GetHashCode() == rightId.GetHashCode());
    }

    [Property(MaxTest = 1000)]
    public bool Maybe_FunctorComposition_And_MonadLaws_Hold_EvenAcrossNullProjections(bool hasValue, string? input, int suffix)
    {
        Maybe<string?> m = hasValue ? Maybe<string?>.Some(input) : Maybe<string?>.None;

        // Functor composition law: m.Map(f).Map(g) == m.Map(x => g(f(x))) even when f returns null!
        Func<string?, string?> f = s => string.IsNullOrEmpty(s) ? null : s + suffix;
        Func<string?, int> g = s => s?.Length ?? -1;

        var mapLeft = m.Map(f).Map(g);
        var mapRight = m.Map(x => g(f(x)));

        // Monad left/right identity & associativity
        Func<string?, Maybe<int>> k = s => s is null ? Maybe<int>.None : Maybe<int>.Some(s.Length);
        Func<int, Maybe<int>> h = n => (n & 1) == 0 ? Maybe<int>.Some(n * 2) : Maybe<int>.None;

        var leftIdentity = Maybe<string?>.Some(input).Bind(k);
        var rightIdentity = m.Bind(static x => Maybe<string?>.Some(x));
        var assocLeft = m.Bind(k).Bind(h);
        var assocRight = m.Bind(x => k(x).Bind(h));

        return mapLeft.Equals(mapRight) &&
               leftIdentity.Equals(k(input)) &&
               rightIdentity.Equals(m) &&
               assocLeft.Equals(assocRight);
    }

    [Property(MaxTest = 1000)]
    public bool GenericResult_TwoParameter_MonadicLaws_Hold(bool isSuccess, int value, byte errCode, int delta)
    {
        var m = isSuccess
            ? Result<int, string>.Success(value)
            : Result<int, string>.Failure($"ERR-{errCode}");

        Func<int, Result<int, string>> f = x => (x & 1) == 0
            ? Result<int, string>.Success(unchecked(x + delta))
            : Result<int, string>.Failure("ERR-100");

        Func<int, Result<long, string>> g = x => x == 0
            ? Result<long, string>.Failure("ERR-200")
            : Result<long, string>.Success(unchecked((long)x * 3));

        var leftId = Result<int, string>.Success(value).Bind(f);
        var rightId = m.Bind(static x => Result<int, string>.Success(x));
        var assocLeft = m.Bind(f).Bind(g);
        var assocRight = m.Bind(x => f(x).Bind(g));

        return leftId.Equals(f(value)) &&
               rightId.Equals(m) &&
               assocLeft.Equals(assocRight);
    }

    [Property(MaxTest = 1000)]
    public bool StrictErrorComparer_GetHashCode_IsOrderIndependent_And_EquivalenceRelationHolds(byte countSeed, int salt)
    {
        int count = (countSeed % 8) + 1;
        var pairs = Enumerable.Range(0, count)
            .Select(i => new KeyValuePair<string, object>($"key_{(i * 7 + Math.Abs(salt)) % 97}_{i}", i ^ salt))
            .ToArray();

        var forwardBuilder = Error.Create("E.Meta", "Metadata order test");
        foreach (var kv in pairs)
        {
            forwardBuilder = forwardBuilder.WithMetadata(kv.Key, kv.Value);
        }

        var reverseBuilder = Error.Create("E.Meta", "Metadata order test");
        for (int i = pairs.Length - 1; i >= 0; i--)
        {
            var kv = pairs[i];
            reverseBuilder = reverseBuilder.WithMetadata(kv.Key, kv.Value);
        }

        var forward = forwardBuilder.Build();
        var reverse = reverseBuilder.Build();

        return forward.Equals(reverse) &&
               reverse.Equals(forward) &&
               forward.GetHashCode() == reverse.GetHashCode() &&
               ErrorEqualityComparer.Strict.Equals(forward, reverse) &&
               ErrorEqualityComparer.Strict.Equals(reverse, forward) &&
               ErrorEqualityComparer.Strict.GetHashCode(forward) == ErrorEqualityComparer.Strict.GetHashCode(reverse);
    }

    [Fact]
    public void Fuzzing_TruncatedNonFinalJsonBuffers_AlwaysThrowJsonException()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new ErrorJsonConverter());
        options.Converters.Add(new ResultJsonConverter());
        options.Converters.Add(new ResultOfTJsonConverter<int>());

        var sampleError = Error.Create("E.Fuzz", "Fuzz payload")
            .WithMetadata("k1", "v1")
            .WithMetadata("k2", 42L)
            .WithInnerError(Error.Validation("E.Inner", "Inner desc"))
            .Build();

        byte[] fullJson = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(Result.Failure<int>(sampleError), options));
        var converter = new ResultOfTJsonConverter<int>();

        for (int len = 1; len < fullJson.Length; len++)
        {
            var slice = fullJson.AsSpan(0, len);
            bool threw = false;
            try
            {
                var reader = new Utf8JsonReader(slice, isFinalBlock: false, state: default);
                if (!reader.Read())
                {
                    threw = true;
                }
                else
                {
                    _ = converter.Read(ref reader, typeof(Result<int>), options);
                }
            }
            catch (JsonException)
            {
                threw = true;
            }

            Assert.True(threw, $"Expected truncated JSON prefix of length {len}/{fullJson.Length} to fail closed.");
        }
    }

    private static bool ResultsSemanticallyEqual<T>(Result<T> a, Result<T> b)
    {
        if (a.IsSuccess != b.IsSuccess || a.IsFailure != b.IsFailure)
        {
            return false;
        }

        return a.IsSuccess
            ? EqualityComparer<T>.Default.Equals(a.Value, b.Value)
            : Equals(a.Error, b.Error);
    }
}
