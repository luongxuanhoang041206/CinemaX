using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Identity
{
    public interface IPasswordHasher
    {
        string Hash(string password);
        bool Verify(string password, string passwordHash);
    }
}
