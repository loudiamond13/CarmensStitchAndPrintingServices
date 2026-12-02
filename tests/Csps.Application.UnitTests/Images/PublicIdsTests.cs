using System.Text.RegularExpressions;
using Csps.Application.Images;

namespace Csps.Application.UnitTests.Images;

/// <summary>IMG-03, D-01: a photo's public id is 128 random bits under the order's folder and never carries the file name.</summary>
public sealed partial class PublicIdsTests
{
    private static readonly Guid OrderId = Guid.Parse("0197d4e2-3c1a-7b55-9d0e-6f2a8c4b1e37");

    [Fact]
    public void AThousandIdsAreDistinctAndEachIsTwentySixLowercaseBase32CharactersAfterTheFolder()
    {
        var ids = Enumerable.Range(0, 1000).Select(_ => PublicIds.New("csps", OrderId)).ToList();

        ids.Distinct(StringComparer.Ordinal).Count().ShouldBe(1000);
        ids.ShouldAllBe(id => IdShape().IsMatch(id));
    }

    [Fact]
    public void TheFolderIsTheRootOrdersAndTheOrderIdAndTheIdLivesInsideIt()
    {
        PublicIds.Folder("csps-dev", OrderId).ShouldBe("csps-dev/orders/0197d4e2-3c1a-7b55-9d0e-6f2a8c4b1e37");
        PublicIds.New("csps-dev", OrderId).ShouldStartWith("csps-dev/orders/0197d4e2-3c1a-7b55-9d0e-6f2a8c4b1e37/");
    }

    [Fact]
    public void TheIdTakesNothingFromAFileName()
    {
        var id = PublicIds.New("csps", OrderId);

        id.ShouldNotContain("photo", Case.Insensitive);
        id.ShouldNotContain(".jpg", Case.Insensitive);
        id.ShouldNotContain(" ");
    }

    [Fact]
    public void TheOwnFoldersAreOrdersContentAndQuotesEachWithATrailingSlash()
    {
        PublicIds.OwnFolders("csps-dev").ShouldBe(["csps-dev/orders/", "csps-dev/content/", "csps-dev/quotes/"]);
        PublicIds.OrdersPrefix("csps-dev").ShouldBe("csps-dev/orders/");
        PublicIds.ContentPrefix("csps-dev").ShouldBe("csps-dev/content/");
        PublicIds.QuotesPrefix("csps-dev").ShouldBe("csps-dev/quotes/");
    }

    // Moved from CloudinarySettingsTests when its own OrdersPrefix went (13 review IN-03, 14 D-115).
    [Theory]
    [InlineData("csps", "csps/orders/")]
    [InlineData("csps-dev", "csps-dev/orders/")]
    public void TheOrdersPrefixEndsWithASlashSoCspsNeverMatchesCspsDev(string root, string expected)
    {
        PublicIds.OrdersPrefix(root).ShouldBe(expected);
        PublicIds.IsInOwnFolder("csps", "csps-dev/orders/x").ShouldBeFalse();
    }

    [Fact]
    public void AnIdMadeByAnyOfTheThreeMakersIsInsideTheOwnFolders()
    {
        PublicIds.IsInOwnFolder("csps-dev", PublicIds.New("csps-dev", OrderId)).ShouldBeTrue();
        PublicIds.IsInOwnFolder("csps-dev", PublicIds.NewQuote("csps-dev", OrderId)).ShouldBeTrue();
        PublicIds.IsInOwnFolder("csps-dev", PublicIds.NewContent("csps-dev", "lines", OrderId)).ShouldBeTrue();
    }

    [Theory]
    [InlineData("csps-dev-more/quotes/x")]
    [InlineData("csps-dev/quotes-old/x")]
    [InlineData("csps-dev/quotes")]
    [InlineData("csps-dev/other/x")]
    [InlineData("csps/quotes/x")]
    [InlineData("CSPS-DEV/quotes/x")]
    [InlineData("csps-dev/QUOTES/x")]
    [InlineData("")]
    public void AnIdOutsideTheOwnFoldersIsNotInThem(string publicId)
    {
        PublicIds.IsInOwnFolder("csps-dev", publicId).ShouldBeFalse();
    }

    // 13 review IN-02 (14 D-115): a bare folder, or an empty, "." or ".." part, is refused, so no such id reaches the storage.
    [Theory]
    [InlineData("csps/quotes/")]
    [InlineData("csps/quotes//x")]
    [InlineData("csps/quotes/./x")]
    [InlineData("csps/quotes/../orders/x")]
    [InlineData("csps/quotes/x/")]
    [InlineData("csps/orders/x/..")]
    [InlineData("csps/content/.")]
    public void ABareFolderOrAnEmptyOrDottedPartIsNotInTheOwnFolders(string publicId)
    {
        PublicIds.IsInOwnFolder("csps", publicId).ShouldBeFalse();
    }

    // Each part after the folder must start with a letter or digit and hold only letters, digits, ".", "_" and "-".
    [Theory]
    [InlineData("csps/quotes/%2e%2e/x")]
    [InlineData("csps/quotes/..\\x")]
    [InlineData("csps/quotes/a\\b")]
    [InlineData("csps/quotes/ /x")]
    [InlineData("csps/quotes/x y")]
    [InlineData("csps/quotes/a\tb")]
    [InlineData("csps/quotes/.hidden")]
    [InlineData("csps/quotes/-x")]
    [InlineData("csps/quotes/café")]
    public void APartWithACharacterOutsideTheAllowListIsNotInTheOwnFolders(string publicId)
    {
        PublicIds.IsInOwnFolder("csps", publicId).ShouldBeFalse();
    }

    [Theory]
    [InlineData("csps/quotes/abc/def")]
    [InlineData("csps/orders/x")]
    [InlineData("csps/content/lines/x.y")]
    [InlineData("csps/quotes/AbC/x_y-z.1")]
    public void AnIdWithARealNameAfterTheFolderIsInTheOwnFolders(string publicId)
    {
        PublicIds.IsInOwnFolder("csps", publicId).ShouldBeTrue();
    }

    [Fact]
    public void ABlankRootOrANullIdIsRefused()
    {
        Should.Throw<ArgumentException>(() => PublicIds.OwnFolders(" "));
        Should.Throw<ArgumentException>(() => PublicIds.OrdersPrefix(string.Empty));
        Should.Throw<ArgumentException>(() => PublicIds.IsInOwnFolder(string.Empty, "csps-dev/orders/x"));
        Should.Throw<ArgumentNullException>(() => PublicIds.IsInOwnFolder("csps-dev", null!));
    }

    [GeneratedRegex("^csps/orders/0197d4e2-3c1a-7b55-9d0e-6f2a8c4b1e37/[a-z2-7]{26}$", RegexOptions.CultureInvariant)]
    private static partial Regex IdShape();
}
