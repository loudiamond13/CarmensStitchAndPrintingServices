using System.Reflection;
using Csps.Domain.Expenses;
using Csps.Domain.OrderLists;
using Csps.Legacy.Shared.Source;
using Csps.Legacy.Testing;
using Csps.LegacyMigration.Reconciliation;
using Csps.Testing;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyMigration.Tests;

/// <summary>
/// The reconciler shares nothing with the import, its mapping or its people code (16 D-14, T-16-34) and cannot write to either database (T-16-35). Every C# file of the
/// Reconciliation folder is scanned, comments included, so even a note cannot name the import's types.
/// </summary>
public sealed class ReconcilerIndependenceTests
{
    private const string Folder = "tools/Csps.LegacyMigration/Reconciliation";

    private static readonly string[] ImportNames =
    [
        "Csps.LegacyMigration.Importing",
        "Csps.LegacyMigration.Planning",
        "Csps.LegacyMigration.Reading",
        "Csps.LegacyMigration.Hosting",
        "ImportPlan",
        "MappedOrder",
        "MappedCompanyExpense",
        "LegacyImportMapping",
        "LegacyImportSource",
        "LegacyImportSet",
        "LegacyOrderParts",
        "Csps.Legacy.Shared.Mapping",
        "Csps.Legacy.Shared.People",
        "LegacyAttribution",
        "LegacyDates",
        "LegacyValues",
        "LegacyReasons",
        "NoteLines",
        "TieOffsets",
        "LegacyTimeWindow",
        "LegacyPeople",
        "LegacyPersonResolver",
        "PeopleProposal",
        "LiveStaff",
        "TransferImporter",
        "TransferPresence",
        "TransferState",
        "StoredTransfer",
        "MappedMoneyTransfer",
        "MoneyTransferImport",
        "TargetFacts",
        "ConfirmedPeople",
        "StaffDisplayNames",
    ];

    private static readonly string[] WriteNames = ["SaveChanges", "ExecuteUpdate", "ExecuteDelete", "CommitAsync", ".Commit("];

    [Fact]
    public void NoReconcilerFileNamesTheImportOrItsMapping()
    {
        var files = ReconcilerFiles();
        files.ShouldNotBeEmpty();

        var offenders = files.SelectMany(file => Offences(File.ReadAllText(file), ImportNames).Select(name => $"{Path.GetFileName(file)}: {name}")).ToList();

        offenders.ShouldBeEmpty("The reconciler reads both databases itself and uses nothing the import produced (16 D-14).");
    }

    [Fact]
    public void NoReconcilerFileCallsAWriteOrACommit()
    {
        var offenders = ReconcilerFiles().SelectMany(file => Offences(File.ReadAllText(file), WriteNames).Select(name => $"{Path.GetFileName(file)}: {name}")).ToList();

        offenders.ShouldBeEmpty("The reconciler holds read transactions that are never committed and calls no save or bulk write.");
    }

    [Theory]
    [InlineData("using Csps.LegacyMigration.Importing;", true)]
    [InlineData("using Csps.LegacyMigration.Planning;", true)]
    [InlineData("var plan = new ImportPlan();", true)]
    [InlineData("// MappedOrder is not used here", true)]
    [InlineData("LegacyImportMapping.MapOrder(order);", true)]
    [InlineData("using Csps.Legacy.Shared.Mapping;", true)]
    [InlineData("var day = LegacyDates.ToManilaDate(value);", true)]
    [InlineData("var text = LegacyValues.Text(raw, 10);", true)]
    [InlineData("using Csps.Legacy.Shared.People;", true)]
    [InlineData("var people = LegacyPeople.Build(a, b, c, d);", true)]
    [InlineData("var time = LegacyAttribution.StatusChangedAt(createdAt, parts);", true)]
    [InlineData("var created = TieOffsets.Assign(orders);", true)]
    [InlineData("// works like LegacyPersonResolver.Find", true)]
    [InlineData("var line = NoteLines.DiscountGiver(reason, name);", true)]
    [InlineData("using Csps.Legacy.Shared.Source;", false)]
    [InlineData("using Csps.LegacyMigration.Reconciliation;", false)]
    [InlineData("var order = new CspsOrder();", false)]
    public void TheScannerFlagsTheImportNamesAnywhereInTheText(string text, bool flagged) =>
        Offences(text, ImportNames).Count.ShouldBe(flagged ? 1 : 0);

    // The files of the people and times check are in the scanned folder, and an import name added to any of them is caught.
    [Theory]
    [InlineData("AttributionComparison.cs")]
    [InlineData("LegacyPersonLookup.cs")]
    [InlineData("RowMultiset.cs")]
    public void TheScanCatchesAnImportNamePlantedInAFileOfThePeopleAndTimesCheck(string name)
    {
        var text = File.ReadAllText(ReconcilerFiles().Single(file => Path.GetFileName(file) == name));

        Offences(text, ImportNames).ShouldBeEmpty();
        Offences(text + "\nvar stamps = LegacyAttribution.ForOrder(order);", ImportNames).ShouldBe(["LegacyAttribution"]);
    }

    // The same for the files that compare the money transfers and each person's money on hand, with every name of the transfer import.
    [Theory]
    [InlineData("TransferComparison.cs")]
    [InlineData("MoneyOnHandComparison.cs")]
    public void TheScanCatchesATransferImportNamePlantedInAFileOfTheTransferCheck(string name)
    {
        var text = File.ReadAllText(ReconcilerFiles().Single(file => Path.GetFileName(file) == name));

        Offences(text, ImportNames).ShouldBeEmpty();
        foreach (var planted in new[] { "TransferImporter", "TransferPresence", "TransferState", "StoredTransfer", "MappedMoneyTransfer", "MoneyTransferImport", "TargetFacts", "ConfirmedPeople", "StaffDisplayNames" })
        {
            Offences($"{text}\n// works like {planted}", ImportNames).ShouldBe([planted]);
        }
    }

