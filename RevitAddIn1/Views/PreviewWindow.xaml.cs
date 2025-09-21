using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using WpfColor = System.Windows.Media.Color;
using WpfColors = System.Windows.Media.Colors;
using WpfPoint = System.Windows.Point;
using WpfLine = System.Windows.Shapes.Line;
using WpfRectangle = System.Windows.Shapes.Rectangle;
using WpfEllipse = System.Windows.Shapes.Ellipse;
using WpfPath = System.Windows.Shapes.Path;
using System.Windows.Shapes;

namespace RevitAddin1.Views
{
    public partial class PreviewWindow : Window
    {
        public PreviewWindow(string categoryA, string categoryB)
        {
            InitializeComponent();
            Title = $"Distance Preview - {categoryA} vs {categoryB}";

            DiagramCanvas.Width = 1200;
            DiagramCanvas.Height = 600;

            CreateSimpleVisualization(categoryA, categoryB);
            AnimateEntrance();
        }

        private void CreateSimpleVisualization(string categoryA, string categoryB)
        {
            DiagramCanvas.Children.Clear();

            // White background
            var background = new WpfRectangle
            {
                Width = DiagramCanvas.Width,
                Height = DiagramCanvas.Height,
                Fill = Brushes.White
            };
            DiagramCanvas.Children.Add(background);

            // Header with proper spacing
            var headerBg = new WpfRectangle
            {
                Width = 1000,
                Height = 60,  // Made taller
                Fill = new SolidColorBrush(WpfColor.FromRgb(25, 42, 86))
            };
            Canvas.SetLeft(headerBg, 100);
            Canvas.SetTop(headerBg, 20);
            DiagramCanvas.Children.Add(headerBg);

            CreateTextAbsolute("DISTANCE CALCULATION PREVIEW", 600, 40, 18, Brushes.White, true);
            CreateTextAbsolute($"Category A: {categoryA}  |  Category B: {categoryB}", 600, 90, 12, Brushes.Black, false);

            if (categoryA == "Beam")
            {
                CreateBeamPreview();
            }
            else
            {
                CreateWallPreview(categoryA);
            }
        }

        private void CreateBeamPreview()
        {
            CreateTextAbsolute("BEAM DISTANCE CALCULATIONS", 600, 120, 16, Brushes.Black, true);

            // Beam dimensions and positioning - more spaced out
            double beamWidth = 400;
            double beamHeight = 60;
            double beamX = 400;  // Fixed position
            double beamY = 180;   // Moved further down to avoid overlap

            var beam = new WpfRectangle
            {
                Width = beamWidth,
                Height = beamHeight,
                Fill = new SolidColorBrush(WpfColor.FromRgb(180, 180, 180)),
                Stroke = new SolidColorBrush(WpfColor.FromRgb(120, 120, 120)),
                StrokeThickness = 2
            };
            Canvas.SetLeft(beam, beamX);
            Canvas.SetTop(beam, beamY);
            DiagramCanvas.Children.Add(beam);

            // Opening - smaller and centered
            double openingX = beamX + 160;
            double openingY = beamY + 15;
            double openingWidth = 60;
            double openingHeight = 30;

            var opening = new WpfRectangle
            {
                Width = openingWidth,
                Height = openingHeight,
                Fill = new SolidColorBrush(WpfColor.FromRgb(100, 100, 100)),
                Stroke = new SolidColorBrush(WpfColor.FromRgb(60, 60, 60)),
                StrokeThickness = 1
            };
            Canvas.SetLeft(opening, openingX);
            Canvas.SetTop(opening, openingY);
            DiagramCanvas.Children.Add(opening);

            CreateTextAbsolute("OPENING", openingX + openingWidth / 2, openingY + openingHeight / 2, 9, Brushes.White, true);

            var blueBrush = new SolidColorBrush(WpfColor.FromRgb(30, 144, 255));
            var redBrush = new SolidColorBrush(WpfColor.FromRgb(220, 20, 60));

            // DISTANCE 1: Horizontal line above beam with more spacing
            double d1Y = beamY - 15;
            CreateHorizontalDimension(beamX, d1Y, openingX, d1Y, blueBrush);
            CreateTextAbsolute("DISTANCE 1", (beamX + openingX) / 2, d1Y - 15, 11, blueBrush, true);

            // DISTANCE 2: Horizontal line above beam
            double d2Y = beamY - 15;
            CreateHorizontalDimension(openingX + openingWidth, d2Y, beamX + beamWidth, d2Y, blueBrush);
            CreateTextAbsolute("DISTANCE 2", ((openingX + openingWidth) + (beamX + beamWidth)) / 2, d2Y - 15, 11, blueBrush, true);

            // DISTANCE 3: Vertical line from top of beam to top of opening (centered above opening)
            double d3X = openingX + (openingWidth / 2);
            CreateVerticalDimension(d3X, beamY, d3X, openingY, blueBrush);
            CreateTextAbsolute("DISTANCE 3", d3X + 50, (beamY + openingY) / 2, 11, blueBrush, true);

            // LENGTH 1: Vertical line to the left of opening
            double l1X = openingX - 40;
            CreateVerticalDimension(l1X, openingY, l1X, openingY + openingHeight, redBrush);
            CreateTextAbsolute("LENGTH 1", l1X - 50, openingY + openingHeight / 2, 11, redBrush, true);

            // LENGTH 2: Horizontal line below beam
            double l2Y = beamY + beamHeight + 40;
            CreateHorizontalDimension(openingX, l2Y, openingX + openingWidth, l2Y, redBrush);
            CreateTextAbsolute("LENGTH 2", openingX + openingWidth / 2, l2Y + 20, 11, redBrush, true);

            // Create explanation section with proper spacing
            CreateBeamExplanationSection(350);
        }

