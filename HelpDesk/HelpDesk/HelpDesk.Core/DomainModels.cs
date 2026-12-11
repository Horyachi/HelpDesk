using System;
using System.Collections.Generic;
using System.Text;

namespace HelpDesk.Core
{
    
    public class Employee
    {
        public long Id { get; set; }

        public string Surname { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? MiddleName { get; set; }

        public string? Position { get; set; }

        public string? Department { get; set; }

        public bool IsDeleted { get; set; }

        public string FullName => $"{Surname} {Name} {MiddleName}".Trim();
    }

    
    public class Equipment
    {
        public long Id { get; set; }

        public string InventoryNumber { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? Department { get; set; }

        public bool IsDeleted { get; set; }
    }

    
    public class Ticket
    {
        public long Id { get; set; }

        public long AuthorId { get; set; }

        public long EquipmentId { get; set; }

        public long? AssigneeId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public Priority Priority { get; set; }

        public Status Status { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        
        public string AuthorName { get; set; } = string.Empty;

        public string EquipmentName { get; set; } = string.Empty;

        public string? AssigneeName { get; set; }

        public List<TicketStatusHistory> StatusHistory { get; set; } = new();

        public List<Comment> Comments { get; set; } = new();
    }

   
    public class TicketStatusHistory
    {
        public long Id { get; set; }

        public long TicketId { get; set; }

        public Status? FromStatus { get; set; }

        public Status ToStatus { get; set; }

        public DateTimeOffset ChangedAt { get; set; }

        public long ChangedBy { get; set; }

        public string ChangedByName { get; set; } = string.Empty;
    }

    
    public class Comment
    {
        public long Id { get; set; }

        public long TicketId { get; set; }

        public long EmployeeId { get; set; }

        public string AuthorName { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;

        public DateTimeOffset CreatedAt { get; set; }
    }

    
    public class TicketStatistics
    {
        public Dictionary<Status, int> CountByStatus { get; set; } = new();

        public double AverageResolutionHours { get; set; }

        public int OverdueCount { get; set; }
    }
}