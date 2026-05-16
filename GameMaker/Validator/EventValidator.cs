using FluentValidation;
using GameMaker.Data.Models;

namespace GameMaker.Validators;

public class EventValidator : AbstractValidator<Event>
{
    public EventValidator()
    {
        RuleFor(eventItem => eventItem.Name)
            .NotEmpty()
            .WithMessage("Event Name is required.")
            .MaximumLength(100)
            .WithMessage("Event Name must not exceed 100 characters.");

        RuleFor(eventItem => eventItem.Date)
            .Must(date => date != default)
            .WithMessage("Event Date is required.");

        RuleFor(eventItem => eventItem.EventLocation)
            .NotEmpty()
            .WithMessage("Event Location is required.")
            .MaximumLength(100)
            .WithMessage("Event Location must not exceed 100 characters.");
    }
}
