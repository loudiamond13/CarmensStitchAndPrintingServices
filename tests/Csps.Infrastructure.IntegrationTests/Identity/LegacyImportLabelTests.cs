using Csps.Application.Users;
using Csps.Domain.Identity;
using Csps.Infrastructure.Identity;

namespace Csps.Infrastructure.IntegrationTests.Identity;

/// <summary>
/// P5 (15 D-50), 15 D-35, 16 D-30: the hidden Legacy holder reads "Legacy import" as a recorder, last changer, status changer
/// or audit actor, and keeps "Legacy / unassigned" on money fields.
/// </summary>
public sealed class LegacyImportLabelTests
{
    private static readonly Guid StaffId = new("5b0e0b6e-3f5c-4a53-9c1e-0d7d3c1f2a10");

    [Fact]
    public void TheHolderReadsLegacyImportEvenWhenItsJoinedNamesArePresent()
    {
        var actor = ActorRefs.Named(LegacyHolder.Id, LegacyHolder.FirstName, LegacyHolder.LastName, false);

        actor.ShouldBe(new ActorRef(LegacyHolder.Id, "Legacy import", false));
    }

    [Fact]
    public void AStaffMemberKeepsTheirOwnNameAndFormerFlag()
    {
        ActorRefs.Named(StaffId, "Mina", "Mercado", false).ShouldBe(new ActorRef(StaffId, "Mina Mercado", false));
        ActorRefs.Named(StaffId, "Mina", "Mercado", true).ShouldBe(new ActorRef(StaffId, "Mina Mercado", true));
    }

    [Fact]
    public void NoIdOrNoUserRowGivesNothing()
    {
        ActorRefs.Named(null, "Mina", "Mercado", false).ShouldBeNull();
        ActorRefs.Named(StaffId, null, null, false).ShouldBeNull();
        ActorRefs.Named(LegacyHolder.Id, null, null, false).ShouldBeNull();
    }
}
