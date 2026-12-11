using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Core
{
    //приоритеты заявок, определяющие нормативный срок решения sla
    public enum Priority
    {
        Low = 1,
        Normal = 2,
        High = 3,
        Critical = 4
    }

    // closed и cancelled являются терминальными статусами
    public enum Status
    {
        New = 1,
        InProgress = 2,
        Resolved = 3,
        Closed = 4,
        Cancelled = 5
    }
}
