using System.ComponentModel;

namespace TRPO25_9v.Models
{
    public interface ICourseItem : INotifyPropertyChanged
    {
        string Title { get; set; }

        int Duration { get; }

        bool IsExpanded { get; set; }

        bool IsSelected { get; set; }
    }
}
