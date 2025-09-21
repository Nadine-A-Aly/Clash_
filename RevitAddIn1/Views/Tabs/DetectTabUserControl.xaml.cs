using RevitAddin1.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
// FIXED: Add alias to resolve Color ambiguity
using WpfColor = System.Windows.Media.Color;
using WpfColors = System.Windows.Media.Colors;

namespace RevitAddin1.Views.Tabs
{
    /// <summary>
    /// Interaction logic for DetectTabUserControl.xaml
    /// Contains the complete clash detection interface including:
    /// - Category selection (A and B)
    /// - Link selection for Category B
    /// - Preview distances functionality
    /// - Clash detection execution
    /// - Sortable DataGrid with all clash information
    /// - Individual clash actions (Focus, Delete, Solve)
    /// </summary>
    public partial class DetectTabUserControl : UserControl
    {
        /// <summary>
        /// Default constructor for XAML designer
        /// </summary>
        public DetectTabUserControl()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Constructor that accepts a ViewModel
        /// This ensures the UserControl has access to all the clash detection functionality
        /// </summary>
        /// <param name="viewModel">MainWindowViewModel containing all the clash detection logic</param>
        public DetectTabUserControl(MainWindowViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }

        /// <summary>
        /// Method to refresh the UserControl when theme changes
        /// Called from MainWindow when theme switching occurs
        /// </summary>
        public void RefreshTheme()
        {
            InvalidateVisual();
            UpdateLayout();
        }

        public void FocusDetectionPanel()
        {
            // Focus on the first ComboBox for Category A selection
            var firstComboBox = FindName("CategoryAComboBox") as ComboBox;
            firstComboBox?.Focus();
        }

        /// <summary>
        /// Method to update theme colors programmatically - includes action button theme updates
        /// </summary>
        /// <param name="isLightTheme">True for light theme, false for dark theme</param>
        public void UpdateThemeColors(bool isLightTheme)
        {
            UpdatePanelColors(isLightTheme);
            UpdateControlPanelButtons(isLightTheme);
            UpdateDataGridElements(isLightTheme);
            UpdateDataGridActionButtons(isLightTheme); // NEW: Update action button colors

            // Force visual refresh
            InvalidateVisual();
            UpdateLayout();
        }

        /// <summary>
        /// Method to update theme colors based on different light theme styles
        /// </summary>
        /// <param name="lightThemeStyle">The specific light theme style to apply</param>
        public void UpdateThemeColors(RevitAddIn1.Themes.LightThemeStyle lightThemeStyle)
        {
            switch (lightThemeStyle)
            {
                case RevitAddIn1.Themes.LightThemeStyle.ClassicGray:
                    UpdateClassicGrayTheme();
                    break;
                case RevitAddIn1.Themes.LightThemeStyle.BlueGray:
                    UpdateBlueGrayTheme();
                    break;
                case RevitAddIn1.Themes.LightThemeStyle.WarmGray:
                    UpdateWarmGrayTheme();
                    break;
                case RevitAddIn1.Themes.LightThemeStyle.Steel:
                    UpdateSteelTheme();
                    break;
                default:
                    UpdateThemeColors(false); // Default to dark theme
                    break;
            }
        }

        /// <summary>
        /// NEW: Method to update DataGrid action button colors based on theme
        /// </summary>
        private void UpdateDataGridActionButtons(bool isLightTheme)
        {
            try
            {
                // Get the current theme colors
                var buttonColor = isLightTheme ? WpfColor.FromRgb(0x90, 0x90, 0x90) : WpfColor.FromRgb(0x2D, 0x5A, 0x5A);
                var textColor = isLightTheme ? WpfColors.Black : WpfColors.White;
                var borderColor = isLightTheme ? WpfColor.FromRgb(0x70, 0x70, 0x70) : WpfColor.FromRgb(0x1A, 0x33, 0x33);

                // Update the UserControl's resources for action button styles
                if (Resources.Contains("DataGridActionButtonBackground"))
                    Resources["DataGridActionButtonBackground"] = new SolidColorBrush(buttonColor);
                else
                    Resources.Add("DataGridActionButtonBackground", new SolidColorBrush(buttonColor));

                if (Resources.Contains("DataGridActionButtonForeground"))
                    Resources["DataGridActionButtonForeground"] = new SolidColorBrush(textColor);
                else
                    Resources.Add("DataGridActionButtonForeground", new SolidColorBrush(textColor));

                if (Resources.Contains("DataGridActionButtonBorder"))
                    Resources["DataGridActionButtonBorder"] = new SolidColorBrush(borderColor);
                else
                    Resources.Add("DataGridActionButtonBorder", new SolidColorBrush(borderColor));

                // Force DataGrid to refresh its visual tree to pick up the new colors
                ClashDataGrid?.Items.Refresh();
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating action buttons: {ex.Message}");
            }
        }

