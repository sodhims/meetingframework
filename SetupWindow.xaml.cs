using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MeetingFramework
{
    public partial class SetupWindow : Window
    {
        private ObservableCollection<TeamMember> TeamMembers { get; set; }
        private ObservableCollection<SelectableItem<TeamMember>> SelectableMembers { get; set; }
        private TeamSettings Settings { get; set; }
        private readonly string SettingsFile = "TeamSettings.json";
        private readonly JsonSerializerOptions JsonOptions;

        public SetupWindow()
        {
            InitializeComponent();
            
            JsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            TeamMembers = new ObservableCollection<TeamMember>();
            SelectableMembers = new ObservableCollection<SelectableItem<TeamMember>>();
            
            LoadSettings();
            SetupBindings();
        }

        private void SetupBindings()
        {
            lstMembers.ItemsSource = TeamMembers;
            lstMembers.DisplayMemberPath = "Name";
            
            cmbDefaultFacilitator.ItemsSource = TeamMembers;
            lstRegularInvitees.ItemsSource = SelectableMembers;
        }

        private void LoadSettings()
        {
            if (File.Exists(SettingsFile))
            {
                try
                {
                    var json = File.ReadAllText(SettingsFile);
                    Settings = JsonSerializer.Deserialize<TeamSettings>(json, JsonOptions) ?? new TeamSettings();
                    
                    // Populate UI from settings
                    txtProjectName.Text = Settings.ProjectName;
                    
                    TeamMembers.Clear();
                    foreach (var member in Settings.TeamMembers)
                    {
                        TeamMembers.Add(member);
                    }
                    
                    UpdateSelectableMembers();
                    
                    // Set default facilitator
                    if (!string.IsNullOrEmpty(Settings.DefaultFacilitator))
                    {
                        cmbDefaultFacilitator.SelectedItem = TeamMembers.FirstOrDefault(m => m.Name == Settings.DefaultFacilitator);
                    }
                    
                    // Meeting settings
                    txtDefaultStartTime.Text = Settings.DefaultStartTime;
                    txtDefaultDuration.Text = Settings.DefaultDuration.ToString();
                    chkAutoEndTime.IsChecked = Settings.AutoCalculateEndTime;
                    chkAutoTimestamp.IsChecked = Settings.AutoTimestamp;
                    
                    // External invitees
                    txtExternalInvitees.Text = string.Join(Environment.NewLine, Settings.ExternalInvitees);
                    
                    // Task settings
                    chkRestrictTaskAssignment.IsChecked = Settings.RestrictTaskAssignment;
                    chkAutoMigrateTasks.IsChecked = Settings.AutoMigrateTasks;
                    cmbDefaultTaskStatus.Text = Settings.DefaultTaskStatus;
                    
                    // Set regular invitees
                    foreach (var invitee in Settings.RegularInvitees)
                    {
                        var item = SelectableMembers.FirstOrDefault(m => m.Item.Name == invitee);
                        if (item != null)
                        {
                            item.IsSelected = true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading settings: {ex.Message}", "Error", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    Settings = new TeamSettings();
                }
            }
            else
            {
                Settings = new TeamSettings();
                // Add some default team members
                TeamMembers.Add(new TeamMember { Name = "John Doe", Email = "john@example.com", Role = "Developer" });
                TeamMembers.Add(new TeamMember { Name = "Jane Smith", Email = "jane@example.com", Role = "Designer" });
                TeamMembers.Add(new TeamMember { Name = "Bob Johnson", Email = "bob@example.com", Role = "Project Manager" });
                UpdateSelectableMembers();
            }
        }

        private void UpdateSelectableMembers()
        {
            SelectableMembers.Clear();
            foreach (var member in TeamMembers)
            {
                SelectableMembers.Add(new SelectableItem<TeamMember> { Item = member, IsSelected = false });
            }
        }

        private void btnAddMember_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new TeamMemberDialog();
            if (dialog.ShowDialog() == true && dialog.TeamMember != null)
            {
                TeamMembers.Add(dialog.TeamMember);
                UpdateSelectableMembers();
            }
        }

        private void btnEditMember_Click(object sender, RoutedEventArgs e)
        {
            if (lstMembers.SelectedItem is TeamMember member)
            {
                var dialog = new TeamMemberDialog(member);
                if (dialog.ShowDialog() == true && dialog.TeamMember != null)
                {
                    var index = TeamMembers.IndexOf(member);
                    TeamMembers[index] = dialog.TeamMember;
                    UpdateSelectableMembers();
                }
            }
        }

        private void btnRemoveMember_Click(object sender, RoutedEventArgs e)
        {
            if (lstMembers.SelectedItem is TeamMember member)
            {
                var result = MessageBox.Show($"Remove {member.Name} from the team?", "Confirm Remove", 
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                    
                if (result == MessageBoxResult.Yes)
                {
                    TeamMembers.Remove(member);
                    UpdateSelectableMembers();
                }
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            // Validate
            if (string.IsNullOrWhiteSpace(txtProjectName.Text))
            {
                MessageBox.Show("Please enter a project team name.", "Validation Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (TeamMembers.Count == 0)
            {
                MessageBox.Show("Please add at least one team member.", "Validation Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Save settings
            Settings.ProjectName = txtProjectName.Text.Trim();
            Settings.TeamMembers = TeamMembers.ToList();
            Settings.DefaultFacilitator = (cmbDefaultFacilitator.SelectedItem as TeamMember)?.Name ?? "";
            Settings.DefaultStartTime = txtDefaultStartTime.Text;
            
            if (int.TryParse(txtDefaultDuration.Text, out int duration))
            {
                Settings.DefaultDuration = duration;
            }
            
            Settings.AutoCalculateEndTime = chkAutoEndTime.IsChecked ?? true;
            Settings.AutoTimestamp = chkAutoTimestamp.IsChecked ?? true;
            
            // Get selected regular invitees
            Settings.RegularInvitees = SelectableMembers
                .Where(m => m.IsSelected)
                .Select(m => m.Item.Name)
                .ToList();
            
            // Parse external invitees
            var externalText = txtExternalInvitees.Text;
            Settings.ExternalInvitees = externalText
                .Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();
            
            Settings.RestrictTaskAssignment = chkRestrictTaskAssignment.IsChecked ?? false;
            Settings.AutoMigrateTasks = chkAutoMigrateTasks.IsChecked ?? true;
            Settings.DefaultTaskStatus = cmbDefaultTaskStatus.Text;
            
            // Save to file
            try
            {
                var json = JsonSerializer.Serialize(Settings, JsonOptions);
                File.WriteAllText(SettingsFile, json);
                
                MessageBox.Show("Settings saved successfully!", "Success", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                    
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving settings: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }
    }
}