        private void CreateWallPreview(string categoryA)
        {
            CreateTextAbsolute($"{categoryA.ToUpper()} DISTANCE CALCULATIONS", 600, 120, 16, Brushes.Black, true);

            // Wall dimensions
            double wallX = 400;
            double wallY = 170;
            double wallWidth = 300;
            double wallHeight = 60;

            var wall = new WpfRectangle
            {
                Width = wallWidth,
                Height = wallHeight,
                Fill = new SolidColorBrush(WpfColor.FromRgb(180, 180, 180)),
                Stroke = new SolidColorBrush(WpfColor.FromRgb(120, 120, 120)),
                StrokeThickness = 2
            };
            Canvas.SetLeft(wall, wallX);
            Canvas.SetTop(wall, wallY);
            DiagramCanvas.Children.Add(wall);

            CreateTextAbsolute($"{categoryA.ToUpper()}", wallX + wallWidth / 2, wallY - 20, 12, Brushes.Black, true);

            // Opening in wall
            double openingX = wallX + 120;
            double openingY = wallY + 15;
            double openingWidth = 50;
            double openingHeight = 30;

            var opening = new WpfRectangle
            {
                Width = openingWidth,
                Height = openingHeight,
                Fill = new SolidColorBrush(WpfColor.FromRgb(100, 100, 100)),
                Stroke = new SolidColorBrush(WpfColor.FromRgb(60, 60, 60)),
                StrokeThickness = 1
            };
            Canvas.SetLeft(opening, openingX);
            Canvas.SetTop(opening, openingY);
            DiagramCanvas.Children.Add(opening);

            CreateTextAbsolute("CLASH", openingX + openingWidth / 2, openingY + openingHeight / 2, 9, Brushes.White, true);

            var redBrush = new SolidColorBrush(WpfColor.FromRgb(220, 20, 60));

            // LENGTH 1: Vertical line to the left
            double l1X = openingX - 40;
            CreateVerticalDimension(l1X, openingY, l1X, openingY + openingHeight, redBrush);
            CreateTextAbsolute("LENGTH 1", l1X - 50, openingY + openingHeight / 2, 11, redBrush, true);

            // LENGTH 2: Horizontal line below - moved up to avoid text overlap
            double l2Y = wallY + wallHeight + 25;
            CreateHorizontalDimension(openingX, l2Y, openingX + openingWidth, l2Y, redBrush);
            CreateTextAbsolute("LENGTH 2", openingX + openingWidth / 2, l2Y + 15, 11, redBrush, true);

            // Create explanation section
            CreateWallExplanationSection(290, categoryA);
        }

        private void CreateHorizontalDimension(double x1, double y, double x2, double y2, SolidColorBrush brush)
        {
            // Main line
            var line = new WpfLine { X1 = x1, Y1 = y, X2 = x2, Y2 = y2, Stroke = brush, StrokeThickness = 2 };
            DiagramCanvas.Children.Add(line);

            // Left arrow
            var arrowLeft = new WpfPath { Fill = brush };
            arrowLeft.Data = Geometry.Parse($"M {x1},{y} L {x1 + 8},{y - 4} L {x1 + 8},{y + 4} Z");
            DiagramCanvas.Children.Add(arrowLeft);

            // Right arrow
            var arrowRight = new WpfPath { Fill = brush };
            arrowRight.Data = Geometry.Parse($"M {x2},{y2} L {x2 - 8},{y2 - 4} L {x2 - 8},{y2 + 4} Z");
            DiagramCanvas.Children.Add(arrowRight);
        }

