using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using HelpDesk.Core;

namespace HelpDesk
{
    public partial class ReportsWindow : Window
    {
        private readonly TicketService _ticketService;
        private readonly SlaCalculator _slaCalculator;

        public class StatusStatRow
        {
            public Status Status { get; set; }

            public int Count { get; set; }
        }

        public class OverdueRow
        {
            public long Id { get; set; }

            public string Title { get; set; } = string.Empty;

            public Priority Priority { get; set; }

            public Status Status { get; set; }

            public string AssigneeName { get; set; } = string.Empty;

            public DateTime SlaDeadlineLocal { get; set; }
        }

        public ReportsWindow(TicketService ticketService, SlaCalculator slaCalculator)
        {
            InitializeComponent();

            _ticketService = ticketService;
            _slaCalculator = slaCalculator;

            Loaded += ReportsWindow_Loaded;
        }

        private async void ReportsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadReportAsync();
        }

        private async Task LoadReportAsync()
        {
            try
            {
                var stats = await _ticketService.GetStatisticsAsync();
                var overdue = await _ticketService.GetOverdueTicketsAsync();

                StatusStatsDataGrid.ItemsSource = stats.CountByStatus
                    .Select(kvp => new StatusStatRow
                    {
                        Status = kvp.Key,
                        Count = kvp.Value
                    })
                    .ToList();

                AvgResolutionTextBlock.Text = $"{stats.AverageResolutionHours} ч.";
                OverdueCountTextBlock.Text = stats.OverdueCount.ToString();

                OverdueTicketsDataGrid.ItemsSource = overdue
                    .Select(t => new OverdueRow
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Priority = t.Priority,
                        Status = t.Status,
                        AssigneeName = t.AssigneeName ?? "Не назначен",
                        SlaDeadlineLocal = _slaCalculator
                            .CalculateSlaDeadline(t.CreatedAt, t.Priority)
                            .LocalDateTime
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось сформировать отчёт.\n{ex.Message}",
                    "Ошибка",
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
