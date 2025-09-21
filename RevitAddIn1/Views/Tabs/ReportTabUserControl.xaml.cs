using System.Windows.Controls;
using RevitAddin1.ViewModels;

namespace RevitAddin1.Views.Tabs
{
    public partial class ReportTabUserControl : UserControl
    {
        public ReportTabUserControl()
        {
            InitializeComponent();
        }

        public ReportTabUserControl(MainWindowViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }
    }
}