        // Individual theme update methods that call the unified approach
        private void UpdateClassicGrayTheme()
        {
            var colors = GetClassicGrayColors();
            ApplyThemeColors(colors);
        }

        private void UpdateBlueGrayTheme()
        {
            var colors = GetBlueGrayColors();
            ApplyThemeColors(colors);
        }

        private void UpdateWarmGrayTheme()
        {
            var colors = GetWarmGrayColors();
            ApplyThemeColors(colors);
        }

        private void UpdateSteelTheme()
        {
            var colors = GetSteelColors();
            ApplyThemeColors(colors);
        }

        // Unified method to apply theme colors
        private void ApplyThemeColors(ThemeColorSet colors)
        {
            // Update panel backgrounds
            ControlPanelBorder.Background = new SolidColorBrush(colors.PanelBackground);
            LinkPanelBorder.Background = new SolidColorBrush(colors.PanelBackground);

            // Update text colors
            CategoryALabel.Foreground = new SolidColorBrush(colors.TextColor);
            CategoryBLabel.Foreground = new SolidColorBrush(colors.TextColor);
            LinksLabel.Foreground = new SolidColorBrush(colors.TextColor);
            SelectAllCheckBox.Foreground = new SolidColorBrush(colors.TextColor);

            // Update button colors
            UpdateButtonColor(PreviewButton, colors.ButtonBackground, colors.ButtonHover);
            UpdateButtonColor(DetectButton, colors.ButtonBackground, colors.ButtonHover);
            UpdateButtonColor(SolveButton, colors.ButtonBackground, colors.ButtonHover);
            UpdateButtonColor(RefreshButton, colors.ButtonBackground, colors.ButtonHover);

            // Update DataGrid header colors
            UpdateDataGridHeader(colors);

            // NEW: Update action button colors with theme-specific colors
            UpdateDataGridActionButtonsWithTheme(colors);
        }

        /// <summary>
        /// NEW: Update action buttons with specific theme colors
        /// </summary>
        private void UpdateDataGridActionButtonsWithTheme(ThemeColorSet colors)
        {
            try
            {
                // Update the UserControl's resources for action button styles with theme-specific colors
                if (Resources.Contains("DataGridActionButtonBackground"))
                    Resources["DataGridActionButtonBackground"] = new SolidColorBrush(colors.ButtonBackground);
                else
                    Resources.Add("DataGridActionButtonBackground", new SolidColorBrush(colors.ButtonBackground));

                if (Resources.Contains("DataGridActionButtonForeground"))
                    Resources["DataGridActionButtonForeground"] = new SolidColorBrush(colors.TextColor);
                else
                    Resources.Add("DataGridActionButtonForeground", new SolidColorBrush(colors.TextColor));

                if (Resources.Contains("DataGridActionButtonBorder"))
                    Resources["DataGridActionButtonBorder"] = new SolidColorBrush(colors.BorderColor);
                else
                    Resources.Add("DataGridActionButtonBorder", new SolidColorBrush(colors.BorderColor));

                // Force DataGrid to refresh its visual tree
                ClashDataGrid?.Items.Refresh();
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating action buttons for theme: {ex.Message}");
            }
        }

        // Helper methods for color management
        private void UpdatePanelColors(bool isLightTheme)
        {
            var panelColor = isLightTheme ? WpfColor.FromRgb(0x90, 0x90, 0x90) : WpfColor.FromRgb(0x2D, 0x5A, 0x5A);
            var textColor = isLightTheme ? WpfColors.Black : WpfColors.White;

            ControlPanelBorder.Background = new SolidColorBrush(panelColor);
            LinkPanelBorder.Background = new SolidColorBrush(panelColor);
            CategoryALabel.Foreground = new SolidColorBrush(textColor);
            CategoryBLabel.Foreground = new SolidColorBrush(textColor);
            LinksLabel.Foreground = new SolidColorBrush(textColor);
            SelectAllCheckBox.Foreground = new SolidColorBrush(textColor);
        }

        private void UpdateControlPanelButtons(bool isLightTheme)
        {
            var buttonColor = isLightTheme ? WpfColor.FromRgb(0xB0, 0xB0, 0xB0) : WpfColor.FromRgb(0x4A, 0x7A, 0x7A);
            var hoverColor = isLightTheme ? WpfColor.FromRgb(0xA0, 0xA0, 0xA0) : WpfColor.FromRgb(0x3A, 0x6A, 0x6A);

            UpdateButtonColor(PreviewButton, buttonColor, hoverColor);
            UpdateButtonColor(DetectButton, buttonColor, hoverColor);
            UpdateButtonColor(SolveButton, buttonColor, hoverColor);
            UpdateButtonColor(RefreshButton, buttonColor, hoverColor);
        }

