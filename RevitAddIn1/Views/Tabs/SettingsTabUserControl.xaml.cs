using System.Windows.Controls;
using RevitAddin1.ViewModels;

namespace RevitAddin1.Views.Tabs
{
    public partial class SettingsTabUserControl : UserControl
    {
        public SettingsTabUserControl()
        {
            InitializeComponent();
        }

        public SettingsTabUserControl(MainWindowViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }
    }
}
