using Masar.Application.Features.Persons.Commands.CreatePerson;
using Masar.Application.Features.Users.Commands.CreateUser;
using Masar.Application.Features.Users.Dtos;
using Masar.Domain.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Masar.Application.Features.Users.Commands.RegisterPassenger
{
    public sealed record RegisterPassengerCommand : IRequest<Result<UserDto>>
    {
        /// <summary>
        /// The person associated with the user account.
        /// </summary>
        public CreatePersonCommand Person { get; init; } = null!;

        /// <summary>
        /// The username used to access the system.
        /// Maximum length: 50 characters.
        /// </summary>
        public string Username { get; init; } = null!;

        /// <summary>
        /// The password used to authenticate the user.
        /// Maximum length: 6 characters.
        /// </summary>
        public string Password { get; init; } = null!;
    }
}
