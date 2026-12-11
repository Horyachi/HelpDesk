using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using HelpDesk.Core;

namespace HelpDesk
{
    public partial class CreateTicketWindow : Window
    {
        private readonly TicketService _ticketService;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IEquipmentRepository _equipmentRepository;

        //инвентарный номер и название в одну строку для выпадающего списка
        public class EquipmentOption
        {
            public long Id { get; set; }

            public string DisplayName { get; set; } = string.Empty;
        }

        public CreateTicketWindow(
            TicketService ticketService,
            IEmployeeRepository employeeRepository,
            IEquipmentRepository equipmentRepository)
        {
            InitializeComponent();

            _ticketService = ticketService;
            _employeeRepository = employeeRepository;
            _equipmentRepository = equipmentRepository;

            Loaded += CreateTicketWindow_Loaded;
        }

        private async void CreateTicketWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDictionariesAsync();
        }

        private async Task LoadDictionariesAsync()
        {
            try
            {
                var employees = await _employeeRepository.GetActiveAsync();

                AuthorComboBox.ItemsSource = employees;

                if (employees.Count > 0)
                {
                    AuthorComboBox.SelectedIndex = 0;
                }

                // нулевой id используем как заглушку для заявки без исполнителя
                var assignees = new List<Employee>
                {
                    new Employee { Id = 0, Surname = "Не", Name = "назначен" }
                };

                assignees.AddRange(employees);
                AssigneeComboBox.ItemsSource = assignees;
                AssigneeComboBox.SelectedIndex = 0;

                var equipmentList = await _equipmentRepository.GetActiveAsync();

                var equipmentOptions = equipmentList
                    .Select(eq => new EquipmentOption
                    {
                        Id = eq.Id,
                        DisplayName = $"{eq.InventoryNumber} — {eq.Name}"
                    })
                    .ToList();

                EquipmentComboBox.ItemsSource = equipmentOptions;

                if (equipmentOptions.Count > 0)
                {
                    EquipmentComboBox.SelectedIndex = 0;
                }

                PriorityComboBox.ItemsSource = Enum.GetValues(typeof(Priority));
                PriorityComboBox.SelectedItem = Priority.Normal;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось загрузить справочники.\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Создаёт заявку через TicketService с обработкой доменных исключений.
        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (AuthorComboBox.SelectedValue is not long authorId)
            {
                MessageBox.Show(
                    "Выберите автора заявки.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (EquipmentComboBox.SelectedValue is not long equipmentId)
            {
                MessageBox.Show(
                    "Выберите оборудование.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (PriorityComboBox.SelectedItem is not Priority priority)
            {
                MessageBox.Show(
                    "Выберите приоритет заявки.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            long? assigneeId = null;

            // передаём null в сервис если выбрана заглушка с нулевым id
            if (AssigneeComboBox.SelectedValue is long selectedAssigneeId &&
                selectedAssigneeId > 0)
            {
                assigneeId = selectedAssigneeId;
            }

            try
            {
                long createdId = await _ticketService.CreateTicketAsync(
                    authorId,
                    equipmentId,
                    TitleTextBox.Text,
                    DescriptionTextBox.Text,
                    priority,
                    assigneeId);

                MessageBox.Show(
                    $"Заявка №{createdId} успешно создана.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                // возвращаем true чтобы главное окно обновило список заявок
                DialogResult = true;
                Close();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка валидации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Объект не найден",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось сохранить заявку.\n{ex.Message}",
                    "Системная ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}