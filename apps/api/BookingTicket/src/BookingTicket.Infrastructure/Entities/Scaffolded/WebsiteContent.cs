using System;
using System.Collections.Generic;

namespace BookingTicket.Infrastructure.Entities.Scaffolded;

public partial class WebsiteContent
{
    public int ContentId { get; set; }

    public string ContentKey { get; set; } = null!;

    public string DraftJson { get; set; } = null!;

    public string? PublishedJson { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int? UpdatedByUserId { get; set; }

    public DateTime? PublishedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual User? UpdatedByUser { get; set; }
}
