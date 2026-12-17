using System.Reflection;
using Csps.Domain.Auditing;

namespace Csps.Domain.UnitTests.Auditing;

/// <summary>AUDIT-01, USER-06: the action catalog is valid, unique and complete.</summary>
public sealed class AuditActionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 14, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CatalogHoldsTheAuthProfileUserPhaseSixSevenAndEleventhCodes()
    {
        AuditActions.All.Count.ShouldBe(138);
        AuditActions.All.ShouldContain(AuditActions.SignInFailed);
        AuditActions.SignInFailed.ShouldBe("auth.sign-in-failed");
    }

    [Fact]
    public void TheLegacyImportCompletedCodeIsInTheCatalogAndAcceptedByAuditEntry()
    {
        var field = typeof(AuditActions).GetField("LegacyImportCompleted").ShouldNotBeNull();

        ((string)field.GetRawConstantValue()!).ShouldBe("legacy.import-completed");
        AuditActions.All.ShouldContain("legacy.import-completed");
        AuditActions.SelfService.ShouldNotContain("legacy.import-completed");
        AuditEntry.Create(Now, null, "legacy.import-completed", null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe("legacy.import-completed");
    }

    [Fact]
    public void TheSiteSettingsChangedCodeIsInTheCatalog()
    {
        AuditActions.SiteSettingsChanged.ShouldBe("site-settings.changed");
        AuditActions.All.ShouldContain(AuditActions.SiteSettingsChanged);
        AuditActions.SelfService.ShouldNotContain(AuditActions.SiteSettingsChanged);
    }

    [Fact]
    public void TheSharePictureChangedCodeIsInTheCatalog()
    {
        AuditActions.All.ShouldContain("site-settings.share-picture-changed");
        AuditActions.SelfService.ShouldNotContain("site-settings.share-picture-changed");
    }

    [Fact]
    public void TheQuoteAlertsTestSentCodeIsInTheCatalogAndAcceptedByAuditEntry()
    {
        var field = typeof(AuditActions).GetField("QuoteAlertsTestSent").ShouldNotBeNull();

        ((string)field.GetRawConstantValue()!).ShouldBe("quote-alerts.test-sent");
        AuditActions.All.ShouldContain("quote-alerts.test-sent");
        AuditActions.SelfService.ShouldNotContain("quote-alerts.test-sent");
        AuditEntry.Create(Now, null, "quote-alerts.test-sent", null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe("quote-alerts.test-sent");
    }

    [Fact]
    public void TheQuoteRequestStatusChangedCodeIsInTheCatalogAndAcceptedByAuditEntry()
    {
        var field = typeof(AuditActions).GetField("QuoteRequestStatusChanged").ShouldNotBeNull();

        ((string)field.GetRawConstantValue()!).ShouldBe("quote-request.status-changed");
        AuditActions.All.ShouldContain("quote-request.status-changed");
        AuditActions.SelfService.ShouldNotContain("quote-request.status-changed");
        AuditEntry.Create(Now, null, "quote-request.status-changed", null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe("quote-request.status-changed");
    }

    [Fact]
    public void TheQuoteRequestNoteAddedCodeIsInTheCatalogAndAcceptedByAuditEntry()
    {
        var field = typeof(AuditActions).GetField("QuoteRequestNoteAdded").ShouldNotBeNull();

        ((string)field.GetRawConstantValue()!).ShouldBe("quote-request.note-added");
        AuditActions.All.ShouldContain("quote-request.note-added");
        AuditActions.SelfService.ShouldNotContain("quote-request.note-added");
        AuditEntry.Create(Now, null, "quote-request.note-added", null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe("quote-request.note-added");
    }

    [Fact]
    public void TheQuoteRequestDeletedCodeIsInTheCatalogAndAcceptedByAuditEntry()
    {
        var field = typeof(AuditActions).GetField("QuoteRequestDeleted").ShouldNotBeNull();

        ((string)field.GetRawConstantValue()!).ShouldBe("quote-request.deleted");
        AuditActions.All.ShouldContain("quote-request.deleted");
        AuditActions.SelfService.ShouldNotContain("quote-request.deleted");
        AuditEntry.Create(Now, null, "quote-request.deleted", null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe("quote-request.deleted");
    }

    [Fact]
    public void TheQuoteRequestConvertedCodeIsInTheCatalogAndAcceptedByAuditEntry()
    {
        var field = typeof(AuditActions).GetField("QuoteRequestConverted").ShouldNotBeNull();

        ((string)field.GetRawConstantValue()!).ShouldBe("quote-request.converted");
        AuditActions.All.ShouldContain("quote-request.converted");
        AuditActions.SelfService.ShouldNotContain("quote-request.converted");
        AuditEntry.Create(Now, null, "quote-request.converted", null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe("quote-request.converted");
    }

    [Fact]
    public void TheOpeningHoursChangedCodeIsInTheCatalog()
    {
        AuditActions.All.ShouldContain("opening-hours.changed");
        AuditActions.SelfService.ShouldNotContain("opening-hours.changed");
    }

    [Theory]
    [InlineData("shop-closure.added")]
    [InlineData("shop-closure.changed")]
    [InlineData("shop-closure.deleted")]
    public void TheShopClosureCodesAreInTheCatalog(string code)
    {
        AuditActions.All.ShouldContain(code);
        AuditActions.SelfService.ShouldNotContain(code);
    }

    [Theory]
    [InlineData("product-line.added")]
    [InlineData("product-line.changed")]
    [InlineData("product-line.moved")]
    [InlineData("product-line.hidden")]
    [InlineData("product-line.shown")]
    [InlineData("product-line.deleted")]
    [InlineData("product-line.photo-changed")]
    [InlineData("product-type.line-linked")]
    public void TheProductLineCodesAreInTheCatalog(string code)
    {
        AuditActions.All.ShouldContain(code);
        AuditActions.SelfService.ShouldNotContain(code);
    }

    [Theory]
    [InlineData("testimonial.added")]
    [InlineData("testimonial.changed")]
    [InlineData("testimonial.moved")]
    [InlineData("testimonial.hidden")]
    [InlineData("testimonial.shown")]
    [InlineData("testimonial.deleted")]
    public void TheTestimonialCodesAreInTheCatalog(string code)
    {
        AuditActions.All.ShouldContain(code);
        AuditActions.SelfService.ShouldNotContain(code);
    }

    [Theory]
    [InlineData("order.public-consent-recorded")]
    [InlineData("order.public-consent-removed")]
    [InlineData("order.shown-on-website")]
    [InlineData("order.taken-off-website")]
    [InlineData("order.public-details-changed")]
    public void TheOrderPublicWebsiteCodesAreInTheCatalog(string code)
    {
        AuditActions.All.ShouldContain(code);
        AuditActions.SelfService.ShouldNotContain(code);
    }

    [Theory]
    [InlineData("gallery-photo.added")]
    [InlineData("gallery-photo.changed")]
    [InlineData("gallery-photo.hidden")]
    [InlineData("gallery-photo.shown")]
    [InlineData("gallery-photo.deleted")]
    [InlineData("gallery-item.moved")]
    public void TheGalleryCodesAreInTheCatalog(string code)
    {
        AuditActions.All.ShouldContain(code);
        AuditActions.SelfService.ShouldNotContain(code);
    }

    [Fact]
    public void TheOrderPhotoAddedCodeIsInTheCatalog()
    {
        AuditActions.OrderImageAdded.ShouldBe("order-image.added");
        AuditActions.All.ShouldContain(AuditActions.OrderImageAdded);
    }

    [Fact]
    public void TheOrderPhotoMovedAndCoverChangedCodesAreInTheCatalog()
    {
        AuditActions.OrderImageMoved.ShouldBe("order-image.moved");
        AuditActions.OrderImageCoverChanged.ShouldBe("order-image.cover-changed");
        AuditActions.All.ShouldContain(AuditActions.OrderImageMoved);
        AuditActions.All.ShouldContain(AuditActions.OrderImageCoverChanged);
    }

    [Fact]
    public void TheOrderPhotoDescriptionChangedCodeIsInTheCatalog()
    {
        AuditActions.OrderImageDescriptionChanged.ShouldBe("order-image.description-changed");
        AuditActions.All.ShouldContain(AuditActions.OrderImageDescriptionChanged);
    }

    [Fact]
    public void TheOrderPhotoDeletedCodeIsInTheCatalog()
    {
        AuditActions.OrderImageDeleted.ShouldBe("order-image.deleted");
        AuditActions.All.ShouldContain(AuditActions.OrderImageDeleted);
    }

    [Fact]
    public void TheManagerResetLinkCodeIsInTheCatalog()
    {
        AuditActions.UserResetLinkSent.ShouldBe("user.reset-link-sent");
        AuditActions.All.ShouldContain(AuditActions.UserResetLinkSent);
    }

    [Fact]
    public void TheTemporaryPasswordSetCodeIsInTheCatalogAndTheRevocationDetailIsListed()
    {
        AuditActions.UserTemporaryPasswordSet.ShouldBe("user.temporary-password-set");
        AuditActions.All.ShouldContain(AuditActions.UserTemporaryPasswordSet);
        AuditActions.SessionsRevokedDetails.ShouldContain("temporary-password");
    }

    [Fact]
    public void TheTemporaryPasswordCreateCodeIsInTheCatalog()
    {
        AuditActions.UserCreatedTemporary.ShouldBe("user.created-temporary");
        AuditActions.All.ShouldContain(AuditActions.UserCreatedTemporary);
    }

    [Fact]
    public void TheDeactivateAndActivateCodesAreInTheCatalog()
    {
        AuditActions.UserDeactivated.ShouldBe("user.deactivated");
        AuditActions.UserActivated.ShouldBe("user.activated");
        AuditActions.All.ShouldContain(AuditActions.UserDeactivated);
        AuditActions.All.ShouldContain(AuditActions.UserActivated);
    }

    [Fact]
    public void TheLockAndUnlockCodesAreInTheCatalog()
    {
        AuditActions.UserLocked.ShouldBe("user.locked");
        AuditActions.UserUnlocked.ShouldBe("user.unlocked");
        AuditActions.All.ShouldContain(AuditActions.UserLocked);
        AuditActions.All.ShouldContain(AuditActions.UserUnlocked);
    }

    [Fact]
    public void TheManagerEditCodeIsInTheCatalog()
    {
        AuditActions.UserDetailsChanged.ShouldBe("user.details-changed");
        AuditActions.All.ShouldContain(AuditActions.UserDetailsChanged);
    }

    [Fact]
    public void TheRoleChangeCodeIsInTheCatalog()
    {
        AuditActions.UserRoleChanged.ShouldBe("user.role-changed");
        AuditActions.All.ShouldContain(AuditActions.UserRoleChanged);
    }

    [Fact]
    public void TheManagerEmailChangeAndInvitationCodesAreInTheCatalog()
    {
        AuditActions.UserEmailChangeStarted.ShouldBe("user.email-change-started");
        AuditActions.UserInvitationResent.ShouldBe("user.invitation-resent");
        AuditActions.All.ShouldContain(AuditActions.UserEmailChangeStarted);
        AuditActions.All.ShouldContain(AuditActions.UserInvitationResent);
    }

    [Fact]
    public void TheProfileNameChangeCodeIsInTheCatalog()
    {
        AuditActions.ProfileNameChanged.ShouldBe("profile.name-changed");
        AuditActions.All.ShouldContain(AuditActions.ProfileNameChanged);
    }

    [Fact]
    public void TheEmailChangeCodesAreInTheCatalog()
    {
        AuditActions.ProfileEmailChangeRequested.ShouldBe("profile.email-change-requested");
        AuditActions.ProfileEmailChanged.ShouldBe("profile.email-changed");
        AuditActions.ProfileEmailChangeCanceled.ShouldBe("profile.email-change-canceled");
        AuditActions.All.ShouldContain(AuditActions.ProfileEmailChangeRequested);
        AuditActions.All.ShouldContain(AuditActions.ProfileEmailChanged);
        AuditActions.All.ShouldContain(AuditActions.ProfileEmailChangeCanceled);
    }

    [Theory]
    [InlineData(nameof(AuditActions.CompanyExpenseAdded), "company-expense.added")]
    [InlineData(nameof(AuditActions.CompanyExpenseChanged), "company-expense.changed")]
    [InlineData(nameof(AuditActions.CompanyExpensePayerChanged), "company-expense.payer-changed")]
    [InlineData(nameof(AuditActions.CompanyExpenseDeleted), "company-expense.deleted")]
    [InlineData(nameof(AuditActions.CompanyExpenseRestored), "company-expense.restored")]
    [InlineData(nameof(AuditActions.CompanyExpensePermanentlyDeleted), "company-expense.permanently-deleted")]
    [InlineData(nameof(AuditActions.ExpenseCategoryAdded), "expense-category.added")]
    [InlineData(nameof(AuditActions.ExpenseCategoryRenamed), "expense-category.renamed")]
    [InlineData(nameof(AuditActions.ExpenseCategoryRecolored), "expense-category.recolored")]
    [InlineData(nameof(AuditActions.ExpenseCategoryRetired), "expense-category.retired")]
    [InlineData(nameof(AuditActions.ExpenseCategoryReactivated), "expense-category.reactivated")]
    [InlineData(nameof(AuditActions.ExpenseCategoryDeleted), "expense-category.deleted")]
    public void ThePhaseSixCodesAreInTheCatalogAndAcceptedByAuditEntry(string constantName, string code)
    {
        var constant = (string)typeof(AuditActions).GetField(constantName)!.GetRawConstantValue()!;

        constant.ShouldBe(code);
        AuditActions.All.ShouldContain(code);
        AuditEntry.Create(Now, null, code, null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe(code);
    }

    [Fact]
    public void ThePhaseSixCodesComeAfterThePhaseFiveCodes()
    {
        AuditActions.All.Skip(37).Take(12).ShouldBe(
        [
            "company-expense.added",
            "company-expense.changed",
            "company-expense.payer-changed",
            "company-expense.deleted",
            "company-expense.restored",
            "company-expense.permanently-deleted",
            "expense-category.added",
            "expense-category.renamed",
            "expense-category.recolored",
            "expense-category.retired",
            "expense-category.reactivated",
            "expense-category.deleted",
        ]);
    }

    // The 43 Phase 7 codes (D-31), in catalog order: the constant name and its text.
    private static readonly (string Constant, string Code)[] PhaseSeven =
    [
        ("OrderCreated", "order.created"),
        ("OrderChanged", "order.changed"),
        ("OrderStatusChanged", "order.status-changed"),
        ("OrderReopened", "order.reopened"),
        ("OrderDeleted", "order.deleted"),
        ("OrderRestored", "order.restored"),
        ("OrderPermanentlyDeleted", "order.permanently-deleted"),
        ("OrderItemAdded", "order-item.added"),
        ("OrderItemChanged", "order-item.changed"),
        ("OrderItemRemoved", "order-item.removed"),
        ("OrderPaymentAdded", "order-payment.added"),
        ("OrderPaymentChanged", "order-payment.changed"),
        ("OrderPaymentReceiverChanged", "order-payment.receiver-changed"),
        ("OrderPaymentRemoved", "order-payment.removed"),
        ("OrderRefundAdded", "order-refund.added"),
        ("OrderRefundChanged", "order-refund.changed"),
        ("OrderRefundRefunderChanged", "order-refund.refunder-changed"),
        ("OrderRefundRemoved", "order-refund.removed"),
        ("OrderDiscountAdded", "order-discount.added"),
        ("OrderDiscountChanged", "order-discount.changed"),
        ("OrderDiscountRemoved", "order-discount.removed"),
        ("OrderExpenseAdded", "order-expense.added"),
        ("OrderExpenseChanged", "order-expense.changed"),
        ("OrderExpensePayerChanged", "order-expense.payer-changed"),
        ("OrderExpenseRemoved", "order-expense.removed"),
        ("ProductTypeAdded", "product-type.added"),
        ("ProductTypeRenamed", "product-type.renamed"),
        ("ProductTypeRecolored", "product-type.recolored"),
        ("ProductTypeRetired", "product-type.retired"),
        ("ProductTypeReactivated", "product-type.reactivated"),
        ("ProductTypeDeleted", "product-type.deleted"),
        ("PaymentMethodAdded", "payment-method.added"),
        ("PaymentMethodRenamed", "payment-method.renamed"),
        ("PaymentMethodRecolored", "payment-method.recolored"),
        ("PaymentMethodRetired", "payment-method.retired"),
        ("PaymentMethodReactivated", "payment-method.reactivated"),
        ("PaymentMethodDeleted", "payment-method.deleted"),
        ("OrderExpenseCategoryAdded", "order-expense-category.added"),
        ("OrderExpenseCategoryRenamed", "order-expense-category.renamed"),
        ("OrderExpenseCategoryRecolored", "order-expense-category.recolored"),
        ("OrderExpenseCategoryRetired", "order-expense-category.retired"),
        ("OrderExpenseCategoryReactivated", "order-expense-category.reactivated"),
        ("OrderExpenseCategoryDeleted", "order-expense-category.deleted"),
    ];

    public static TheoryData<string, string> PhaseSevenCodes
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var (constant, code) in PhaseSeven)
            {
                data.Add(constant, code);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(PhaseSevenCodes))]
    public void ThePhaseSevenCodesAreInTheCatalogAndAcceptedByAuditEntry(string constantName, string code)
    {
        var field = typeof(AuditActions).GetField(constantName).ShouldNotBeNull();

        ((string)field.GetRawConstantValue()!).ShouldBe(code);
        AuditActions.All.ShouldContain(code);
        AuditEntry.Create(Now, null, code, null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe(code);
    }

    [Fact]
    public void ThePhaseSevenCodesComeAfterThePhaseSixCodesInThisOrderAndTheEleventhPhaseCodesComeLast()
    {
        PhaseSeven.Length.ShouldBe(43);
        AuditActions.All.Skip(49).Take(PhaseSeven.Length).ShouldBe(PhaseSeven.Select(entry => entry.Code));
        AuditActions.All.Skip(49 + PhaseSeven.Length).ShouldBe([AuditActions.OrderImageAdded, AuditActions.OrderImageMoved, AuditActions.OrderImageCoverChanged, AuditActions.OrderImageDescriptionChanged, "order-image.deleted", "money-transfer.added", "money-transfer.deleted", "money-transfer.permanently-deleted", "money-transfer.handed-over", "site-settings.changed", "opening-hours.changed", "shop-closure.added", "shop-closure.changed", "shop-closure.deleted", "product-line.added", "product-line.changed", "product-line.moved", "product-line.hidden", "product-line.shown", "product-line.deleted", "product-type.line-linked", "product-line.photo-changed", "testimonial.added", "testimonial.changed", "testimonial.moved", "testimonial.hidden", "testimonial.shown", "testimonial.deleted", "order.public-consent-recorded", "order.public-consent-removed", "order.shown-on-website", "order.taken-off-website", "order.public-details-changed", "gallery-photo.added", "gallery-photo.changed", "gallery-photo.hidden", "gallery-photo.shown", "gallery-photo.deleted", "gallery-item.moved", "site-settings.share-picture-changed", "quote-alerts.test-sent", "quote-request.status-changed", "quote-request.note-added", "quote-request.deleted", "quote-request.converted", "legacy.import-completed"]);
    }

    [Theory]
    [InlineData("MoneyTransferAdded", "money-transfer.added")]
    [InlineData("MoneyTransferDeleted", "money-transfer.deleted")]
    [InlineData("MoneyTransferPermanentlyDeleted", "money-transfer.permanently-deleted")]
    [InlineData("MoneyHandedOver", "money-transfer.handed-over")]
    public void ThePhaseTenMoneyCodesAreInTheCatalogAndAcceptedByAuditEntry(string constantName, string code)
    {
        var field = typeof(AuditActions).GetField(constantName).ShouldNotBeNull();

        ((string)field.GetRawConstantValue()!).ShouldBe(code);
        AuditActions.All.ShouldContain(code);
        AuditEntry.Create(Now, null, code, null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null).Action.ShouldBe(code);
    }

    [Fact]
    public void EveryCodeIsAcceptedByAuditEntry()
    {
        foreach (var action in AuditActions.All)
        {
            action.Length.ShouldBeLessThanOrEqualTo(AuditEntry.ActionMaxLength);

            var entry = AuditEntry.Create(Now, null, action, null, null, null, null, new string('a', AuditEntry.CorrelationIdLength), null);

            entry.Action.ShouldBe(action);
        }
    }

    [Fact]
    public void CatalogHasNoDuplicates()
    {
        AuditActions.All.Distinct(StringComparer.Ordinal).Count().ShouldBe(AuditActions.All.Count);
    }

    [Fact]
    public void SignInFailureReasonsAreTheEightDocumentedOnes()
    {
        AuditActions.SignInFailureReasons.ShouldBe(["unknown-account", "bad-password", "locked", "deactivated", "unconfirmed", "no-password", "manager-locked", "deleted"]);
    }

    [Fact]
    public void LockoutAndSessionRevokeDetailsAreFixed()
    {
        AuditActions.LockoutDetails.ShouldBe(["password", "code"]);
        AuditActions.SessionsRevokedDetails.ShouldBe(["sign-out-others", "password-reset", "password-changed", "account-changed", "temporary-password"]);
    }

    [Fact]
    public void EveryDetailWordHasAConstant()
    {
        var constants = typeof(AuditActions)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        foreach (var word in AuditActions.SignInFailureReasons.Concat(AuditActions.LockoutDetails).Concat(AuditActions.SessionsRevokedDetails).Concat(["capped", "sent"]))
        {
            constants.ShouldContain(word);
        }
    }

    [Fact]
    public void EveryDetailListIsBuiltFromItsConstants()
    {
        var listed = typeof(AuditActions)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string) && field.Name.StartsWith("Detail", StringComparison.Ordinal))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        listed.Count.ShouldBeGreaterThan(0);
        AuditActions.SignInFailureReasons.ShouldBeSubsetOf(listed);
        AuditActions.LockoutDetails.ShouldBeSubsetOf(listed);
        AuditActions.SessionsRevokedDetails.ShouldBeSubsetOf(listed);
    }

    [Fact]
    public void TheDetailWordsTheHandlersWriteAreOneConstantEach()
    {
        AuditActions.DetailProfile.ShouldBe("profile");
        AuditActions.DetailManager.ShouldBe("manager");
        AuditActions.DetailTaken.ShouldBe("taken");
        AuditActions.DetailResent.ShouldBe("resent");
    }

    [Fact]
    public void ResetRequestDetailsAreTheFiveDocumentedOnes()
    {
        AuditActions.ResetRequestDetails.ShouldBe(["unknown-account", "manager-locked", "capped", "sent", "deactivated"]);
    }

    [Fact]
    public void SelfServiceHoldsOnlyCodesFromTheCatalogWithoutDuplicates()
    {
        AuditActions.SelfService.ShouldBeSubsetOf(AuditActions.All);
        AuditActions.SelfService.Distinct(StringComparer.Ordinal).Count().ShouldBe(AuditActions.SelfService.Count);
    }

    [Fact]
    public void SelfServiceCoversSignInCodesResetInvitationAndEmailConfirmationButNotManagerActions()
    {
        AuditActions.SelfService.ShouldContain(AuditActions.SignInFailed);
        AuditActions.SelfService.ShouldContain(AuditActions.TwoFactorVerified);
        AuditActions.SelfService.ShouldContain(AuditActions.SignedIn);
        AuditActions.SelfService.ShouldContain(AuditActions.PasswordResetCompleted);
        AuditActions.SelfService.ShouldContain(AuditActions.InviteAccepted);
        AuditActions.SelfService.ShouldContain(AuditActions.ProfileEmailChanged);
        AuditActions.SelfService.ShouldNotContain(AuditActions.UserDeactivated);
        AuditActions.SelfService.ShouldNotContain(AuditActions.UserRoleChanged);
        AuditActions.SelfService.ShouldNotContain(AuditActions.BootstrapManagerCreated);
        AuditActions.SelfService.ShouldNotContain(AuditActions.UserInvited);
    }

    [Fact]
    public void AuditEntriesAreKeptForEightMonths()
    {
        AuditRetention.Months.ShouldBe(8);
    }
}
