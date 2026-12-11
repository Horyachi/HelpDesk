using System;
using System.Collections.Generic;

namespace HelpDesk.Models;

public partial class TicketStatusHistory
{
    public long IdTicketStatusHistory { get; set; }

    public long TicketId { get; set; }

    public string? FromStatus { get; set; }

    public string ToStatus { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public long ChangedBy { get; set; }

    public virtual Employee ChangedByNavigation { get; set; } = null!;

    public virtual Ticket Ticket { get; set; } = null!;
}
