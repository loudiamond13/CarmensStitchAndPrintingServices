using System.Data;
using System.Data.Common;
using Csps.Infrastructure.Money;
using Csps.Testing;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Csps.Infrastructure.IntegrationTests.Money;

/// <summary>
/// The ledger read runs serializable (D-105), and SQL Server keeps that level on the connection after the transaction ends. Whoever
/// borrows the connection next from the pool must still get read committed (14 D-151). Each test uses a pool of its own.
/// </summary>
public sealed class StaffLedgerConnectionResetTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    private const int ReadCommitted = PoolOfItsOwn.ReadCommitted;
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AfterASuccessfulLedgerReadTheNextBorrowerOfThePoolRunsAtReadCommitted()
    {
        var person = await OrderSeeding.AddStaffAsync(database, "Ana", Now);
        using var pool = new PoolOfItsOwn(database);
        (await pool.NextBorrowerLevelAsync(TestContext.Current.CancellationToken)).ShouldBe(ReadCommitted, "setup: a pool nobody has used starts at read committed");

        await using (var context = pool.CreateContext())
        {
            var page = await new StaffMoneyReader(context).GetLedgerPageAsync(person, 1, 10, false, TestContext.Current.CancellationToken);
            page.Total.ShouldBe(0);
        }

        (await pool.NextBorrowerLevelAsync(TestContext.Current.CancellationToken))
            .ShouldBe(ReadCommitted, "the ledger read left its pooled connection at serializable (4); the next request on it would read at serializable");
    }

    [Fact]
    public async Task AfterAFailedLedgerReadTheNextBorrowerOfThePoolRunsAtReadCommitted()
    {
        var person = await OrderSeeding.AddStaffAsync(database, "Ana", Now);
        using var pool = new PoolOfItsOwn(database);
        var failing = new FailTheFirstRead(new InvalidOperationException("The ledger read failed."));

        await using (var context = pool.CreateContext(failing))
        {
            var error = await Should.ThrowAsync<InvalidOperationException>(
                () => new StaffMoneyReader(context).GetLedgerPageAsync(person, 1, 10, false, TestContext.Current.CancellationToken));
            error.Message.ShouldBe("The ledger read failed.");
        }

        failing.LevelOfTheTransaction.ShouldBe(IsolationLevel.Serializable, "setup: the failure must come after the serializable transaction has begun");
        (await pool.NextBorrowerLevelAsync(TestContext.Current.CancellationToken))
            .ShouldBe(ReadCommitted, "a failed ledger read left its pooled connection at serializable (4)");
    }

    [Fact]
    public async Task AfterACancelledLedgerReadTheNextBorrowerOfThePoolRunsAtReadCommitted()
    {
        var person = await OrderSeeding.AddStaffAsync(database, "Ana", Now);
        using var pool = new PoolOfItsOwn(database);
        using var cancel = new CancellationTokenSource();

        await using (var context = pool.CreateContext(new CancelOnTheFirstRead(cancel)))
        {
            await Should.ThrowAsync<OperationCanceledException>(
                () => new StaffMoneyReader(context).GetLedgerPageAsync(person, 1, 10, false, cancel.Token));
        }

        cancel.IsCancellationRequested.ShouldBeTrue("setup: the request was cancelled during the read");
        (await pool.NextBorrowerLevelAsync(TestContext.Current.CancellationToken))
            .ShouldBe(ReadCommitted, "a cancelled ledger read left its pooled connection at serializable (4)");
    }

    // The next borrower asks for a connection at the instant EF closes the ledger's connection, which is when the pool can hand
    // that connection out again. Only a reset that runs before the close is early enough; a reset after the close is too late.
    [Fact]
    public async Task ABorrowerThatTakesTheConnectionAtTheMomentEfClosesItRunsAtReadCommitted()
    {
        var person = await OrderSeeding.AddStaffAsync(database, "Ana", Now);
        using var pool = new PoolOfItsOwn(database);
        (await pool.NextBorrowerLevelAsync(TestContext.Current.CancellationToken)).ShouldBe(ReadCommitted, "setup: a pool nobody has used starts at read committed");
        var borrower = new BorrowWhenEfClosesTheConnection(pool.ConnectionString);

        await using (var context = pool.CreateContext(borrower))
        {
            await new StaffMoneyReader(context).GetLedgerPageAsync(person, 1, 10, false, TestContext.Current.CancellationToken);
        }

        borrower.Levels.Distinct().ToArray()
            .ShouldBe([ReadCommitted], "a borrower that took the connection as EF closed it must not get the serializable level (4); an empty list means EF never closed the connection");
    }

    // Throws from the first command of the context, so the serializable transaction has already begun.
    private sealed class FailTheFirstRead(Exception error) : DbCommandInterceptor
    {
        public IsolationLevel? LevelOfTheTransaction { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            LevelOfTheTransaction = command.Transaction?.IsolationLevel;
            throw error;
        }
    }

    // Cancels the request during the first command, as a client that goes away mid-read would.
    private sealed class CancelOnTheFirstRead(CancellationTokenSource cancel) : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            cancel.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(result);
        }
    }

    // Opens a second connection on the same pool each time EF has closed the context's connection and notes the level it starts at.
    private sealed class BorrowWhenEfClosesTheConnection(string connectionString) : DbConnectionInterceptor
    {
        private readonly List<int> _levels = [];

        public IReadOnlyList<int> Levels
        {
            get
            {
                lock (_levels)
                {
                    return [.. _levels];
                }
            }
        }

        public override async Task ConnectionClosedAsync(DbConnection connection, ConnectionEndEventData eventData)
        {
            var level = await PoolOfItsOwn.LevelOnAsync(connectionString, CancellationToken.None);
            lock (_levels)
            {
                _levels.Add(level);
            }
        }
    }
}
