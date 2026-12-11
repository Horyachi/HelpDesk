using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HelpDesk.Core;
using HelpDesk.Data;

namespace HelpDesk
{
    public partial class MainWindow : Window
    {
        private readonly TicketService _ticketService;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IEquipmentRepository _equipmentRepository;
        private readonly SlaCalculator _slaCalculator;

        private List<Ticket> _allTickets = new();
        private bool _isInitializing = true;

        // модель строки таблицы с локальным временем и флагом просрочки sla
        public class TicketRowViewModel
        {
            public long Id { get; set; }

            public string Title { get; set; } = string.Empty;

            public string EquipmentName { get; set; } = string.Empty;

            public Priority Priority { get; set; }

            public Status Status { get; set; }

            public string AssigneeName { get; set; } = string.Empty;

            public DateTime CreatedAtLocal { get; set; }

            public DateTime SlaDeadlineLocal { get; set; }

            public bool IsOverdue { get; set; }
        }

        public MainWindow()
        {
            InitializeComponent();

            var ticketRepo = new TicketRepository();
            _employeeRepository = new EmployeeRepository();
            _equipmentRepository = new EquipmentRepository();
            _slaCalculator = new SlaCalculator();

            _ticketService = new TicketService(
                ticketRepo,
                _employeeRepository,
                _equipmentRepository,
                _slaCalculator);

            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await InitializeFiltersAsync();
            await LoadTicketsAsync();
        }

        private async Task InitializeFiltersAsync()
        {
            try
            {
                // блокируем фильтрацию пока программно заполняем списки
                _isInitializing = true;

                StatusFilterComboBox.Items.Clear();
                StatusFilterComboBox.Items.Add("Все статусы");

                foreach (Status status in Enum.GetValues(typeof(Status)))
                {
                    StatusFilterComboBox.Items.Add(status);
                }

                StatusFilterComboBox.SelectedIndex = 0;

                PriorityFilterComboBox.Items.Clear();
                PriorityFilterComboBox.Items.Add("Все приоритеты");

                foreach (Priority priority in Enum.GetValues(typeof(Priority)))
                {
                    PriorityFilterComboBox.Items.Add(priority);
                }

                PriorityFilterComboBox.SelectedIndex = 0;

                var employees = await _employeeRepository.GetActiveAsync();


                // отрицательный и нулевой id используем как служебные пункты фильтра
                var assigneeList = new List<Employee>
                {
                    new Employee { Id = -1, Surname = "Все", Name = "исполнители" },
                    new Employee { Id = 0, Surname = "Не", Name = "назначен" }
                };

                assigneeList.AddRange(employees);

                AssigneeFilterComboBox.ItemsSource = assigneeList;
                AssigneeFilterComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка инициализации фильтров: {ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                _isInitializing = false;
            }
        }

        public async Task LoadTicketsAsync()
        {
            try
            {
                var ticketRepo = new TicketRepository();
                _allTickets = await ticketRepo.GetAllAsync();

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось загрузить заявки из базы данных.\n{ex.Message}",
                    "Ошибка подключения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Применяет выбранные фильтры по статусу, приоритету, исполнителю и периоду дат.
        private void ApplyFilters()
        {
            if (_isInitializing)
            {
                return;
            }

            try
            {
                IEnumerable<Ticket> filtered = _allTickets;

                if (StatusFilterComboBox.SelectedItem is Status selectedStatus)
                {
                    filtered = filtered.Where(t => t.Status == selectedStatus);
                }

                if (PriorityFilterComboBox.SelectedItem is Priority selectedPriority)
                {
                    filtered = filtered.Where(t => t.Priority == selectedPriority);
                }

                if (AssigneeFilterComboBox.SelectedValue is long assigneeId)
                {
                    // нулевой id означает поиск заявок без назначенного исполнителя
                    if (assigneeId == 0)
                    {
                        filtered = filtered.Where(t => t.AssigneeId == null);
                    }
                    else if (assigneeId > 0)
                    {
                        filtered = filtered.Where(t => t.AssigneeId == assigneeId);
                    }
                }

                if (DateFromPicker.SelectedDate.HasValue)
                {
                    DateTime fromDate = DateFromPicker.SelectedDate.Value.Date;
                    filtered = filtered.Where(t => t.CreatedAt.LocalDateTime.Date >= fromDate);
                }

                if (DateToPicker.SelectedDate.HasValue)
                {
                    DateTime toDate = DateToPicker.SelectedDate.Value.Date;
                    filtered = filtered.Where(t => t.CreatedAt.LocalDateTime.Date <= toDate);
                }

                DateTimeOffset now = DateTimeOffset.UtcNow;

                var rows = filtered.Select(t =>
                {
                    DateTimeOffset deadline = _slaCalculator.CalculateSlaDeadline(t.CreatedAt, t.Priority);

                    // закрытые и отменённые заявки не считаем просроченными
                    bool isOverdue = t.Status != Status.Closed &&
                                     t.Status != Status.Cancelled &&
                                     now > deadline;

                    return new TicketRowViewModel
                    {
                        Id = t.Id,
                        Title = t.Title,
                        EquipmentName = t.EquipmentName,
                        Priority = t.Priority,
                        Status = t.Status,
                        AssigneeName = t.AssigneeName ?? "Не назначен",
                        CreatedAtLocal = t.CreatedAt.LocalDateTime,
                        SlaDeadlineLocal = deadline.LocalDateTime,
                        IsOverdue = isOverdue
                    };
                }).ToList();

                TicketsDataGrid.ItemsSource = rows;
                TicketsSummaryTextBlock.Text = $"Показано {rows.Count} из {_allTickets.Count}";
            }
            catch (Exception ex)
            {
                // фильтрация не должна приводить к необработанному падению окна
                MessageBox.Show(
                    $"Не удалось применить фильтры.\n{ex.Message}",
                    "Ошибка фильтрации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private async void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;

            StatusFilterComboBox.SelectedIndex = 0;
            PriorityFilterComboBox.SelectedIndex = 0;
            AssigneeFilterComboBox.SelectedIndex = 0;
            DateFromPicker.SelectedDate = null;
            DateToPicker.SelectedDate = null;

            _isInitializing = false;

            await LoadTicketsAsync();
        }

        private async void CreateTicketButton_Click(object sender, RoutedEventArgs e)
        {
            var createWindow = new CreateTicketWindow(
                _ticketService,
                _employeeRepository,
                _equipmentRepository)
            {
                Owner = this
            };

            if (createWindow.ShowDialog() == true)
            {
                await LoadTicketsAsync();
            }
        }

        private async void TicketsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (TicketsDataGrid.SelectedItem is not TicketRowViewModel row)
            {
                return;
            }

            var ticketRepo = new TicketRepository();

            var detailsWindow = new TicketDetailsWindow(
                row.Id,
                _ticketService,
                ticketRepo,
                _employeeRepository,
                _slaCalculator)
            {
                Owner = this
            };

            detailsWindow.ShowDialog();
            await LoadTicketsAsync();
        }

        private async void DirectoriesButton_Click(object sender, RoutedEventArgs e)
        {
            var dirWindow = new DirectoriesWindow(
                _ticketService,
                _employeeRepository,
                _equipmentRepository)
            {
                Owner = this
            };

            dirWindow.ShowDialog();
            await InitializeFiltersAsync();
            await LoadTicketsAsync();
        }

        private void ReportsButton_Click(object sender, RoutedEventArgs e)
        {
            var reportsWindow = new ReportsWindow(_ticketService, _slaCalculator)
            {
                Owner = this
            };

            reportsWindow.ShowDialog();
        }

    }
}
