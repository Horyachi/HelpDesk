using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HelpDesk.Core;

namespace HelpDesk.Tests.Unit
{
    /// <summary>
    /// Управляемые часы для детерминированной проверки сроков SLA.
    /// Позволяют в тесте «перевести» время вперёд без реального ожидания.
    /// </summary>
    public class FakeClock : IClock
    {
        /// <summary>
        /// Текущее время, которое видят тестируемые классы.
        /// </summary>
        public DateTimeOffset UtcNow { get; set; }

        /// <summary>
        /// Создаёт часы с заданным начальным временем.
        /// </summary>
        /// <param name="initialTime">Начальное значение UTC-времени.</param>
        public FakeClock(DateTimeOffset initialTime)
        {
            UtcNow = initialTime;
        }
    }

    /// <summary>
    /// In-memory заглушка репозитория сотрудников.
    /// Хранит данные в списке и имитирует мягкое удаление.
    /// </summary>
    public class FakeEmployeeRepository : IEmployeeRepository
    {
        /// <summary>
        /// Сотрудники, «хранящиеся в базе» во время теста.
        /// </summary>
        public List<Employee> Employees { get; } = new();

        /// <summary>
        /// Возвращает только неудалённых сотрудников.
        /// </summary>
        public Task<List<Employee>> GetActiveAsync()
        {
            return Task.FromResult(Employees.Where(e => !e.IsDeleted).ToList());
        }

        /// <summary>
        /// Ищет активного сотрудника по идентификатору.
        /// </summary>
        public Task<Employee?> GetByIdAsync(long id)
        {
            return Task.FromResult(Employees.FirstOrDefault(e => e.Id == id && !e.IsDeleted));
        }

        /// <summary>
        /// Добавляет сотрудника и присваивает ему следующий идентификатор.
        /// </summary>
        public Task<long> CreateAsync(Employee employee)
        {
            long nextId = Employees.Count == 0 ? 1 : Employees.Max(e => e.Id) + 1;
            employee.Id = nextId;
            Employees.Add(employee);
            return Task.FromResult(nextId);
        }

        /// <summary>
        /// Выполняет мягкое удаление сотрудника.
        /// </summary>
        public Task SoftDeleteAsync(long id)
        {
            var employee = Employees.FirstOrDefault(e => e.Id == id);
            if (employee != null)
            {
                employee.IsDeleted = true;
            }
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// In-memory заглушка репозитория оборудования.
    /// Хранит данные в списке и имитирует мягкое удаление.
    /// </summary>
    public class FakeEquipmentRepository : IEquipmentRepository
    {
        /// <summary>
        /// Оборудование, «хранящееся в базе» во время теста.
        /// </summary>
        public List<Equipment> Equipments { get; } = new();

        /// <summary>
        /// Возвращает только не списанное оборудование.
        /// </summary>
        public Task<List<Equipment>> GetActiveAsync()
        {
            return Task.FromResult(Equipments.Where(e => !e.IsDeleted).ToList());
        }

        /// <summary>
        /// Ищет активную единицу оборудования по идентификатору.
        /// </summary>
        public Task<Equipment?> GetByIdAsync(long id)
        {
            return Task.FromResult(Equipments.FirstOrDefault(e => e.Id == id && !e.IsDeleted));
        }

        /// <summary>
        /// Добавляет оборудование и присваивает ему следующий идентификатор.
        /// </summary>
        public Task<long> CreateAsync(Equipment equipment)
        {
            long nextId = Equipments.Count == 0 ? 1 : Equipments.Max(e => e.Id) + 1;
            equipment.Id = nextId;
            Equipments.Add(equipment);
            return Task.FromResult(nextId);
        }

        /// <summary>
        /// Выполняет мягкое удаление (списание) оборудования.
        /// </summary>
        public Task SoftDeleteAsync(long id)
        {
            var equipment = Equipments.FirstOrDefault(e => e.Id == id);
            if (equipment != null)
            {
                equipment.IsDeleted = true;
            }
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// In-memory заглушка репозитория заявок.
    /// Хранит заявки, историю статусов и комментарии в памяти.
    /// </summary>
    public class FakeTicketRepository : ITicketRepository
    {
        /// <summary>
        /// Заявки, «хранящиеся в базе» во время теста.
        /// </summary>
        public List<Ticket> Tickets { get; } = new();

        /// <summary>
        /// Возвращает все заявки из памяти.
        /// </summary>
        public Task<List<Ticket>> GetAllAsync()
        {
            return Task.FromResult(Tickets.ToList());
        }

        /// <summary>
        /// Ищет заявку по идентификатору.
        /// </summary>
        public Task<Ticket?> GetByIdAsync(long id)
        {
            return Task.FromResult(Tickets.FirstOrDefault(t => t.Id == id));
        }

        /// <summary>
        /// Добавляет заявку и первую запись истории со статусом New.
        /// </summary>
        public Task<long> CreateAsync(Ticket ticket, TicketStatusHistory initialHistory)
        {
            long nextId = Tickets.Count == 0 ? 1 : Tickets.Max(t => t.Id) + 1;
            ticket.Id = nextId;
            initialHistory.TicketId = nextId;
            ticket.StatusHistory.Add(initialHistory);
            Tickets.Add(ticket);
            return Task.FromResult(nextId);
        }

        /// <summary>
        /// Обновляет основные поля существующей заявки.
        /// </summary>
        public Task UpdateAsync(Ticket ticket)
        {
            var existing = Tickets.FirstOrDefault(t => t.Id == ticket.Id);
            if (existing != null)
            {
                existing.AssigneeId = ticket.AssigneeId;
                existing.Title = ticket.Title;
                existing.Description = ticket.Description;
                existing.Priority = ticket.Priority;
            }
            return Task.CompletedTask;
        }

        /// <summary>
        /// Меняет статус заявки и добавляет запись в историю переходов.
        /// </summary>
        public Task ChangeStatusWithHistoryAsync(Ticket ticket, TicketStatusHistory historyEntry)
        {
            var existing = Tickets.FirstOrDefault(t => t.Id == ticket.Id);
            if (existing != null)
            {
                existing.Status = ticket.Status;

                if (!existing.StatusHistory.Contains(historyEntry))
                {
                    existing.StatusHistory.Add(historyEntry);
                }
            }
            return Task.CompletedTask;
        }

        /// <summary>
        /// Добавляет комментарий к существующей заявке.
        /// </summary>
        public Task AddCommentAsync(Comment comment)
        {
            var existing = Tickets.FirstOrDefault(t => t.Id == comment.TicketId);
            if (existing != null)
            {
                comment.Id = existing.Comments.Count == 0
                    ? 1
                    : existing.Comments.Max(c => c.Id) + 1;
                existing.Comments.Add(comment);
            }
            return Task.CompletedTask;
        }
    }
}
