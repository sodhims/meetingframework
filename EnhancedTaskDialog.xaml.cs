using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MeetingFramework
{
    public partial class EnhancedTaskDialog : Window
    {
        public IncomingTask? IncomingTask { get; private set; }
        public NewTask? NewTask { get; private set; }
        private bool IsIncoming { get; set; }
        private ObservableCollection<SelectableItem<TeamMember>> TeamMembersList { get; set; }
        private List<TeamMember>? AvailableMembers { get; set; }

        public EnhancedTaskDialog(string title, bool isIncoming, List<TeamMember>? teamMembers = null, 
            IncomingTask? incomingTask = null, NewTask? newTask = null)
        {
            InitializeComponent();
            
            Title = title;
            IsIncoming = isIncoming;
            AvailableMembers = teamMembers ?? new List<TeamMember>();
            TeamMembersList = new ObservableCollection<SelectableItem<TeamMember>>();

            // Populate team members
            foreach (var member in AvailableMembers)
            {
                TeamMembersList.Add(new SelectableItem<TeamMember> { Item = member, IsSelected = false });
            }

            // Set up UI
            cmbWho.ItemsSource = AvailableMembers;
            lstMultipleAssignees.ItemsSource = TeamMembersList;

            // Show/hide fields based on task type
            lblStatus.Visibility = isIncoming ? Visibility.Visible : Visibility.Collapsed;
            cmbStatus.Visibility = isIncoming ? Visibility.Visible : Visibility.Collapsed;
            lblDependencies.Visibility = isIncoming ? Visibility.Collapsed : Visibility.Visible;
            gridDependencies.Visibility = isIncoming ? Visibility.Collapsed : Visibility.Visible;

            // Populate fields if editing
            if (incomingTask != null)
            {
                PopulateFromIncomingTask(incomingTask);
            }
            else if (newTask != null)
            {
                PopulateFromNewTask(newTask);
            }

            // Set focus to first field
            cmbWho.Focus();
        }

        private void PopulateFromIncomingTask(IncomingTask task)
        {
            // Check if multiple assignees
            if (task.Who.Contains(",") || task.Who.Contains(" & ") || task.Who.Contains(" and "))
            {
                chkMultipleAssignees.IsChecked = true;
                var assignees = SplitAssignees(task.Who);
                foreach (var assignee in assignees)
                {
                    var member = TeamMembersList.FirstOrDefault(m => m.Item.Name.Equals(assignee.Trim(), 
                        StringComparison.OrdinalIgnoreCase));
                    if (member != null)
                    {
                        member.IsSelected = true;
                    }
                }
            }
            else
            {
                cmbWho.Text = task.Who;
            }

            txtWhat.Text = task.What;
            txtWhen.Text = task.When;
            cmbStatus.Text = task.Status;
            txtNotes.Text = task.Notes;
            
            // Try to extract priority from notes if present
            if (task.Notes.Contains("[Priority:"))
            {
                var match = Regex.Match(task.Notes, @"\[Priority:\s*(\w+)\]");
                if (match.Success)
                {
                    cmbPriority.Text = match.Groups[1].Value;
                    txtNotes.Text = task.Notes.Replace(match.Value, "").Trim();
                }
            }
        }

        private void PopulateFromNewTask(NewTask task)
        {
            // Check if multiple assignees
            if (task.Who.Contains(",") || task.Who.Contains(" & ") || task.Who.Contains(" and "))
            {
                chkMultipleAssignees.IsChecked = true;
                var assignees = SplitAssignees(task.Who);
                foreach (var assignee in assignees)
                {
                    var member = TeamMembersList.FirstOrDefault(m => m.Item.Name.Equals(assignee.Trim(), 
                        StringComparison.OrdinalIgnoreCase));
                    if (member != null)
                    {
                        member.IsSelected = true;
                    }
                }
            }
            else
            {
                cmbWho.Text = task.Who;
            }

            txtWhat.Text = task.What;
            txtWhen.Text = task.When;
            txtDependencies.Text = task.Dependencies;
            txtNotes.Text = task.Notes;
            
            // Try to extract priority from notes if present
            if (task.Notes.Contains("[Priority:"))
            {
                var match = Regex.Match(task.Notes, @"\[Priority:\s*(\w+)\]");
                if (match.Success)
                {
                    cmbPriority.Text = match.Groups[1].Value;
                    txtNotes.Text = task.Notes.Replace(match.Value, "").Trim();
                }
            }
        }

        private List<string> SplitAssignees(string assignees)
        {
            return assignees.Split(new[] { ',', '&' }, StringSplitOptions.RemoveEmptyEntries)
                           .Select(s => s.Trim())
                           .Where(s => !string.IsNullOrWhiteSpace(s))
                           .ToList();
        }

        private void chkMultipleAssignees_Changed(object sender, RoutedEventArgs e)
        {
            if (chkMultipleAssignees.IsChecked == true)
            {
                cmbWho.Visibility = Visibility.Collapsed;
                lstMultipleAssignees.Visibility = Visibility.Visible;
            }
            else
            {
                cmbWho.Visibility = Visibility.Visible;
                lstMultipleAssignees.Visibility = Visibility.Collapsed;
            }
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            // Get assignees
            string assignees;
            if (chkMultipleAssignees.IsChecked == true)
            {
                var selected = TeamMembersList.Where(m => m.IsSelected).Select(m => m.Item.Name).ToList();
                if (selected.Count == 0)
                {
                    MessageBox.Show("Please select at least one person for this task.", "Validation Error",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                assignees = string.Join(", ", selected);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(cmbWho.Text))
                {
                    MessageBox.Show("Please enter who is responsible for this task.", "Validation Error",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                assignees = cmbWho.Text.Trim();
            }

            if (string.IsNullOrWhiteSpace(txtWhat.Text))
            {
                MessageBox.Show("Please enter what the task is.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Parse and format the date
            string formattedDate = ParseDate(txtWhen.Text);

            // Add priority to notes if not Normal
            string notes = txtNotes.Text.Trim();
            if (cmbPriority.Text != "Normal" && !string.IsNullOrEmpty(cmbPriority.Text))
            {
                notes = $"[Priority: {cmbPriority.Text}] {notes}".Trim();
            }

            if (IsIncoming)
            {
                IncomingTask = new IncomingTask
                {
                    Who = assignees,
                    What = txtWhat.Text.Trim(),
                    When = formattedDate,
                    Status = cmbStatus.Text,
                    Notes = notes
                };
            }
            else
            {
                NewTask = new NewTask
                {
                    Who = assignees,
                    What = txtWhat.Text.Trim(),
                    When = formattedDate,
                    Dependencies = txtDependencies.Text.Trim(),
                    Notes = notes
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

        private void cmbQuickDates_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbQuickDates.SelectedItem is ComboBoxItem item)
            {
                string? content = item.Content?.ToString();
                if (!string.IsNullOrEmpty(content))
                {
                    txtWhen.Text = content.ToLower();
                    txtWhen_LostFocus(sender, null);
                }
            }
        }

        private void cmbDependencyTemplates_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbDependencyTemplates.SelectedItem is ComboBoxItem item)
            {
                string? content = item.Content?.ToString();
                if (content == "None")
                {
                    txtDependencies.Text = "";
                }
                else if (!string.IsNullOrEmpty(content) && content != "None")
                {
                    txtDependencies.Text = content;
                    txtDependencies.Focus();
                    txtDependencies.SelectionStart = txtDependencies.Text.Length;
                }
            }
        }

        private string ParseDate(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            input = input.Trim().ToLower();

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
            switch (input)
            {
                case "today":
                    return DateTime.Today.ToString("MM/dd/yyyy");
                case "tomorrow":
                    return DateTime.Today.AddDays(1).ToString("MM/dd/yyyy");
                case "in 3 days":
                case "3 days":
                    return DateTime.Today.AddDays(3).ToString("MM/dd/yyyy");
                case "next week":
                case "1 week":
                case "1w":
                    return DateTime.Today.AddDays(7).ToString("MM/dd/yyyy");
                case "in 2 weeks":
                case "2 weeks":
                case "2w":
                    return DateTime.Today.AddDays(14).ToString("MM/dd/yyyy");
                case "next month":
                case "1 month":
                case "1m":
                    return DateTime.Today.AddMonths(1).ToString("MM/dd/yyyy");
                case "end of week":
                case "eow": // End of week (Friday)
                    var daysUntilFriday = ((int)DayOfWeek.Friday - (int)DateTime.Today.DayOfWeek + 7) % 7;
                    if (daysUntilFriday == 0) daysUntilFriday = 7; // If today is Friday, next Friday
                    return DateTime.Today.AddDays(daysUntilFriday).ToString("MM/dd/yyyy");
                case "end of month":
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

        private void txtWhen_LostFocus(object? sender, RoutedEventArgs? e)
        {
            // Auto-parse date when leaving field
            txtWhen.Text = ParseDate(txtWhen.Text);
        }

        private void OnEnterKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                // Move to next control
                e.Handled = true;
                var request = new TraversalRequest(FocusNavigationDirection.Next);
                if (sender is UIElement element)
                {
                    element.MoveFocus(request);
                }
            }
        }
    }
}