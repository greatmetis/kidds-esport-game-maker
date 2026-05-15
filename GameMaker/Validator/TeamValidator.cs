using FluentValidation;
using GameMaker.Data.Models;

namespace GameMaker.Validators;

public class TeamValidator: AbstractValidator<Team>
{
    // Australian phone number patterns:
    //   Mobile:    04XX XXX XXX  (10 digits starting with 04)
    //   Landline:  0X XXXX XXXX  (10 digits starting with 02/03/07/08)
    
    private const string AustralianPhonePattern =
        @"^(04\d{8}|0[2378]\d{8})$";
    public TeamValidator()
    {

        RuleFor(t => t.Name)
            .NotEmpty()
            .WithMessage("Team Name is required.")
            .MaximumLength(100)
            .WithMessage("Team Name must not exceed 100 characters.");

        RuleFor(t => t.PrimaryContact)
            .NotEmpty()
            .WithMessage("Primary Contact is required.")
            .MaximumLength(100)
            .WithMessage("Primary Contact must not exceed 100 characters.");

        RuleFor(t => t.PrimaryContactPhone)
            .NotEmpty()
            .WithMessage("Contact Phone is required.")
            .Matches(AustralianPhonePattern)
            .WithMessage("Contact Phone must be a valid Australian phone number (e.g. 0412345678 or 0754123123).");

        RuleFor(t => t.PrimaryContactEmail)
            .NotEmpty()
            .WithMessage("Contact Email is required.")
            .EmailAddress()
            .WithMessage("Contact Email must be a valid email address.");

        RuleFor(t => t.CompetitionPoints)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Number only. Competition Points must be 0 or greater.");
    }
}