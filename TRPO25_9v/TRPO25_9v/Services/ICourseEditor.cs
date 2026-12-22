using System.Collections.ObjectModel;
using TRPO25_9v.Models;

namespace TRPO25_9v.Services
{
    public interface ICourseEditor
    {
        CourseSection Root { get; }

        ReadOnlyObservableCollection<CourseSection> Courses { get; }

        void EnsureWritable();

        void SelectCourse(CourseSection course);

        CourseSection AddCourse(string title);

        void RenameCourse(CourseSection course, string title);

        void DeleteCourse(CourseSection course);

        string ValidateCourseTitle(string? title, CourseSection? exceptCourse);

        CourseSection? FindParent(ICourseItem item);

        CourseSection AddSection(CourseSection? parent, string title);

        CourseMaterial AddMaterial(CourseSection? parent, string title, int duration);

        void UpdateItem(ICourseItem item, string title, int? duration);

        void DeleteItem(ICourseItem item);

        void ResetCourse();
    }
}
