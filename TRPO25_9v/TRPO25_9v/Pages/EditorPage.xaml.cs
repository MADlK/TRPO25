using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TRPO25_9v.Pages
{
    public partial class EditorPage : Page
    {
        private static readonly Brush ErrorBrush = new SolidColorBrush(Color.FromRgb(198, 40, 40));

        public EditorPage(
            string header,
            string? hint,
            string initialTitle,
            bool showDuration,
            int initialDuration)
        {
            InitializeComponent();

            EditorHeader.Text = header;

            if (string.IsNullOrWhiteSpace(hint))
            {
                EditorHint.Text = string.Empty;
                EditorHint.Visibility = Visibility.Collapsed;
            }
            else
            {
                EditorHint.Text = hint;
                EditorHint.Visibility = Visibility.Visible;
            }

            EditorTitleBox.Text = initialTitle;
            EditorDurationPanel.Visibility = showDuration ? Visibility.Visible : Visibility.Collapsed;
            EditorDurationBox.Text = showDuration
                ? initialDuration.ToString()
                : string.Empty;
        }

        public event EventHandler? SaveRequested;

        public event EventHandler? CancelRequested;

        public string TitleText => EditorTitleBox.Text;

        public string DurationText => EditorDurationBox.Text;

        public void ScrollToTop()
        {
            EditorScroll.ScrollToTop();
        }

        public void FocusTitle()
        {
            EditorTitleBox.Focus();
            EditorTitleBox.SelectAll();
        }

        public void ShowError(string message, bool durationField)
        {
            EditorErrorText.Text = message;
            EditorErrorPanel.Visibility = Visibility.Visible;
            EditorErrorPanel.BringIntoView();

            TextBox box = durationField ? EditorDurationBox : EditorTitleBox;
            box.BorderBrush = ErrorBrush;
            box.BorderThickness = new Thickness(2);
            box.Focus();
            box.SelectAll();
        }

        public void ClearError()
        {
            if (EditorErrorPanel.Visibility != Visibility.Visible)
                return;

            EditorErrorPanel.Visibility = Visibility.Collapsed;
            EditorErrorText.Text = string.Empty;
            EditorTitleBox.ClearValue(Control.BorderBrushProperty);
            EditorTitleBox.ClearValue(Control.BorderThicknessProperty);
            EditorDurationBox.ClearValue(Control.BorderBrushProperty);
            EditorDurationBox.ClearValue(Control.BorderThicknessProperty);
        }

        private void EditorInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            ClearError();
        }

        private void EditorInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (SaveRequested != null)
                    SaveRequested(this, EventArgs.Empty);

                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                if (CancelRequested != null)
                    CancelRequested(this, EventArgs.Empty);

                e.Handled = true;
            }
        }

        private void EditorSave_Click(object sender, RoutedEventArgs e)
        {
            if (SaveRequested != null)
                SaveRequested(this, EventArgs.Empty);
        }

        private void EditorCancel_Click(object sender, RoutedEventArgs e)
        {
            if (CancelRequested != null)
                CancelRequested(this, EventArgs.Empty);
        }
    }
}
