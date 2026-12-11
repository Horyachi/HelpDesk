using System;
using System.Threading.Tasks;
using System.Windows;
using HelpDesk.Core;

namespace HelpDesk
{
    public partial class DirectoriesWindow : Window
    {
        private readonly TicketService _ticketService;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IEquipmentRepository _equipmentRepository;

        public DirectoriesWindow(
            TicketService ticketService,
            IEmployeeRepository employeeRepository,
            IEquipmentRepository equipmentRepository)
        {
            InitializeComponent();

            _ticketService = ticketService;
            _employeeRepository = employeeRepository;
            _equipmentRepository = equipmentRepository;

            Loaded += DirectoriesWindow_Loaded;
        }

        private async void DirectoriesWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                EmployeesDataGrid.ItemsSource = await _employeeRepository.GetActiveAsync();
                EquipmentDataGrid.ItemsSource = await _equipmentRepository.GetActiveAsync();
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

        private async void AddEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EmpSurnameTextBox.Text) ||
                string.IsNullOrWhiteSpace(EmpNameTextBox.Text))
            {
                MessageBox.Show(
                    "Укажите фамилию и имя сотрудника.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                // пустые необязательные поля сохраняем в базу как null вместо пустых строк
                var employee = new Employee
                {
                    Surname = EmpSurnameTextBox.Text.Trim(),
                    Name = EmpNameTextBox.Text.Trim(),
                    MiddleName = string.IsNullOrWhiteSpace(EmpMiddleNameTextBox.Text)
                        ? null
                        : EmpMiddleNameTextBox.Text.Trim(),
                    Position = string.IsNullOrWhiteSpace(EmpPositionTextBox.Text)
                        ? null
                        : EmpPositionTextBox.Text.Trim(),
                    Department = string.IsNullOrWhiteSpace(EmpDepartmentTextBox.Text)
                        ? null
                        : EmpDepartmentTextBox.Text.Trim()
                };

                await _employeeRepository.CreateAsync(employee);

                EmpSurnameTextBox.Clear();
                EmpNameTextBox.Clear();
                EmpMiddleNameTextBox.Clear();
                EmpPositionTextBox.Clear();
                EmpDepartmentTextBox.Clear();

                await LoadDataAsync();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось добавить сотрудника.\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void DeleteEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            if (EmployeesDataGrid.SelectedItem is not Employee selected)
            {
                MessageBox.Show(
                    "Выберите сотрудника в таблице.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                // удаляем через сервис чтобы сработала проверка на наличие незакрытых заявок
                await _ticketService.SoftDeleteEmployeeAsync(selected.Id);

                MessageBox.Show(
                    $"Сотрудник «{selected.FullName}» помечен как удалённый.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await LoadDataAsync();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Удаление запрещено",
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
                    $"Ошибка удаления сотрудника.\n{ex.Message}",
                    "Системная ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void AddEquipmentButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EqInvNumberTextBox.Text) ||
                string.IsNullOrWhiteSpace(EqNameTextBox.Text))
            {
                MessageBox.Show(
                    "Укажите инвентарный номер и наименование оборудования.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                var equipment = new Equipment
                {
                    InventoryNumber = EqInvNumberTextBox.Text.Trim(),
                    Name = EqNameTextBox.Text.Trim(),
                    Department = string.IsNullOrWhiteSpace(EqDepartmentTextBox.Text)
                        ? null
                        : EqDepartmentTextBox.Text.Trim()
                };

                await _equipmentRepository.CreateAsync(equipment);

                EqInvNumberTextBox.Clear();
                EqNameTextBox.Clear();
                EqDepartmentTextBox.Clear();

                await LoadDataAsync();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось добавить оборудование.\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void DeleteEquipmentButton_Click(object sender, RoutedEventArgs e)
        {
            if (EquipmentDataGrid.SelectedItem is not Equipment selected)
            {
                MessageBox.Show(
                    "Выберите оборудование в таблице.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                await _ticketService.SoftDeleteEquipmentAsync(selected.Id);

                MessageBox.Show(
                    $"Оборудование «{selected.InventoryNumber} — {selected.Name}» списано.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await LoadDataAsync();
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
                    $"Ошибка удаления оборудования.\n{ex.Message}",
                    "Системная ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
