using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Threading;
using TRPO25_9v.Models;
using TRPO25_9v.Pages;
using TRPO25_9v.Services;

namespace TRPO25_9v
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private static readonly string DataFilePath =
            Path.Combine(AppContext.BaseDirectory, "данные", "course.json");

        private readonly CourseJsonStorage _storage;
        private readonly CourseEditorProxy _editor;
        private string? _startupError;
        private ICourseItem? _selectedItem;
        private bool _syncingCourseSelection;
        private EditorMode _editorMode = EditorMode.None;
        private CourseSection? _editorCourse;
        private CourseSection? _editorParent;
        private ICourseItem? _editorItem;
        private EditorPage? _editorPage;

        private enum EditorMode
        {
            None,
            AddCourse,
            RenameCourse,
            AddSection,
            AddMaterial,
            EditItem
        }

        public MainWindow()
        {
            InitializeComponent();

            _storage = new CourseJsonStorage(DataFilePath);
            List<CourseSection> courses;
            string? startupError = null;

            try
            {
                if (File.Exists(DataFilePath))
                {
                    courses = _storage.Load();
                }
                else
                {
                    courses = SampleCourseFactory.CreateCourses();
                    _storage.Save(courses);
                }
            }
            catch (CourseStorageException ex)
            {
                courses = new List<CourseSection> { new CourseSection("Учебный курс") };
                startupError = ex.Message +
                    "\n\nСоздан пустой курс. При первом изменении файл данных будет перезаписан.";
            }

            _editor = new CourseEditorProxy(new CourseEditor(courses, _storage));
            _startupError = startupError;

            DataContext = this;
            SelectCourseInComboBox(_editor.Root);

            ReadOnlyCheckBox.Checked += ReadOnly_Changed;
            ReadOnlyCheckBox.Unchecked += ReadOnly_Changed;
            Loaded += MainWindow_Loaded;

            UpdateDetails();
            UpdateButtons();
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public CourseSection Root => _editor.Root;

        public ReadOnlyObservableCollection<CourseSection> Courses => _editor.Courses;

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_startupError))
                return;

            string message = _startupError;
            _startupError = null;

            MessageBox.Show(this, message, "Загрузка курса",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void CourseComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncingCourseSelection)
                return;

            CourseSection? course = CourseComboBox.SelectedItem as CourseSection;

            if (course != null && !ReferenceEquals(course, _editor.Root))
            {
                _editor.SelectCourse(course);
                OnCourseChanged();
            }
        }

        private void AddCourse_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWritable())
                return;

            _editorCourse = null;
            OpenEditor(
                EditorMode.AddCourse,
                "Новый курс",
                "Новый пустой курс будет добавлен в список и открыт для редактирования.",
                string.Empty,
                showDuration: false,
                initialDuration: 0);
        }

        private void RenameCourse_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWritable())
                return;

            CourseSection course = _editor.Root;
            _editorCourse = course;
            OpenEditor(
                EditorMode.RenameCourse,
                "Переименование курса",
                null,
                course.Title,
                showDuration: false,
                initialDuration: 0);
        }

        private void DeleteCourse_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWritable())
                return;

            CourseSection course = _editor.Root;

            if (_editor.Courses.Count <= 1)
            {
                MessageBox.Show(
                    this,
                    "Нельзя удалить единственный курс — в списке должен остаться хотя бы один курс.",
                    "Удаление курса",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            int itemCount = CountAll(course);
            string question = itemCount == 0
                ? $"Удалить курс «{course.Title}»?"
                : $"Удалить курс «{course.Title}» вместе со всеми разделами и материалами ({itemCount} элем.)?";

            MessageBoxResult answer = MessageBox.Show(
                this, question, "Удаление курса", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                _editor.DeleteCourse(course);
                SelectCourseInComboBox(_editor.Root);
                OnCourseChanged();
            }
            catch (Exception ex)
            {
                if (!IsEditorError(ex))
                    throw;

                HandleEditorError(ex);
            }
        }

        private string? ValidateCourseTitle(string title, CourseSection? exceptCourse)
        {
            try
            {
                _editor.ValidateCourseTitle(title, exceptCourse);
                return null;
            }
            catch (CourseValidationException ex)
            {
                return ex.Message;
            }
        }

        private void SelectCourseInComboBox(CourseSection course)
        {
            _syncingCourseSelection = true;

            try
            {
                CourseComboBox.SelectedItem = course;
            }
            finally
            {
                _syncingCourseSelection = false;
            }
        }

        private void OnCourseChanged()
        {
            ResetEditorState();

            if (_selectedItem != null)
            {
                _selectedItem.IsSelected = false;
                _selectedItem = null;
            }

            OnPropertyChanged(nameof(Root));
            UpdateDetails();
            UpdateButtons();
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void AddSection_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWritable())
                return;

            CourseSection parent = GetTargetParent();
            string hint = ReferenceEquals(parent, Root)
                ? "Раздел будет добавлен в корень курса."
                : $"Раздел будет добавлен внутрь «{parent.Title}».";

            _editorParent = parent;
            OpenEditor(
                EditorMode.AddSection,
                "Новый раздел",
                hint,
                string.Empty,
                showDuration: false,
                initialDuration: 0);
        }

        private void AddMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWritable())
                return;

            CourseSection parent = GetTargetParent();
            string hint = ReferenceEquals(parent, Root)
                ? "Материал будет добавлен в корень курса."
                : $"Материал будет добавлен внутрь «{parent.Title}».";

            _editorParent = parent;
            OpenEditor(
                EditorMode.AddMaterial,
                "Новый материал",
                hint,
                string.Empty,
                showDuration: true,
                initialDuration: 30);
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWritable())
                return;

            if (_selectedItem == null)
            {
                MessageBox.Show(this, "Выберите раздел или материал в дереве курса.",
                    "Редактирование", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            CourseMaterial? material = _selectedItem as CourseMaterial;
            bool isMaterial = material != null;
            int duration = 0;

            if (material != null)
                duration = material.Duration;

            _editorItem = _selectedItem;
            OpenEditor(
                EditorMode.EditItem,
                isMaterial ? "Редактирование материала" : "Редактирование раздела",
                null,
                _selectedItem.Title,
                showDuration: isMaterial,
                initialDuration: duration);
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWritable())
                return;

            if (_selectedItem == null)
            {
                MessageBox.Show(this, "Выберите раздел или материал в дереве курса.",
                    "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            ICourseItem item = _selectedItem;
            CourseSection? section = item as CourseSection;
            string question;

            if (section != null && section.Children.Count > 0)
            {
                int nestedCount = CountAll(section);
                question = $"Удалить раздел «{section.Title}» вместе со всем содержимым ({nestedCount} элем.)?";
            }
            else
            {
                question = $"Удалить «{item.Title}»?";
            }

            MessageBoxResult answer = MessageBox.Show(
                this, question, "Удаление", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
                return;

            CourseSection? parent = _editor.FindParent(item);

            try
            {
                _editor.DeleteItem(item);
            }
            catch (Exception ex)
            {
                if (!IsEditorError(ex))
                    throw;

                HandleEditorError(ex);
                return;
            }

            SelectItem(parent == null || ReferenceEquals(parent, Root) ? null : parent);
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWritable())
                return;

            if (Root.Children.Count == 0)
            {
                MessageBox.Show(this, "Курс уже пуст — удалять нечего.",
                    "Очистить курс", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                this,
                "Очистить курс? Все разделы и материалы будут удалены, а файл данных — перезаписан.",
                "Очистить курс",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                _editor.ResetCourse();
            }
            catch (Exception ex)
            {
                if (!IsEditorError(ex))
                    throw;

                HandleEditorError(ex);
                return;
            }

            SelectItem(null);
        }

        private void OpenEditor(
            EditorMode mode,
            string header,
            string? hint,
            string initialTitle,
            bool showDuration,
            int initialDuration)
        {
            _editorMode = mode;

            var page = new EditorPage(header, hint, initialTitle, showDuration, initialDuration);
            page.SaveRequested += EditorSaveRequested;
            page.CancelRequested += EditorCancelRequested;
            _editorPage = page;

            NavigateTo(page);
            page.ScrollToTop();

            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (ReferenceEquals(_editorPage, page))
                    page.FocusTitle();
            }));
        }

        private void ResetEditorState()
        {
            _editorMode = EditorMode.None;
            _editorCourse = null;
            _editorParent = null;
            _editorItem = null;

            if (_editorPage != null)
            {
                _editorPage.SaveRequested -= EditorSaveRequested;
                _editorPage.CancelRequested -= EditorCancelRequested;
                _editorPage = null;
            }
        }

        private void EditorCancelRequested(object? sender, EventArgs e)
        {
            ResetEditorState();
            UpdateDetails();
            UpdateButtons();
        }

        private void EditorSaveRequested(object? sender, EventArgs e)
        {
            if (_editorMode == EditorMode.None || _editorPage == null)
                return;

            if (!EnsureWritable())
            {
                ResetEditorState();
                UpdateDetails();
                return;
            }

            EditorPage page = _editorPage;
            page.ClearError();

            string title;

            try
            {
                title = CourseEditor.ValidateTitle(page.TitleText);
            }
            catch (CourseValidationException ex)
            {
                page.ShowError(ex.Message, durationField: false);
                return;
            }

            if (_editorMode == EditorMode.AddCourse || _editorMode == EditorMode.RenameCourse)
            {
                CourseSection? exceptCourse = null;

                if (_editorMode == EditorMode.RenameCourse)
                    exceptCourse = _editorCourse;

                string? titleError = ValidateCourseTitle(title, exceptCourse);

                if (!string.IsNullOrEmpty(titleError))
                {
                    page.ShowError(titleError, durationField: false);
                    return;
                }
            }

            bool needsDuration = _editorMode == EditorMode.AddMaterial ||
                (_editorMode == EditorMode.EditItem && _editorItem is CourseMaterial);
            int duration = 0;

            if (needsDuration)
            {
                string durationText = page.DurationText.Trim();

                if (!int.TryParse(durationText, out duration))
                {
                    page.ShowError("Длительность должна быть целым числом минут, например 45.", durationField: true);
                    return;
                }

                try
                {
                    duration = CourseEditor.ValidateDuration(duration);
                }
                catch (CourseValidationException ex)
                {
                    page.ShowError(ex.Message, durationField: true);
                    return;
                }
            }

            try
            {
                switch (_editorMode)
                {
                    case EditorMode.AddCourse:
                    {
                        CourseSection course = _editor.AddCourse(title);
                        ResetEditorState();
                        SelectCourseInComboBox(course);
                        OnCourseChanged();
                        return;
                    }
                    case EditorMode.RenameCourse:
                    {
                        if (_editorCourse == null)
                            return;

                        _editor.RenameCourse(_editorCourse, title);
                        ResetEditorState();
                        UpdateDetails();
                        UpdateButtons();
                        return;
                    }
                    case EditorMode.AddSection:
                    {
                        CourseSection? parent = _editorParent;
                        if (parent == null)
                            parent = Root;

                        CourseSection section = _editor.AddSection(parent, title);
                        ResetEditorState();
                        SelectItem(section);
                        return;
                    }
                    case EditorMode.AddMaterial:
                    {
                        CourseSection? parent = _editorParent;
                        if (parent == null)
                            parent = Root;

                        CourseMaterial material = _editor.AddMaterial(parent, title, duration);
                        ResetEditorState();
                        SelectItem(material);
                        return;
                    }
                    case EditorMode.EditItem:
                    {
                        if (_editorItem == null)
                            return;

                        ICourseItem item = _editorItem;
                        CourseMaterial? material = item as CourseMaterial;
                        int? itemDuration = null;

                        if (material != null)
                            itemDuration = duration;

                        _editor.UpdateItem(item, title, itemDuration);
                        ResetEditorState();
                        SelectItem(item);
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                if (!IsEditorError(ex))
                    throw;

                HandleEditorError(ex);
            }
        }

        private void ReadOnly_Changed(object sender, RoutedEventArgs e)
        {
            _editor.IsReadOnly = ReadOnlyCheckBox.IsChecked == true;

            if (_editor.IsReadOnly && _editorMode != EditorMode.None)
                ResetEditorState();

            UpdateDetails();
            UpdateButtons();
        }

        private void CourseTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            ResetEditorState();
            _selectedItem = e.NewValue as ICourseItem;
            UpdateDetails();
            UpdateButtons();
        }

        private CourseSection GetTargetParent()
        {
            CourseSection? section = _selectedItem as CourseSection;

            if (section != null)
                return section;

            CourseMaterial? material = _selectedItem as CourseMaterial;

            if (material != null)
            {
                CourseSection? parent = _editor.FindParent(material);

                if (parent != null)
                    return parent;
            }

            return Root;
        }

        private void SelectItem(ICourseItem? item)
        {
            ResetEditorState();

            if (_selectedItem != null && !ReferenceEquals(_selectedItem, item))
                _selectedItem.IsSelected = false;

            _selectedItem = item;

            if (item != null)
            {
                ExpandParents(item);
                item.IsSelected = true;

                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                {
                    TreeViewItem? container = FindContainer(CourseTree, item);

                    if (container != null)
                        container.BringIntoView();
                }));
            }

            UpdateDetails();
            UpdateButtons();
        }

        private void ExpandParents(ICourseItem item)
        {
            CourseSection? parent = _editor.FindParent(item);

            while (parent != null)
            {
                parent.IsExpanded = true;
                parent = _editor.FindParent(parent);
            }
        }

        private void UpdateDetails()
        {
            if (_editorMode != EditorMode.None)
                return;

            if (_selectedItem == null)
            {
                NavigateTo(new EmptyPage());
                return;
            }

            ShowDetailsPage(_selectedItem);
        }

        private void ShowDetailsPage(ICourseItem item)
        {
            string type;
            string durationLabel;
            string duration;
            string extra;

            CourseSection? section = item as CourseSection;

            if (section != null)
            {
                if (ReferenceEquals(section, Root))
                    type = "Курс";
                else
                    type = "Раздел курса";

                durationLabel = "Длительность раздела с подразделами";
                duration = $"{section.Duration} мин";

                int sections = CountSections(section);
                int materials = CountMaterials(section);

                if (sections == 0 && materials == 0)
                    extra = "Раздел пока пуст: добавьте подраздел или материал.";
                else
                    extra = $"Подразделов: {sections}. Материалов: {materials}.";
            }
            else
            {
                CourseMaterial? material = item as CourseMaterial;

                if (material == null)
                    return;

                type = "Учебный материал";
                durationLabel = "Длительность материала";
                duration = $"{material.Duration} мин";

                CourseSection? parent = _editor.FindParent(material);

                if (parent == null)
                    extra = "Учебный материал.";
                else
                    extra = $"Входит в раздел «{parent.Title}».";
            }

            var page = new DetailsPage();
            page.ShowDetails(type, item.Title, durationLabel, duration, extra);
            NavigateTo(page);
        }

        private void NavigateTo(Page page)
        {
            DetailsFrame.Navigate(page);

            while (DetailsFrame.CanGoBack)
                DetailsFrame.RemoveBackEntry();
        }

        private void DetailsFrame_Navigating(object sender, NavigatingCancelEventArgs e)
        {
            if (e.NavigationMode == NavigationMode.Back || e.NavigationMode == NavigationMode.Forward)
                e.Cancel = true;
        }

        private void UpdateButtons()
        {
            ReadOnlyHint.Visibility = _editor.IsReadOnly ? Visibility.Visible : Visibility.Collapsed;
        }

        private bool EnsureWritable()
        {
            try
            {
                _editor.EnsureWritable();
                return true;
            }
            catch (CourseReadOnlyException ex)
            {
                ShowEditorError(ex);
                return false;
            }
        }

        private static bool IsEditorError(Exception ex)
        {
            if (ex is CourseValidationException)
                return true;

            if (ex is CourseReadOnlyException)
                return true;

            if (ex is CourseStorageException)
                return true;

            return false;
        }

        private void HandleEditorError(Exception ex)
        {
            ShowEditorError(ex);
            UpdateDetails();
            UpdateButtons();
        }

        private void ShowEditorError(Exception ex)
        {
            if (ex is CourseReadOnlyException)
            {
                MessageBox.Show(this, ex.Message, "Только просмотр",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (ex is CourseValidationException)
            {
                MessageBox.Show(this, ex.Message, "Проверка данных",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (ex is CourseStorageException)
            {
                MessageBox.Show(this, "Изменение не сохранено.\n" + ex.Message, "Ошибка сохранения",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(this, ex.Message, "Ошибка",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private static int CountAll(CourseSection section)
        {
            int count = 0;

            foreach (ICourseItem child in section.Children)
            {
                count++;

                CourseSection? childSection = child as CourseSection;

                if (childSection != null)
                    count += CountAll(childSection);
            }

            return count;
        }

        private static int CountSections(CourseSection section)
        {
            int count = 0;

            foreach (ICourseItem child in section.Children)
            {
                CourseSection? childSection = child as CourseSection;

                if (childSection != null)
                    count += 1 + CountSections(childSection);
            }

            return count;
        }

        private static int CountMaterials(CourseSection section)
        {
            int count = 0;

            foreach (ICourseItem child in section.Children)
            {
                CourseMaterial? material = child as CourseMaterial;

                if (material != null)
                {
                    count++;
                }
                else
                {
                    CourseSection? childSection = child as CourseSection;

                    if (childSection != null)
                        count += CountMaterials(childSection);
                }
            }

            return count;
        }

        private static TreeViewItem? FindContainer(ItemsControl parent, object item)
        {
            TreeViewItem? direct = parent.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;

            if (direct != null)
                return direct;

            foreach (object child in parent.Items)
            {
                TreeViewItem? container = parent.ItemContainerGenerator.ContainerFromItem(child) as TreeViewItem;

                if (container != null)
                {
                    container.UpdateLayout();

                    TreeViewItem? found = FindContainer(container, item);

                    if (found != null)
                        return found;
                }
            }

            return null;
        }
    }
}
