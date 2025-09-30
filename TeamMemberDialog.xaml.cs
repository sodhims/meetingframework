using System;
using System.Text.RegularExpressions;
using System.Windows;

namespace MeetingFramework
{
    public partial class TeamMemberDialog : Window
    {
        public TeamMember? TeamMember { get; private set; }

        public TeamMemberDialog(TeamMember? member = null)
        {
            InitializeComponent();

            if (member != null)
            {
                // Editing existing member
                Title = "Edit Team Member";
                txtName.Text = member.Name;
                txtEmail.Text = member.Email;
                cmbRole.Text = member.Role;
            }
            else
            {
                Title = "Add Team Member";
            }

            txtName.Focus();
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            // Validate
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Please enter a name.", "Validation Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                // Simple email validation
                var emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
                if (!Regex.IsMatch(txtEmail.Text, emailPattern))
                {
                    MessageBox.Show("Please enter a valid email address.", "Validation Error", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            TeamMember = new TeamMember
            {
                Name = txtName.Text.Trim(),
                Email = txtEmail.Text.Trim(),
                Role = cmbRole.Text.Trim()
            };

            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}