using System;
using System.Collections.Generic;

namespace HelpDesk.Models;

public partial class Equipment
{
    public long IdEquipment { get; set; }

    public string InventoryNumber { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Department { get; set; }

    public bool IsDeleted { get; set; }

    public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}
