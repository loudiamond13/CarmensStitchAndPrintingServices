using Csps.LegacyFitCheck.Discovery;
using Csps.LegacyFitCheck.Source;
using Csps.LegacyFitCheck.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace Csps.LegacyFitCheck.Tests;

/// <summary>Image storage counts on a fake restore. Made-up rows in a throwaway CSPS_Test database only.</summary>
public sealed class ImageFactsTests
{
    private const string SentinelCloud = "sentinel-cloud-4k";
    private const string SentinelFile = "sentinel-path.jpg";
    private const string SentinelPublicId = "sentinel-folder/sentinel-public-8z";
    private const string CloudinaryUrl = $"https://res.cloudinary.com/{SentinelCloud}/image/upload/v1/{SentinelFile}";

    [Fact]
    public async Task TheFakesImageOnAnInvalidHostCountsAsAnotherUrlWithAPublicId()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            var counts = await ReadAsync(fake, [], token);

            counts.ShouldBe(new ImageCounts(Rows: 1, WithPublicId: 1, CloudinaryDelivery: 0, OtherUrl: 1, BlankUrl: 0, OrdersWithImages: 1));
        }
    }

    [Fact]
    public async Task ACloudinaryDeliveryUrlIsCountedAndNoAddressPartIsInTheFactsFile()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrderImagesRow { ImageId = 2, OrderId = FakeLegacyRestore.InProgressOrderId, ImageUrl = CloudinaryUrl, PublicId = SentinelPublicId }, token);

            var counts = await ReadAsync(fake, [], token);
            var lines = await FactsAsync(fake, token);

            counts.CloudinaryDelivery.ShouldBe(1);
            counts.OtherUrl.ShouldBe(1);
            counts.WithPublicId.ShouldBe(2);
            lines.ShouldContain("## Image storage");
            lines.ShouldContain("Image rows: 2");
            lines.ShouldContain("With a public id: 2");
            lines.ShouldContain("Cloudinary delivery URL: 1 of 2");
            lines.ShouldContain("Other URL: 1");
            lines.ShouldContain("Blank URL: 0");
            lines.ShouldContain("Orders with images: 2");
            var text = string.Join('\n', lines);
            text.ShouldNotContain(SentinelCloud, Case.Insensitive);
            text.ShouldNotContain("sentinel-path", Case.Insensitive);
            text.ShouldNotContain("sentinel-public", Case.Insensitive);
            text.ShouldNotContain("res.cloudinary.com", Case.Insensitive);
        }
    }

    [Fact]
    public async Task EveryUrlSegmentAndPublicIdIsHandedToThePrivacyCheck()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrderImagesRow { ImageId = 2, OrderId = FakeLegacyRestore.InProgressOrderId, ImageUrl = CloudinaryUrl, PublicId = SentinelPublicId }, token);
            var read = new List<string>();

            await ReadAsync(fake, read, token);

            read.ShouldContain(CloudinaryUrl);
            read.ShouldContain(SentinelCloud);
            read.ShouldContain(SentinelFile);
            read.ShouldContain(SentinelPublicId);
            read.ShouldContain("sentinel-folder");
            read.ShouldContain("sentinel-public-8z");
            read.ShouldContain(FakeLegacyRestore.ImageUrl);
            read.ShouldContain("example.invalid");
            read.ShouldNotContain("image");
        }
    }

    [Fact]
    public async Task ACloudNameThatTheFactsFileWouldPrintStopsTheRunWithNoFile()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            // The facts print "Procedures" in the other objects section, and it is not an allowed word, so a cloud name equal to it would show up in the file.
            await fake.AddRowAsync(new FullOrderImagesRow { ImageId = 2, OrderId = FakeLegacyRestore.InProgressOrderId, ImageUrl = "https://res.cloudinary.com/Procedures/image/upload/v1/x.jpg" }, token);
            var localRoot = NewLocalRoot();
            using var output = new StringWriter();
            using var error = new StringWriter();

            try
            {
                var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token);

                exit.ShouldBe(Program.Failed);
                error.ToString().TrimEnd().ShouldBe("Failed: the facts held a personal value in section 'Other objects', so they were not written.");
                error.ToString().ShouldNotContain("Procedures", Case.Insensitive);
                output.ToString().ShouldBeEmpty();
                Directory.Exists(Path.Combine(localRoot, "legacy-discovery")).ShouldBeFalse();
            }
            finally
            {
                DeleteRoot(localRoot);
            }
        }
    }

    [Fact]
    public async Task BlankUrlsAreCountedAndOrdersWithImagesCountsDistinctOrders()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.AddRowAsync(new FullOrderImagesRow { ImageId = 2, OrderId = FakeLegacyRestore.CompletedOrderId, ImageUrl = null }, token);
            await fake.AddRowAsync(new FullOrderImagesRow { ImageId = 3, OrderId = FakeLegacyRestore.CompletedOrderId, ImageUrl = "   ", PublicId = "  " }, token);

            var counts = await ReadAsync(fake, [], token);

            counts.Rows.ShouldBe(3);
            counts.BlankUrl.ShouldBe(2);
            counts.OtherUrl.ShouldBe(1);
            counts.WithPublicId.ShouldBe(1);
            counts.OrdersWithImages.ShouldBe(1);
        }
    }

    [Fact]
    public async Task ARestoreWithNoImagesGivesZeroCounts()
    {
        var token = TestContext.Current.CancellationToken;
        var fake = await FakeLegacyRestore.CreateAsync(token);
        await using (fake.ConfigureAwait(true))
        {
            await fake.ExecuteTestSqlAsync("DELETE FROM [OrderImages];", token);

            (await ReadAsync(fake, [], token)).ShouldBe(new ImageCounts(0, 0, 0, 0, 0, 0));
        }
    }

    private static async Task<ImageCounts> ReadAsync(FakeLegacyRestore fake, ICollection<string> readValues, CancellationToken token)
    {
        var context = DiscoveryDbContext.Open(fake.ConnectionString);
        await using (context.ConfigureAwait(false))
        {
            return await ImageFacts.ReadAsync(context, readValues, token);
        }
    }

    private static async Task<string[]> FactsAsync(FakeLegacyRestore fake, CancellationToken token)
    {
        var localRoot = NewLocalRoot();
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            var exit = await DiscoveryRunner.SchemaAsync(new DiscoveryTargets(fake.ConnectionString), localRoot, NewTime(), output, error, token);

            exit.ShouldBe(Program.Succeeded, error.ToString());
            var file = Directory.EnumerateFiles(Path.Combine(localRoot, "legacy-discovery"), "schema-facts-*.md").ShouldHaveSingleItem();
            return await File.ReadAllLinesAsync(file, token);
        }
        finally
        {
            DeleteRoot(localRoot);
        }
    }

    private static string NewLocalRoot() => Path.Combine(Path.GetTempPath(), $"csps-discovery-{Guid.NewGuid():N}", "_local");

    private static FakeTimeProvider NewTime() => new(new DateTimeOffset(2026, 10, 29, 0, 0, 0, TimeSpan.Zero));

    private static void DeleteRoot(string localRoot)
    {
        var root = Path.GetDirectoryName(localRoot);
        if (root is not null && Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