    [Fact]
    public void NoReconcilerMemberSignatureUsesATypeOfTheImport()
    {
        var assembly = typeof(Reconciler).Assembly;
        var types = assembly.GetTypes().Where(static type => type.Namespace == "Csps.LegacyMigration.Reconciliation").ToList();
        types.ShouldNotBeEmpty();

        var used = types
            .SelectMany(static type => type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .SelectMany(MemberTypes)
            .Select(static type => type.Namespace)
            .Where(static name => name is not null && ((name.StartsWith("Csps.LegacyMigration", StringComparison.Ordinal) && name != "Csps.LegacyMigration.Reconciliation") || (name.StartsWith("Csps.Legacy.Shared", StringComparison.Ordinal) && name != "Csps.Legacy.Shared.Source")))
            .Distinct()
            .ToList();

        used.ShouldBeEmpty("Only the Reconciliation namespace and the shared row types may appear in the reconciler's own signatures.");
    }

    [Fact]
    public async Task TheTargetContextRefusesAnAddedEntityAndANonSelectCommandAndChangesNothing()
    {
        var target = await CspsDatabase.CreateAsync();
        await using (target)
        {
            var token = TestContext.Current.CancellationToken;
            var read = await TargetReadContext.OpenAsync(target.ConnectionString, token);
            await using (read.ConfigureAwait(false))
            {
                var type = ProductType.Create("Refused", CategoryTones.Neutral, DateTimeOffset.UnixEpoch).Value;
                read.Context.ProductTypes.Add(type);

                var save = await Should.ThrowAsync<DbUpdateException>(() => read.Context.SaveChangesAsync(token));
                save.InnerException.ShouldBeOfType<InvalidOperationException>();
                await Should.ThrowAsync<InvalidOperationException>(() => read.Context.ProductTypes.ExecuteDeleteAsync(token));
            }

            var check = target.CreateContext();
            await using (check.ConfigureAwait(false))
            {
                (await check.ProductTypes.AnyAsync(row => row.Name == "Refused", token)).ShouldBeFalse();
                (await check.ProductTypes.CountAsync(token)).ShouldBe(6);
            }
        }
    }

    [Fact]
    public async Task AReconcileRunChangesNeitherDatabase()
    {
        var harness = await ToolHarness.CreateAsync();
        await using (harness)
        {
            (await harness.ImportAsync()).ExitCode.ShouldBe(Program.Succeeded);
            var before = await CountsAsync(harness);

            var outcome = await ReconcileCommand.RunAsync(new ReconcileRequest(harness.Restore.ConnectionString, harness.Target.ConnectionString, null, null), TestContext.Current.CancellationToken);

            outcome.Result.Orders.Count.ShouldBe(3);
            (await CountsAsync(harness)).ShouldBe(before);
        }
    }

    private static async Task<int[]> CountsAsync(ToolHarness harness)
    {
        var token = TestContext.Current.CancellationToken;
        var context = harness.Target.CreateContext();
        await using (context.ConfigureAwait(false))
        {
            return
            [
                await harness.Restore.CountAsync<FullOrdersRow>(token),
                await harness.Restore.CountAsync<FullPaymentsRow>(token),
                await harness.Restore.CountAsync<FullExpensesRow>(token),
                await harness.Restore.CountAsync<FullMoneyTransfersRow>(token),
                await harness.Restore.CountAsync<FullAspNetUsersRow>(token),
                await context.Orders.IgnoreQueryFilters().CountAsync(token),
                await context.CompanyExpenses.IgnoreQueryFilters().CountAsync(token),
                await context.MoneyTransfers.IgnoreQueryFilters().CountAsync(token),
                await context.Users.IgnoreQueryFilters().CountAsync(token),
                await context.AuditLog.CountAsync(token),
                await context.ProductTypes.CountAsync(token),
            ];
        }
    }

    private static IEnumerable<Type> MemberTypes(MemberInfo member) =>
        member switch
        {
            FieldInfo field => Flatten(field.FieldType),
            PropertyInfo property => Flatten(property.PropertyType),
            MethodBase method => Flatten((method as MethodInfo)?.ReturnType).Concat(method.GetParameters().SelectMany(static parameter => Flatten(parameter.ParameterType))),
            _ => [],
        };

    private static IEnumerable<Type> Flatten(Type? type)
    {
        if (type is null)
        {
            yield break;
        }

        var element = type.HasElementType ? type.GetElementType() : null;
        if (element is not null)
        {
            foreach (var inner in Flatten(element))
            {
                yield return inner;
            }

            yield break;
        }

        yield return type;
        if (type.IsGenericType)
        {
            foreach (var argument in type.GetGenericArguments().SelectMany(Flatten))
            {
                yield return argument;
            }
        }
    }

    private static List<string> Offences(string text, IEnumerable<string> names) =>
        [.. names.Where(name => text.Contains(name, StringComparison.Ordinal))];

    private static List<string> ReconcilerFiles()
    {
        var folder = Path.Combine(FindRepoRoot(), Folder);
        Directory.Exists(folder).ShouldBeTrue($"{Folder} must exist.");
        return
        [
            .. Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(static file => !file.Split(Path.DirectorySeparatorChar).Any(static part => part is "bin" or "obj"))
                .Order(StringComparer.Ordinal),
        ];
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Csps.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
