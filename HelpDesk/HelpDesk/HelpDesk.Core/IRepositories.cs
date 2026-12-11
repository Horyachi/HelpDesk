using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    
    public interface ITicketRepository
    {
        Task<List<Ticket>> GetAllAsync();

        Task<Ticket?> GetByIdAsync(long id);

        Task<long> CreateAsync(Ticket ticket, TicketStatusHistory initialHistory);

        Task UpdateAsync(Ticket ticket);

        Task ChangeStatusWithHistoryAsync(Ticket ticket, TicketStatusHistory historyEntry);

        Task AddCommentAsync(Comment comment);
    }

    public interface IEmployeeRepository
    {
        Task<List<Employee>> GetActiveAsync();

        Task<Employee?> GetByIdAsync(long id);

        Task<long> CreateAsync(Employee employee);

        Task SoftDeleteAsync(long id);
    }

    public interface IEquipmentRepository
    {
        Task<List<Equipment>> GetActiveAsync();

        Task<Equipment?> GetByIdAsync(long id);

        Task<long> CreateAsync(Equipment equipment);

        Task SoftDeleteAsync(long id);
    }
}