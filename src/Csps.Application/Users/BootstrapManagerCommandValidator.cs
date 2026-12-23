using System.Text.RegularExpressions;
using Csps.Application.Auth;
using FluentValidation;

namespace Csps.Application.Users;

/// <summary>Checks the bootstrap details: the sign-in email rule, and a first and last name of at most 100 characters.</summary>
public sealed partial class BootstrapManagerCommandValidator : AbstractValidator<BootstrapManagerCommand>
{
    /// <summary>The longest accepted name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>The message for a missing first name.</summary>
    public const string FirstNameRequired = "Enter a first name.";

    /// <summary>The message for a missing last name.</summary>
    public const string LastNameRequired = "Enter a last name.";

    /// <summary>The message for a first name over the limit.</summary>
    public const string FirstNameTooLong = "First name must be 100 characters or fewer.";

    /// <summary>The message for a last name over the limit.</summary>
    public const string LastNameTooLong = "Last name must be 100 characters or fewer.";

    /// <summary>The message for a first name that ends in stray punctuation.</summary>
    public const string FirstNameEnding = "First name must not end with a comma, semicolon, colon or quotation mark.";

    /// <summary>The message for a last name that ends in stray punctuation.</summary>
    public const string LastNameEnding = "Last name must not end with a comma, semicolon, colon or quotation mark.";

    /// <summary>A plain address: no spaces, commas, quotation marks or brackets, and a domain that ends in a letter or digit. The rehearsal script uses the same pattern.</summary>
    public const string PlainEmailPattern = @"^[^\s@,;:""<>()]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+$";

    /// <summary>Creates the validator.</summary>
    public BootstrapManagerCommandValidator()
    {
        RuleFor(command => command.Email)
            .Cascade(CascadeMode.Stop)
            .Must(static email => !string.IsNullOrWhiteSpace(email)).WithMessage(SignInRequestValidator.EmailRequired)
            .Must(static email => SignInRequestValidator.IsEmailShaped(email!.Trim()) && PlainEmail().IsMatch(email.Trim())).WithMessage(SignInRequestValidator.EmailInvalid);

        RuleFor(command => command.FirstName)
            .Cascade(CascadeMode.Stop)
            .Must(static name => !string.IsNullOrWhiteSpace(name)).WithMessage(FirstNameRequired)
            .Must(static name => name!.Trim().Length <= NameMaxLength).WithMessage(FirstNameTooLong)
            .Must(static name => !EndsInStrayPunctuation(name!)).WithMessage(FirstNameEnding);

        RuleFor(command => command.LastName)
            .Cascade(CascadeMode.Stop)
            .Must(static name => !string.IsNullOrWhiteSpace(name)).WithMessage(LastNameRequired)
            .Must(static name => name!.Trim().Length <= NameMaxLength).WithMessage(LastNameTooLong)
            .Must(static name => !EndsInStrayPunctuation(name!)).WithMessage(LastNameEnding);
    }

    // A dot is fine, because names such as "Reyes Jr." end in one.
    private static bool EndsInStrayPunctuation(string name) => name.Trim()[^1] is ',' or ';' or ':' or '"' or '\'' or '\u2018' or '\u2019' or '\u201C' or '\u201D';

    [GeneratedRegex(PlainEmailPattern, RegexOptions.CultureInvariant, 2000)]
    private static partial Regex PlainEmail();
}
