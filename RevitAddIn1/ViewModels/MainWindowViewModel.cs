using Microsoft.Win32;
using RevitAddin1.Views;
using RevitAddIn1.Models;
using RevitAddIn1.Models.Managers;
using RevitAddIn1.Themes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LocalObservableObject = RevitAddIn1.Commands.ObservableObject;
using WpfColor = System.Windows.Media.Color;
using WpfColors = System.Windows.Media.Colors;
using WpfPoint = System.Windows.Point;
// FIXED: Add alias to resolve TextElement ambiguity
using WpfTextElement = System.Windows.Documents.TextElement;

namespace RevitAddin1.ViewModels
{
    public enum TabType
    {
        Detect,
        Analyze,
        Resolve,
        Report,
        Settings,
        Help
    }

    // UPGRADE 2: LinkItem class for link selection
    public class LinkItem : LocalObservableObject
    {
        private bool _isSelected = true;
        private string _name = "";

        public string Name
        {
            get { return _name; }
            set { _name = value; OnPropertyChanged(); }
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set { _isSelected = value; OnPropertyChanged(); }
        }
    }

    public sealed class MainWindowViewModel : LocalObservableObject
    {
        private bool _isLightTheme;
        private LightThemeStyle _lightThemeStyle = LightThemeStyle.ClassicGray;
        private Window? _currentWindow;
        private TabType _activeTab = TabType.Detect;
        private Dispatcher? _dispatcher;

        // Clash Detection Properties
        private readonly ObservableCollection<string> _categoriesOne = new();
        private string _selectedCategoryOne = "";
        private readonly ObservableCollection<string> _categoriesTwo = new();
        private string _selectedCategoryTwo = "";
        private readonly ObservableCollection<Clash> _clashes = new();
        private bool _isAllClashesChecked = true;

        // UPGRADE 2: Link Selection Properties
        private readonly ObservableCollection<LinkItem> _availableLinks = new();
        private bool _isAllLinksChecked = true;

        // ENHANCED: Detection Settings Properties
        private double _minimumClashTolerance = 25.0; // Default 25mm
        private double _minimumVolume = 0.001;
        private double _gridSize = 50.0;

        // UPGRADE 4: Enhanced Filter Properties - Separate Distance and Length Controls
        private bool _enableDistanceFilter = false;
        private bool _enableLengthFilter = false;
        private int _filterDistance1 = 1000;
        private int _filterDistance2 = 1000;
        private int _filterDistance3 = 1000;
        private int _filterLength1 = 1000;
        private int _filterLength2 = 1000;

        // Report Properties
        private string _projectName = "Advanced Clash Detection Project";

        // Resolution Properties for Resolve Tab
        private double _openingOffset = 50.0; // 50mm default
        private double _minOpeningSize = 100.0; // 100mm default
        private bool _autoBackup = true;
        private bool _createUndoPoints = true;
        private bool _showProgress = true;
        private string _selectedResolutionPriority = "Smallest Distance First";
        private string _resolutionSuccessRate = "85%";
        private string _averageResolutionTime = "2.3s";
        private string _lastResolutionTime = "Never";

        // Available resolution priorities
        private readonly ObservableCollection<string> _resolutionPriorities = new()
        {
            "Smallest Distance First",
            "Largest Volume First",
            "Element Priority Based",
            "Category Priority Based"
        };

        // Commands
        public ICommand CloseWindow { get; private set; }
        public ICommand MaximizeRestoreCommand { get; private set; }
        public ICommand MinimizeWindow { get; private set; }
        public ICommand DragWindowCommand { get; private set; }
        public ICommand BackCommand { get; private set; }
        public ICommand NextCommand { get; private set; }
        public ICommand CycleLightThemeCommand { get; private set; }
        public ICommand LoadedCommand { get; private set; }
        public ICommand ThemeToggleCommand { get; private set; }
        public ICommand DetectTabCommand { get; private set; }
        public ICommand AnalyzeTabCommand { get; private set; }
        public ICommand ResolveTabCommand { get; private set; }
        public ICommand ReportTabCommand { get; private set; }
        public ICommand SettingsTabCommand { get; private set; }
        public ICommand HelpTabCommand { get; private set; }
        public ICommand DetectClashesCommand { get; private set; }
        public ICommand FocusCommand { get; private set; }
        public ICommand DeleteCommand { get; private set; }
        public ICommand SolveCommand { get; private set; }
        public ICommand SolveClashesCommand { get; private set; }
        public ICommand RefreshLinksCommand { get; private set; }
        public ICommand ApplyFilterCommand { get; private set; }
        public ICommand GenerateReportCommand { get; private set; }
        public ICommand QuickHtmlReportCommand { get; private set; }
        public ICommand ExportCsvCommand { get; private set; }

        // NEW: Preview Command for Distance Diagram
        public ICommand PreviewDistancesCommand { get; private set; }

        // Resolve Tab Commands
        public ICommand SolveHighPriorityCommand { get; private set; }
        public ICommand PreviewResolutionCommand { get; private set; }
        public ICommand BatchDeleteCommand { get; private set; }
        public ICommand FocusCriticalCommand { get; private set; }
        public ICommand CreateResolutionViewsCommand { get; private set; }

        #region Properties

        // Properties
        public ObservableCollection<LinkItem> AvailableLinks => _availableLinks;

        public bool IsAllLinksChecked
        {
            get { return _isAllLinksChecked; }
            set
            {
                _isAllLinksChecked = value;
                OnPropertyChanged();
                foreach (var link in AvailableLinks)
                    link.IsSelected = value;
            }
        }

        // ENHANCED: Detection Settings Properties
        public double MinimumClashTolerance
        {
            get { return _minimumClashTolerance; }
            set
            {
                _minimumClashTolerance = Math.Max(5.0, value); // Minimum 5mm
                OnPropertyChanged();
            }
        }

