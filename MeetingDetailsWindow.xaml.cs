using System.Windows;

namespace MeetingFramework
{
    public partial class MeetingDetailsWindow : Window
    {
        public MeetingDetailsWindow(Meeting meeting)
        {
            InitializeComponent();
            DisplayMeetingDetails(meeting);
        }

        private void DisplayMeetingDetails(Meeting meeting)
        {
            var details = "MEETING DETAILS - " + meeting.MeetingDate + "\n";
            details += "================================================\n\n";
            details += "Facilitator: " + meeting.Facilitator + "\n";
            details += "Attendees: " + string.Join(", ", meeting.Attendees) + "\n";
            details += "Created: " + meeting.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") + "\n\n";

            details += "1. INCOMING TASKS REVIEW\n";
            details += "------------------------\n";
            if (meeting.IncomingTasks.Count == 0)
            {
                details += "(No incoming tasks)\n";
            }
            else
            {
                foreach (var task in meeting.IncomingTasks)
                {
                    details += "• " + task.Who + ": " + task.What + "\n";
                    details += "  Due: " + task.When + " | Status: " + task.Status + "\n";
                    if (!string.IsNullOrWhiteSpace(task.Notes))
                        details += "  Notes: " + task.Notes + "\n";
                    details += "\n";
                }
            }

            details += "\n2. DISCUSSION & DECISIONS\n";
            details += "------------------------\n";
            if (meeting.DiscussionPoints.Count == 0)
            {
                details += "(No discussion points)\n";
            }
            else
            {
                foreach (var point in meeting.DiscussionPoints)
                {
                    details += "• " + point + "\n";
                }
            }

            details += "\n\n3. NEW/UPDATED TASK ASSIGNMENTS\n";
            details += "-------------------------------\n";
            if (meeting.NewTasks.Count == 0)
            {
                details += "(No new tasks assigned)\n";
            }
            else
            {
                foreach (var task in meeting.NewTasks)
                {
                    details += "• " + task.Who + ": " + task.What + "\n";
                    details += "  Due: " + task.When + "\n";
                    if (!string.IsNullOrWhiteSpace(task.Dependencies))
                        details += "  Dependencies: " + task.Dependencies + "\n";
                    if (!string.IsNullOrWhiteSpace(task.Notes))
                        details += "  Notes: " + task.Notes + "\n";
                    details += "\n";
                }
            }

            txtDetails.Text = details;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}