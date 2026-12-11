using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Core
{ 
    public class StatusTransitionValidator
    {
        public bool IsTransitionAllowed(Status from, Status to)
        {
            // из терминальных статусов переход запрещён
            if (from == Status.Closed || from == Status.Cancelled)
            {
                return false;
            }

            if (from == Status.New)
            {
                return to == Status.InProgress || to == Status.Cancelled;
            }

            if (from == Status.InProgress)
            {
                return to == Status.Resolved || to == Status.Cancelled;
            }

            if (from == Status.Resolved)
            {
                return to == Status.Closed;
            }

            return false;
        }
    }
}