using System;
using System.Linq;
using System.Threading.Tasks;
using HelpDesk.Core;
using Xunit;

namespace HelpDesk.Tests.Unit
{
    /// <summary>
    /// Модульные тесты бизнес-логики TicketService.
    /// Тесты не обращаются к PostgreSQL: вместо репозиториев используются
    /// in-memory заглушки, а время управляется через FakeClock.
    /// </summary>
    public class TicketServiceTests
    {
        private readonly FakeTicketRepository _ticketRepo = new();
        private readonly FakeEmployeeRepository _employeeRepo = new();
        private readonly FakeEquipmentRepository _equipmentRepo = new();
        private readonly FakeClock _clock = new(
            new DateTimeOffset(2026, 5, 10, 9, 0, 0, TimeSpan.Zero));

        /// <summary>
        /// Создаёт сервис с предварительно заполненными справочниками:
        /// два сотрудника и одна единица оборудования.
        /// </summary>
        private TicketService CreateService()
        {
            _employeeRepo.Employees.Add(new Employee
            {
                Id = 1,
                Surname = "Иванов",
                Name = "Иван"
            });

            _employeeRepo.Employees.Add(new Employee
            {
                Id = 2,
                Surname = "Петров",
                Name = "Пётр"
            });

            _equipmentRepo.Equipments.Add(new Equipment
            {
                Id = 1,
                InventoryNumber = "INV-001",
                Name = "Принтер HP"
            });

            return new TicketService(
                _ticketRepo,
                _employeeRepo,
                _equipmentRepo,
                new SlaCalculator(),
                new StatusTransitionValidator(),
                _clock);
        }

        /// <summary>
        /// Проверяет успешное создание заявки: она должна получить статус New,
        /// а в историю должна попасть первая запись о создании.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_ValidData_CreatesTicketWithNewStatusAndHistory()
        {
            // Arrange
            var service = CreateService();

            // Act
            long id = await service.CreateTicketAsync(
                1,
                1,
                "Не печатает принтер",
                "Замятие бумаги",
                Priority.High);

            var created = await _ticketRepo.GetByIdAsync(id);

            // Assert
            Assert.NotNull(created);
            Assert.Equal(Status.New, created!.Status);
            Assert.Single(created.StatusHistory);
            Assert.Equal(Status.New, created.StatusHistory.First().ToStatus);
        }

        /// <summary>
        /// Проверяет, что при создании заявки с исполнителем
        /// выбранный исполнитель сохраняется в заявке.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_WithAssignee_StoresAssignee()
        {
            // Arrange
            var service = CreateService();

            // Act
            long id = await service.CreateTicketAsync(
                1,
                1,
                "Не работает мышь",
                null,
                Priority.Normal,
                assigneeId: 2);

            var created = await _ticketRepo.GetByIdAsync(id);

            // Assert
            Assert.NotNull(created);
            Assert.Equal(2, created!.AssigneeId);
        }

        /// <summary>
        /// Проверяет негативный сценарий: пустой заголовок заявки
        /// должен приводить к DomainException.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_EmptyTitle_ThrowsDomainException()
        {
            // Arrange
            var service = CreateService();

            // Act & Assert
            await Assert.ThrowsAsync<DomainException>(() =>
                service.CreateTicketAsync(1, 1, "   ", null, Priority.Normal));
        }

        /// <summary>
        /// Проверяет, что сообщение об ошибке пустого заголовка
        /// содержит название поля Title для понятной диагностики.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_EmptyTitle_ExceptionMessageContainsTitle()
        {
            // Arrange
            var service = CreateService();

            // Act
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                service.CreateTicketAsync(1, 1, "", null, Priority.High));

            // Assert
            Assert.Contains("Title", ex.Message);
        }

        /// <summary>
        /// Проверяет граничное ограничение описания: строка длиной 2001 символ
        /// должна отклоняться с упоминанием поля Description.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_DescriptionExceeds2000Chars_ThrowsDomainException()
        {
            // Arrange
            var service = CreateService();
            string longDescription = new string('A', 2001);

            // Act
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                service.CreateTicketAsync(1, 1, "Сбой сети", longDescription, Priority.Normal));