        private void CreateVerticalDimension(double x, double y1, double x2, double y2, SolidColorBrush brush)
        {
            // Main line
            var line = new WpfLine { X1 = x, Y1 = y1, X2 = x2, Y2 = y2, Stroke = brush, StrokeThickness = 2 };
            DiagramCanvas.Children.Add(line);

            // Top arrow
            var arrowTop = new WpfPath { Fill = brush };
            arrowTop.Data = Geometry.Parse($"M {x},{y1} L {x - 4},{y1 + 8} L {x + 4},{y1 + 8} Z");
            DiagramCanvas.Children.Add(arrowTop);

            // Bottom arrow
            var arrowBottom = new WpfPath { Fill = brush };
            arrowBottom.Data = Geometry.Parse($"M {x2},{y2} L {x2 - 4},{y2 - 8} L {x2 + 4},{y2 - 8} Z");
            DiagramCanvas.Children.Add(arrowBottom);
        }

        private void CreateTextAbsolute(string text, double x, double y, int fontSize, Brush brush, bool isBold)
        {
            var textBlock = new TextBlock
            {
                Text = text,
                FontSize = fontSize,
                FontWeight = isBold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = brush,
                FontFamily = new FontFamily("Segoe UI"),
                TextAlignment = TextAlignment.Center
            };

            // Force measurement
            textBlock.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            textBlock.Arrange(new Rect(textBlock.DesiredSize));

            // Position absolutely - center the text on the coordinates
            Canvas.SetLeft(textBlock, x - textBlock.DesiredSize.Width / 2);
            Canvas.SetTop(textBlock, y - textBlock.DesiredSize.Height / 2);
            DiagramCanvas.Children.Add(textBlock);
        }

        private void CreateBeamExplanationSection(double startY)
        {
            // Title
            CreateTextAbsolute("Key Points for Beam Distance Calculations:", 600, startY, 14, Brushes.Black, true);

            // Background box for explanations
            var background = new WpfRectangle
            {
                Width = 800,
                Height = 120,
                Fill = new SolidColorBrush(WpfColor.FromArgb(240, 248, 248, 255)),
                Stroke = new SolidColorBrush(WpfColor.FromRgb(100, 149, 237)),
                StrokeThickness = 2
            };
            Canvas.SetLeft(background, 200);
            Canvas.SetTop(background, startY + 20);
            DiagramCanvas.Children.Add(background);

            // Explanation points with proper vertical spacing
            CreateTextAbsolute("• Distance 1: From beam start point to clash center", 600, startY + 50, 12, Brushes.DarkBlue, false);
            CreateTextAbsolute("• Distance 2: From clash center to beam end point", 600, startY + 70, 12, Brushes.DarkBlue, false);
            CreateTextAbsolute("• Distance 3: Vertical distance from beam to clash center", 600, startY + 90, 12, Brushes.DarkBlue, false);
            CreateTextAbsolute("• All distances calculated in millimeters for precision", 600, startY + 110, 12, Brushes.DarkBlue, false);
        }

        private void CreateWallExplanationSection(double startY, string categoryA)
        {
            // Title
            CreateTextAbsolute($"For {categoryA} elements:", 600, startY, 14, Brushes.Black, true);

            // Background box
            var background = new WpfRectangle
            {
                Width = 800,
                Height = 120,
                Fill = new SolidColorBrush(WpfColor.FromArgb(240, 255, 248, 248)),
                Stroke = new SolidColorBrush(WpfColor.FromRgb(220, 20, 60)),
                StrokeThickness = 2
            };
            Canvas.SetLeft(background, 200);
            Canvas.SetTop(background, startY + 20);
            DiagramCanvas.Children.Add(background);

            // Explanation points with proper spacing
            CreateTextAbsolute("DISTANCE 1 = 0mm (No start point)", 600, startY + 50, 12, new SolidColorBrush(WpfColor.FromRgb(220, 20, 60)), false);
            CreateTextAbsolute("DISTANCE 2 = 0mm (No end point)", 600, startY + 70, 12, new SolidColorBrush(WpfColor.FromRgb(220, 20, 60)), false);
            CreateTextAbsolute("DISTANCE 3 = 0mm (No reference needed)", 600, startY + 90, 12, new SolidColorBrush(WpfColor.FromRgb(220, 20, 60)), false);
            CreateTextAbsolute("Only LENGTH 1 and LENGTH 2 matter for opening size", 600, startY + 110, 13, new SolidColorBrush(WpfColor.FromRgb(30, 144, 255)), true);
        }

        private void AnimateEntrance()
        {
            var fadeIn = new DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromSeconds(0.8) };
            DiagramCanvas.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var fadeOut = new DoubleAnimation { From = 1, To = 0, Duration = TimeSpan.FromSeconds(0.3) };
            fadeOut.Completed += (s, args) => Close();
            DiagramCanvas.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }
    }
}