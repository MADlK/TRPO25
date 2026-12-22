using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TRPO25_9v.Models
{
    public class CourseMaterial : ICourseItem
    {
        private string _title = string.Empty;
        private int _duration;
        private bool _isExpanded;
        private bool _isSelected;

        public CourseMaterial()
        {
        }

        public CourseMaterial(string title, int duration)
        {
            _title = title;
            _duration = duration;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public IEnumerable<ICourseItem>? Children => null;

        public string Title
        {
            get => _title;
            set
            {
                string newValue = value ?? string.Empty;

                if (_title == newValue)
                    return;

                _title = newValue;
                OnPropertyChanged();
            }
        }

        public int Duration
        {
            get => _duration;
            set
            {
                if (_duration == value)
                    return;

                _duration = value;
                OnPropertyChanged();
            }
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded == value)
                    return;

                _isExpanded = value;
                OnPropertyChanged();
            }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value)
                    return;

                _isSelected = value;
                OnPropertyChanged();
            }
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
