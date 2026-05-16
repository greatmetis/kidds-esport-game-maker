using FluentValidation;
using GameMaker.Data.Models;

namespace GameMaker.Validator;

public class GameValidator : AbstractValidator<Game>
{
    public GameValidator()
    {
        RuleFor(game => game.Name)
            .NotEmpty()
            .WithMessage("Game Name is required.")
            .MaximumLength(100)
            .WithMessage("Game Name must not exceed 100 characters.");

        RuleFor(game => game.Type)
            .NotEmpty()
            .WithMessage("Game Type is required.")
            .Must(type => type is "Team" or "Solo")
            .WithMessage("Game Type must be Team or Solo.");
    }
}
