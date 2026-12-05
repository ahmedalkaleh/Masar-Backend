using FluentValidation;
using Masar.Application.Features.Persons.Commands.CreatePerson;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Users.Commands.RegisterPassenger
{
    public sealed class RegisterPassengerCommandValidator : AbstractValidator<RegisterPassengerCommand>
    {
        public RegisterPassengerCommandValidator(IValidator<CreatePersonCommand> personValidator)
        {
            RuleFor(x => x.Person)
           .NotNull()
           .SetValidator(personValidator);

            RuleFor(x => x.Username)
                .NotEmpty().WithMessage("Username is required.")
                .MaximumLength(50).WithMessage("Username must not exceed 50 characters.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.")
                .MinimumLength(6).WithMessage("Password must be at least 6 characters long.");

        }
    }
}
