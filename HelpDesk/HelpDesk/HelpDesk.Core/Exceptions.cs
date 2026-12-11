using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Core
{
    // исключение при нарушении бизнес-правил и валидации
    public class DomainException : Exception
    {
        public DomainException(string message)
            : base(message)
        {
        }
    }

    public class NotFoundException : Exception
    {
        public NotFoundException(string message)
            : base(message)
        {
        }
    }
}

