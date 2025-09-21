using System.Windows.Controls;
using RevitAddin1.ViewModels;

namespace RevitAddin1.Views.Tabs
{
    public partial class HelpTabUserControl : UserControl
    {
        public HelpTabUserControl()
        {
            InitializeComponent();
        }

        public HelpTabUserControl(MainWindowViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }
    }
}