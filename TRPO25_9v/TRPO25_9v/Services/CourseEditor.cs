using System.Collections.ObjectModel;
using TRPO25_9v.Models;

namespace TRPO25_9v.Services
{
    public sealed class CourseEditor : ICourseEditor
    {
        public const int MaxTitleLength = 120;
        public const int MinDuration = 1;
        public const int MaxDuration = 10000;

        private readonly ObservableCollection<CourseSection> _courses;
        private readonly ReadOnlyObservableCollection<CourseSection> _coursesView;
        private readonly CourseJsonStorage _storage;
        private CourseSection _root;

        public CourseEditor(CourseSection root, CourseJsonStorage storage)
            : this(new CourseSection[] { root }, storage)
        {
        }

        public CourseEditor(IEnumerable<CourseSection> courses, CourseJsonStorage storage)
        {
            if (courses == null)
                throw new ArgumentNullException(nameof(courses));

            if (storage == null)
                throw new ArgumentNullException(nameof(storage));

            var courseList = new List<CourseSection>();

            foreach (CourseSection course in courses)
            {
                if (course == null)
                    throw new ArgumentException("Список курсов содержит пустой элемент.", nameof(courses));

                courseList.Add(course);
            }

            if (courseList.Count == 0)
                throw new ArgumentException("Список курсов не может быть пустым.", nameof(courses));

            _courses = new ObservableCollection<CourseSection>(courseList);
            _coursesView = new ReadOnlyObservableCollection<CourseSection>(_courses);
            _storage = storage;
            _root = _courses[0];
        }

        public CourseSection Root => _root;

        public ReadOnlyObservableCollection<CourseSection> Courses => _coursesView;

        public void EnsureWritable()
        {
        }

        public void SelectCourse(CourseSection course)
        {
            if (course == null || !_courses.Contains(course))
                throw new CourseValidationException("Курс не найден в списке. Обновите список курсов.");

            _root = course;
        }

        public CourseSection AddCourse(string title)
        {
            string cleanTitle = ValidateCourseTitle(title, null);

            var course = new CourseSection(cleanTitle);
            CourseSection previousRoot = _root;

            _courses.Add(course);
            _root = course;

            try
            {
                _storage.Save(_courses);
            }
            catch
            {
                _courses.Remove(course);
                _root = previousRoot;
                throw;
            }

            return course;
        }

        public void RenameCourse(CourseSection course, string title)
        {
            if (course == null || !_courses.Contains(course))
                throw new CourseValidationException("Курс не найден в списке. Обновите список курсов.");

            string cleanTitle = ValidateCourseTitle(title, course);

            string previousTitle = course.Title;
            course.Title = cleanTitle;

            try
            {
                _storage.Save(_courses);
            }
            catch
            {
                course.Title = previousTitle;
                throw;
            }
        }

        public void DeleteCourse(CourseSection course)
        {
            if (course == null || !_courses.Contains(course))
                throw new CourseValidationException("Курс не найден в списке. Обновите список курсов.");

            if (_courses.Count <= 1)
            {
                throw new CourseValidationException(
                    "Нельзя удалить единственный курс — в списке должен остаться хотя бы один курс.");
            }

            int index = _courses.IndexOf(course);
            CourseSection previousRoot = _root;

            _courses.RemoveAt(index);

            if (ReferenceEquals(_root, course))
                _root = _courses[Math.Min(index, _courses.Count - 1)];

            try
            {
                _storage.Save(_courses);
            }
            catch
            {
                _courses.Insert(index, course);
                _root = previousRoot;
                throw;
            }
        }

        public CourseSection? FindParent(ICourseItem item)
        {
            if (item == null || ReferenceEquals(item, _root))
                return null;

            return FindParent(_root, item);
        }

        public CourseSection AddSection(CourseSection? parent, string title)
        {
            if (parent == null)
                parent = _root;

            if (!IsSectionInCourse(parent))
                throw new CourseValidationException("Раздел, в который добавляется элемент, не найден в курсе.");

            string cleanTitle = ValidateTitle(title);

            var section = new CourseSection(cleanTitle);
            parent.AddChild(section);

            try
            {
                _storage.Save(_courses);
            }
            catch
            {
                parent.RemoveChild(section);
                throw;
            }

            return section;
        }

        public CourseMaterial AddMaterial(CourseSection? parent, string title, int duration)
        {
            if (parent == null)
                parent = _root;

            if (!IsSectionInCourse(parent))
                throw new CourseValidationException("Раздел, в который добавляется элемент, не найден в курсе.");

            string cleanTitle = ValidateTitle(title);
            int cleanDuration = ValidateDuration(duration);

            var material = new CourseMaterial(cleanTitle, cleanDuration);
            parent.AddChild(material);

            try
            {
                _storage.Save(_courses);
            }
            catch
            {
                parent.RemoveChild(material);
                throw;
            }

            return material;
        }

