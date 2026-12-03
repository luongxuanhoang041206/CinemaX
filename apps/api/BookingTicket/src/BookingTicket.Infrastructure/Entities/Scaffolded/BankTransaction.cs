using System;
using System.Collections.Generic;

namespace BookingTicket.Infrastructure.Entities.Scaffolded;

public partial class BankTransaction
{
    public long BankTransactionId { get; set; }

    public long ProviderTransactionId { get; set; }

    public string? ReferenceCode { get; set; }

    public decimal Amount { get; set; }

    public string? Content { get; set; }

    public int? PaymentId { get; set; }

    public string Result { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Payment? Payment { get; set; }
}