            // Assert
            Assert.Contains("Description", ex.Message);
        }

        /// <summary>
        /// Проверяет, что неизвестное числовое значение приоритета
        /// не принимается сервисом.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_InvalidPriority_ThrowsDomainException()
        {
            // Arrange
            var service = CreateService();
            Priority invalidPriority = (Priority)999;

            // Act
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                service.CreateTicketAsync(1, 1, "Не работает монитор", null, invalidPriority));

            // Assert
            Assert.Contains("Priority", ex.Message);
        }

        /// <summary>
        /// Проверяет, что создание заявки от несуществующего автора
        /// приводит к NotFoundException.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_UnknownAuthor_ThrowsNotFoundException()
        {
            // Arrange
            var service = CreateService();

            // Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.CreateTicketAsync(999, 1, "Ошибка сети", null, Priority.Low));
        }

        /// <summary>
        /// Проверяет, что создание заявки для несуществующего оборудования
        /// приводит к NotFoundException.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_UnknownEquipment_ThrowsNotFoundException()
        {
            // Arrange
            var service = CreateService();

            // Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.CreateTicketAsync(1, 999, "Ошибка сети", null, Priority.Normal));
        }

        /// <summary>
        /// Проверяет, что создание заявки с несуществующим исполнителем
        /// приводит к NotFoundException.
        /// </summary>
        [Fact]
        public async Task CreateTicketAsync_UnknownAssignee_ThrowsNotFoundException()
        {
            // Arrange
            var service = CreateService();

            // Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.CreateTicketAsync(1, 1, "Ошибка сети", null, Priority.Normal, assigneeId: 999));
        }

        /// <summary>
        /// Проверяет успешное назначение исполнителя на активную заявку.
        /// </summary>
        [Fact]
        public async Task AssignExecutorAsync_ValidAssignee_UpdatesTicket()
        {
            // Arrange
            var service = CreateService();
            long id = await service.CreateTicketAsync(1, 1, "Сбой ПК", null, Priority.Normal);

            // Act
            await service.AssignExecutorAsync(id, 2);

            var ticket = await _ticketRepo.GetByIdAsync(id);

            // Assert
            Assert.NotNull(ticket);
            Assert.Equal(2, ticket!.AssigneeId);
        }

        /// <summary>
        /// Проверяет запрет назначения исполнителя на закрытую заявку.
        /// </summary>
        [Fact]
        public async Task AssignExecutorAsync_ClosedTicket_ThrowsDomainException()
        {
            // Arrange
            var service = CreateService();
            long id = await service.CreateTicketAsync(1, 1, "Сбой ПК", null, Priority.Normal);
            await service.ChangeStatusAsync(id, Status.InProgress, 2);
            await service.ChangeStatusAsync(id, Status.Resolved, 2);
            await service.ChangeStatusAsync(id, Status.Closed, 2);

            // Act & Assert
            await Assert.ThrowsAsync<DomainException>(() =>
                service.AssignExecutorAsync(id, 2));
        }

        /// <summary>
        /// Проверяет, что назначение несуществующего сотрудника
        /// приводит к NotFoundException.
        /// </summary>
        [Fact]
        public async Task AssignExecutorAsync_UnknownEmployee_ThrowsNotFoundException()
        {
            // Arrange
            var service = CreateService();
            long id = await service.CreateTicketAsync(1, 1, "Сбой ПК", null, Priority.Normal);

            // Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.AssignExecutorAsync(id, 999));
        }

        /// <summary>
        /// Проверяет, что переход New -> Closed запрещён матрицей статусов
        /// и приводит к DomainException.
        /// </summary>
        [Fact]
        public async Task ChangeStatusAsync_InvalidTransition_ThrowsDomainException()
        {
            // Arrange
            var service = CreateService();
            long id = await service.CreateTicketAsync(1, 1, "Сбой ПК", null, Priority.Normal);

            // Act & Assert (переход New -> Closed запрещён матрицей)
            await Assert.ThrowsAsync<DomainException>(() =>
                service.ChangeStatusAsync(id, Status.Closed, 2));
        }

        /// <summary>
        /// Проверяет, что последовательные допустимые переходы
        /// корректно записываются в историю статусов заявки.
        /// </summary>
        [Fact]
        public async Task ChangeStatusAsync_ValidChain_WritesHistoryEntries()
        {
            // Arrange
            var service = CreateService();
            long id = await service.CreateTicketAsync(1, 1, "Не работает сканер", null, Priority.Normal);

            // Act
            await service.ChangeStatusAsync(id, Status.InProgress, 2);
            _clock.UtcNow = _clock.UtcNow.AddHours(3);
            await service.ChangeStatusAsync(id, Status.Resolved, 2);

            var ticket = await _ticketRepo.GetByIdAsync(id);

            // Assert
            Assert.NotNull(ticket);
            Assert.Equal(Status.Resolved, ticket!.Status);
            Assert.Equal(3, ticket.StatusHistory.Count);
        }

        /// <summary>
        /// Проверяет, что смена статуса несуществующей заявки
        /// приводит к NotFoundException.
        /// </summary>
        [Fact]
        public async Task ChangeStatusAsync_UnknownTicket_ThrowsNotFoundException()
        {
            // Arrange
            var service = CreateService();

            // Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.ChangeStatusAsync(999, Status.InProgress, 2));
        }

        /// <summary>
        /// Проверяет успешное добавление комментария: текст обрезается
        /// по краям и сохраняется вместе с автором.
        /// </summary>
        [Fact]
        public async Task AddCommentAsync_ValidBody_AddsTrimmedComment()
        {
            // Arrange
            var service = CreateService();
            long id = await service.CreateTicketAsync(1, 1, "Сбой ПК", null, Priority.Normal);

            // Act
            await service.AddCommentAsync(id, 2, "  Проверяю оборудование  ");

            var ticket = await _ticketRepo.GetByIdAsync(id);

            // Assert
            Assert.NotNull(ticket);
            var comment = Assert.Single(ticket!.Comments);
            Assert.Equal("Проверяю оборудование", comment.Body);
            Assert.Equal(2, comment.EmployeeId);
        }

        /// <summary>
        /// Проверяет, что пустой текст комментария отклоняется.
        /// </summary>
        [Fact]
        public async Task AddCommentAsync_EmptyBody_ThrowsDomainException()
        {
            // Arrange
            var service = CreateService();
            long id = await service.CreateTicketAsync(1, 1, "Сбой ПК", null, Priority.Normal);

            // Act & Assert
            await Assert.ThrowsAsync<DomainException>(() =>
                service.AddCommentAsync(id, 1, "   "));
        }

        /// <summary>
        /// Проверяет, что комментарий к несуществующей заявке
        /// приводит к NotFoundException.
        /// </summary>
        [Fact]
        public async Task AddCommentAsync_UnknownTicket_ThrowsNotFoundException()
        {
            // Arrange
            var service = CreateService();

            // Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.AddCommentAsync(999, 1, "Комментарий"));
        }

        /// <summary>
        /// Проверяет граничное значение SLA для Critical: ровно в момент
        /// дедлайна заявка ещё не просрочена, а через секунду — уже просрочена.
        /// </summary>
        [Fact]
        public async Task GetOverdueTicketsAsync_BoundaryCheck_ExactDeadlineNotOverdue_OneSecondAfterIsOverdue()
        {
            // Arrange (Critical = 4 часа)
            var service = CreateService();
            long id = await service.CreateTicketAsync(1, 1, "Упал сервер", null, Priority.Critical);

            // Act 1: ровно 4 часа с момента создания (на границе SLA)
            _clock.UtcNow = _clock.UtcNow.AddHours(4);
            var atBoundary = await service.GetOverdueTicketsAsync();

            // Act 2: +1 секунда после дедлайна
            _clock.UtcNow = _clock.UtcNow.AddSeconds(1);
            var afterBoundary = await service.GetOverdueTicketsAsync();

            // Assert
            Assert.Empty(atBoundary);
            Assert.Single(afterBoundary);
            Assert.Equal(id, afterBoundary[0].Id);
        }

        /// <summary>
        /// Проверяет, что закрытые и отменённые заявки не попадают
        /// в список просроченных, даже если срок SLA уже истёк.
        /// </summary>
        [Fact]
        public async Task GetOverdueTicketsAsync_ClosedAndCancelledTickets_AreExcluded()
        {
            // Arrange
            var service = CreateService();

            long cancelledId = await service.CreateTicketAsync(1, 1, "Отменённая заявка", null, Priority.Critical);
            await service.ChangeStatusAsync(cancelledId, Status.Cancelled, 2);

            long closedId = await service.CreateTicketAsync(1, 1, "Закрытая заявка", null, Priority.Critical);
            await service.ChangeStatusAsync(closedId, Status.InProgress, 2);
            await service.ChangeStatusAsync(closedId, Status.Resolved, 2);
            await service.ChangeStatusAsync(closedId, Status.Closed, 2);

            // Act: переводим часы далеко за пределы SLA
            _clock.UtcNow = _clock.UtcNow.AddHours(5);
            var overdue = await service.GetOverdueTicketsAsync();

            // Assert
            Assert.Empty(overdue);
        }

        /// <summary>
        /// Проверяет, что сотрудник без незакрытых заявок
        /// корректно помечается как удалённый (мягкое удаление).
        /// </summary>
        [Fact]
        public async Task SoftDeleteEmployeeAsync_NoActiveTickets_MarksAsDeleted()
        {
            // Arrange
            var service = CreateService();

            // Act
            await service.SoftDeleteEmployeeAsync(2);

            var employee = _employeeRepo.Employees.Single(e => e.Id == 2);

            // Assert
            Assert.True(employee.IsDeleted);
        }

        /// <summary>
        /// Проверяет запрет удаления сотрудника, на которого назначены
        /// незакрытые заявки.
        /// </summary>
        [Fact]
        public async Task SoftDeleteEmployeeAsync_HasActiveTicket_ThrowsDomainException()
        {
            // Arrange
            var service = CreateService();
            await service.CreateTicketAsync(1, 1, "Настройка ПО", null, Priority.Low, assigneeId: 2);

            // Act & Assert
            await Assert.ThrowsAsync<DomainException>(() =>
                service.SoftDeleteEmployeeAsync(2));
        }

        /// <summary>
        /// Проверяет, что существующее оборудование корректно
        /// помечается как списанное (мягкое удаление).
        /// </summary>
        [Fact]
        public async Task SoftDeleteEquipmentAsync_ExistingEquipment_MarksAsDeleted()
        {
            // Arrange
            var service = CreateService();

            // Act
            await service.SoftDeleteEquipmentAsync(1);

            var equipment = _equipmentRepo.Equipments.Single(e => e.Id == 1);

            // Assert
            Assert.True(equipment.IsDeleted);
        }

        /// <summary>
        /// Проверяет, что попытка списать несуществующее оборудование
        /// приводит к NotFoundException.
        /// </summary>
        [Fact]
        public async Task SoftDeleteEquipmentAsync_UnknownEquipment_ThrowsNotFoundException()
        {
            // Arrange
            var service = CreateService();

            // Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.SoftDeleteEquipmentAsync(999));
        }

        /// <summary>
        /// Проверяет корректный расчёт отчёта на смешанном наборе заявок:
        /// количество по статусам и среднее время решения.
        /// </summary>
        [Fact]
        public async Task GetStatisticsAsync_MixedTickets_ReturnsAccurateCountsAndAverageHours()
        {
            // Arrange
            var service = CreateService();
            long id1 = await service.CreateTicketAsync(1, 1, "Заявка 1", null, Priority.Normal);
            await service.CreateTicketAsync(1, 1, "Заявка 2", null, Priority.Low);

            await service.ChangeStatusAsync(id1, Status.InProgress, 2);
            _clock.UtcNow = _clock.UtcNow.AddHours(6);
            await service.ChangeStatusAsync(id1, Status.Resolved, 2);

            // Act
            var stats = await service.GetStatisticsAsync();

            // Assert
            Assert.Equal(1, stats.CountByStatus[Status.New]);
            Assert.Equal(1, stats.CountByStatus[Status.Resolved]);
            Assert.Equal(6.0, stats.AverageResolutionHours);
        }

        /// <summary>
        /// Проверяет отчёт на пустом репозитории: все счётчики должны быть
        /// нулевыми, а не вызывать исключение деления на ноль.
        /// </summary>
        [Fact]
        public async Task GetStatisticsAsync_EmptyRepository_ReturnsZeroValues()
        {
            // Arrange
            var service = CreateService();

            // Act
            var stats = await service.GetStatisticsAsync();

            // Assert
            Assert.All(
                Enum.GetValues<Status>(),
                status => Assert.Equal(0, stats.CountByStatus[status]));
            Assert.Equal(0, stats.AverageResolutionHours);
            Assert.Equal(0, stats.OverdueCount);
        }
    }
}
