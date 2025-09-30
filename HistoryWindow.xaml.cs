// HistoryWindow.xaml.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace MeetingFramework
{
    public partial class HistoryWindow : Window
    {
        private readonly string DataDirectory = "MeetingData";
        private readonly JsonSerializerOptions JsonOptions;
        private List<(string FileName, Meeting Meeting)> Meetings = new();

        public HistoryWindow()
        {
            InitializeComponent();

            JsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            LoadMeetingHistory();
        }

        private void LoadMeetingHistory()
        {
            Meetings = LoadAllMeetings();
            dgMeetings.ItemsSource = Meetings.Select(m => new MeetingViewModel
            {
                Date = m.Meeting.MeetingDate,
                Facilitator = m.Meeting.Facilitator,
                AttendeeCount = m.Meeting.Attendees.Count,
                IncomingTaskCount = m.Meeting.IncomingTasks.Count,
                NewTaskCount = m.Meeting.NewTasks.Count,
                FileName = m.FileName,
                CreatedAt = m.Meeting.CreatedAt
            }).ToList();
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

        private void btnView_Click(object sender, RoutedEventArgs e)
        {
            if (dgMeetings.SelectedItem is MeetingViewModel selected)
            {
                var meeting = Meetings.FirstOrDefault(m => m.FileName == selected.FileName).Meeting;
                if (meeting != null)
                {
                    var detailsWindow = new MeetingDetailsWindow(meeting);
                    detailsWindow.ShowDialog();
                }
            }
        }

        private void btnLoad_Click(object sender, RoutedEventArgs e)
        {
            if (dgMeetings.SelectedItem is MeetingViewModel selected)
            {
                var result = MessageBox.Show("Load this meeting into the main window? Current unsaved changes will be lost.",
                    "Confirm Load", MessageBoxButton.YesNo, MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    // This would load the meeting into the main window
                    // The main window will check for changes when this dialog closes
                    DialogResult = true;
                }
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgMeetings.SelectedItem is MeetingViewModel selected)
            {
                var result = MessageBox.Show($"Delete meeting from {selected.Date}?",
                    "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    var filePath = Path.Combine(DataDirectory, selected.FileName);
                    try
                    {
                        File.Delete(filePath);
                        LoadMeetingHistory();
                        MessageBox.Show("Meeting deleted successfully.", "Success",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error deleting file: {ex.Message}", "Error",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            if (dgMeetings.SelectedItem is MeetingViewModel selected)
            {
                var meeting = Meetings.FirstOrDefault(m => m.FileName == selected.FileName).Meeting;
                if (meeting != null)
                {
                    var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                    {
                        Filter = "Text files (*.txt)|*.txt|JSON files (*.json)|*.json",
                        Title = "Export Meeting",
                        FileName = $"Meeting_{meeting.MeetingDate.Replace("/", "-")}"
                    };

                    if (saveFileDialog.ShowDialog() == true)
                    {
                        try
                        {
                            if (Path.GetExtension(saveFileDialog.FileName).ToLower() == ".txt")
                            {
                                ExportAsText(meeting, saveFileDialog.FileName);
                            }
                            else
                            {
                                var json = JsonSerializer.Serialize(meeting, JsonOptions);
                                File.WriteAllText(saveFileDialog.FileName, json);
                            }
                            
                            MessageBox.Show("Meeting exported successfully.", "Success",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error exporting: {ex.Message}", "Error",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        private void ExportAsText(Meeting meeting, string filePath)
        {
            using (var writer = new StreamWriter(filePath))
            {
                writer.WriteLine("================================================");
                writer.WriteLine("     ISE401 - CAPSTONE MEETING REPORT");
                writer.WriteLine("================================================");
                writer.WriteLine();
                writer.WriteLine($"Meeting Date: {meeting.MeetingDate}");
                writer.WriteLine($"Facilitator: {meeting.Facilitator}");
                writer.WriteLine($"Attendees: {string.Join(", ", meeting.Attendees)}");
                writer.WriteLine();

                writer.WriteLine("1. INCOMING TASKS REVIEW");
                writer.WriteLine("------------------------");
                foreach (var task in meeting.IncomingTasks)
                {
                    writer.WriteLine($"Who: {task.Who}");
                    writer.WriteLine($"What: {task.What}");
                    writer.WriteLine($"When: {task.When}");
                    writer.WriteLine($"Status: {task.Status}");
                    writer.WriteLine($"Notes: {task.Notes}");
                    writer.WriteLine();
                }

                writer.WriteLine("2. DISCUSSION & DECISIONS");
                writer.WriteLine("------------------------");
                foreach (var point in meeting.DiscussionPoints)
                {
                    writer.WriteLine($"• {point}");
                }
                writer.WriteLine();

                writer.WriteLine("3. NEW/UPDATED TASK ASSIGNMENTS");
                writer.WriteLine("-------------------------------");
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
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void dgMeetings_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            btnView_Click(sender, e);
        }
    }

    public class MeetingViewModel
    {
        public string Date { get; set; } = string.Empty;
        public string Facilitator { get; set; } = string.Empty;
        public int AttendeeCount { get; set; }
        public int IncomingTaskCount { get; set; }
        public int NewTaskCount { get; set; }
        public string FileName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}