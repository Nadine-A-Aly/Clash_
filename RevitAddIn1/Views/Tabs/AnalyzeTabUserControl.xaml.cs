using System.Windows.Controls;
using RevitAddin1.ViewModels;

namespace RevitAddin1.Views.Tabs
{
    public partial class AnalyzeTabUserControl : UserControl
    {
        public AnalyzeTabUserControl()
        {
            InitializeComponent();
        }

        public AnalyzeTabUserControl(MainWindowViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }
    }
}