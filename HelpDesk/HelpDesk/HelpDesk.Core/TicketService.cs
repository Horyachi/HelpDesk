using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public class TicketService
    {
        private readonly ITicketRepository _ticketRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IEquipmentRepository _equipmentRepository;
        private readonly SlaCalculator _slaCalculator;
        private readonly StatusTransitionValidator _transitionValidator;
        private readonly IClock _clock;

        public TicketService(
            ITicketRepository ticketRepository,
            IEmployeeRepository employeeRepository,
            IEquipmentRepository equipmentRepository,
            SlaCalculator? slaCalculator = null,
            StatusTransitionValidator? transitionValidator = null,
            IClock? clock = null)
        {
            _ticketRepository = ticketRepository;
            _employeeRepository = employeeRepository;
            _equipmentRepository = equipmentRepository;
            _slaCalculator = slaCalculator ?? new SlaCalculator();
            _transitionValidator = transitionValidator ?? new StatusTransitionValidator();
            _clock = clock ?? new SystemClock();
        }

        public async Task<long> CreateTicketAsync(
            long authorId,
            long equipmentId,
            string title,
            string? description,
            Priority priority,
            long? assigneeId = null)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new DomainException("Title: заголовок заявки не может быть пустым.");
            }

            if (title.Trim().Length > 200)
            {
                throw new DomainException("Title: длина заголовка не должна превышать 200 символов.");
            }

            if (description != null && description.Length > 2000)
            {
                throw new DomainException("Description: длина описания не должна превышать 2000 символов.");
            }

            if (!Enum.IsDefined(typeof(Priority), priority))
            {
                throw new DomainException("Priority: указан неизвестный приоритет заявки.");
            }

            var author = await _employeeRepository.GetByIdAsync(authorId);

            if (author == null || author.IsDeleted)
            {
                throw new NotFoundException($"Автор заявки с ID={authorId} не найден.");
            }

            var equipment = await _equipmentRepository.GetByIdAsync(equipmentId);

            if (equipment == null || equipment.IsDeleted)
            {
                throw new NotFoundException($"Оборудование с ID={equipmentId} не найдено.");
            }

            if (assigneeId.HasValue)
            {
                var assignee = await _employeeRepository.GetByIdAsync(assigneeId.Value);

                if (assignee == null || assignee.IsDeleted)
                {
                    throw new NotFoundException($"Исполнитель с ID={assigneeId.Value} не найден.");
                }
            }

            DateTimeOffset now = _clock.UtcNow;

            var ticket = new Ticket
            {
                AuthorId = authorId,
                EquipmentId = equipmentId,
                AssigneeId = assigneeId,
                Title = title.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                Priority = priority,
                Status = Status.New,
                CreatedAt = now
            };
            // фиксируем создание заявки как первую запись в истории статусов
            var initialHistory = new TicketStatusHistory
            {
                FromStatus = null,
                ToStatus = Status.New,
                ChangedAt = now,
                ChangedBy = authorId
            };

            return await _ticketRepository.CreateAsync(ticket, initialHistory);
        }

        public async Task AssignExecutorAsync(long ticketId, long assigneeId)
        {
            var ticket = await _ticketRepository.GetByIdAsync(ticketId);

            if (ticket == null)
            {
                throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");
            }

            if (ticket.Status == Status.Closed || ticket.Status == Status.Cancelled)
            {
                throw new DomainException("Нельзя назначить исполнителя на закрытую или отменённую заявку.");
            }

            var assignee = await _employeeRepository.GetByIdAsync(assigneeId);

            if (assignee == null || assignee.IsDeleted)
            {
                throw new NotFoundException($"Сотрудник с ID={assigneeId} не найден.");
            }

            ticket.AssigneeId = assigneeId;

            await _ticketRepository.UpdateAsync(ticket);
        }

        public async Task ChangeStatusAsync(
            long ticketId,
            Status newStatus,
            long changedByEmployeeId)
        {
            var ticket = await _ticketRepository.GetByIdAsync(ticketId);

            if (ticket == null)
            {
                throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");
            }

            var employee = await _employeeRepository.GetByIdAsync(changedByEmployeeId);

            if (employee == null || employee.IsDeleted)
            {
                throw new NotFoundException($"Сотрудник с ID={changedByEmployeeId} не найден.");
            }

            if (!_transitionValidator.IsTransitionAllowed(ticket.Status, newStatus))
            {
                throw new DomainException(
                    $"Недопустимый переход статуса из «{ticket.Status}» в «{newStatus}».");
            }

            Status previousStatus = ticket.Status;
            DateTimeOffset now = _clock.UtcNow;

            ticket.Status = newStatus;

            var historyEntry = new TicketStatusHistory
            {
                TicketId = ticket.Id,
                FromStatus = previousStatus,
                ToStatus = newStatus,
                ChangedAt = now,
                ChangedBy = changedByEmployeeId
            };

            ticket.StatusHistory.Add(historyEntry);

            await _ticketRepository.ChangeStatusWithHistoryAsync(ticket, historyEntry);
        }

        public async Task AddCommentAsync(long ticketId, long employeeId, string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                throw new DomainException("Текст комментария не может быть пустым.");
            }

            var ticket = await _ticketRepository.GetByIdAsync(ticketId);

            if (ticket == null)
            {
                throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");
            }

            var employee = await _employeeRepository.GetByIdAsync(employeeId);

            if (employee == null || employee.IsDeleted)
            {
                throw new NotFoundException($"Сотрудник с ID={employeeId} не найден.");
            }

            var comment = new Comment
            {
                TicketId = ticketId,
                EmployeeId = employeeId,
                Body = body.Trim(),
                CreatedAt = _clock.UtcNow
            };

            await _ticketRepository.AddCommentAsync(comment);
        }

        public async Task<List<Ticket>> GetOverdueTicketsAsync()
        {
            var tickets = await _ticketRepository.GetAllAsync();
            return GetOverdueTickets(tickets, _clock.UtcNow);
        }

        // выделено в отдельный метод, чтобы отчёт не делал повторный запрос к БД
        private List<Ticket> GetOverdueTickets(IEnumerable<Ticket> tickets, DateTimeOffset now)
        {
            var overdue = new List<Ticket>();

            foreach (var ticket in tickets)
            {
                //закрытые и отмененные заявки не считаются просроченными
                if (ticket.Status == Status.Closed || ticket.Status == Status.Cancelled)
                {
                    continue;
                }

                DateTimeOffset deadline = _slaCalculator.CalculateSlaDeadline(
                    ticket.CreatedAt,
                    ticket.Priority);

                //граница срока
                if (now > deadline)
                {
                    overdue.Add(ticket);
                }
            }

            return overdue;
        }

        //отчет по статистике
        public async Task<TicketStatistics> GetStatisticsAsync()
        {
            var tickets = await _ticketRepository.GetAllAsync();
            var overdueTickets = GetOverdueTickets(tickets, _clock.UtcNow);

            var countByStatus = new Dictionary<Status, int>();

            foreach (Status status in Enum.GetValues(typeof(Status)))
            {
                countByStatus[status] = tickets.Count(t => t.Status == status);
            }

           //расчет sla
            var resolutionDurations = new List<double>();

            foreach (var ticket in tickets)
            {
                var resolvedEntry = ticket.StatusHistory
                    .Where(h => h.ToStatus == Status.Resolved)
                    .OrderBy(h => h.ChangedAt)
                    .FirstOrDefault();

                if (resolvedEntry != null)
                {
                    double hours = (resolvedEntry.ChangedAt - ticket.CreatedAt).TotalHours;

                    if (hours >= 0)
                    {
                        resolutionDurations.Add(hours);
                    }
                }
            }

            double averageHours = resolutionDurations.Count > 0
                ? Math.Round(resolutionDurations.Average(), 2)
                : 0;

            return new TicketStatistics
            {
                CountByStatus = countByStatus,
                AverageResolutionHours = averageHours,
                OverdueCount = overdueTickets.Count
            };
        }

        public async Task SoftDeleteEmployeeAsync(long employeeId)
        {
            var employee = await _employeeRepository.GetByIdAsync(employeeId);

            if (employee == null || employee.IsDeleted)
            {
                throw new NotFoundException($"Сотрудник с ID={employeeId} не найден.");
            }

            var allTickets = await _ticketRepository.GetAllAsync();

            bool hasActiveTickets = allTickets.Any(t =>
                t.AssigneeId == employeeId &&
                t.Status != Status.Closed &&
                t.Status != Status.Cancelled);

            if (hasActiveTickets)
            {
                throw new DomainException(
                    "Нельзя удалить сотрудника, так как на него назначены незакрытые заявки.");
            }

            await _employeeRepository.SoftDeleteAsync(employeeId);
        }

        public async Task SoftDeleteEquipmentAsync(long equipmentId)
        {
            var equipment = await _equipmentRepository.GetByIdAsync(equipmentId);

            if (equipment == null || equipment.IsDeleted)
            {
                throw new NotFoundException($"Оборудование с ID={equipmentId} не найдено.");
            }

            await _equipmentRepository.SoftDeleteAsync(equipmentId);
        }
    }
}