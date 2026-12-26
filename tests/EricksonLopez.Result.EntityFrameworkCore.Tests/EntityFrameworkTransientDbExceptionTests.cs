// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Xunit;

namespace EricksonLopez.Result.EntityFrameworkCore.Tests;

public sealed class EntityFrameworkTransientDbExceptionTests
{
    public sealed class SampleRow
    {
        public int Id { get; set; }
    }

    private sealed class TransientTestDbException : DbException
    {
        public override bool IsTransient => true;
    }

    private sealed class ThrowingDbContext(DbContextOptions options) : DbContext(options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => Task.FromException<int>(new TransientTestDbException());
    }

    private sealed class ThrowingAsyncQueryProvider : IAsyncQueryProvider
    {
        public IQueryable CreateQuery(Expression expression) => new ThrowingAsyncQueryable<SampleRow>(expression);
        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new ThrowingAsyncQueryable<TElement>(expression);
        public object? Execute(Expression expression) => throw new TransientTestDbException();
        public TResult Execute<TResult>(Expression expression) => throw new TransientTestDbException();
        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
            => throw new TransientTestDbException();
    }

    private sealed class ThrowingAsyncQueryable<T>(Expression? expression = null) : IQueryable<T>, IAsyncEnumerable<T>
    {
        public Type ElementType => typeof(T);
        public Expression Expression { get; } = expression ?? Expression.Constant(Array.Empty<T>().AsQueryable());
        public IQueryProvider Provider { get; } = new ThrowingAsyncQueryProvider();
        public IEnumerator<T> GetEnumerator() => throw new TransientTestDbException();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) => new ThrowingEnumerator();

        private sealed class ThrowingEnumerator : IAsyncEnumerator<T>
        {
            public T Current => default!;
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
            public ValueTask<bool> MoveNextAsync() => ValueTask.FromException<bool>(new TransientTestDbException());
        }
    }

    [Fact]
    public async Task AllEfCoreResultExtensions_MapDirectTransientDbException_ToTransientUnavailableError()
    {
        var dbOpts = new DbContextOptionsBuilder<ThrowingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        await using var ctx = new ThrowingDbContext(dbOpts);

        var saveRes = await ctx.SaveChangesAsyncToResult();
        saveRes.IsFailure.Should().BeTrue();
        saveRes.Error.Code.Should().Be(EntityFrameworkErrorCodes.TransientFailure);
        saveRes.Error.Retryability.Should().Be(ErrorRetryability.Transient);

        var query = new ThrowingAsyncQueryable<SampleRow>();
        var nf = Error.NotFound("SampleRow.NotFound", "Missing");

        var firstRes = await query.FirstOrDefaultToResultAsync(x => x.Id == 1, nf);
        firstRes.Error.Code.Should().Be(EntityFrameworkErrorCodes.TransientFailure);

        var singleRes = await query.SingleOrDefaultToResultAsync(x => x.Id == 1, nf);
        singleRes.Error.Code.Should().Be(EntityFrameworkErrorCodes.TransientFailure);

        var listRes = await query.ToListToResultAsync();
        listRes.Error.Code.Should().Be(EntityFrameworkErrorCodes.TransientFailure);
    }
}
