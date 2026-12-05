using FluentValidation;
using Masar.Application.Features.Persons.Commands.CreatePerson;
using Masar.Application.Features.Users.Commands.RegisterPassenger;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Passengers.Commands.ChangePassengerPassword
{
    public class ChangePassengerPasswordCommandValidator : AbstractValidator<ChangePassengerPasswordCommand>
    {
        public ChangePassengerPasswordCommandValidator()
        {
            RuleFor(x => x.CurrentPassword)
                .NotEmpty().WithMessage("CurrentPassword is required.");


            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage("New Password is required.")
                .MinimumLength(6).WithMessage("New Password must be at least 6 characters long.");


        }
    }
}