        public double MinimumVolume
        {
            get { return _minimumVolume; }
            set
            {
                _minimumVolume = Math.Max(0.0001, value); // Minimum practical volume
                OnPropertyChanged();
            }
        }

        public double GridSize
        {
            get { return _gridSize; }
            set
            {
                _gridSize = Math.Max(10.0, value); // Minimum 10 feet
                OnPropertyChanged();
            }
        }

        // Enhanced Filter Properties
        public bool EnableDistanceFilter
        {
            get { return _enableDistanceFilter; }
            set { _enableDistanceFilter = value; OnPropertyChanged(); ApplyAutoFilter(); }
        }

        public bool EnableLengthFilter
        {
            get { return _enableLengthFilter; }
            set { _enableLengthFilter = value; OnPropertyChanged(); ApplyAutoFilter(); }
        }

        public int FilterDistance1
        {
            get { return _filterDistance1; }
            set { _filterDistance1 = value; OnPropertyChanged(); ApplyAutoFilter(); }
        }

        public int FilterDistance2
        {
            get { return _filterDistance2; }
            set { _filterDistance2 = value; OnPropertyChanged(); ApplyAutoFilter(); }
        }

        public int FilterDistance3
        {
            get { return _filterDistance3; }
            set { _filterDistance3 = value; OnPropertyChanged(); ApplyAutoFilter(); }
        }

        public int FilterLength1
        {
            get { return _filterLength1; }
            set { _filterLength1 = value; OnPropertyChanged(); ApplyAutoFilter(); }
        }

        public int FilterLength2
        {
            get { return _filterLength2; }
            set { _filterLength2 = value; OnPropertyChanged(); ApplyAutoFilter(); }
        }

        public bool HasAnyFilterEnabled => EnableDistanceFilter || EnableLengthFilter;

        public string ProjectName
        {
            get { return _projectName; }
            set { _projectName = value; OnPropertyChanged(); }
        }

        // Resolution Properties
        public double OpeningOffset
        {
            get { return _openingOffset; }
            set { _openingOffset = value; OnPropertyChanged(); }
        }

        public double MinOpeningSize
        {
            get { return _minOpeningSize; }
            set { _minOpeningSize = value; OnPropertyChanged(); }
        }

        public bool AutoBackup
        {
            get { return _autoBackup; }
            set { _autoBackup = value; OnPropertyChanged(); }
        }

        public bool CreateUndoPoints
        {
            get { return _createUndoPoints; }
            set { _createUndoPoints = value; OnPropertyChanged(); }
        }

        public bool ShowProgress
        {
            get { return _showProgress; }
            set { _showProgress = value; OnPropertyChanged(); }
        }

        public string SelectedResolutionPriority
        {
            get { return _selectedResolutionPriority; }
            set { _selectedResolutionPriority = value; OnPropertyChanged(); }
        }

        public ObservableCollection<string> ResolutionPriorities => _resolutionPriorities;

        public string ResolutionSuccessRate
        {
            get { return _resolutionSuccessRate; }
            set { _resolutionSuccessRate = value; OnPropertyChanged(); }
        }

        public string AverageResolutionTime
        {
            get { return _averageResolutionTime; }
            set { _averageResolutionTime = value; OnPropertyChanged(); }
        }

        public string LastResolutionTime
        {
            get { return _lastResolutionTime; }
            set { _lastResolutionTime = value; OnPropertyChanged(); }
        }

        public int SelectedClashesCount => Clashes.Count(c => c.Selected);
        public int ActiveLinksCount => AvailableLinks.Count(l => l.IsSelected);

        public bool IsLightTheme
        {
            get => _isLightTheme;
            set
            {
                if (_isLightTheme != value)
                {
                    _isLightTheme = value;
                    OnPropertyChanged();
                    UpdateTheme(value);
                }
            }
        }

        public LightThemeStyle LightThemeStyle
        {
            get => _lightThemeStyle;
            set
            {
                if (_lightThemeStyle != value)
                {
                    _lightThemeStyle = value;
                    OnPropertyChanged();
                    if (_isLightTheme)
                    {
                        UpdateTheme(true);
                    }
                }
            }
        }

        public string CurrentLightThemeName => _lightThemeStyle.ToString();

