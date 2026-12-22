using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace TRPO25_9v.Models
{
    public class CourseSection : ICourseItem
    {
        private string _title = string.Empty;
        private bool _isExpanded = true;
        private bool _isSelected;

        public CourseSection()
        {
        }

        public CourseSection(string title)
        {
            _title = title;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<ICourseItem> Children { get; } = new ObservableCollection<ICourseItem>();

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

        public int Duration => Children.Sum(item => item.Duration);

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

        public void AddChild(ICourseItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            Children.Add(item);
            item.PropertyChanged += Child_PropertyChanged;
            OnPropertyChanged(nameof(Duration));
        }

        public void InsertChild(int index, ICourseItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            Children.Insert(index, item);
            item.PropertyChanged += Child_PropertyChanged;
            OnPropertyChanged(nameof(Duration));
        }

        public bool RemoveChild(ICourseItem item)
        {
            if (item == null)
                return false;

            if (!Children.Remove(item))
                return false;

            item.PropertyChanged -= Child_PropertyChanged;
            OnPropertyChanged(nameof(Duration));
            return true;
        }

        public void ClearChildren()
        {
            while (Children.Count > 0)
                RemoveChild(Children[^1]);
        }

        private void Child_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ICourseItem.Duration))
                OnPropertyChanged(nameof(Duration));
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
