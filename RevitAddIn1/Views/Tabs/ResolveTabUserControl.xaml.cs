using System.Windows.Controls;
using RevitAddin1.ViewModels;

namespace RevitAddin1.Views.Tabs
{
    public partial class ResolveTabUserControl : UserControl
    {
        public ResolveTabUserControl()
        {
            InitializeComponent();
        }

        public ResolveTabUserControl(MainWindowViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }
    }
}