        public void UpdateItem(ICourseItem item, string title, int? duration)
        {
            if (item == null)
                throw new CourseValidationException("Выберите элемент курса.");

            if (ReferenceEquals(item, _root))
                throw new CourseValidationException("Корневой раздел курса нельзя изменить или удалить.");

            if (FindParent(_root, item) == null)
                throw new CourseValidationException("Элемент не найден в структуре курса. Обновите дерево.");

            string cleanTitle = ValidateTitle(title);

            CourseMaterial? material = item as CourseMaterial;

            if (material != null)
            {
                int cleanDuration = ValidateDuration(duration);
                string oldTitle = material.Title;
                int oldDuration = material.Duration;

                material.Title = cleanTitle;
                material.Duration = cleanDuration;

                try
                {
                    _storage.Save(_courses);
                }
                catch
                {
                    material.Title = oldTitle;
                    material.Duration = oldDuration;
                    throw;
                }

                return;
            }

            string previousTitle = item.Title;
            item.Title = cleanTitle;

            try
            {
                _storage.Save(_courses);
            }
            catch
            {
                item.Title = previousTitle;
                throw;
            }
        }

        public void DeleteItem(ICourseItem item)
        {
            if (item == null)
                throw new CourseValidationException("Выберите элемент курса.");

            if (ReferenceEquals(item, _root))
                throw new CourseValidationException("Корневой раздел курса нельзя изменить или удалить.");

            CourseSection? parent = FindParent(_root, item);

            if (parent == null)
                throw new CourseValidationException("Элемент не найден в структуре курса. Обновите дерево.");

            int index = parent.Children.IndexOf(item);

            if (index < 0)
                throw new CourseValidationException("Элемент не найден в структуре курса.");

            parent.RemoveChild(item);

            try
            {
                _storage.Save(_courses);
            }
            catch
            {
                parent.InsertChild(index, item);
                throw;
            }
        }

        public void ResetCourse()
        {
            var snapshot = new List<ICourseItem>(_root.Children);
            _root.ClearChildren();

            try
            {
                _storage.Save(_courses);
            }
            catch
            {
                foreach (ICourseItem child in snapshot)
                    _root.AddChild(child);

                throw;
            }
        }

        public string ValidateCourseTitle(string? title, CourseSection? exceptCourse)
        {
            string cleanTitle = ValidateTitle(title);

            if (exceptCourse != null && !_courses.Contains(exceptCourse))
                throw new CourseValidationException("Курс не найден в списке. Обновите список курсов.");

            foreach (CourseSection course in _courses)
            {
                if (ReferenceEquals(course, exceptCourse))
                    continue;

                if (string.Equals(course.Title, cleanTitle, StringComparison.CurrentCultureIgnoreCase))
                {
                    throw new CourseValidationException(
                        $"Курс с названием «{cleanTitle}» уже существует. Укажите другое название.");
                }
            }

            return cleanTitle;
        }

        public static string ValidateTitle(string? title)
        {
            if (title == null)
                throw new CourseValidationException("Введите название — оно не может быть пустым.");

            string cleanTitle = title.Trim();

            if (cleanTitle.Length == 0)
                throw new CourseValidationException("Введите название — оно не может быть пустым.");

            if (cleanTitle.Length > MaxTitleLength)
                throw new CourseValidationException($"Название не должно быть длиннее {MaxTitleLength} символов.");

            return cleanTitle;
        }

        public static int ValidateDuration(int? duration)
        {
            if (duration == null)
                throw new CourseValidationException("Укажите длительность материала в минутах.");

            int value = duration.Value;

            if (value < MinDuration || value > MaxDuration)
                throw new CourseValidationException(
                    $"Длительность должна быть целым числом от {MinDuration} до {MaxDuration} минут.");

            return value;
        }

        private bool IsSectionInCourse(CourseSection section)
        {
            if (ReferenceEquals(section, _root))
                return true;

            if (FindParent(_root, section) != null)
                return true;

            return false;
        }

        private static CourseSection? FindParent(CourseSection parent, ICourseItem item)
        {
            foreach (ICourseItem child in parent.Children)
            {
                if (ReferenceEquals(child, item))
                    return parent;

                CourseSection? section = child as CourseSection;

                if (section != null)
                {
                    CourseSection? found = FindParent(section, item);

                    if (found != null)
                        return found;
                }
            }

            return null;
        }
    }
}
