// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Result;
using Xunit;

namespace EricksonLopez.Result.Tests.Core;

public class ResultLinqExtensionsValidationTests
{
    [Fact]
    public void LinqExtensions_NullValidations()
    {
        var r = Result.Success(1);
        Assert.Throws<ArgumentNullException>("selector", () => ResultLinqExtensions.Select<int, int>(r, null!));
        Assert.Throws<ArgumentNullException>("collectionSelector", () => ResultLinqExtensions.SelectMany<int, int, int>(r, null!, (a, b) => 1));
        Assert.Throws<ArgumentNullException>("resultSelector", () => ResultLinqExtensions.SelectMany<int, int, int>(r, x => Result.Success(1), null!));
    }
}



