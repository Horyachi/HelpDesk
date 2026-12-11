using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using HelpDesk.Core;

namespace HelpDesk
{
    public partial class TicketDetailsWindow : Window
    {
        private readonly long _ticketId;
        private readonly TicketService _ticketService;
        private readonly ITicketRepository _ticketRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly SlaCalculator _slaCalculator;

        public class HistoryRowViewModel
        {
            public DateTime ChangedAtLocal { get; set; }
            public string FromStatusText { get; set; } = string.Empty;
            public Status ToStatus { get; set; }
            public string ChangedByName { get; set; } = string.Empty;
        }

        public class CommentRowViewModel
        {
            public DateTime CreatedAtLocal { get; set; }
            public string AuthorName { get; set; } = string.Empty;
            public string Body { get; set; } = string.Empty;
        }

        public TicketDetailsWindow(
            long ticketId,
            TicketService ticketService,
            ITicketRepository ticketRepository,
            IEmployeeRepository employeeRepository,
            SlaCalculator slaCalculator)
        {
            InitializeComponent();

            _ticketId = ticketId;
            _ticketService = ticketService;
            _ticketRepository = ticketRepository;
            _employeeRepository = employeeRepository;
            _slaCalculator = slaCalculator;

            Loaded += TicketDetailsWindow_Loaded;
        }

        private async void TicketDetailsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadEmployeesAsync();
            await LoadTicketDetailsAsync();
        }

        private async Task LoadEmployeesAsync()
        {
            try
            {
                var employees = await _employeeRepository.GetActiveAsync();

                AssigneeComboBox.ItemsSource = employees;
                StatusChangedByComboBox.ItemsSource = employees;
                CommentAuthorComboBox.ItemsSource = employees;

                if (employees.Count > 0)
                {
                    StatusChangedByComboBox.SelectedIndex = 0;
                    CommentAuthorComboBox.SelectedIndex = 0;
                }

                NextStatusComboBox.ItemsSource = Enum.GetValues(typeof(Status));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось загрузить список сотрудников.\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async Task LoadTicketDetailsAsync()
        {
            try
            {
                var ticket = await _ticketRepository.GetByIdAsync(_ticketId);

                if (ticket == null)
                {
                    MessageBox.Show(
                        $"Заявка №{_ticketId} не найдена.",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    Close();
                    return;
                }

                DateTimeOffset deadline = _slaCalculator.CalculateSlaDeadline(
                    ticket.CreatedAt,
                    ticket.Priority);

                TicketNumberTextBlock.Text = $"Заявка №{ticket.Id}";
                HeaderTextBlock.Text = ticket.Title;

                StatusBadgeTextBlock.Text = ticket.Status.ToString();
                StatusBadgeBorder.Background = GetStatusBrush(ticket.Status);

                PriorityBadgeTextBlock.Text = ticket.Priority.ToString();
                PriorityBadgeBorder.Background = GetPriorityBrush(ticket.Priority);

                MetaInfoTextBlock.Text =
                    $"Оборудование: {ticket.EquipmentName}   •   Автор: {ticket.AuthorName}   •   " +
                    $"Создана: {ticket.CreatedAt.LocalDateTime:dd.MM.yyyy HH:mm}   •   " +
                    $"Срок SLA: {deadline.LocalDateTime:dd.MM.yyyy HH:mm}";

                DescriptionTextBlock.Text = string.IsNullOrWhiteSpace(ticket.Description)
                    ? "Описание не указано"
                    : ticket.Description;

                if (ticket.AssigneeId.HasValue)
                {
                    AssigneeComboBox.SelectedValue = ticket.AssigneeId.Value;
                }

                NextStatusComboBox.SelectedItem = ticket.Status;

                // при создании заявки исходный статус отсутствует поэтому подставляем прочерк
                var historyRows = ticket.StatusHistory
                    .Select(h => new HistoryRowViewModel
                    {
                        ChangedAtLocal = h.ChangedAt.LocalDateTime,
                        FromStatusText = h.FromStatus?.ToString() ?? "— (Создание)",
                        ToStatus = h.ToStatus,
                        ChangedByName = h.ChangedByName
                    })
                    .ToList();

                HistoryDataGrid.ItemsSource = historyRows;

                // Заполняем таблицу комментариев.
                var commentRows = ticket.Comments
                    .Select(c => new CommentRowViewModel
                    {
                        CreatedAtLocal = c.CreatedAt.LocalDateTime,
                        AuthorName = c.AuthorName,
                        Body = c.Body
                    })
                    .ToList();

                CommentsDataGrid.ItemsSource = commentRows;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось загрузить данные заявки.\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Назначение исполнителя через TicketService.
        private async void AssignExecutorButton_Click(object sender, RoutedEventArgs e)
        {
            if (AssigneeComboBox.SelectedValue is not long assigneeId)
            {
                MessageBox.Show(
                    "Выберите сотрудника для назначения исполнителем.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                // проверка допустимости перехода по матрице выполняется внутри сервиса
                await _ticketService.AssignExecutorAsync(_ticketId, assigneeId);

                MessageBox.Show(
                    "Исполнитель успешно назначен.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await LoadTicketDetailsAsync();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Нарушение бизнес-правила",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Не найдено",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при назначении исполнителя.\n{ex.Message}",
                    "Системная ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Смена статуса заявки с проверкой матрицы допустимых переходов.
        private async void ChangeStatusButton_Click(object sender, RoutedEventArgs e)
        {
            if (NextStatusComboBox.SelectedItem is not Status newStatus)
            {
                return;
            }

            if (StatusChangedByComboBox.SelectedValue is not long employeeId)
            {
                MessageBox.Show(
                    "Выберите сотрудника, выполняющего смену статуса.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                await _ticketService.ChangeStatusAsync(_ticketId, newStatus, employeeId);

                MessageBox.Show(
                    $"Статус заявки изменён на «{newStatus}».",
                    "Статус обновлён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await LoadTicketDetailsAsync();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Недопустимый переход статуса",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Не найдено",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при смене статуса.\n{ex.Message}",
                    "Системная ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Добавление комментария к заявке.
        private async void AddCommentButton_Click(object sender, RoutedEventArgs e)
        {
            if (CommentAuthorComboBox.SelectedValue is not long employeeId)
            {
                MessageBox.Show(
                    "Выберите автора комментария.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                await _ticketService.AddCommentAsync(
                    _ticketId,
                    employeeId,
                    CommentBodyTextBox.Text);

                CommentBodyTextBox.Clear();

                await LoadTicketDetailsAsync();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Не найдено",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при добавлении комментария.\n{ex.Message}",
                    "Системная ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Закрытие окна.
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Цвета бейджей в шапке карточки.
        private static SolidColorBrush GetStatusBrush(Status status) =>
            status switch
            {
                Status.New => new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)),
                Status.InProgress => new SolidColorBrush(Color.FromRgb(0xB4, 0x53, 0x09)),
                Status.Resolved => new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D)),
                Status.Closed => new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                Status.Cancelled => new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C)),
                _ => new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69))
            };

        private static SolidColorBrush GetPriorityBrush(Priority priority) =>
            priority switch
            {
                Priority.Critical => new SolidColorBrush(Color.FromRgb(0xB9, 0x1C, 0x1C)),
                Priority.High => new SolidColorBrush(Color.FromRgb(0xC2, 0x41, 0x0C)),
                Priority.Normal => new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)),
                Priority.Low => new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                _ => new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69))
            };
    }
}