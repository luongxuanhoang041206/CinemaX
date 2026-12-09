using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BookingTicket.Application.Features.Shared.Authentication.Commands.Login
{
    public sealed record LoginCommand(
    [Required, EmailAddress, StringLength(100)] string Email,
    [Required, StringLength(128, MinimumLength = 8)] string Password);
}