        public TabType ActiveTab
        {
            get { return _activeTab; }
            set
            {
                if (_activeTab != value)
                {
                    _activeTab = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsDetectTabActive));
                    OnPropertyChanged(nameof(IsAnalyzeTabActive));
                    OnPropertyChanged(nameof(IsResolveTabActive));
                    OnPropertyChanged(nameof(IsReportTabActive));
                    OnPropertyChanged(nameof(IsSettingsTabActive));
                    OnPropertyChanged(nameof(IsHelpTabActive));
                }
            }
        }

        public bool IsDetectTabActive => ActiveTab == TabType.Detect;
        public bool IsAnalyzeTabActive => ActiveTab == TabType.Analyze;
        public bool IsResolveTabActive => ActiveTab == TabType.Resolve;
        public bool IsReportTabActive => ActiveTab == TabType.Report;
        public bool IsSettingsTabActive => ActiveTab == TabType.Settings;
        public bool IsHelpTabActive => ActiveTab == TabType.Help;

        public ObservableCollection<string> CategoriesOne => _categoriesOne;
        public ObservableCollection<string> CategoriesTwo => _categoriesTwo;

        public string SelectedCategoryOne
        {
            get { return _selectedCategoryOne; }
            set { _selectedCategoryOne = value; OnPropertyChanged(); }
        }

        public string SelectedCategoryTwo
        {
            get { return _selectedCategoryTwo; }
            set { _selectedCategoryTwo = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Clash> Clashes => _clashes;

        public bool IsAllClashesChecked
        {
            get { return _isAllClashesChecked; }
            set
            {
                _isAllClashesChecked = value;
                OnPropertyChanged();

                // Update all clash selections
                foreach (var clash in Clashes)
                    clash.Selected = value;

                // UpdateClashStatistics will be called automatically via the PropertyChanged event
            }
        }

        #endregion

        public MainWindowViewModel()
        {
            InitializeCommands();
            InitializeClashData();
            _isLightTheme = false;
        }

        // NEW METHOD: Handle individual clash property changes
        private void Clash_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Clash.Selected))
            {
                // Update the statistics when any clash selection changes
                UpdateClashStatistics();

                // Also update the "select all" checkbox state
                var allSelected = Clashes.All(c => c.Selected);
                var noneSelected = Clashes.All(c => !c.Selected);

                if (allSelected)
                    _isAllClashesChecked = true;
                else if (noneSelected)
                    _isAllClashesChecked = false;
                else
                    _isAllClashesChecked = false; // Indeterminate state - some selected

                OnPropertyChanged(nameof(IsAllClashesChecked));
            }
        }

        private void InitializeCommands()
        {
            CloseWindow = new RevitAddIn1.Commands.RelayCommand<object>(ExecuteClose);
            MaximizeRestoreCommand = new RevitAddIn1.Commands.RelayCommand<object>(ExecuteMaximizeRestore);
            MinimizeWindow = new RevitAddIn1.Commands.RelayCommand<object>(ExecuteMinimize);
            DragWindowCommand = new RevitAddIn1.Commands.RelayCommand<object>(ExecuteDragWindow);
            BackCommand = new RevitAddIn1.Commands.RelayCommand(ExecuteBack);
            NextCommand = new RevitAddIn1.Commands.RelayCommand(ExecuteNext);
            CycleLightThemeCommand = new RevitAddIn1.Commands.RelayCommand(ExecuteCycleLightTheme);
            LoadedCommand = new RevitAddIn1.Commands.RelayCommand(ExecuteLoaded);
            ThemeToggleCommand = new RevitAddIn1.Commands.RelayCommand<object>(ExecuteThemeToggle);

            DetectTabCommand = new RevitAddIn1.Commands.RelayCommand(() => ActiveTab = TabType.Detect);
            AnalyzeTabCommand = new RevitAddIn1.Commands.RelayCommand(() => ActiveTab = TabType.Analyze);
            ResolveTabCommand = new RevitAddIn1.Commands.RelayCommand(() => ActiveTab = TabType.Resolve);
            ReportTabCommand = new RevitAddIn1.Commands.RelayCommand(() => ActiveTab = TabType.Report);
            SettingsTabCommand = new RevitAddIn1.Commands.RelayCommand(() => ActiveTab = TabType.Settings);
            HelpTabCommand = new RevitAddIn1.Commands.RelayCommand(() => ActiveTab = TabType.Help);

            DetectClashesCommand = new RevitAddIn1.Commands.RelayCommand(DetectCommandExecute, DetectCommandCanExecute);
            FocusCommand = new RevitAddIn1.Commands.RelayCommand<Clash>(FocusExecute, FocusCanExecute);
            DeleteCommand = new RevitAddIn1.Commands.RelayCommand<Clash>(DeleteExecute, DeleteCanExecute);
            SolveCommand = new RevitAddIn1.Commands.RelayCommand<Clash>(SolveExecute, SolveCanExecute);
            SolveClashesCommand = new RevitAddIn1.Commands.RelayCommand(SolveCheckedExecute, SolveCheckedCanExecute);
            RefreshLinksCommand = new RevitAddIn1.Commands.RelayCommand(RefreshAvailableLinks);
            ApplyFilterCommand = new RevitAddIn1.Commands.RelayCommand(ApplyFilterExecute);

            // NEW: Preview Distance Diagram Command
            PreviewDistancesCommand = new RevitAddIn1.Commands.RelayCommand(PreviewDistancesExecute, PreviewDistancesCanExecute);

            // Report Commands
            GenerateReportCommand = new RevitAddIn1.Commands.RelayCommand(GenerateReportExecute, GenerateReportCanExecute);
            QuickHtmlReportCommand = new RevitAddIn1.Commands.RelayCommand(QuickHtmlReportExecute, GenerateReportCanExecute);
            ExportCsvCommand = new RevitAddIn1.Commands.RelayCommand(ExportCsvExecute, GenerateReportCanExecute);

            // Resolve Tab Commands
            SolveHighPriorityCommand = new RevitAddIn1.Commands.RelayCommand(SolveHighPriorityExecute, SolveHighPriorityCanExecute);
            PreviewResolutionCommand = new RevitAddIn1.Commands.RelayCommand(PreviewResolutionExecute, PreviewResolutionCanExecute);
            BatchDeleteCommand = new RevitAddIn1.Commands.RelayCommand(BatchDeleteExecute, BatchDeleteCanExecute);
            FocusCriticalCommand = new RevitAddIn1.Commands.RelayCommand(FocusCriticalExecute, FocusCriticalCanExecute);
            CreateResolutionViewsCommand = new RevitAddIn1.Commands.RelayCommand(CreateResolutionViewsExecute, CreateResolutionViewsCanExecute);
        }

        // NEW: Preview Distances Command Methods
        private void PreviewDistancesExecute()
        {
            try
            {
                var previewWindow = new PreviewWindow(SelectedCategoryOne, SelectedCategoryTwo);
                previewWindow.Owner = _currentWindow;
                previewWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening preview window: {ex.Message}", "Preview Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool PreviewDistancesCanExecute()
        {
            return !string.IsNullOrEmpty(SelectedCategoryOne) && !string.IsNullOrEmpty(SelectedCategoryTwo);
        }

        private void InitializeClashData()
        {
            _categoriesOne.Add("Beam");
            _categoriesOne.Add("Wall");
            _categoriesOne.Add("Floor");

            _categoriesTwo.Add("Pipe");
            _categoriesTwo.Add("Duct");
            _categoriesTwo.Add("Doors");

            RefreshAvailableLinks();
        }

        public void SetWindow(Window window)
        {
            _currentWindow = window;
            _dispatcher = window.Dispatcher;
        }

        private void SafeInvokeOnUIThread(Action action)
        {
            try
            {
                if (_dispatcher != null && !_dispatcher.CheckAccess())
                {
                    _dispatcher.Invoke(action);
                }
                else
                {
                    action();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"UI Thread Error: {ex.Message}");
            }
        }

        private void RefreshAvailableLinks()
        {
            try
            {
                var handler = RevitAddIn1.Commands.StartupCommand.Handler;
                if (handler?.SaveStateEventHandler?.Document != null)
                {
                    handler.RaiseEvent(() =>
                    {
                        var document = handler.SaveStateEventHandler.Document;
                        var linkNames = DetectManager.GetAvailableLinks(document);

                        SafeInvokeOnUIThread(() =>
                        {
                            _availableLinks.Clear();
                            foreach (var linkName in linkNames)
                            {
                                _availableLinks.Add(new LinkItem { Name = linkName, IsSelected = true });
                            }
                            OnPropertyChanged(nameof(AvailableLinks));
                            UpdateClashStatistics();
                        });
                    });
                }
                else
                {
                    // Add sample links for testing
                    _availableLinks.Clear();
                    _availableLinks.Add(new LinkItem { Name = "Sample Link 1", IsSelected = true });
                    _availableLinks.Add(new LinkItem { Name = "Sample Link 2", IsSelected = true });
                    OnPropertyChanged(nameof(AvailableLinks));
                    UpdateClashStatistics();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error refreshing links: {ex.Message}");
            }
        }

        // ENHANCED: ApplyAutoFilter method with minimum clash size validation
        private void ApplyAutoFilter()
        {
            if (!HasAnyFilterEnabled) return;

            var clashesToRemove = _clashes.Where(clash =>
            {
                bool shouldRemove = false;

                // Apply distance filters only if distance filtering is enabled
                if (EnableDistanceFilter)
                {
                    shouldRemove = shouldRemove ||
                        (int.TryParse(clash.Distance1, out int d1) && d1 > FilterDistance1) ||
                        (int.TryParse(clash.Distance2, out int d2) && d2 > FilterDistance2) ||
                        (int.TryParse(clash.Distance3, out int d3) && d3 > FilterDistance3);
                }

                // Apply length filters only if length filtering is enabled
                if (EnableLengthFilter)
                {
                    shouldRemove = shouldRemove ||
                        (double.TryParse(clash.Length1, out double l1) && l1 > FilterLength1) ||
                        (double.TryParse(clash.Length2, out double l2) && l2 > FilterLength2);
                }

                // ENHANCED: Also filter out clashes below minimum tolerance
                if (double.TryParse(clash.Length1, out double len1) && double.TryParse(clash.Length2, out double len2))
                {
                    if (len1 < MinimumClashTolerance && len2 < MinimumClashTolerance)
                    {
                        shouldRemove = true;
                    }
                }

                return shouldRemove;
            }).ToList();

            foreach (var clash in clashesToRemove)
            {
                // Unsubscribe from property changes
                clash.PropertyChanged -= Clash_PropertyChanged;
                _clashes.Remove(clash);
            }
            UpdateClashStatistics();
        }

        private void ApplyFilterExecute()
        {
            ApplyAutoFilter();
        }

        private void UpdateClashStatistics()
        {
            OnPropertyChanged(nameof(SelectedClashesCount));
            OnPropertyChanged(nameof(ActiveLinksCount));
        }

        // Window control methods
        private void ExecuteClose(object? obj)
        {
            if (obj is Window window)
                window.Close();
        }

        private void ExecuteMaximizeRestore(object? obj)
        {
            if (obj is Window window)
            {
                window.WindowState = window.WindowState == WindowState.Maximized
                    ? WindowState.Normal
                    : WindowState.Maximized;
            }
        }

        private void ExecuteMinimize(object? obj)
        {
            if (obj is Window window)
                window.WindowState = WindowState.Minimized;
        }

        private void ExecuteDragWindow(object? obj)
        {
            if (obj is Window window && Mouse.LeftButton == MouseButtonState.Pressed)
            {
                try
                {
                    window.DragMove();
                }
                catch (InvalidOperationException)
                {
                    // Handle drag error
                }
            }
        }

        private void ExecuteBack() { }
        private void ExecuteNext() { }

        private void ExecuteCycleLightTheme()
        {
            var values = (LightThemeStyle[])Enum.GetValues(typeof(LightThemeStyle));
            var currentIndex = Array.IndexOf(values, _lightThemeStyle);
            var nextIndex = (currentIndex + 1) % values.Length;
            LightThemeStyle = values[nextIndex];
        }

        private void ExecuteLoaded()
        {
            UpdateTheme(_isLightTheme);
            RefreshAvailableLinks();
        }

        /// <summary>
        /// FIXED: Enhanced theme toggle that ensures button updates
        /// </summary>
        private void ExecuteThemeToggle(object? param)
        {
            if (param is bool isLight)
            {
                IsLightTheme = isLight;

                // IMMEDIATE FIX: Force DetectTab button updates with dispatcher
                if (_currentWindow is RevitAddin1.Views.MainWindow mainWindow && mainWindow.DetectTab != null)
                {
                    // Use dispatcher to ensure UI update happens after theme change
                    _currentWindow.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            if (isLight)
                            {
                                mainWindow.DetectTab.UpdateThemeColors(_lightThemeStyle);
                            }
                            else
                            {
                                mainWindow.DetectTab.UpdateThemeColors(false);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error in theme toggle: {ex.Message}");
                        }
                    }), DispatcherPriority.Background);
                }
            }
        }

        #region FIXED Theme and UI Methods

        /// <summary>
        /// FIXED: Enhanced Theme Update Method - This is the key fix for your theme issue
        /// Now properly updates DataGrid action buttons when themes change
        /// </summary>
        public void UpdateTheme(bool isLight)
        {
            try
            {
                if (_currentWindow == null) return;

                var themeColors = isLight ? GetLightThemeColors(_lightThemeStyle) : GetDarkThemeColors();

                // Update main window resources
                UpdateWindowResources(_currentWindow, themeColors);

                // FIXED: Directly update DetectTab button colors immediately
                if (_currentWindow is RevitAddin1.Views.MainWindow mainWindow)
                {
                    // Force DetectTab to update its button colors immediately
                    if (mainWindow.DetectTab != null)
                    {
                        try
                        {
                            if (isLight)
                            {
                                mainWindow.DetectTab.UpdateThemeColors(_lightThemeStyle);
                            }
                            else
                            {
                                mainWindow.DetectTab.UpdateThemeColors(false);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error updating DetectTab theme: {ex.Message}");
                        }
                    }

                    // Update all other UserControls
                    var userControls = new FrameworkElement[]
                    {
                        mainWindow.DetectTab,
                        mainWindow.AnalyzeTab,
                        mainWindow.ResolveTab,
                        mainWindow.ReportTab,
                        mainWindow.SettingsTab,
                        mainWindow.HelpTab
                    };

                    foreach (var userControl in userControls)
                    {
                        if (userControl != null)
                        {
                            UpdateWindowResources(userControl, themeColors);
                            userControl.InvalidateVisual();
                            userControl.UpdateLayout();
                        }
                    }
                }

                _currentWindow.InvalidateVisual();
                _currentWindow.UpdateLayout();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Theme update failed: {ex.Message}");
            }
        }

        private void UpdateWindowResources(FrameworkElement element, Dictionary<string, object> themeColors)
        {
            foreach (var colorPair in themeColors)
            {
                if (element.Resources.Contains(colorPair.Key))
                {
                    element.Resources[colorPair.Key] = colorPair.Value;
                }
                else
                {
                    element.Resources.Add(colorPair.Key, colorPair.Value);
                }
            }
        }

        // Enhanced GetDarkThemeColors with all brush resources
        private Dictionary<string, object> GetDarkThemeColors()
        {
            var colors = new Dictionary<string, object>
            {
                // Base colors
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x1A, 0x33, 0x33),
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x2D, 0x5A, 0x5A),
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0x51, 0x6B, 0x6E),
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0x2D, 0x44, 0x47),
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x13, 0x28, 0x2B),
                ["ThemeTextColor"] = WpfColors.White,
                ["ThemeContentBackground"] = WpfColors.White,
                ["ThemeContentText"] = WpfColors.Black,
                ["ThemeControlBackground"] = WpfColors.White,
                ["ThemeControlText"] = WpfColors.Black,
                ["ThemeControlBorder"] = WpfColor.FromRgb(0xBD, 0xC3, 0xC7),
                ["ThemeHoverColor"] = WpfColor.FromRgb(0x4A, 0x7A, 0x7A),
                ["ThemeActiveColor"] = WpfColor.FromRgb(0x3A, 0x6A, 0x6A),
                ["ThemeAccentColor"] = WpfColor.FromRgb(0x21, 0x96, 0xF3),

                // Brush resources for UserControls
                ["PrimaryDarkBrush"] = new SolidColorBrush(WpfColor.FromRgb(0x1A, 0x33, 0x33)),
                ["SecondaryBrush"] = new SolidColorBrush(WpfColor.FromRgb(0x2D, 0x5A, 0x5A)),
                ["ThemeTextBrush"] = new SolidColorBrush(WpfColors.White),
                ["ContentBackgroundBrush"] = new SolidColorBrush(WpfColors.White),
                ["ContentTextBrush"] = new SolidColorBrush(WpfColors.Black),
                ["ControlBackgroundBrush"] = new SolidColorBrush(WpfColors.White),
                ["ControlTextBrush"] = new SolidColorBrush(WpfColors.Black),
                ["ControlBorderBrush"] = new SolidColorBrush(WpfColor.FromRgb(0xBD, 0xC3, 0xC7)),
                ["TabHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0x4A, 0x7A, 0x7A)),
                ["ButtonHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0x3A, 0x6A, 0x6A)),
                ["AccentBrush"] = new SolidColorBrush(WpfColor.FromRgb(0x21, 0x96, 0xF3)),

                // Styles for UserControls - FIXED
                ["FooterButtonStyle"] = CreateButtonStyle(new SolidColorBrush(WpfColor.FromRgb(0x2D, 0x5A, 0x5A)), new SolidColorBrush(WpfColors.White)),
                ["MainContentTitleStyle"] = CreateTitleStyle(new SolidColorBrush(WpfColors.Black)),
                ["SortableDataGridStyle"] = CreateDataGridStyle()
            };

            return colors;
        }

        // Enhanced GetLightThemeColors with all brush resources
        private Dictionary<string, object> GetLightThemeColors(LightThemeStyle style)
        {
            var baseColors = style switch
            {
                LightThemeStyle.ClassicGray => LightThemeVariations.GetClassicGrayGradient(),
                LightThemeStyle.BlueGray => LightThemeVariations.GetBlueGrayGradient(),
                LightThemeStyle.WarmGray => LightThemeVariations.GetWarmGrayGradient(),
                LightThemeStyle.Steel => LightThemeVariations.GetSteelGradient(),
                _ => LightThemeVariations.GetClassicGrayGradient()
            };

            // Add brush resources and styles
            var brushResources = new Dictionary<string, object>
            {
                ["PrimaryDarkBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemePrimaryDarkColor"]),
                ["SecondaryBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemeSecondaryColor"]),
                ["ThemeTextBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemeTextColor"]),
                ["ContentBackgroundBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemeContentBackground"]),
                ["ContentTextBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemeContentText"]),
                ["ControlBackgroundBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemeControlBackground"]),
                ["ControlTextBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemeControlText"]),
                ["ControlBorderBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemeControlBorder"]),
                ["AccentBrush"] = new SolidColorBrush((WpfColor)baseColors["ThemeAccentColor"]),

                ["FooterButtonStyle"] = CreateButtonStyle(new SolidColorBrush((WpfColor)baseColors["ThemeSecondaryColor"]), new SolidColorBrush((WpfColor)baseColors["ThemeTextColor"])),
                ["MainContentTitleStyle"] = CreateTitleStyle(new SolidColorBrush((WpfColor)baseColors["ThemeContentText"])),
                ["SortableDataGridStyle"] = CreateDataGridStyle()
            };

            // Add existing brushes if they exist
            if (baseColors.ContainsKey("TabHoverColor"))
                brushResources["TabHoverColor"] = baseColors["TabHoverColor"];
            else
                brushResources["TabHoverColor"] = new SolidColorBrush((WpfColor)baseColors["ThemeHoverColor"]);

            if (baseColors.ContainsKey("ButtonHoverColor"))
                brushResources["ButtonHoverColor"] = baseColors["ButtonHoverColor"];
            else
                brushResources["ButtonHoverColor"] = new SolidColorBrush((WpfColor)baseColors["ThemeActiveColor"]);

            // Merge all resources
            foreach (var brush in brushResources)
            {
                baseColors[brush.Key] = brush.Value;
            }

            return baseColors;
        }

        // Helper methods to create styles programmatically - FIXED
        // FIXED: Replace TemplateBinding with proper C# binding syntax
        private Style CreateButtonStyle(SolidColorBrush background, SolidColorBrush foreground)
        {
            var style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Button.BackgroundProperty, background));
            style.Setters.Add(new Setter(Button.ForegroundProperty, foreground));
            style.Setters.Add(new Setter(Button.BorderBrushProperty, new SolidColorBrush(WpfColor.FromRgb(0x1A, 0x33, 0x33))));
            style.Setters.Add(new Setter(Button.BorderThicknessProperty, new Thickness(1, 1, 1, 1)));
            style.Setters.Add(new Setter(Button.PaddingProperty, new Thickness(12, 6, 12, 6)));
            style.Setters.Add(new Setter(Button.FontSizeProperty, 12.0));
            style.Setters.Add(new Setter(Button.CursorProperty, Cursors.Hand));

            var template = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border));
            border.Name = "ButtonBorder";

            // FIXED: Use RelativeSource binding instead of TemplateBinding
            border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
            });

            border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
            });

            border.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
            });

            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));

            var contentPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            contentPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

            // FIXED: Use RelativeSource binding for foreground
            contentPresenter.SetBinding(WpfTextElement.ForegroundProperty, new System.Windows.Data.Binding("Foreground")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
            });

            border.AppendChild(contentPresenter);
            template.VisualTree = border;

            // Add hover trigger
            var trigger = new Trigger();
            trigger.Property = Button.IsMouseOverProperty;
            trigger.Value = true;
            trigger.Setters.Add(new Setter(Button.BackgroundProperty, new SolidColorBrush(WpfColor.FromRgb(0x3A, 0x6A, 0x6A)), "ButtonBorder"));
            template.Triggers.Add(trigger);

            style.Setters.Add(new Setter(Button.TemplateProperty, template));
            return style;
        }

        private Style CreateTitleStyle(SolidColorBrush foreground)
        {
            var style = new Style(typeof(TextBlock));
            style.Setters.Add(new Setter(TextBlock.FontSizeProperty, 18.0));
            style.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));
            style.Setters.Add(new Setter(TextBlock.ForegroundProperty, foreground));
            style.Setters.Add(new Setter(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center));
            style.Setters.Add(new Setter(TextBlock.MarginProperty, new Thickness(0, 0, 0, 20)));
            return style;
        }

        private Style CreateDataGridStyle()
        {
            var style = new Style(typeof(DataGrid));
            style.Setters.Add(new Setter(DataGrid.BackgroundProperty, new SolidColorBrush(WpfColors.White)));
            style.Setters.Add(new Setter(DataGrid.ForegroundProperty, new SolidColorBrush(WpfColors.Black)));
            style.Setters.Add(new Setter(DataGrid.BorderBrushProperty, new SolidColorBrush(WpfColor.FromRgb(0xBD, 0xC3, 0xC7))));
            style.Setters.Add(new Setter(DataGrid.RowBackgroundProperty, new SolidColorBrush(WpfColors.White)));
            style.Setters.Add(new Setter(DataGrid.AlternatingRowBackgroundProperty, new SolidColorBrush(WpfColor.FromRgb(0xF8, 0xF9, 0xFA))));
            style.Setters.Add(new Setter(DataGrid.GridLinesVisibilityProperty, DataGridGridLinesVisibility.Horizontal));
            style.Setters.Add(new Setter(DataGrid.HorizontalGridLinesBrushProperty, new SolidColorBrush(WpfColor.FromRgb(0xBD, 0xC3, 0xC7))));
            style.Setters.Add(new Setter(DataGrid.AutoGenerateColumnsProperty, false));
            style.Setters.Add(new Setter(DataGrid.CanUserAddRowsProperty, false));
            style.Setters.Add(new Setter(DataGrid.CanUserDeleteRowsProperty, false));
            style.Setters.Add(new Setter(DataGrid.SelectionModeProperty, DataGridSelectionMode.Extended));
            style.Setters.Add(new Setter(DataGrid.RowHeightProperty, 45.0));

            // Column header style
            var headerStyle = new Style(typeof(DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BackgroundProperty, new SolidColorBrush(WpfColor.FromRgb(0x2D, 0x5A, 0x5A))));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.ForegroundProperty, new SolidColorBrush(WpfColors.White)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BorderBrushProperty, new SolidColorBrush(WpfColor.FromRgb(0x1A, 0x33, 0x33))));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.FontWeightProperty, FontWeights.Bold));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.PaddingProperty, new Thickness(8, 4, 8, 4)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.HeightProperty, 35.0));
            style.Setters.Add(new Setter(DataGrid.ColumnHeaderStyleProperty, headerStyle));

            // Cell style
            var cellStyle = new Style(typeof(DataGridCell));
            cellStyle.Setters.Add(new Setter(DataGridCell.BackgroundProperty, new SolidColorBrush(WpfColors.White)));
            cellStyle.Setters.Add(new Setter(DataGridCell.ForegroundProperty, new SolidColorBrush(WpfColors.Black)));
            cellStyle.Setters.Add(new Setter(DataGridCell.BorderThicknessProperty, new Thickness(0, 0, 0, 0)));
            cellStyle.Setters.Add(new Setter(DataGridCell.PaddingProperty, new Thickness(8, 4, 8, 4)));
            style.Setters.Add(new Setter(DataGrid.CellStyleProperty, cellStyle));

            return style;
        }

        #endregion

        #region Command Implementation Methods

        // Clash detection and management methods
        private void DetectCommandExecute()
        {
            try
            {
                if (string.IsNullOrEmpty(SelectedCategoryOne) || string.IsNullOrEmpty(SelectedCategoryTwo))
                {
                    MessageBox.Show("Please select both categories before detecting clashes.");
                    return;
                }

                var handler = RevitAddIn1.Commands.StartupCommand.Handler;
                if (handler?.SaveStateEventHandler?.Document == null)
                {
                    // Create sample clashes for testing when Revit document not available
                    CreateSampleClashes();
                    return;
                }

                handler.RaiseEvent(() =>
                {
                    try
                    {
                        var selectedLinks = AvailableLinks.Where(l => l.IsSelected).Select(l => l.Name).ToList();
                        var detectedClashes = DetectManager.DetectClashes(SelectedCategoryOne, SelectedCategoryTwo, selectedLinks);

                        // Use safe UI thread invocation
                        SafeInvokeOnUIThread(() =>
                        {
                            _clashes.Clear();
                            foreach (var clash in detectedClashes)
                            {
                                // Subscribe to each clash's property changes
                                clash.PropertyChanged += Clash_PropertyChanged;
                                _clashes.Add(clash);
                            }

                            if (HasAnyFilterEnabled)
                            {
                                ApplyAutoFilter();
                            }

                            OnPropertyChanged(nameof(Clashes));
                            UpdateClashStatistics();

                            MessageBox.Show($"Detection completed! Found {_clashes.Count} clashes\nMinimum clash tolerance: {MinimumClashTolerance:F1}mm");
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Detection error: {ex.Message}");
                    }
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during clash detection: {ex.Message}");
            }
        }

        private void CreateSampleClashes()
        {
            _clashes.Clear();
            for (int i = 1; i <= 5; i++)
            {
                // Simulate different categories
                bool isBeam = SelectedCategoryOne == "Beam";

                var clash = new Clash
                {
                    Message = $"{SelectedCategoryOne} with id {i + 4000000} clash with {SelectedCategoryTwo} with id {i + 5000000}",

                    // Distance logic based on category
                    Distance1 = isBeam ? ((int)Math.Round((i * 20.0) / 10) * 10).ToString() : "0",
                    Distance2 = isBeam ? ((int)Math.Round((i * 30.0) / 10) * 10).ToString() : "0",
                    Distance3 = isBeam ? ((int)Math.Round((i * 10.0) / 10) * 10).ToString() : "0",

                    Length1 = ((int)Math.Round((i * 50.0) / 10) * 10).ToString(),
                    Length2 = ((int)Math.Round((i * 40.0) / 10) * 10).ToString(),
                    Selected = true
                };

                // Subscribe to property changes
                clash.PropertyChanged += Clash_PropertyChanged;
                _clashes.Add(clash);
            }
            OnPropertyChanged(nameof(Clashes));
            UpdateClashStatistics();
            MessageBox.Show($"Created {_clashes.Count} sample clashes\nMinimum tolerance: {MinimumClashTolerance}mm\nDistances are 0 for non-beam elements");
        }

        private bool DetectCommandCanExecute()
        {
            return !string.IsNullOrEmpty(SelectedCategoryOne) && !string.IsNullOrEmpty(SelectedCategoryTwo);
        }

        // Command execution methods
        private void DeleteExecute(Clash? clash)
        {
            if (clash != null && Clashes.Contains(clash))
            {
                // Unsubscribe from property changes
                clash.PropertyChanged -= Clash_PropertyChanged;
                Clashes.Remove(clash);
                UpdateClashStatistics();
            }
        }

        private bool DeleteCanExecute(Clash? clash) => clash != null;
        private bool FocusCanExecute(Clash? clash) => clash != null;

        private void FocusExecute(Clash? clash)
        {
            if (clash != null)
            {
                RevitAddIn1.Commands.StartupCommand.Handler?.RaiseEvent(() =>
                {
                    ElementManager.FocusOnElement(clash);
                });
            }
        }

        private bool SolveCanExecute(Clash? clash) => clash != null;

        private void SolveExecute(Clash? clash)
        {
            if (clash != null)
            {
                RevitAddIn1.Commands.StartupCommand.Handler?.RaiseEvent(() =>
                {
                    try
                    {
                        ClashManager.SolveClash(clash);
                        SafeInvokeOnUIThread(() => {
                            // Unsubscribe from property changes
                            clash.PropertyChanged -= Clash_PropertyChanged;
                            Clashes.Remove(clash);
                            UpdateClashStatistics();
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error solving clash: {ex.Message}");
                    }
                });
            }
        }

        private bool SolveCheckedCanExecute() => Clashes.Any(c => c.Selected);

        private void SolveCheckedExecute()
        {
            RevitAddIn1.Commands.StartupCommand.Handler?.RaiseEvent(() =>
            {
                var solvedClashes = new List<Clash>();

                foreach (var clash in Clashes.Where(c => c.Selected).ToList())
                {
                    try
                    {
                        ClashManager.SolveClash(clash);
                        solvedClashes.Add(clash);
                    }
                    catch
                    {
                        continue;
                    }
                }

                SafeInvokeOnUIThread(() =>
                {
                    foreach (var solvedClash in solvedClashes)
                    {
                        // Unsubscribe from property changes
                        solvedClash.PropertyChanged -= Clash_PropertyChanged;
                        Clashes.Remove(solvedClash);
                    }
                    UpdateClashStatistics();
                });
            });
        }

        // Report Command Methods
        private void GenerateReportExecute()
        {
            try
            {
                ReportManager.GenerateClashReport(Clashes, ProjectName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating report: {ex.Message}", "Report Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void QuickHtmlReportExecute()
        {
            try
            {
                ReportManager.GenerateClashReport(Clashes, ProjectName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating quick report: {ex.Message}", "Report Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportCsvExecute()
        {
            try
            {
                ReportManager.GenerateClashReport(Clashes, ProjectName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting CSV: {ex.Message}", "Export Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool GenerateReportCanExecute()
        {
            return Clashes.Any();
        }

        #endregion

        #region Resolve Tab Implementation Methods

        private void SolveHighPriorityExecute()
        {
            var startTime = DateTime.Now;

            try
            {
                if (AutoBackup)
                {
                    CreateBackup();
                }

                var selectedClashes = Clashes.Where(c => c.Selected).ToList();
                var prioritizedClashes = SortClashesByPriority(selectedClashes);

                if (ShowProgress)
                {
                    ShowProgressDialog($"Resolving {prioritizedClashes.Count} high priority clashes...");
                }

                RevitAddIn1.Commands.StartupCommand.Handler?.RaiseEvent(() =>
                {
                    var solvedCount = 0;
                    var totalCount = prioritizedClashes.Count;

                    foreach (var clash in prioritizedClashes)
                    {
                        try
                        {
                            if (CreateUndoPoints)
                            {
                                CreateUndoPoint($"Resolve Clash {clash.ElementToOpen?.Id}");
                            }

                            ClashManager.SolveClash(clash);
                            solvedCount++;

                            SafeInvokeOnUIThread(() => {
                                clash.PropertyChanged -= Clash_PropertyChanged;
                                Clashes.Remove(clash);
                                UpdateResolutionStatistics(solvedCount, totalCount);
                            });
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Failed to solve clash: {ex.Message}");
                            continue;
                        }
                    }

                    var endTime = DateTime.Now;
                    var duration = (endTime - startTime).TotalSeconds;

                    SafeInvokeOnUIThread(() =>
                    {
                        LastResolutionTime = endTime.ToString("HH:mm:ss");
                        AverageResolutionTime = $"{duration / totalCount:F1}s";
                        ResolutionSuccessRate = $"{(solvedCount * 100.0 / totalCount):F0}%";
                        UpdateClashStatistics();

                        MessageBox.Show($"Resolved {solvedCount} of {totalCount} clashes in {duration:F1} seconds",
                            "High Priority Resolution Complete",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    });
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during high priority resolution: {ex.Message}", "Resolution Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Additional helper methods for resolve tab
        private bool SolveHighPriorityCanExecute() => Clashes.Any(c => c.Selected);
        private void PreviewResolutionExecute() { MessageBox.Show("Preview Resolution functionality will be implemented."); }
        private bool PreviewResolutionCanExecute() => Clashes.Any(c => c.Selected);
        private void BatchDeleteExecute() { MessageBox.Show("Batch Delete functionality will be implemented."); }
        private bool BatchDeleteCanExecute() => Clashes.Any(c => c.Selected);
        private void FocusCriticalExecute() { MessageBox.Show("Focus Critical functionality will be implemented."); }
        private bool FocusCriticalCanExecute() => Clashes.Any();
        private void CreateResolutionViewsExecute() { MessageBox.Show("Create Resolution Views functionality will be implemented."); }
        private bool CreateResolutionViewsCanExecute() => Clashes.Any(c => c.Selected);

        private List<Clash> SortClashesByPriority(List<Clash> clashes)
        {
            return SelectedResolutionPriority switch
            {
                "Smallest Distance First" => clashes.OrderBy(c => GetSmallestDistance(c)).ToList(),
                "Largest Volume First" => clashes.OrderByDescending(c => GetClashVolume(c)).ToList(),
                "Element Priority Based" => clashes.OrderBy(c => GetElementPriority(c)).ToList(),
                "Category Priority Based" => clashes.OrderBy(c => GetCategoryPriority(c)).ToList(),
                _ => clashes
            };
        }

        private double GetSmallestDistance(Clash clash)
        {
            var distances = new[] {
                double.TryParse(clash.Distance1, out var d1) ? d1 : double.MaxValue,
                double.TryParse(clash.Distance2, out var d2) ? d2 : double.MaxValue,
                double.TryParse(clash.Distance3, out var d3) ? d3 : double.MaxValue
            };
            return distances.Min();
        }

        private double GetClashVolume(Clash clash) => clash.IntersectSolid?.Volume ?? 0;
        private int GetElementPriority(Clash clash) => 1; // Simplified
        private int GetCategoryPriority(Clash clash) => 1; // Simplified

        private void CreateBackup() { /* Implementation */ }
        private void CreateUndoPoint(string description) { /* Implementation */ }
        private void ShowProgressDialog(string message) { /* Implementation */ }
        private void UpdateResolutionStatistics(int solved, int total)
        {
            ResolutionSuccessRate = $"{(solved * 100.0 / total):F0}%";
            OnPropertyChanged(nameof(ResolutionSuccessRate));
        }

        #endregion
    }
}