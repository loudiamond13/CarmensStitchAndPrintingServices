using Csps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Csps.LegacyFitCheck.Discovery;

/// <summary>One CSPS staff account on the live copy.</summary>
internal sealed record LiveStaff(Guid Id, string? Email, string FirstName, string LastName, string Role, bool IsActive, bool IsDeleted);

/// <summary>Reads the private live copy through a guarded CSPS context.</summary>
internal static class LiveCopyReader
{
    public static CspsDbContext Open(string connectionString)
    {
        var builder = new DbContextOptionsBuilder<CspsDbContext>();
        CspsDbContextOptions.Configure(builder, connectionString);
        return new CspsDbContext(builder.Options);
    }

    public static Task<IReadOnlyList<LiveStaff>> ReadStaffAsync(CspsDbContext context, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LiveStaff>>([]);
}
