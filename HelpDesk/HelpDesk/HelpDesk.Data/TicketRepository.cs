using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HelpDesk.Core;
using HelpDesk.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data
{
    public class TicketRepository : ITicketRepository
    {
        public async Task<List<Core.Ticket>> GetAllAsync()
        {
            using var db = new DBContext();

            var entities = await db.Tickets
                .AsNoTracking()
                .Include(t => t.Author)
                .Include(t => t.Equipment)
                .Include(t => t.Assignee)
                .Include(t => t.TicketStatusHistories)
                    .ThenInclude(h => h.ChangedByNavigation)
                .Include(t => t.Comments)
                    .ThenInclude(c => c.Employee)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return entities.Select(MapToDomain).ToList();
        }

        public async Task<Core.Ticket?> GetByIdAsync(long id)
        {
            using var db = new DBContext();

            var entity = await db.Tickets
                .AsNoTracking()
                .Include(t => t.Author)
                .Include(t => t.Equipment)
                .Include(t => t.Assignee)
                .Include(t => t.TicketStatusHistories)
                    .ThenInclude(h => h.ChangedByNavigation)
                .Include(t => t.Comments)
                    .ThenInclude(c => c.Employee)
                .FirstOrDefaultAsync(t => t.IdTicket == id);

            return entity == null ? null : MapToDomain(entity);
        }

        public async Task<long> CreateAsync(
            Core.Ticket ticket,
            Core.TicketStatusHistory initialHistory)
        {
            using var db = new DBContext();
            using var transaction = await db.Database.BeginTransactionAsync();

            // приводим время к utc так как postgresql ожидает timestamptz без смещения
            var entity = new Models.Ticket
            {
                AuthorId = ticket.AuthorId,
                EquipmentId = ticket.EquipmentId,
                AssigneeId = ticket.AssigneeId,
                Title = ticket.Title,
                Description = ticket.Description,
                Priority = ticket.Priority.ToString(),
                Status = ticket.Status.ToString(),
                CreatedAt = ticket.CreatedAt.UtcDateTime
            };

            db.Tickets.Add(entity);
            await db.SaveChangesAsync();

            var historyEntity = new Models.TicketStatusHistory
            {
                TicketId = entity.IdTicket,
                FromStatus = initialHistory.FromStatus?.ToString(),
                ToStatus = initialHistory.ToStatus.ToString(),
                ChangedAt = initialHistory.ChangedAt.UtcDateTime,
                ChangedBy = initialHistory.ChangedBy
            };

            db.TicketStatusHistories.Add(historyEntity);
            await db.SaveChangesAsync();

            await transaction.CommitAsync();

            return entity.IdTicket;
        }

        public async Task UpdateAsync(Core.Ticket ticket)
        {
            using var db = new DBContext();

            var entity = await db.Tickets.FirstOrDefaultAsync(t => t.IdTicket == ticket.Id);

            // не скрываем рассинхронизацию данных: заявка должна существовать
            if (entity == null)
            {
                throw new NotFoundException($"Заявка с ID={ticket.Id} не найдена.");
            }

            entity.AssigneeId = ticket.AssigneeId;
            entity.Title = ticket.Title;
            entity.Description = ticket.Description;
            entity.Priority = ticket.Priority.ToString();

            await db.SaveChangesAsync();
        }

        public async Task ChangeStatusWithHistoryAsync(
            Core.Ticket ticket,
            Core.TicketStatusHistory historyEntry)
        {
            using var db = new DBContext();
            using var transaction = await db.Database.BeginTransactionAsync();

            var entity = await db.Tickets.FirstOrDefaultAsync(t => t.IdTicket == ticket.Id);

            if (entity == null)
            {
                throw new NotFoundException($"Заявка с ID={ticket.Id} не найдена.");
            }

            entity.Status = ticket.Status.ToString();

            db.TicketStatusHistories.Add(new Models.TicketStatusHistory
            {
                TicketId = ticket.Id,
                FromStatus = historyEntry.FromStatus?.ToString(),
                ToStatus = historyEntry.ToStatus.ToString(),
                ChangedAt = historyEntry.ChangedAt.UtcDateTime,
                ChangedBy = historyEntry.ChangedBy
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        public async Task AddCommentAsync(Core.Comment comment)
        {
            using var db = new DBContext();

            db.Comments.Add(new Models.Comment
            {
                TicketId = comment.TicketId,
                EmployeeId = comment.EmployeeId,
                Body = comment.Body,
                CreatedAt = comment.CreatedAt.UtcDateTime
            });

            await db.SaveChangesAsync();
        }

        private static Core.Ticket MapToDomain(Models.Ticket entity)
        {
            // некорректные значения в БД не должны ронять интерфейс:
            // подставляем безопасные значения по умолчанию
            if (!Enum.TryParse(entity.Priority, ignoreCase: true, out Priority priority) ||
                !Enum.IsDefined(typeof(Priority), priority))
            {
                priority = Priority.Normal;
            }

            if (!Enum.TryParse(entity.Status, ignoreCase: true, out Status status) ||
                !Enum.IsDefined(typeof(Status), status))
            {
                status = Status.New;
            }

            DateTimeOffset createdAt = new DateTimeOffset(
                DateTime.SpecifyKind(entity.CreatedAt, DateTimeKind.Utc));

            var domain = new Core.Ticket
            {
                Id = entity.IdTicket,
                AuthorId = entity.AuthorId,
                EquipmentId = entity.EquipmentId,
                AssigneeId = entity.AssigneeId,
                Title = entity.Title,
                Description = entity.Description,
                Priority = priority,
                Status = status,
                CreatedAt = createdAt,
                AuthorName = entity.Author != null
                    ? $"{entity.Author.Surname} {entity.Author.Name}".Trim()
                    : "Не указан",
                EquipmentName = entity.Equipment != null
                    ? $"{entity.Equipment.InventoryNumber} — {entity.Equipment.Name}"
                    : "Не указано",
                AssigneeName = entity.Assignee != null
                    ? $"{entity.Assignee.Surname} {entity.Assignee.Name}".Trim()
                    : "Не назначен"
            };

            foreach (var h in entity.TicketStatusHistories.OrderBy(x => x.ChangedAt))
            {
                Status? fromStatus = null;

                if (!string.IsNullOrEmpty(h.FromStatus) &&
                    Enum.TryParse(h.FromStatus, ignoreCase: true, out Status parsedFrom) &&
                    Enum.IsDefined(typeof(Status), parsedFrom))
                {
                    fromStatus = parsedFrom;
                }

                if (!Enum.TryParse(h.ToStatus, ignoreCase: true, out Status toStatus) ||
                    !Enum.IsDefined(typeof(Status), toStatus))
                {
                    toStatus = Status.New;
                }

                domain.StatusHistory.Add(new Core.TicketStatusHistory
                {
                    Id = h.IdTicketStatusHistory,
                    TicketId = h.TicketId,
                    FromStatus = fromStatus,
                    ToStatus = toStatus,
                    ChangedAt = new DateTimeOffset(
                        DateTime.SpecifyKind(h.ChangedAt, DateTimeKind.Utc)),
                    ChangedBy = h.ChangedBy,
                    ChangedByName = h.ChangedByNavigation != null
                        ? $"{h.ChangedByNavigation.Surname} {h.ChangedByNavigation.Name}".Trim()
                        : "Не указан"
                });
            }

            foreach (var c in entity.Comments.OrderBy(x => x.CreatedAt))
            {
                domain.Comments.Add(new Core.Comment
                {
                    Id = c.IdComment,
                    TicketId = c.TicketId,
                    EmployeeId = c.EmployeeId,
                    AuthorName = c.Employee != null
                        ? $"{c.Employee.Surname} {c.Employee.Name}".Trim()
                        : "Не указан",
                    Body = c.Body,
                    CreatedAt = new DateTimeOffset(
                        DateTime.SpecifyKind(c.CreatedAt, DateTimeKind.Utc))
                });
            }

            return domain;
        }
    }
}