        private void UpdateDataGridElements(bool isLightTheme)
        {
            var headerColor = isLightTheme ? WpfColor.FromRgb(0x90, 0x90, 0x90) : WpfColor.FromRgb(0x2D, 0x5A, 0x5A);
            var headerTextColor = isLightTheme ? WpfColors.Black : WpfColors.White;
            var borderColor = isLightTheme ? WpfColor.FromRgb(0x70, 0x70, 0x70) : WpfColor.FromRgb(0x1A, 0x33, 0x33);

            var headerStyle = new Style(typeof(DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BackgroundProperty, new SolidColorBrush(headerColor)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.ForegroundProperty, new SolidColorBrush(headerTextColor)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BorderBrushProperty, new SolidColorBrush(borderColor)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.FontWeightProperty, FontWeights.Bold));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.PaddingProperty, new System.Windows.Thickness(8, 4, 8, 4)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.HeightProperty, 35.0));

            ClashDataGrid.ColumnHeaderStyle = headerStyle;
        }

        private void UpdateButtonColor(Button button, WpfColor backgroundColor, WpfColor hoverColor)
        {
            if (button?.Template is ControlTemplate template)
            {
                button.Background = new SolidColorBrush(backgroundColor);
                // Note: Hover color would need template modification for full implementation
            }
        }

        private void UpdateDataGridHeader(ThemeColorSet colors)
        {
            var headerStyle = new Style(typeof(DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BackgroundProperty, new SolidColorBrush(colors.PanelBackground)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.ForegroundProperty, new SolidColorBrush(colors.TextColor)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BorderBrushProperty, new SolidColorBrush(colors.BorderColor)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.FontWeightProperty, FontWeights.Bold));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.PaddingProperty, new System.Windows.Thickness(8, 4, 8, 4)));
            headerStyle.Setters.Add(new Setter(DataGridColumnHeader.HeightProperty, 35.0));
            ClashDataGrid.ColumnHeaderStyle = headerStyle;
        }

        // Theme color definitions
        private ThemeColorSet GetClassicGrayColors()
        {
            return new ThemeColorSet
            {
                PanelBackground = WpfColor.FromRgb(0x70, 0x70, 0x70),
                TextColor = WpfColors.Black,
                ButtonBackground = WpfColor.FromRgb(0x90, 0x90, 0x90),
                ButtonHover = WpfColor.FromRgb(0xB0, 0xB0, 0xB0),
                BorderColor = WpfColor.FromRgb(0x50, 0x50, 0x50)
            };
        }

        private ThemeColorSet GetBlueGrayColors()
        {
            return new ThemeColorSet
            {
                PanelBackground = WpfColor.FromRgb(0x60, 0x70, 0x80),
                TextColor = WpfColor.FromRgb(0x20, 0x20, 0x30),
                ButtonBackground = WpfColor.FromRgb(0x80, 0x90, 0xA0),
                ButtonHover = WpfColor.FromRgb(0x87, 0xCE, 0xFA),
                BorderColor = WpfColor.FromRgb(0x40, 0x50, 0x60)
            };
        }

        private ThemeColorSet GetWarmGrayColors()
        {
            return new ThemeColorSet
            {
                PanelBackground = WpfColor.FromRgb(0x78, 0x70, 0x68),
                TextColor = WpfColor.FromRgb(0x30, 0x28, 0x20),
                ButtonBackground = WpfColor.FromRgb(0x98, 0x90, 0x88),
                ButtonHover = WpfColor.FromRgb(0xF4, 0xA4, 0x60),
                BorderColor = WpfColor.FromRgb(0x58, 0x50, 0x48)
            };
        }

        private ThemeColorSet GetSteelColors()
        {
            return new ThemeColorSet
            {
                PanelBackground = WpfColor.FromRgb(0x68, 0x78, 0x80),
                TextColor = WpfColor.FromRgb(0x20, 0x30, 0x38),
                ButtonBackground = WpfColor.FromRgb(0x88, 0x98, 0xA0),
                ButtonHover = WpfColor.FromRgb(0x70, 0x90, 0xB0),
                BorderColor = WpfColor.FromRgb(0x48, 0x58, 0x60)
            };
        }

        // Helper class for theme color management
        private class ThemeColorSet
        {
            public WpfColor PanelBackground { get; set; }
            public WpfColor TextColor { get; set; }
            public WpfColor ButtonBackground { get; set; }
            public WpfColor ButtonHover { get; set; }
            public WpfColor BorderColor { get; set; }
        }
    }
}