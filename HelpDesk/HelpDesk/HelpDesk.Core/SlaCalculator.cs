using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Core
{
    public class SlaCalculator
    {
        public DateTimeOffset CalculateSlaDeadline(DateTimeOffset createdAt, Priority priority)
        {
            int hours = priority switch
            {
                Priority.Critical => 4,
                Priority.High => 8,
                Priority.Normal => 24,
                Priority.Low => 72,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(priority),
                    priority,
                    "Неизвестный приоритет заявки.")
            };

            return createdAt.AddHours(hours);
        }
    }
}
