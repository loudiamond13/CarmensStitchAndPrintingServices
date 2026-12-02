using Csps.Application.Images;
using Csps.Application.Maintenance;
using Csps.Application.Ports;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Csps.Application.UnitTests.Maintenance;

/// <summary>
/// JOB-02, D-23, D-07: the stray sweep queues files in this environment's own orders folder that no photo row or removal row knows
/// and that are older than 2 days. It never touches another folder, a known file or a young file.
/// </summary>
public sealed class StraySweepJobTests
{
    private const string StrayLabel = "Stray files removed (older than 2 days)";
    private const string Folder = "csps-test/orders/";
    private const string ContentFolder = "csps-test/content/";
    private const string QuotesFolder = "csps-test/quotes/";
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 12, 0, 0, TimeSpan.Zero);

    private static string PublicId(string name) => $"{Folder}00000000-0000-0000-0000-000000000001/{name}";

    private static string ContentId(string name) => $"{ContentFolder}lines/00000000-0000-0000-0000-000000000002/{name}";

    private static string QuoteId(string name) => $"{QuotesFolder}00000000-0000-0000-0000-000000000003/{name}";

    private static StoredImageEntry Entry(string publicId, TimeSpan age) => new(publicId, Now - age);

    [Fact]
    public void TheJobRunsSecondInThePassAsOrder20()
    {
        var harness = new Harness();

        harness.Job.Order.ShouldBe(20);
        harness.Job.Name.ShouldBe("stray-sweep");
    }

    [Fact]
    public async Task OnlyTheOldUnknownFileInTheOwnFolderIsQueuedAsStray()
    {
        var harness = new Harness();
        harness.Inventory.Photos.Add(PublicId("known"));
        harness.Inventory.Queued.Add(PublicId("queued"));
        harness.Storage.Page(null, new StoredImagePage(
            [
                Entry(PublicId("known"), TimeSpan.FromDays(30)),
                Entry(PublicId("queued"), TimeSpan.FromDays(30)),
                Entry(PublicId("stray"), TimeSpan.FromDays(3)),
                Entry(PublicId("young"), TimeSpan.FromDays(1)),
                Entry("csps/orders/00000000-0000-0000-0000-000000000001/other-root", TimeSpan.FromDays(30)),
            ],
            null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.ShouldBe([(PublicId("stray"), ImageDeletionReason.Stray)]);
        var line = report.Lines.ShouldHaveSingleItem();
        (line.Label, line.Value, line.Failed).ShouldBe((StrayLabel, 1L, false));
        report.More.ShouldBeFalse();
    }

    [Fact]
    public async Task OnlyFilesOfTheOwnFolderPrefixWithTheTrailingSlashAreEverChecked()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage(
            [
                Entry("csps-test-more/orders/x/old", TimeSpan.FromDays(30)),
                Entry("csps-test/orders", TimeSpan.FromDays(30)),
                Entry("csps-test/other/x/old", TimeSpan.FromDays(30)),
                Entry(PublicId("old"), TimeSpan.FromDays(30)),
            ],
            null));

        await harness.RunAsync();

        harness.OrderListings.ShouldBe([(Folder, null)]);
        harness.Inventory.Asked.ShouldHaveSingleItem().ShouldBe([PublicId("old")]);
        harness.Queue.Queued.ShouldBe([(PublicId("old"), ImageDeletionReason.Stray)]);
    }

    [Fact]
    public async Task APageIsFollowedThroughItsCursorUntilTheLastPage()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage([Entry(PublicId("a"), TimeSpan.FromDays(5))], "next-1"));
        harness.Storage.Page("next-1", new StoredImagePage([Entry(PublicId("b"), TimeSpan.FromDays(5))], "next-2"));
        harness.Storage.Page("next-2", new StoredImagePage([Entry(PublicId("c"), TimeSpan.FromDays(5))], null));

        var report = await harness.RunAsync();

        harness.OrderListings.ShouldBe([(Folder, null), (Folder, "next-1"), (Folder, "next-2")]);
        harness.Queue.Queued.Select(queued => queued.PublicId).ShouldBe([PublicId("a"), PublicId("b"), PublicId("c")]);
        report.Lines.ShouldHaveSingleItem().Value.ShouldBe(3);
    }

    [Fact]
    public async Task AFileCreatedTwoDaysMinusOneSecondAgoIsKeptAndOneTwoDaysPlusOneSecondAgoIsQueued()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage(
            [
                Entry(PublicId("almost"), TimeSpan.FromDays(2) - TimeSpan.FromSeconds(1)),
                Entry(PublicId("just-over"), TimeSpan.FromDays(2) + TimeSpan.FromSeconds(1)),
            ],
            null));

        await harness.RunAsync();

        harness.Queue.Queued.ShouldBe([(PublicId("just-over"), ImageDeletionReason.Stray)]);
    }

    [Fact]
    public async Task AFileExactlyTwoDaysOldIsQueued()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage([Entry(PublicId("exact"), TimeSpan.FromDays(2))], null));

        await harness.RunAsync();

        harness.Queue.Queued.ShouldBe([(PublicId("exact"), ImageDeletionReason.Stray)]);
    }

    [Fact]
    public async Task AFileListedTwiceOnOnePageIsQueuedOnce()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage([Entry(PublicId("twice"), TimeSpan.FromDays(5)), Entry(PublicId("twice"), TimeSpan.FromDays(5))], null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.Count.ShouldBe(1);
        report.Lines.ShouldHaveSingleItem().Value.ShouldBe(1);
    }

    [Fact]
    public async Task WhenEveryFileIsKnownOrYoungNothingIsQueuedAndTheLineSaysZero()
    {
        var harness = new Harness();
        harness.Inventory.Photos.Add(PublicId("known"));
        harness.Storage.Page(null, new StoredImagePage([Entry(PublicId("known"), TimeSpan.FromDays(9)), Entry(PublicId("young"), TimeSpan.FromHours(1))], null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.ShouldBeEmpty();
        var line = report.Lines.ShouldHaveSingleItem();
        (line.Value, line.Failed).ShouldBe((0L, false));
    }

    [Fact]
    public async Task AStorageThatIsNotSetUpDoesNoWorkAndDoesNotFailTheRun()
    {
        var harness = new Harness();
        harness.Storage.IsConfigured = false;

        var report = await harness.RunAsync();

        harness.Storage.Listings.ShouldBeEmpty();
        harness.Queue.Queued.ShouldBeEmpty();
        report.More.ShouldBeFalse();
        var line = report.Lines.ShouldHaveSingleItem();
        line.Failed.ShouldBeFalse();
        line.Text.ShouldBe("photo storage is not set up.");
    }

    [Fact]
    public async Task ASpentBudgetBetweenPagesStopsListingAndReportsMore()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage([Entry(PublicId("a"), TimeSpan.FromDays(5))], "next-1"));
        harness.Storage.Page("next-1", new StoredImagePage([Entry(PublicId("b"), TimeSpan.FromDays(5))], null));
        harness.Storage.OnList = () => harness.Time.Advance(TimeSpan.FromSeconds(2));

        var report = await harness.RunAsync(new MaintenanceBudget(harness.Time, TimeSpan.FromSeconds(1)));

        report.More.ShouldBeTrue();
        harness.Storage.Listings.Count.ShouldBe(1);
        harness.Queue.Queued.Select(queued => queued.PublicId).ShouldBe([PublicId("a")]);
        report.Lines.Single(line => line.Label == StrayLabel).Value.ShouldBe(1);
    }

    [Fact]
    public async Task AListingThatCannotBeReadGivesAFailedLineAndKeepsWhatWasAlreadyQueued()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage([Entry(PublicId("a"), TimeSpan.FromDays(5))], "next-1"));
        harness.Storage.OnList = () => harness.Storage.ListFailure = new ImageStorageException("transient");

        var report = await harness.RunAsync();

        harness.Queue.Queued.Select(queued => queued.PublicId).ShouldBe([PublicId("a")]);
        report.Lines.Single(line => line.Label == StrayLabel).Value.ShouldBe(1);
        var failed = report.Lines.Single(line => line.Failed);
        failed.Label.ShouldBe("Photo storage");
        failed.Text.ShouldBe("The stray file sweep could not read the photo storage.");
        report.More.ShouldBeFalse();
        harness.Log.Received(1).StorageReadFailed("stray-sweep", "transient");
    }

    [Fact]
    public async Task AListingThatFailsAtOnceStillAnswersWithAFailedLineAndNeverThrows()
    {
        var harness = new Harness();
        harness.Storage.ListFailure = new ImageStorageException("unauthorized");

        var report = await harness.RunAsync();

        harness.Queue.Queued.ShouldBeEmpty();
        report.Lines.Single(line => line.Failed).Text.ShouldBe("The stray file sweep could not read the photo storage.");
        harness.Log.Received(1).StorageReadFailed("stray-sweep", "unauthorized");
    }

    [Fact]
    public void TheCapIs50FilesPerRun()
    {
        StraySweepJob.MaxStraysPerRun.ShouldBe(50);
    }

    [Fact]
    public async Task ExactlyAsManyStraysAsTheCapAreAllQueuedAndTheRunStaysGreen()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage(Strays(0, StraySweepJob.MaxStraysPerRun), null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.Count.ShouldBe(StraySweepJob.MaxStraysPerRun);
        report.Lines.ShouldHaveSingleItem().Value.ShouldBe(StraySweepJob.MaxStraysPerRun);
        report.Lines.ShouldNotContain(line => line.Failed);
    }

    [Fact]
    public async Task MoreStraysThanTheCapOnOnePageQueuesTheFirstFiftyAndTurnsTheRunRed()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage(Strays(0, StraySweepJob.MaxStraysPerRun + 1), null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.Select(queued => queued.PublicId).ShouldBe(Strays(0, StraySweepJob.MaxStraysPerRun).Select(entry => entry.PublicId));
        report.Lines.Single(line => line.Label == StrayLabel).Value.ShouldBe(StraySweepJob.MaxStraysPerRun);
        var failed = report.Lines.Single(line => line.Failed);
        failed.Label.ShouldBe("Stray file limit");
        failed.Text.ShouldBe("More than 50 stray files were found, so only the first 50 were queued for removal. Check the photo storage and the database before the next run.");
        report.More.ShouldBeFalse();
    }

    [Fact]
    public async Task TheCapHoldsAcrossPagesAndTheListingStopsOnceItIsPassed()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage(Strays(0, 30), "next-1"));
        harness.Storage.Page("next-1", new StoredImagePage(Strays(30, 30), "next-2"));
        harness.Storage.Page("next-2", new StoredImagePage(Strays(60, 30), null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.Count.ShouldBe(StraySweepJob.MaxStraysPerRun);
        harness.Storage.Listings.Count.ShouldBe(2);
        report.Lines.Single(line => line.Label == StrayLabel).Value.ShouldBe(StraySweepJob.MaxStraysPerRun);
        report.Lines.ShouldContain(line => line.Failed);
    }

    [Fact]
    public async Task AFullCapFollowedByAPageOfOnlyKnownFilesStaysGreen()
    {
        var harness = new Harness();
        harness.Inventory.Photos.Add(PublicId("known"));
        harness.Storage.Page(null, new StoredImagePage(Strays(0, StraySweepJob.MaxStraysPerRun), "next-1"));
        harness.Storage.Page("next-1", new StoredImagePage([Entry(PublicId("known"), TimeSpan.FromDays(9))], null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.Count.ShouldBe(StraySweepJob.MaxStraysPerRun);
        report.Lines.ShouldNotContain(line => line.Failed);
    }

    [Fact]
    public async Task ARunStartsAtTheSavedCursorInsteadOfThePageOne()
    {
        var harness = new Harness();
        harness.Cursors.Saved["stray-sweep"] = "saved-7";
        harness.Storage.Page("saved-7", new StoredImagePage([Entry(PublicId("a"), TimeSpan.FromDays(5))], null));

        var report = await harness.RunAsync();

        harness.OrderListings.ShouldBe([(Folder, "saved-7")]);
        report.Lines.Single(line => line.Label == StrayLabel).Value.ShouldBe(1);
    }

    [Fact]
    public async Task APassThatReachesTheLastPageClearsTheSavedCursor()
    {
        var harness = new Harness();
        harness.Cursors.Saved["stray-sweep"] = "saved-7";
        harness.Storage.Page("saved-7", new StoredImagePage([Entry(PublicId("a"), TimeSpan.FromDays(5))], "next-8"));
        harness.Storage.Page("next-8", new StoredImagePage([], null));

        var report = await harness.RunAsync();

        harness.Cursors.Saved.ShouldBeEmpty();
        report.More.ShouldBeFalse();
    }

    [Fact]
    public async Task ASpentBudgetSavesTheCursorOfTheNextUnreadPageSoTheNextRunResumes()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage([Entry(PublicId("a"), TimeSpan.FromDays(5))], "next-1"));
        harness.Storage.Page("next-1", new StoredImagePage([Entry(PublicId("b"), TimeSpan.FromDays(5))], null));
        harness.Storage.OnList = () => harness.Time.Advance(TimeSpan.FromSeconds(2));

        var first = await harness.RunAsync(new MaintenanceBudget(harness.Time, TimeSpan.FromSeconds(1)));
        harness.Storage.OnList = null;
        var second = await harness.RunAsync();

        first.More.ShouldBeTrue();
        harness.OrderListings.ShouldBe([(Folder, null), (Folder, "next-1")]);
        harness.Queue.Queued.Select(queued => queued.PublicId).ShouldBe([PublicId("a"), PublicId("b")]);
        second.More.ShouldBeFalse();
        harness.Cursors.Saved.ShouldBeEmpty();
    }

    [Fact]
    public async Task ABudgetThatIsSpentBeforeAnyPageWasReadKeepsTheCursorItStartedWith()
    {
        var harness = new Harness();
        harness.Cursors.Saved["stray-sweep"] = "saved-7";
        var budget = new MaintenanceBudget(harness.Time, TimeSpan.FromSeconds(1));
        harness.Time.Advance(TimeSpan.FromSeconds(2));

        var report = await harness.RunAsync(budget);

        report.More.ShouldBeTrue();
        harness.Storage.Listings.ShouldBeEmpty();
        harness.Cursors.Saved["stray-sweep"].ShouldBe("saved-7");
    }

    [Fact]
    public async Task TheCapKeepsTheCursorOfThePageItStoppedOnSoThatPageIsReadAgain()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage(Strays(0, 30), "next-1"));
        harness.Storage.Page("next-1", new StoredImagePage(Strays(30, 30), "next-2"));

        await harness.RunAsync();

        harness.Cursors.Saved["stray-sweep"].ShouldBe("next-1");
    }

    [Fact]
    public async Task TheCapOnTheFirstPageLeavesNoCursor()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage(Strays(0, StraySweepJob.MaxStraysPerRun + 1), "next-1"));

        await harness.RunAsync();

        harness.Cursors.Saved.ShouldBeEmpty();
    }

    [Fact]
    public async Task AListingThatFailsForNowKeepsTheSavedCursor()
    {
        var harness = new Harness();
        harness.Cursors.Saved["stray-sweep"] = "saved-7";
        harness.Storage.ListFailure = new ImageStorageException(ImageFailureCodes.Transient);

        await harness.RunAsync();

        harness.Cursors.Saved["stray-sweep"].ShouldBe("saved-7");
    }

    [Fact]
    public async Task AListingThatTheStorageRefusesForTheSavedCursorClearsItSoTheNextRunStartsOver()
    {
        var harness = new Harness();
        harness.Cursors.Saved["stray-sweep"] = "saved-7";
        harness.Storage.ListFailure = new ImageStorageException("failed");

        var report = await harness.RunAsync();

        harness.Cursors.Saved.ShouldBeEmpty();
        report.Lines.ShouldContain(line => line.Failed);
    }

    [Fact]
    public async Task AWrongKeyKeepsTheSavedCursor()
    {
        var harness = new Harness();
        harness.Cursors.Saved["stray-sweep"] = "saved-7";
        harness.Storage.ListFailure = new ImageStorageException(ImageFailureCodes.Unauthorized);

        await harness.RunAsync();

        harness.Cursors.Saved["stray-sweep"].ShouldBe("saved-7");
    }

    [Fact]
    public async Task NoLineCarriesAPublicId()
    {
        var harness = new Harness();
        harness.Storage.Page(null, new StoredImagePage([Entry(PublicId("secret-name"), TimeSpan.FromDays(5))], null));

        var report = await harness.RunAsync();

        report.Lines.ShouldAllBe(line => !(line.Label + line.Text).Contains("secret-name", StringComparison.Ordinal));
    }

    // -- the content folder (RESEARCH P-9) ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task AContentFileNamedByALinePhotoIsKeptAndAnOldContentFileNamedByNothingIsQueuedAsStray()
    {
        var harness = new Harness();
        harness.Inventory.Photos.Add(ContentId("known"));
        harness.Storage.Page(ContentFolder, null, new StoredImagePage(
            [
                Entry(ContentId("known"), TimeSpan.FromDays(30)),
                Entry(ContentId("stray"), TimeSpan.FromDays(3)),
                Entry(ContentId("young"), TimeSpan.FromDays(1)),
            ],
            null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.ShouldBe([(ContentId("stray"), ImageDeletionReason.Stray)]);
        var line = report.Lines.ShouldHaveSingleItem();
        (line.Label, line.Value, line.Failed).ShouldBe((StrayLabel, 1L, false));
        harness.ContentListings.ShouldBe([(ContentFolder, null)]);
    }

    [Fact]
    public async Task OnlyFilesUnderTheOwnContentFolderWithTheTrailingSlashAreEverChecked()
    {
        var harness = new Harness();
        harness.Storage.Page(ContentFolder, null, new StoredImagePage(
            [
                Entry("csps-test-dev/content/lines/x/old", TimeSpan.FromDays(30)),
                Entry("csps-test/content", TimeSpan.FromDays(30)),
                Entry("csps-test/other/x/old", TimeSpan.FromDays(30)),
                Entry(ContentId("old"), TimeSpan.FromDays(30)),
            ],
            null));

        await harness.RunAsync();

        harness.Inventory.Asked.ShouldHaveSingleItem().ShouldBe([ContentId("old")]);
        harness.Queue.Queued.ShouldBe([(ContentId("old"), ImageDeletionReason.Stray)]);
    }

    [Fact]
    public async Task TheOrdersPassRunsFirstAndAnOrdersFileIsNeverJudgedByTheContentPass()
    {
        var harness = new Harness();
        harness.Storage.Page(Folder, null, new StoredImagePage([Entry(PublicId("order-stray"), TimeSpan.FromDays(5))], null));
        harness.Storage.Page(ContentFolder, null, new StoredImagePage([Entry(ContentId("content-stray"), TimeSpan.FromDays(5))], null));

        var report = await harness.RunAsync();

        harness.Storage.Listings.Select(listing => listing.Prefix).ShouldBe([Folder, ContentFolder, QuotesFolder]);
        harness.Queue.Queued.Select(queued => queued.PublicId).ShouldBe([PublicId("order-stray"), ContentId("content-stray")]);
        report.Lines.ShouldHaveSingleItem().Value.ShouldBe(2);
    }

    [Fact]
    public async Task TheSweepListsExactlyTheFoldersTheRemovalJobAccepts()
    {
        var harness = new Harness();

        await harness.RunAsync();

        harness.Storage.Listings.Select(listing => listing.Prefix).ShouldBe(PublicIds.OwnFolders("csps-test"));
    }

    // The sweep queues only ids the removal job accepts, so a file the job would refuse never takes a place under the cap.
    [Theory]
    [InlineData("csps-test/quotes//x")]
    [InlineData("csps-test/quotes/./x")]
    [InlineData("csps-test/quotes/../x")]
    [InlineData("csps-test/quotes/x/")]
    public async Task AStrayTheRemovalJobWouldRefuseIsNeverQueued(string refused)
    {
        var harness = new Harness();
        harness.Storage.Page(QuotesFolder, null, new StoredImagePage(
            [
                Entry(refused, TimeSpan.FromDays(30)),
                Entry(QuoteId("old"), TimeSpan.FromDays(30)),
            ],
            null));

        await harness.RunAsync();

        PublicIds.IsInOwnFolder("csps-test", refused).ShouldBeFalse();
        harness.Inventory.Asked.ShouldHaveSingleItem().ShouldBe([QuoteId("old")]);
        harness.Queue.Queued.ShouldBe([(QuoteId("old"), ImageDeletionReason.Stray)]);
    }

    [Fact]
    public async Task TheContentPassFollowsItsOwnCursorAndKeepsItsOwnPlaceWhenTheBudgetIsSpent()
    {
        var harness = new Harness();
        harness.Storage.Page(ContentFolder, null, new StoredImagePage([Entry(ContentId("a"), TimeSpan.FromDays(5))], "content-next"));
        harness.Storage.Page(ContentFolder, "content-next", new StoredImagePage([Entry(ContentId("b"), TimeSpan.FromDays(5))], null));
        harness.Storage.OnList = () =>
        {
            if (harness.Storage.Listings.Any(listing => listing.Prefix == ContentFolder))
            {
                harness.Time.Advance(TimeSpan.FromSeconds(2));
            }
        };

        var first = await harness.RunAsync(new MaintenanceBudget(harness.Time, TimeSpan.FromSeconds(1)));
        var savedAfterFirst = new Dictionary<string, string>(harness.Cursors.Saved);
        harness.Storage.OnList = null;
        var second = await harness.RunAsync();

        first.More.ShouldBeTrue();
        savedAfterFirst.ShouldBe(new Dictionary<string, string> { ["stray-sweep-content"] = "content-next" });
        harness.ContentListings.ShouldBe([(ContentFolder, null), (ContentFolder, "content-next")]);
        harness.Queue.Queued.Select(queued => queued.PublicId).ShouldBe([ContentId("a"), ContentId("b")]);
        second.More.ShouldBeFalse();
        harness.Cursors.Saved.ShouldBeEmpty();
    }

    [Fact]
    public async Task ASavedContentCursorIsUsedAndTheOrdersCursorIsNotTouched()
    {
        var harness = new Harness();
        harness.Cursors.Saved["stray-sweep-content"] = "content-7";
        harness.Storage.Page(ContentFolder, "content-7", new StoredImagePage([Entry(ContentId("a"), TimeSpan.FromDays(5))], null));

        var report = await harness.RunAsync();

        harness.ContentListings.ShouldBe([(ContentFolder, "content-7")]);
        harness.OrderListings.ShouldBe([(Folder, null)]);
        harness.Cursors.Saved.ShouldBeEmpty();
        report.Lines.ShouldHaveSingleItem().Value.ShouldBe(1);
    }

    [Fact]
    public async Task TheCapIsSharedByBothPassesAndTheContentPassStopsOnceItIsPassed()
    {
        var harness = new Harness();
        harness.Storage.Page(Folder, null, new StoredImagePage(Strays(0, 30), null));
        harness.Storage.Page(ContentFolder, null, new StoredImagePage([.. Enumerable.Range(0, 30).Select(number => Entry(ContentId($"stray{number:D3}"), TimeSpan.FromDays(5)))], null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.Count.ShouldBe(StraySweepJob.MaxStraysPerRun);
        report.Lines.Single(line => line.Label == StrayLabel).Value.ShouldBe(StraySweepJob.MaxStraysPerRun);
        report.Lines.Single(line => line.Failed).Label.ShouldBe("Stray file limit");
    }

    [Fact]
    public async Task AnOrdersListingThatCannotBeReadSkipsTheContentPass()
    {
        var harness = new Harness();
        harness.Storage.ListFailure = new ImageStorageException(ImageFailureCodes.Transient);

        await harness.RunAsync();

        harness.ContentListings.ShouldBeEmpty();
    }

    [Fact]
    public async Task AContentListingThatCannotBeReadGivesAFailedLineAndKeepsWhatWasQueued()
    {
        var harness = new Harness();
        harness.Storage.Page(Folder, null, new StoredImagePage([Entry(PublicId("a"), TimeSpan.FromDays(5))], null));
        harness.Storage.OnList = () => harness.Storage.ListFailure = new ImageStorageException("failed");

        var report = await harness.RunAsync();

        harness.Queue.Queued.Select(queued => queued.PublicId).ShouldBe([PublicId("a")]);
        report.Lines.Single(line => line.Failed).Text.ShouldBe("The stray file sweep could not read the photo storage.");
    }

    // -- the quotes folder (INQ-07, Pitfall 3) ------------------------------------------------------------------------------------------

    [Fact]
    public async Task TheQuotesFolderIsSweptWithItsOwnCursor()
    {
        var harness = new Harness();
        harness.Storage.Page(QuotesFolder, null, new StoredImagePage([Entry(QuoteId("a"), TimeSpan.FromDays(5))], "quotes-next"));
        harness.Storage.Page(QuotesFolder, "quotes-next", new StoredImagePage([Entry(QuoteId("b"), TimeSpan.FromDays(5))], null));
        harness.Storage.OnList = () =>
        {
            if (harness.Storage.Listings.Any(listing => listing.Prefix == QuotesFolder))
            {
                harness.Time.Advance(TimeSpan.FromSeconds(2));
            }
        };

        var first = await harness.RunAsync(new MaintenanceBudget(harness.Time, TimeSpan.FromSeconds(1)));
        var savedAfterFirst = new Dictionary<string, string>(harness.Cursors.Saved);
        harness.Storage.OnList = null;
        var second = await harness.RunAsync();

        first.More.ShouldBeTrue();
        StraySweepJob.QuotesCursorName.ShouldBe("stray-sweep-quotes");
        savedAfterFirst.ShouldBe(new Dictionary<string, string> { ["stray-sweep-quotes"] = "quotes-next" });
        harness.QuotesListings.ShouldBe([(QuotesFolder, null), (QuotesFolder, "quotes-next")]);
        harness.Queue.Queued.ShouldBe([(QuoteId("a"), ImageDeletionReason.Stray), (QuoteId("b"), ImageDeletionReason.Stray)]);
        second.More.ShouldBeFalse();
        harness.Cursors.Saved.ShouldBeEmpty();
    }

    [Fact]
    public async Task ALiveQuotePhotoIsNeverAStrayAndAFailedUploadIs()
    {
        var harness = new Harness();
        harness.Inventory.Photos.Add(QuoteId("live"));
        harness.Storage.Page(QuotesFolder, null, new StoredImagePage(
            [
                Entry(QuoteId("live"), TimeSpan.FromDays(30)),
                Entry(QuoteId("failed-upload"), TimeSpan.FromDays(3)),
                Entry(QuoteId("young"), TimeSpan.FromDays(1)),
            ],
            null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.ShouldBe([(QuoteId("failed-upload"), ImageDeletionReason.Stray)]);
        var line = report.Lines.ShouldHaveSingleItem();
        (line.Label, line.Value, line.Failed).ShouldBe((StrayLabel, 1L, false));
    }

    [Fact]
    public async Task OnlyFilesUnderTheOwnQuotesFolderWithTheTrailingSlashAreEverChecked()
    {
        var harness = new Harness();
        harness.Storage.Page(QuotesFolder, null, new StoredImagePage(
            [
                Entry("csps-test/quotes-old/x/old", TimeSpan.FromDays(30)),
                Entry("csps-test-dev/quotes/x/old", TimeSpan.FromDays(30)),
                Entry("csps-test/quotes", TimeSpan.FromDays(30)),
                Entry(QuoteId("old"), TimeSpan.FromDays(30)),
            ],
            null));

        await harness.RunAsync();

        harness.Inventory.Asked.ShouldHaveSingleItem().ShouldBe([QuoteId("old")]);
        harness.Queue.Queued.ShouldBe([(QuoteId("old"), ImageDeletionReason.Stray)]);
    }

    [Fact]
    public async Task ASavedQuotesCursorIsUsedAndTheOtherCursorsAreNotTouched()
    {
        var harness = new Harness();
        harness.Cursors.Saved["stray-sweep-quotes"] = "quotes-7";
        harness.Cursors.Saved["stray-sweep-content"] = "content-7";
        harness.Storage.Page(QuotesFolder, "quotes-7", new StoredImagePage([Entry(QuoteId("a"), TimeSpan.FromDays(5))], null));

        var report = await harness.RunAsync();

        harness.QuotesListings.ShouldBe([(QuotesFolder, "quotes-7")]);
        harness.ContentListings.ShouldBe([(ContentFolder, "content-7")]);
        harness.OrderListings.ShouldBe([(Folder, null)]);
        harness.Cursors.Saved.ShouldBeEmpty();
        report.Lines.ShouldHaveSingleItem().Value.ShouldBe(1);
    }

    [Fact]
    public async Task TheCapIsSharedByAllThreePassesSoAQuoteStrayPastItTurnsTheRunRed()
    {
        var harness = new Harness();
        harness.Storage.Page(Folder, null, new StoredImagePage(Strays(0, 50), null));
        harness.Storage.Page(QuotesFolder, null, new StoredImagePage([Entry(QuoteId("a"), TimeSpan.FromDays(5))], null));

        var report = await harness.RunAsync();

        harness.Queue.Queued.Count.ShouldBe(StraySweepJob.MaxStraysPerRun);
        harness.Queue.Queued.ShouldNotContain(queued => queued.PublicId == QuoteId("a"));
        report.Lines.Single(line => line.Label == StrayLabel).Value.ShouldBe(StraySweepJob.MaxStraysPerRun);
        report.Lines.Single(line => line.Failed).Label.ShouldBe("Stray file limit");
    }

    [Fact]
    public async Task AContentListingThatCannotBeReadSkipsTheQuotesPass()
    {
        var harness = new Harness();
        harness.Storage.Page(Folder, null, new StoredImagePage([Entry(PublicId("a"), TimeSpan.FromDays(5))], null));
        harness.Storage.OnList = () => harness.Storage.ListFailure = new ImageStorageException(ImageFailureCodes.Transient);

        var report = await harness.RunAsync();

        harness.ContentListings.ShouldHaveSingleItem();
        harness.QuotesListings.ShouldBeEmpty();
        report.Lines.ShouldContain(line => line.Failed);
    }

    private static List<StoredImageEntry> Strays(int first, int count) =>
        [.. Enumerable.Range(first, count).Select(number => Entry(PublicId($"stray{number:D3}"), TimeSpan.FromDays(5)))];

    private sealed class Harness
    {
        public Harness()
        {
            Time = new FakeTimeProvider(Now);
            Job = new StraySweepJob(Storage, Queue, Inventory, Cursors, Time, Log);
        }

        public FakeTimeProvider Time { get; }

        public IMaintenanceJobLog Log { get; } = Substitute.For<IMaintenanceJobLog>();

        public FakeImageStorage Storage { get; } = new();

        public FakeImageDeletionQueue Queue { get; } = new();

        public FakeImageInventory Inventory { get; } = new();

        public FakeMaintenanceCursors Cursors { get; } = new();

        public StraySweepJob Job { get; }

        public List<(string Prefix, string? Cursor)> OrderListings => [.. Storage.Listings.Where(listing => listing.Prefix == Folder)];

        public List<(string Prefix, string? Cursor)> ContentListings => [.. Storage.Listings.Where(listing => listing.Prefix == ContentFolder)];

        public List<(string Prefix, string? Cursor)> QuotesListings => [.. Storage.Listings.Where(listing => listing.Prefix == QuotesFolder)];

        public Task<MaintenanceJobReport> RunAsync(MaintenanceBudget? budget = null) =>
            Job.RunAsync(budget ?? new MaintenanceBudget(Time), TestContext.Current.CancellationToken);
    }
}
