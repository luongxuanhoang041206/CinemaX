using System;
using System.Collections.Generic;
using System.Text;


using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Features.Shared.Authentication.Commands.ForgotPassword;

public sealed record ForgotPasswordCommand(
    [Required, EmailAddress, StringLength(100)] string Email);