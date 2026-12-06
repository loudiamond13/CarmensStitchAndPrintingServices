#if DEBUG
using Csps.Infrastructure.Content;
using Csps.Infrastructure.Images;
using Csps.Infrastructure.Persistence;
using Csps.Infrastructure.Persistence.Locking;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.Infrastructure.IntegrationTests.Content;

/// <summary>
/// G-06 (14 D-68): the test-only demo reset and a real site-content writer, such as a Manager removing the share picture, change the
/// same settings row. The reset takes the site-content lock in one transaction like every real writer, so it waits for the other
/// writer to commit and then saves over what that writer saved, instead of failing with a lost update.
/// </summary>
public sealed class TestingSiteContentSeederTests(CspsDatabase database) : IClassFixture<CspsDatabase>
{
    [Fact]
    public async Task AResetThatMeetsAnOpenSiteContentWriterWaitsForItAndThenSucceeds()
    {
        var token = TestContext.Current.CancellationToken;
        await using (var first = database.CreateContext())
        {
            // The demo facts, with a share picture the writer below can remove.
            await NewSeeder(first).ResetAsync(token);
        }

        await using var writer = database.CreateContext();
        var transaction = await writer.Database.BeginTransactionAsync(token);
        await using (transaction)
        {
            // What the share-picture removal does: take the lock, change the settings row and save, then commit a moment later.
            await DatabaseLocks.TakeAsync(writer, DatabaseLocks.SiteContent, TimeProvider.System.GetUtcNow(), DatabaseLocks.DefaultWait, "Busy.", token);
            var settings = await writer.SiteSettings.SingleAsync(token);
            settings.RemoveSharePicture().ShouldNotBeNull();
            await writer.SaveChangesAsync(token);

            await using var resetContext = database.CreateContext();
            var reset = NewSeeder(resetContext).ResetAsync(token);
            await Task.Delay(TimeSpan.FromSeconds(1), token);
            reset.IsCompleted.ShouldBeFalse("The reset waits while another writer holds the settings row.");

            await transaction.CommitAsync(token);
            await reset;
        }

        await using var check = database.CreateContext();
        var row = await check.SiteSettings.AsNoTracking().SingleAsync(token);
        row.SharePicturePublicId.ShouldNotBeNull().ShouldStartWith("csps-test/demo/");
        row.Street.ShouldBe("12 Sample St., Poblacion");
    }

    private static TestingSiteContentSeeder NewSeeder(CspsDbContext context) =>
        new(context, TimeProvider.System, new TestingImageStorage(TimeProvider.System));
}
#endif
