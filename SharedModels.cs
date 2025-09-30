using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MeetingFramework
{
    // Team-related models
    public class TeamSettings
    {
        public string ProjectName { get; set; } = "ISE401 Capstone Team";
        public List<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();
        public string DefaultFacilitator { get; set; } = "";
        public string DefaultStartTime { get; set; } = "09:00 AM";
        public int DefaultDuration { get; set; } = 60;
        public bool AutoCalculateEndTime { get; set; } = true;
        public bool AutoTimestamp { get; set; } = true;
        public List<string> RegularInvitees { get; set; } = new List<string>();
        public List<string> ExternalInvitees { get; set; } = new List<string>();
        public bool RestrictTaskAssignment { get; set; } = false;
        public bool AutoMigrateTasks { get; set; } = true;
        public string DefaultTaskStatus { get; set; } = "In Progress";
    }

    public class TeamMember : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private string _email = string.Empty;
        private string _role = string.Empty;

        public string Name 
        { 
            get => _name; 
            set { _name = value; OnPropertyChanged(); } 
        }
        
        public string Email 
        { 
            get => _email; 
            set { _email = value; OnPropertyChanged(); } 
        }
        
        public string Role 
        { 
            get => _role; 
            set { _role = value; OnPropertyChanged(); } 
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class SelectableItem<T> : INotifyPropertyChanged
    {
        private bool _isSelected;
        private T? _item;

        public T? Item 
        { 
            get => _item; 
            set { _item = value; OnPropertyChanged(); } 
        }
        
        public bool IsSelected 
        { 
            get => _isSelected; 
            set { _isSelected = value; OnPropertyChanged(); } 
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}