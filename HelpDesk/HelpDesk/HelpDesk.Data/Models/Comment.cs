using System;
using System.Collections.Generic;

namespace HelpDesk.Models;

public partial class Comment
{
    public long IdComment { get; set; }

    public long TicketId { get; set; }

    public long EmployeeId { get; set; }

    public string Body { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Employee Employee { get; set; } = null!;

    public virtual Ticket Ticket { get; set; } = null!;
}
