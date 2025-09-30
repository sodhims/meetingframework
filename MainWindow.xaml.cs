using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace MeetingFramework
{
    public partial class MainWindow : Window
    {
        private readonly string DataDirectory = "MeetingData";
        private readonly JsonSerializerOptions JsonOptions;
        private ObservableCollection<IncomingTask> IncomingTasks { get; set; }
        private ObservableCollection<string> DiscussionPoints { get; set; }
        private ObservableCollection<NewTask> NewTasks { get; set; }
        private ObservableCollection<SelectableItem<TeamMember>> AttendeesList { get; set; }
        private Meeting? LastMeeting { get; set; }
        private TeamSettings? TeamSettings { get; set; }
        private readonly string SettingsFile = "TeamSettings.json";

        public MainWindow()
        {
            InitializeComponent();
            
            JsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            IncomingTasks = new ObservableCollection<IncomingTask>();
            DiscussionPoints = new ObservableCollection<string>();
            NewTasks = new ObservableCollection<NewTask>();
            AttendeesList = new ObservableCollection<SelectableItem<TeamMember>>();

            dgIncomingTasks.ItemsSource = IncomingTasks;
            lbDiscussionPoints.ItemsSource = DiscussionPoints;
            dgNewTasks.ItemsSource = NewTasks;
            lstAttendees.ItemsSource = AttendeesList;

            EnsureDataDirectory();
            LoadTeamSettings();
            LoadLastMeeting();
            
            // Set default date to today
            dpMeetingDate.SelectedDate = DateTime.Today;
            
            // Set default times
            SetDefaultMeetingTimes();
        }

        private void EnsureDataDirectory()
        {
            if (!Directory.Exists(DataDirectory))
            {
                Directory.CreateDirectory(DataDirectory);
            }
        }

        private void LoadTeamSettings()
        {
            if (File.Exists(SettingsFile))
            {
                try
                {
                    var json = File.ReadAllText(SettingsFile);
                    TeamSettings = JsonSerializer.Deserialize<TeamSettings>(json, JsonOptions);
                    
                    if (TeamSettings != null)
                    {
                        // Populate facilitator dropdown
                        cmbFacilitator.ItemsSource = TeamSettings.TeamMembers;
                        
                        // Set default facilitator
                        if (!string.IsNullOrEmpty(TeamSettings.DefaultFacilitator))
                        {
                            cmbFacilitator.Text = TeamSettings.DefaultFacilitator;
                        }
                        
                        // Populate attendees list
                        AttendeesList.Clear();
                        foreach (var member in TeamSettings.TeamMembers)
                        {
                            var isRegular = TeamSettings.RegularInvitees.Contains(member.Name);
                            AttendeesList.Add(new SelectableItem<TeamMember> 
                            { 
                                Item = member, 
                                IsSelected = isRegular 
                            });
                        }
                        
                        // Set external invitees
                        txtExternalAttendees.Text = string.Join(Environment.NewLine, TeamSettings.ExternalInvitees);
                        
                        // Update auto-calculate checkbox text with duration
                        chkAutoCalculateEnd.Content = $"Auto-calculate end time ({TeamSettings.DefaultDuration} min)";
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading team settings: {ex.Message}", "Warning", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                // Prompt to set up team
                var result = MessageBox.Show("No team settings found. Would you like to set up your team now?", 
                    "Setup Required", MessageBoxButton.YesNo, MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    Setup_Click(null, null);
                }
            }
        }

        private void SetDefaultMeetingTimes()
        {
            if (TeamSettings != null)
            {
                txtStartTime.Text = TeamSettings.DefaultStartTime;
                
                if (TeamSettings.AutoCalculateEndTime && chkAutoCalculateEnd.IsChecked == true)
                {
                    CalculateEndTime();
                }
            }
            else
            {
                txtStartTime.Text = "09:00 AM";
                txtEndTime.Text = "10:00 AM";
            }
        }

        private void CalculateEndTime()
        {
            if (TeamSettings == null || !chkAutoCalculateEnd.IsChecked.GetValueOrDefault()) 
                return;

            if (DateTime.TryParse(txtStartTime.Text, out DateTime startTime))
            {
                var endTime = startTime.AddMinutes(TeamSettings.DefaultDuration);
                txtEndTime.Text = endTime.ToString("hh:mm tt");
            }
        }

        private void LoadLastMeeting()
        {
            var meetings = LoadAllMeetings();
            if (meetings.Any())
            {
                LastMeeting = meetings.First().Meeting;
                StatusBar.Text = $"Last meeting loaded: {LastMeeting.MeetingDate}";
                
                // Automatically populate incoming tasks from last meeting's new tasks
                if (TeamSettings?.AutoMigrateTasks ?? false)
                {
                    PopulateIncomingFromLastMeeting();
                }
            }
            else
            {
                StatusBar.Text = "No previous meetings found";
            }
        }

        private void PopulateIncomingFromLastMeeting()
        {
            if (LastMeeting == null) return;

            IncomingTasks.Clear();
            foreach (var task in LastMeeting.NewTasks)
            {
                IncomingTasks.Add(new IncomingTask
                {
                    Who = task.Who,
                    What = task.What,
                    When = task.When,
                    Status = TeamSettings?.DefaultTaskStatus ?? "In Progress",
                    Notes = $"From meeting {LastMeeting.MeetingDate}"
                });
            }
        }

        private List<(string FileName, Meeting Meeting)> LoadAllMeetings()
        {
            var meetings = new List<(string FileName, Meeting Meeting)>();
            
            if (!Directory.Exists(DataDirectory))
                return meetings;
            
            var files = Directory.GetFiles(DataDirectory, "*.json");
            
            foreach (var file in files)
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var meeting = JsonSerializer.Deserialize<Meeting>(json, JsonOptions);
                    if (meeting != null)
                    {
                        meetings.Add((Path.GetFileName(file), meeting));
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading {file}: {ex.Message}", "Load Error", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            
            return meetings.OrderByDescending(m => m.Meeting.CreatedAt).ToList();
        }

        private void AddIncomingTask_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new EnhancedTaskDialog("Add Incoming Task", true, TeamSettings?.TeamMembers);
            if (dialog.ShowDialog() == true)
            {
                IncomingTasks.Add(dialog.IncomingTask!);
            }
        }

        private void EditIncomingTask_Click(object sender, RoutedEventArgs e)
        {
            if (dgIncomingTasks.SelectedItem is IncomingTask task)
            {
                var dialog = new EnhancedTaskDialog("Edit Incoming Task", true, TeamSettings?.TeamMembers, task);
                if (dialog.ShowDialog() == true)
                {
                    var index = IncomingTasks.IndexOf(task);
                    IncomingTasks[index] = dialog.IncomingTask!;
                }
            }
        }

        private void DeleteIncomingTask_Click(object sender, RoutedEventArgs e)
        {
            if (dgIncomingTasks.SelectedItem is IncomingTask task)
            {
                IncomingTasks.Remove(task);
            }
        }

        private void AddDiscussionPoint_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtNewDiscussion.Text))
            {
                DiscussionPoints.Add(txtNewDiscussion.Text);
                txtNewDiscussion.Clear();
            }
        }

        private void DeleteDiscussionPoint_Click(object sender, RoutedEventArgs e)
        {
            if (lbDiscussionPoints.SelectedItem is string point)
            {
                DiscussionPoints.Remove(point);
            }
        }

        private void AddNewTask_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new EnhancedTaskDialog("Add New Task", false, TeamSettings?.TeamMembers);
            if (dialog.ShowDialog() == true)
            {
                NewTasks.Add(dialog.NewTask!);
            }
        }

        private void EditNewTask_Click(object sender, RoutedEventArgs e)
        {
            if (dgNewTasks.SelectedItem is NewTask task)
            {
                var dialog = new EnhancedTaskDialog("Edit New Task", false, TeamSettings?.TeamMembers, null, task);
                if (dialog.ShowDialog() == true)
                {
                    var index = NewTasks.IndexOf(task);
                    NewTasks[index] = dialog.NewTask!;
                }
            }
        }

        private void DeleteNewTask_Click(object sender, RoutedEventArgs e)
        {
            if (dgNewTasks.SelectedItem is NewTask task)
            {
                NewTasks.Remove(task);
            }
        }

        private void SaveMeeting_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateMeeting()) return;

            // Get selected attendees
            var selectedAttendees = AttendeesList
                .Where(a => a.IsSelected)
                .Select(a => a.Item.Name)
                .ToList();
                
            // Add external attendees
            var externalAttendees = txtExternalAttendees.Text
                .Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s));
                
            selectedAttendees.AddRange(externalAttendees);

            var meeting = new Meeting
            {
                MeetingDate = dpMeetingDate.SelectedDate?.ToString("MM/dd/yyyy") ?? DateTime.Today.ToString("MM/dd/yyyy"),
                Facilitator = cmbFacilitator.Text,
                StartTime = txtStartTime.Text,
                EndTime = txtEndTime.Text,
                Attendees = selectedAttendees,
                IncomingTasks = IncomingTasks.ToList(),
                DiscussionPoints = DiscussionPoints.ToList(),
                NewTasks = NewTasks.ToList(),
                CreatedAt = DateTime.Now,
                ProjectName = TeamSettings?.ProjectName ?? "ISE401 Capstone"
            };

            SaveMeeting(meeting);
            
            MessageBox.Show("Meeting saved successfully!", "Success", 
                MessageBoxButton.OK, MessageBoxImage.Information);
            
            StatusBar.Text = $"Meeting saved at {DateTime.Now:HH:mm:ss}";
            
            // Reload last meeting
            LoadLastMeeting();
        }

        private bool ValidateMeeting()
        {
            if (dpMeetingDate.SelectedDate == null)
            {
                MessageBox.Show("Please select a meeting date", "Validation Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(cmbFacilitator.Text))
            {
                MessageBox.Show("Please select or enter a facilitator", "Validation Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void SaveMeeting(Meeting meeting)
        {
            var fileName = $"{meeting.MeetingDate.Replace("/", "-")}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            var filePath = Path.Combine(DataDirectory, fileName);
            
            var json = JsonSerializer.Serialize(meeting, JsonOptions);
            File.WriteAllText(filePath, json);
        }

        // New event handlers
        private void Setup_Click(object? sender, RoutedEventArgs? e)
        {
            var setupWindow = new SetupWindow();
            if (setupWindow.ShowDialog() == true)
            {
                // Reload settings
                LoadTeamSettings();
                StatusBar.Text = "Team settings updated";
            }
        }

        private void MigrateTasks_Click(object sender, RoutedEventArgs e)
        {
            var incompleteTasks = IncomingTasks
                .Where(t => t.Status != "Completed")
                .ToList();
                
            if (incompleteTasks.Count == 0)
            {
                MessageBox.Show("No incomplete tasks to migrate.", "Information", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"Migrate {incompleteTasks.Count} incomplete task(s) to new tasks?", 
                "Confirm Migration", MessageBoxButton.YesNo, MessageBoxImage.Question);
                
            if (result == MessageBoxResult.Yes)
            {
                foreach (var task in incompleteTasks)
                {
                    NewTasks.Add(new NewTask
                    {
                        Who = task.Who,
                        What = task.What,
                        When = task.When,
                        Dependencies = "",
                        Notes = $"Migrated from incoming: {task.Notes}"
                    });
                    
                    // Mark as completed in incoming
                    task.Status = "Completed";
                    task.Notes = $"{task.Notes} [Migrated to new tasks]";
                }
                
                StatusBar.Text = $"{incompleteTasks.Count} task(s) migrated successfully";
            }
        }

        private void btnNowStart_Click(object sender, RoutedEventArgs e)
        {
            txtStartTime.Text = DateTime.Now.ToString("hh:mm tt");
            if (chkAutoCalculateEnd.IsChecked == true)
            {
                CalculateEndTime();
            }
        }

        private void btnNowEnd_Click(object sender, RoutedEventArgs e)
        {
            txtEndTime.Text = DateTime.Now.ToString("hh:mm tt");
            chkAutoCalculateEnd.IsChecked = false;
        }

        private void chkAutoCalculateEnd_Changed(object sender, RoutedEventArgs e)
        {
            if (chkAutoCalculateEnd.IsChecked == true)
            {
                CalculateEndTime();
                txtEndTime.IsReadOnly = true;
            }
            else
            {
                txtEndTime.IsReadOnly = false;
            }
        }

        private void ImportMeeting_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Title = "Import Meeting File"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    var json = File.ReadAllText(openFileDialog.FileName);
                    var meeting = JsonSerializer.Deserialize<Meeting>(json, JsonOptions);
                    
                    if (meeting != null)
                    {
                        // Load the imported meeting data
                        dpMeetingDate.SelectedDate = DateTime.TryParse(meeting.MeetingDate, out var date) 
                            ? date : DateTime.Today;
                        cmbFacilitator.Text = meeting.Facilitator;
                        txtStartTime.Text = meeting.StartTime ?? "09:00 AM";
                        txtEndTime.Text = meeting.EndTime ?? "10:00 AM";
                        
                        // Update attendees
                        foreach (var item in AttendeesList)
                        {
                            item.IsSelected = meeting.Attendees.Contains(item.Item.Name);
                        }
                        
                        // External attendees
                        var externalAttendees = meeting.Attendees
                            .Where(a => !AttendeesList.Any(m => m.Item.Name == a))
                            .ToList();
                        txtExternalAttendees.Text = string.Join(Environment.NewLine, externalAttendees);
                        
                        IncomingTasks.Clear();
                        foreach (var task in meeting.IncomingTasks)
                            IncomingTasks.Add(task);
                        
                        DiscussionPoints.Clear();
                        foreach (var point in meeting.DiscussionPoints)
                            DiscussionPoints.Add(point);
                        
                        NewTasks.Clear();
                        foreach (var task in meeting.NewTasks)
                            NewTasks.Add(task);
                        
                        StatusBar.Text = $"Meeting imported from {Path.GetFileName(openFileDialog.FileName)}";
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error importing file: {ex.Message}", "Import Error", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportMeeting_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateMeeting()) return;

            var saveFileDialog = new SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json|Text files (*.txt)|*.txt",
                Title = "Export Meeting",
                FileName = $"Meeting_{dpMeetingDate.SelectedDate:yyyy-MM-dd}"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                // Get selected attendees
                var selectedAttendees = AttendeesList
                    .Where(a => a.IsSelected)
                    .Select(a => a.Item.Name)
                    .ToList();
                    
                // Add external attendees
                var externalAttendees = txtExternalAttendees.Text
                    .Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrWhiteSpace(s));
                    
                selectedAttendees.AddRange(externalAttendees);

                var meeting = new Meeting
                {
                    MeetingDate = dpMeetingDate.SelectedDate?.ToString("MM/dd/yyyy") ?? DateTime.Today.ToString("MM/dd/yyyy"),
                    Facilitator = cmbFacilitator.Text,
                    StartTime = txtStartTime.Text,
                    EndTime = txtEndTime.Text,
                    Attendees = selectedAttendees,
                    IncomingTasks = IncomingTasks.ToList(),
                    DiscussionPoints = DiscussionPoints.ToList(),
                    NewTasks = NewTasks.ToList(),
                    CreatedAt = DateTime.Now,
                    ProjectName = TeamSettings?.ProjectName ?? "ISE401 Capstone"
                };

                if (Path.GetExtension(saveFileDialog.FileName).ToLower() == ".txt")
                {
                    ExportAsText(meeting, saveFileDialog.FileName);
                }
                else
                {
                    var json = JsonSerializer.Serialize(meeting, JsonOptions);
                    File.WriteAllText(saveFileDialog.FileName, json);
                }
                
                StatusBar.Text = $"Meeting exported to {Path.GetFileName(saveFileDialog.FileName)}";
            }
        }

        private void ExportAsText(Meeting meeting, string filePath)
        {
            using (var writer = new StreamWriter(filePath))
            {
                writer.WriteLine("================================================");
                writer.WriteLine($"     {meeting.ProjectName ?? "ISE401 - CAPSTONE"} MEETING REPORT");
                writer.WriteLine("================================================");
                writer.WriteLine();
                writer.WriteLine($"Meeting Date: {meeting.MeetingDate}");
                writer.WriteLine($"Time: {meeting.StartTime} - {meeting.EndTime}");
                writer.WriteLine($"Facilitator: {meeting.Facilitator}");
                writer.WriteLine($"Attendees: {string.Join(", ", meeting.Attendees)}");
                writer.WriteLine();
                
                writer.WriteLine("1. INCOMING TASKS REVIEW");
                writer.WriteLine("------------------------");
                if (meeting.IncomingTasks.Count == 0)
                {
                    writer.WriteLine("(No incoming tasks)");
                }
                else
                {
                    foreach (var task in meeting.IncomingTasks)
                    {
                        writer.WriteLine($"Who: {task.Who}");
                        writer.WriteLine($"What: {task.What}");
                        writer.WriteLine($"When: {task.When}");
                        writer.WriteLine($"Status: {task.Status}");
                        writer.WriteLine($"Notes: {task.Notes}");
                        writer.WriteLine();
                    }
                }
                
                writer.WriteLine("2. DISCUSSION & DECISIONS");
                writer.WriteLine("------------------------");
                if (meeting.DiscussionPoints.Count == 0)
                {
                    writer.WriteLine("(No discussion points recorded)");
                }
                else
                {
                    foreach (var point in meeting.DiscussionPoints)
                    {
                        writer.WriteLine($"• {point}");
                    }
                }
                writer.WriteLine();
                
                writer.WriteLine("3. NEW/UPDATED TASK ASSIGNMENTS");
                writer.WriteLine("-------------------------------");
                if (meeting.NewTasks.Count == 0)
                {
                    writer.WriteLine("(No new tasks assigned)");
                }
                else
                {
                    foreach (var task in meeting.NewTasks)
                    {
                        writer.WriteLine($"Who: {task.Who}");
                        writer.WriteLine($"What: {task.What}");
                        writer.WriteLine($"When: {task.When}");
                        writer.WriteLine($"Dependencies: {task.Dependencies}");
                        writer.WriteLine($"Notes: {task.Notes}");
                        writer.WriteLine();
                    }
                }
                
                writer.WriteLine("================================================");
                writer.WriteLine($"Meeting recorded: {meeting.CreatedAt:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine("================================================");
            }
        }

        private void ViewHistory_Click(object sender, RoutedEventArgs e)
        {
            var historyWindow = new HistoryWindow();
            historyWindow.ShowDialog();
            
            // Reload in case user loaded a meeting from history
            LoadLastMeeting();
        }

        private void ClearAll_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Clear all fields?", "Confirm Clear", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                dpMeetingDate.SelectedDate = DateTime.Today;
                cmbFacilitator.Text = TeamSettings?.DefaultFacilitator ?? "";
                SetDefaultMeetingTimes();
                
                // Reset attendees to defaults
                foreach (var item in AttendeesList)
                {
                    item.IsSelected = TeamSettings?.RegularInvitees.Contains(item.Item.Name) ?? false;
                }
                
                txtExternalAttendees.Text = string.Join(Environment.NewLine, TeamSettings?.ExternalInvitees ?? new List<string>());
                
                IncomingTasks.Clear();
                DiscussionPoints.Clear();
                NewTasks.Clear();
                StatusBar.Text = "All fields cleared";
            }
        }

        private void NewMeeting_Click(object sender, RoutedEventArgs e)
        {
            // Keep facilitator and attendees, convert new tasks to incoming
            var newIncoming = NewTasks.Select(task => new IncomingTask
            {
                Who = task.Who,
                What = task.What,
                When = task.When,
                Status = TeamSettings?.DefaultTaskStatus ?? "In Progress",
                Notes = $"From meeting {dpMeetingDate.SelectedDate?.ToString("MM/dd/yyyy")}"
            }).ToList();

            IncomingTasks.Clear();
            foreach (var task in newIncoming)
            {
                IncomingTasks.Add(task);
            }

            DiscussionPoints.Clear();
            NewTasks.Clear();
            dpMeetingDate.SelectedDate = DateTime.Today;
            SetDefaultMeetingTimes();
            
            StatusBar.Text = "New meeting started with carried-over tasks";
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to exit?", "Exit Application", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }

        private void txtNewDiscussion_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddDiscussionPoint_Click(sender, e);
                e.Handled = true;
            }
        }
    }

    // Updated Meeting model with new fields
    public class Meeting
    {
        public string MeetingDate { get; set; } = string.Empty;
        public string Facilitator { get; set; } = string.Empty;
        public string? StartTime { get; set; }
        public string? EndTime { get; set; }
        public string? ProjectName { get; set; }
        public List<string> Attendees { get; set; } = new List<string>();
        public List<IncomingTask> IncomingTasks { get; set; } = new List<IncomingTask>();
        public List<string> DiscussionPoints { get; set; } = new List<string>();
        public List<NewTask> NewTasks { get; set; } = new List<NewTask>();
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class IncomingTask : INotifyPropertyChanged
    {
        private string _who = string.Empty;
        private string _what = string.Empty;
        private string _when = string.Empty;
        private string _status = string.Empty;
        private string _notes = string.Empty;

        public string Who 
        { 
            get => _who; 
            set { _who = value; OnPropertyChanged(); } 
        }
        
        public string What 
        { 
            get => _what; 
            set { _what = value; OnPropertyChanged(); } 
        }
        
        public string When 
        { 
            get => _when; 
            set { _when = value; OnPropertyChanged(); } 
        }
        
        public string Status 
        { 
            get => _status; 
            set { _status = value; OnPropertyChanged(); } 
        }
        
        public string Notes 
        { 
            get => _notes; 
            set { _notes = value; OnPropertyChanged(); } 
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class NewTask : INotifyPropertyChanged
    {
        private string _who = string.Empty;
        private string _what = string.Empty;
        private string _when = string.Empty;
        private string _dependencies = string.Empty;
        private string _notes = string.Empty;

        public string Who 
        { 
            get => _who; 
            set { _who = value; OnPropertyChanged(); } 
        }
        
        public string What 
        { 
            get => _what; 
            set { _what = value; OnPropertyChanged(); } 
        }
        
        public string When 
        { 
            get => _when; 
            set { _when = value; OnPropertyChanged(); } 
        }
        
        public string Dependencies 
        { 
            get => _dependencies; 
            set { _dependencies = value; OnPropertyChanged(); } 
        }
        
        public string Notes 
        { 
            get => _notes; 
            set { _notes = value; OnPropertyChanged(); } 
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}