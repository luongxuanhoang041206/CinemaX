using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Identity
{
    public interface IEmailSender
    {
        Task SendPasswordResetAsync(
            string email,
            string resetToken,
            CancellationToken cancellationToken = default);
    }
}
