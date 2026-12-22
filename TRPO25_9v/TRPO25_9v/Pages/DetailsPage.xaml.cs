using System.Windows.Controls;

namespace TRPO25_9v.Pages
{
    public partial class DetailsPage : Page
    {
        public DetailsPage()
        {
            InitializeComponent();
        }

        public void ShowDetails(
            string type,
            string title,
            string durationLabel,
            string duration,
            string extra)
        {
            DetailsType.Text = type;
            DetailsTitle.Text = title;
            DetailsDurationLabel.Text = durationLabel;
            DetailsDuration.Text = duration;
            DetailsExtra.Text = extra;
        }
    }
}
