using System.Windows;
using RevitAddin1.ViewModels;

namespace RevitAddin1.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// Main window that hosts all the clash detection functionality in separate UserControl tabs
    /// Features:
    /// - Custom window with no standard chrome
    /// - Theme switching capabilities (Dark/Light with variations)
    /// - Tab-based navigation
    /// - Draggable title area
    /// - Window control buttons (minimize, maximize, close)
    /// - Footer with navigation and branding
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainWindowViewModel _viewModel;

        /// <summary>
        /// Default constructor that creates a new ViewModel
        /// </summary>
        public MainWindow() : this(new MainWindowViewModel())
        {
        }

        /// <summary>
        /// Constructor that accepts a specific ViewModel instance
        /// </summary>
        /// <param name="viewModel">The MainWindowViewModel containing all clash detection logic</param>
        public MainWindow(MainWindowViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            _viewModel.SetWindow(this);

            // Subscribe to theme changes to ensure UserControls get updated
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;

            // Initialize all UserControls with the ViewModel
            InitializeTabUserControls();
        }

        /// <summary>
        /// Handles property changes from the ViewModel, specifically for theme changes
        /// </summary>
        /// <param name="sender">The ViewModel</param>
        /// <param name="e">Property change event args</param>
        private void ViewModel_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            // Force update of all UserControls when theme properties change
            if (e.PropertyName == nameof(MainWindowViewModel.IsLightTheme) ||
                e.PropertyName == nameof(MainWindowViewModel.LightThemeStyle))
            {
                // UPDATED: Call the new theme update method
                UpdateTabUserControlThemes();
            }
        }

        /// <summary>
        /// Initialize all UserControls with the proper DataContext
        /// This ensures all tabs have access to the same ViewModel instance
        /// </summary>
        private void InitializeTabUserControls()
        {
            // All UserControls get the same ViewModel instance for consistent data binding
            DetectTab.DataContext = _viewModel;
            AnalyzeTab.DataContext = _viewModel;
            ResolveTab.DataContext = _viewModel;
            ReportTab.DataContext = _viewModel;
            SettingsTab.DataContext = _viewModel;
            HelpTab.DataContext = _viewModel;
        }

        /// <summary>
        /// UPDATED: Forces all UserControls to refresh their visual tree when themes change
        /// This ensures DynamicResource bindings are re-evaluated for consistent theming
        /// </summary>
        private void UpdateTabUserControlThemes()
        {
            // Get current theme state
            var isLight = _viewModel.IsLightTheme;
            var lightStyle = _viewModel.LightThemeStyle;

            // Update DetectTab with specific theme colors
            if (isLight)
            {
                DetectTab.UpdateThemeColors(lightStyle);
            }
            else
            {
                DetectTab.UpdateThemeColors(false); // Dark theme
            }

            // Force UserControls to refresh their visual tree to pick up theme changes
            // This ensures DynamicResource bindings are re-evaluated
            DetectTab.InvalidateVisual();
            DetectTab.UpdateLayout();

            AnalyzeTab.InvalidateVisual();
            AnalyzeTab.UpdateLayout();

            ResolveTab.InvalidateVisual();
            ResolveTab.UpdateLayout();

            ReportTab.InvalidateVisual();
            ReportTab.UpdateLayout();

            SettingsTab.InvalidateVisual();
            SettingsTab.UpdateLayout();

            HelpTab.InvalidateVisual();
            HelpTab.UpdateLayout();

            // TODO: Add theme update methods to other UserControls as needed:
            // AnalyzeTab.UpdateThemeColors(isLight ? lightStyle : default);
            // ResolveTab.UpdateThemeColors(isLight ? lightStyle : default);
            // etc.
        }

        /// <summary>
        /// Public method to programmatically switch to a specific tab
        /// Useful for navigation from code or external triggers
        /// </summary>
        /// <param name="tabType">The tab to switch to</param>
        public void SwitchToTab(TabType tabType)
        {
            _viewModel.ActiveTab = tabType;
        }

        /// <summary>
        /// Public method to get the current active tab
        /// </summary>
        /// <returns>The currently active tab type</returns>
        public TabType GetActiveTab()
        {
            return _viewModel.ActiveTab;
        }

        /// <summary>
        /// Public method to access the ViewModel from external code
        /// </summary>
        /// <returns>The MainWindowViewModel instance</returns>
        public MainWindowViewModel GetViewModel()
        {
            return _viewModel;
        }

        /// <summary>
        /// Method to manually trigger theme refresh
        /// Can be called externally if needed
        /// </summary>
        public void RefreshTheme()
        {
            UpdateTabUserControlThemes();
        }

        /// <summary>
        /// Override to handle window closing and cleanup
        /// </summary>
        /// <param name="e">Cancel event args</param>
        protected override void OnClosed(System.EventArgs e)
        {
            // Clean up event subscriptions to prevent memory leaks
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            }
            base.OnClosed(e);
        }

        /// <summary>
        /// Override to handle window state changes
        /// Ensures proper layout updates when window is maximized/restored
        /// </summary>
        /// <param name="e">Event args</param>
        protected override void OnStateChanged(System.EventArgs e)
        {
            base.OnStateChanged(e);

            // Update layout when window state changes
            UpdateLayout();

            // Refresh UserControls when window state changes
            UpdateTabUserControlThemes();
        }
    }
}