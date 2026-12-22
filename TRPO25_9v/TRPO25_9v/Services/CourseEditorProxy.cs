using System.Collections.ObjectModel;
using TRPO25_9v.Models;

namespace TRPO25_9v.Services
{
    public sealed class CourseEditorProxy : ICourseEditor
    {
        private readonly ICourseEditor _editor;

        public CourseEditorProxy(ICourseEditor editor)
        {
            if (editor == null)
                throw new ArgumentNullException(nameof(editor));

            _editor = editor;
        }

        public bool IsReadOnly { get; set; }

        public CourseSection Root => _editor.Root;

        public ReadOnlyObservableCollection<CourseSection> Courses => _editor.Courses;

        public void EnsureWritable()
        {
            if (IsReadOnly)
            {
                throw new CourseReadOnlyException(
                    "Включён режим «Только просмотр»: изменения запрещены. " +
                    "Снимите флажок «Только просмотр», чтобы редактировать курс.");
            }
        }

        public void SelectCourse(CourseSection course)
        {
            _editor.SelectCourse(course);
        }

        public CourseSection AddCourse(string title)
        {
            EnsureWritable();
            return _editor.AddCourse(title);
        }

        public void RenameCourse(CourseSection course, string title)
        {
            EnsureWritable();
            _editor.RenameCourse(course, title);
        }

        public void DeleteCourse(CourseSection course)
        {
            EnsureWritable();
            _editor.DeleteCourse(course);
        }

        public string ValidateCourseTitle(string? title, CourseSection? exceptCourse)
        {
            return _editor.ValidateCourseTitle(title, exceptCourse);
        }

        public CourseSection? FindParent(ICourseItem item)
        {
            return _editor.FindParent(item);
        }

        public CourseSection AddSection(CourseSection? parent, string title)
        {
            EnsureWritable();
            return _editor.AddSection(parent, title);
        }

        public CourseMaterial AddMaterial(CourseSection? parent, string title, int duration)
        {
            EnsureWritable();
            return _editor.AddMaterial(parent, title, duration);
        }

        public void UpdateItem(ICourseItem item, string title, int? duration)
        {
            EnsureWritable();
            _editor.UpdateItem(item, title, duration);
        }

        public void DeleteItem(ICourseItem item)
        {
            EnsureWritable();
            _editor.DeleteItem(item);
        }

        public void ResetCourse()
        {
            EnsureWritable();
            _editor.ResetCourse();
        }
    }
}
