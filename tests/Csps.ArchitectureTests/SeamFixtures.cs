using Csps.Application.Expenses;
using Csps.Application.Orders;
using Csps.Application.Ports;
using Csps.Domain.Orders;
using Microsoft.Extensions.DependencyInjection;

namespace Csps.ArchitectureTests.SeamFixtures;

// 16 D-48 (IN5-03): each type below breaks one seam rule on purpose. The fixture facts in ImportStampSeamTests run the real rule over it and
// expect the rule to fail, so a rule that stops seeing the violation (a library upgrade, a refactor) fails a test. No production code uses these.

/// <summary>A scope that is always on: the shape the scope rules exist to refuse.</summary>
public sealed class AlwaysOnScope : IImportStampScope
{
    /// <inheritdoc />
    public bool IsActive => true;
}

/// <summary>A type that takes the order import handler and the import snapshot through its constructor.</summary>
/// <param name="handler">The order import handler.</param>
/// <param name="snapshot">The import snapshot.</param>
public sealed class TakesTheOrderImportHandlerAndSnapshot(ImportOrderHandler handler, OrderImportSnapshot snapshot)
{
    /// <summary>Gets the handler.</summary>
    public ImportOrderHandler Handler => handler;

    /// <summary>Gets the snapshot.</summary>
    public OrderImportSnapshot Snapshot => snapshot;
}

/// <summary>A type that takes the expense import handler through its constructor.</summary>
/// <param name="handler">The expense import handler.</param>
public sealed class TakesTheExpenseImportHandler(ImportCompanyExpensesHandler handler)
{
    /// <summary>Gets the handler.</summary>
    public ImportCompanyExpensesHandler Handler => handler;
}

/// <summary>A registration that adds the order import handler through a generic call.</summary>
public static class RegistersTheOrderImportHandler
{
    /// <summary>Registers the handler.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection Add(IServiceCollection services) => services.AddScoped<ImportOrderHandler>();
}

/// <summary>A type that names none of the import types: every rule must pass over it.</summary>
public sealed class NamesNoImportType
{
    /// <summary>Gets a harmless value.</summary>
    public static int Value => 1;
}
