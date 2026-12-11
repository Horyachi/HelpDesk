using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Core
{
    // абстракция времени для подмены часов в модульных тестах
    public interface IClock
    {
        DateTimeOffset UtcNow { get; }
    }

    //системные часы
    public class SystemClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}