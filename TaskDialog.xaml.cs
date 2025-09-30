using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace MeetingFramework
{
    public partial class TaskDialog : Window
    {
        public IncomingTask? IncomingTask { get; private set; }
        public NewTask? NewTask { get; private set; }
        private bool IsIncoming { get; set; }

        public TaskDialog(string title, bool isIncoming, IncomingTask? incomingTask = null, NewTask? newTask = null)
        {
            InitializeComponent();
            
            Title = title;
            IsIncoming = isIncoming;

            // Show/hide status field based on task type
            lblStatus.Visibility = isIncoming ? Visibility.Visible : Visibility.Collapsed;
            cmbStatus.Visibility = isIncoming ? Visibility.Visible : Visibility.Collapsed;
            lblDependencies.Visibility = isIncoming ? Visibility.Collapsed : Visibility.Visible;
            txtDependencies.Visibility = isIncoming ? Visibility.Collapsed : Visibility.Visible;

            // Populate fields if editing
            if (incomingTask != null)
            {
                txtWho.Text = incomingTask.Who;
                txtWhat.Text = incomingTask.What;
                txtWhen.Text = incomingTask.When;
                cmbStatus.Text = incomingTask.Status;
                txtNotes.Text = incomingTask.Notes;
            }
            else if (newTask != null)
            {
                txtWho.Text = newTask.Who;
                txtWhat.Text = newTask.What;
                txtWhen.Text = newTask.When;
                txtDependencies.Text = newTask.Dependencies;
                txtNotes.Text = newTask.Notes;
            }

            // Set focus to first field
            txtWho.Focus();
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            // Validate required fields
            if (string.IsNullOrWhiteSpace(txtWho.Text))
            {
                MessageBox.Show("Please enter who is responsible for this task.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtWhat.Text))
            {
                MessageBox.Show("Please enter what the task is.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Parse and format the date
            string formattedDate = ParseDate(txtWhen.Text);

            if (IsIncoming)
            {
                IncomingTask = new IncomingTask
                {
                    Who = txtWho.Text.Trim(),
                    What = txtWhat.Text.Trim(),
                    When = formattedDate,
                    Status = cmbStatus.Text,
                    Notes = txtNotes.Text.Trim()
                };
            }
            else
            {
                NewTask = new NewTask
                {
                    Who = txtWho.Text.Trim(),
                    What = txtWhat.Text.Trim(),
                    When = formattedDate,
                    Dependencies = txtDependencies.Text.Trim(),
                    Notes = txtNotes.Text.Trim()
                };
            }

            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void btnPickDate_Click(object sender, RoutedEventArgs e)
        {
            // Show calendar popup
            var popup = new System.Windows.Controls.Primitives.Popup
            {
                StaysOpen = false,
                PlacementTarget = btnPickDate,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom
            };

            var calendar = new Calendar
            {
                SelectedDate = DateTime.Today
            };

            calendar.SelectedDatesChanged += (s, args) =>
            {
                if (calendar.SelectedDate.HasValue)
                {
                    txtWhen.Text = calendar.SelectedDate.Value.ToString("MM/dd/yyyy");
                    popup.IsOpen = false;
                }
            };

            var border = new Border
            {
                BorderBrush = System.Windows.Media.Brushes.Gray,
                BorderThickness = new Thickness(1),
                Background = System.Windows.Media.Brushes.White,
                Child = calendar
            };

            popup.Child = border;
            popup.IsOpen = true;
        }

        private string ParseDate(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            input = input.Trim();

            // Check for relative date patterns (+7, +14, etc.)
            var relativePattern = @"^\+(\d+)$";
            var match = Regex.Match(input, relativePattern);
            if (match.Success)
            {
                if (int.TryParse(match.Groups[1].Value, out int days))
                {
                    return DateTime.Today.AddDays(days).ToString("MM/dd/yyyy");
                }
            }

            // Check for common keywords
            switch (input.ToLower())
            {
                case "today":
                    return DateTime.Today.ToString("MM/dd/yyyy");
                case "tomorrow":
                    return DateTime.Today.AddDays(1).ToString("MM/dd/yyyy");
                case "next week":
                case "1 week":
                case "1w":
                    return DateTime.Today.AddDays(7).ToString("MM/dd/yyyy");
                case "2 weeks":
                case "2w":
                    return DateTime.Today.AddDays(14).ToString("MM/dd/yyyy");
                case "next month":
                case "1 month":
                case "1m":
                    return DateTime.Today.AddMonths(1).ToString("MM/dd/yyyy");
                case "eow": // End of week (Friday)
                    var daysUntilFriday = ((int)DayOfWeek.Friday - (int)DateTime.Today.DayOfWeek + 7) % 7;
                    if (daysUntilFriday == 0) daysUntilFriday = 7; // If today is Friday, next Friday
                    return DateTime.Today.AddDays(daysUntilFriday).ToString("MM/dd/yyyy");
                case "eom": // End of month
                    var lastDay = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 
                        DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month));
                    return lastDay.ToString("MM/dd/yyyy");
            }

            // Try to parse as a date
            if (DateTime.TryParse(input, out DateTime date))
            {
                return date.ToString("MM/dd/yyyy");
            }

            // Return original input if can't parse
            return input;
        }

        private void txtWhen_LostFocus(object sender, RoutedEventArgs e)
        {
            // Auto-parse date when leaving field
            txtWhen.Text = ParseDate(txtWhen.Text);
        }

        // Event handlers for Enter key navigation
        private void OnEnterKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                // Move to next control
                e.Handled = true;
                var request = new System.Windows.Input.TraversalRequest(
                    System.Windows.Input.FocusNavigationDirection.Next);
                if (sender is UIElement element)
                {
                    element.MoveFocus(request);
                }
            }
        }
    }
}
