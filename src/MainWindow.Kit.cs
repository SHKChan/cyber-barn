using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace CyberBarn
{
    public partial class MainWindow
    {
        // Crisp 24x24 Lucide-style vector icon paths
        private const string ICO_EYE = "M2,12 C4.5,7.5 8,5.5 12,5.5 C16,5.5 19.5,7.5 22,12 C19.5,16.5 16,18.5 12,18.5 C8,18.5 4.5,16.5 2,12 Z M12,9 A3,3 0 1,0 12,15 A3,3 0 1,0 12,9";
        private const string ICO_EYE_OFF = "M3,3 L21,21 M10.5,10.7 A2.5,2.5 0 0,0 13.3,13.5 M6.5,6.8 C4.5,8.2 3,10 2,12 C4.5,16.5 8,18.5 12,18.5 C13.8,18.5 15.5,18 17,17.1 M10,5.7 C10.6,5.6 11.3,5.5 12,5.5 C16,5.5 19.5,7.5 22,12 C21.2,13.5 20.1,14.8 18.8,15.8";
        private const string ICO_GHOST = "M9,10 L9,10.2 M15,10 L15,10.2 M12,3 C7.6,3 4,6.6 4,11 L4,20 L7,18 L9.5,20 L12,18 L14.5,20 L17,18 L20,20 L20,11 C20,6.6 16.4,3 12,3 Z";
        private const string ICO_COFFEE = "M4,8 L16,8 L16,15 C16,17.8 13.8,20 11,20 L9,20 C6.2,20 4,17.8 4,15 Z M16,10 L18.5,10 C19.9,10 21,11.1 21,12.5 C21,13.9 19.9,15 18.5,15 L16,15 M7,4 L7,6 M10,3 L10,6 M13,4 L13,6";
        private const string ICO_SETTINGS = "M12,8.5 A3.5,3.5 0 1,0 12,15.5 A3.5,3.5 0 1,0 12,8.5 M12,3 L12,5.5 M12,18.5 L12,21 M3,12 L5.5,12 M18.5,12 L21,12 M5.6,5.6 L7.4,7.4 M16.6,16.6 L18.4,18.4 M18.4,5.6 L16.6,7.4 M7.4,16.6 L5.6,18.4";
        private const string ICO_CAT = "M4,20 L4,9 L7,4 L9.5,8 L14.5,8 L17,4 L20,9 L20,20 Z M9,13 L9,13.2 M15,13 L15,13.2 M10.5,16 C11.3,16.8 12.7,16.8 13.5,16";
        private const string ICO_MOUSE = "M12,3 C8.7,3 6,5.7 6,9 L6,15 C6,18.3 8.7,21 12,21 C15.3,21 18,18.3 18,15 L18,9 C18,5.7 15.3,3 12,3 Z M12,7 L12,11";
        private const string ICO_KEYBOARD = "M3,6 L21,6 C21.6,6 22,6.4 22,7 L22,17 C22,17.6 21.6,18 21,18 L3,18 C2.4,18 2,17.6 2,17 L2,7 C2,6.4 2.4,6 3,6 Z M6,10 L7.2,10 M10,10 L11.2,10 M14,10 L15.2,10 M17.8,10 L18.5,10 M7,14 L17,14";
        private const string ICO_HEADSET = "M4,15 L4,12 C4,7.6 7.6,4 12,4 C16.4,4 20,7.6 20,12 L20,15 M4,14 L6.5,14 C7.3,14 8,14.7 8,15.5 L8,18.5 C8,19.3 7.3,20 6.5,20 L5.5,20 C4.7,20 4,19.3 4,18.5 Z M20,14 L17.5,14 C16.7,14 16,14.7 16,15.5 L16,18.5 C16,19.3 16.7,20 17.5,20 L18.5,20 C19.3,20 20,19.3 20,18.5 Z";
        private const string ICO_GAMEPAD = "M6,9 L18,9 C20.2,9 22,10.8 22,13 L21.2,17 C20.9,18.4 19.6,19 18.5,18.2 L16,16 L8,16 L5.5,18.2 C4.4,19 3.1,18.4 2.8,17 L2,13 C2,10.8 3.8,9 6,9 Z M7,12.5 L10,12.5 M8.5,11 L8.5,14 M15.5,12 L15.7,12 M17.5,13.5 L17.7,13.5";
        private const string ICO_BOLT = "M13,2 L5,13 L11,13 L10,22 L19,10 L13,10 Z";
        private const string ICO_BATTERY = "M3,8 L18,8 C18.6,8 19,8.4 19,9 L19,15 C19,15.6 18.6,16 18,16 L3,16 C2.4,16 2,15.6 2,15 L2,9 C2,8.4 2.4,8 3,8 Z M21,10.5 L21,13.5";
        private const string ICO_VOL_HIGH = "M4,9.5 L8,9.5 L13,5 L13,19 L8,14.5 L4,14.5 Z M16.5,8.5 C17.8,9.8 18.5,11 18.5,12 C18.5,13 17.8,14.2 16.5,15.5 M19.2,6 C21,7.8 21.8,9.8 21.8,12 C21.8,14.2 21,16.2 19.2,18";
        private const string ICO_VOL_LOW = "M4,9.5 L8,9.5 L13,5 L13,19 L8,14.5 L4,14.5 Z M16.5,9 C17.6,10 18.2,11 18.2,12 C18.2,13 17.6,14 16.5,15";
        private const string ICO_VOL_MUTE = "M4,9.5 L8,9.5 L13,5 L13,19 L8,14.5 L4,14.5 Z M16.5,9.5 L21.5,14.5 M21.5,9.5 L16.5,14.5";
        private const string ICO_PREV = "M6,6 L6,18 M18,6 L10,12 L18,18 Z";
        private const string ICO_PLAY_PAUSE = "M4.5,6 L11.5,12 L4.5,18 Z M15,6 L15,18 M19.5,6 L19.5,18";
        private const string ICO_NEXT = "M18,6 L18,18 M6,6 L14,12 L6,18 Z";
        private const string ICO_NOTE = "M5,3 L19,3 C20.1,3 21,3.9 21,5 L21,15 L15,21 L5,21 C3.9,21 3,20.1 3,19 L3,5 C3,3.9 3.9,3 5,3 Z M15,21 L15,15 L21,15 M8,9 L16,9 M8,13 L12,13";
        private const string ICO_CLEAN = "M9,3.5 L15,3.5 L15,6.5 L9,6.5 Z M9,5 L6,5 C5.4,5 5,5.4 5,6 L5,19.5 C5,20.1 5.4,20.5 6,20.5 L18,20.5 C18.6,20.5 19,20.1 19,19.5 L19,6 C19,5.4 18.6,5 18,5 L15,5 M8.5,13 L11,15.5 L16,10.5";
        private const string ICO_TIMER = "M12,6 A7,7 0 1,0 12,20 A7,7 0 1,0 12,6 M12,10 L12,13 L14.5,14.5 M9.5,3 L14.5,3";
        private const string ICO_FOCUS = "M4,10.5 L4,13.5 M8,7.5 L8,16.5 M12,4.5 L12,19.5 M16,7.5 L16,16.5 M20,10.5 L20,13.5";
        private const string ICO_DICE = "M5,4 L19,4 C19.6,4 20,4.4 20,5 L20,19 C20,19.6 19.6,20 19,20 L5,20 C4.4,20 4,19.6 4,19 L4,5 C4,4.4 4.4,4 5,4 Z M8.5,8.5 L8.7,8.5 M15.3,8.5 L15.5,8.5 M11.9,12 L12.1,12 M8.5,15.5 L8.7,15.5 M15.3,15.5 L15.5,15.5";
        private const string ICO_CLOCK = "M12,3 A9,9 0 1,0 12,21 A9,9 0 1,0 12,3 M12,7 L12,12 L15.5,14";
        private const string ICO_CALENDAR = "M4,6 L20,6 C20.6,6 21,6.4 21,7 L21,19 C21,19.6 20.6,20 20,20 L4,20 C3.4,20 3,19.6 3,19 L3,7 C3,6.4 3.4,6 4,6 Z M8,3 L8,6 M16,3 L16,6 M3,10 L21,10 M8,14.5 L10,14.5 M14,14.5 L16,14.5";
        private const string ICO_BOSS = "M3,12 L21,12 M5,12 L7,6 L12,8 L17,6 L19,12 M7.5,14.5 A2,2 0 1,0 7.5,18.5 A2,2 0 1,0 7.5,14.5 M16.5,14.5 A2,2 0 1,0 16.5,18.5 A2,2 0 1,0 16.5,14.5";
        private const string ICO_CLOSE = "M6,6 L18,18 M18,6 L6,18";
        private const string ICO_PLUS = "M12,5 L12,19 M5,12 L19,12";
        private const string ICO_REFRESH = "M20,11 A8,8 0 1,0 18,17 M20,5 L20,11 L14,11";
        private const string ICO_PIN = "M9,4 L15,4 M10,4 L10,10 L7,13 L17,13 L14,10 L14,4 M12,13 L12,20";
        private const string ICO_CHECK = "M5,12.5 L10,17 L19,7.5";
        private const string ICO_TRASH = "M4,7 L20,7 M9,7 L9,4.5 L15,4.5 L15,7 M6.5,7 L7.5,20 L16.5,20 L17.5,7 M10,11 L10,16 M14,11 L14,16";
        private const string ICO_EDIT = "M4,20 L8,19 L19,8 L16,5 L5,16 Z M14,7 L17,10";
        private const string ICO_SPARK = "M12,3 L13.8,9.2 L20,11 L13.8,12.8 L12,19 L10.2,12.8 L4,11 L10.2,9.2 Z";
        private const string ICO_LIST = "M8,6 L20,6 M8,12 L20,12 M8,18 L20,18 M4,6 L4.2,6 M4,12 L4.2,12 M4,18 L4.2,18";
        private const string ICO_CHIP = "M7,7 L17,7 L17,17 L7,17 Z M10,3 L10,7 M14,3 L14,7 M10,17 L10,21 M14,17 L14,21 M3,10 L7,10 M3,14 L7,14 M17,10 L21,10 M17,14 L21,14";
        private const string ICO_PALETTE = "M12,3 C7,3 3,7 3,12 C3,16.5 6.5,20 11,20 C12.2,20 12.6,19 12,18 C11.2,16.8 12,15.5 13.5,15.5 L16,15.5 C18.8,15.5 21,13.3 21,10.5 C21,6.4 17,3 12,3 Z M7.5,11 L7.7,11 M10.5,7.5 L10.7,7.5 M15,7.5 L15.2,7.5";
        private const string ICO_WALLET = "M4,7 L18,7 C19.1,7 20,7.9 20,9 L20,18 C20,19.1 19.1,20 18,20 L6,20 C4.9,20 4,19.1 4,18 L4,7 L15,4 L16,7 M16,13.5 L16.2,13.5";

        private static void SetFastTooltip(DependencyObject obj, string text)
        {
            ToolTipService.SetToolTip(obj, text);
            ToolTipService.SetInitialShowDelay(obj, 260);
            ToolTipService.SetShowDuration(obj, 15000);
        }

        private UIElement MakeVectorIcon(string pathData, double size, string colorTag)
        {
            Canvas canvas = new Canvas();
            canvas.Width = 24;
            canvas.Height = 24;

            System.Windows.Shapes.Path p = new System.Windows.Shapes.Path();
            p.Data = Geometry.Parse(pathData);
            p.StrokeThickness = 2.0;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            p.StrokeLineJoin = PenLineJoin.Round;
            p.Fill = Brushes.Transparent;
            p.Tag = colorTag;

            Color c = _fgPrimaryCol;
            if (colorTag == "icon-muted") c = _fgMutedCol;
            else if (colorTag == "icon-accent") c = _accentTextCol;
            else if (colorTag == "icon-white") c = Colors.White;
            p.Stroke = new SolidColorBrush(c);
            if (colorTag == "icon-onaccent") p.Stroke = (Brush)FindBrush("CB.OnAccent", Colors.White);

            canvas.Children.Add(p);

            Viewbox vb = new Viewbox();
            vb.Width = size;
            vb.Height = size;
            vb.Stretch = Stretch.Uniform;
            vb.Child = canvas;
            vb.VerticalAlignment = VerticalAlignment.Center;
            vb.HorizontalAlignment = HorizontalAlignment.Center;
            return vb;
        }

        /// <summary>Rounded button with a soft hover lift and press-shrink.</summary>
        private static Style CreateRoundedButtonStyle()
        {
            Style style = new Style(typeof(Button));
            ControlTemplate tpl = new ControlTemplate(typeof(Button));

            FrameworkElementFactory root = new FrameworkElementFactory(typeof(Grid));
            root.Name = "root";
            root.SetValue(UIElement.RenderTransformOriginProperty, new Point(0.5, 0.5));
            root.SetValue(UIElement.RenderTransformProperty, new ScaleTransform(1, 1));
            root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);

            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));

            FrameworkElementFactory hv = new FrameworkElementFactory(typeof(Border));
            hv.Name = "hv";
            hv.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            hv.SetResourceReference(Border.BackgroundProperty, "CB.BtnHover");
            hv.SetValue(UIElement.OpacityProperty, 0.0);
            hv.SetValue(UIElement.IsHitTestVisibleProperty, false);

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Button.PaddingProperty));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Button.HorizontalContentAlignmentProperty));
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            root.AppendChild(bd);
            root.AppendChild(hv);
            root.AppendChild(cp);
            tpl.VisualTree = root;

            Trigger hoverT = new Trigger();
            hoverT.Property = UIElement.IsMouseOverProperty;
            hoverT.Value = true;
            hoverT.Setters.Add(new Setter(UIElement.OpacityProperty, 0.6, "hv"));
            tpl.Triggers.Add(hoverT);

            Trigger pressed = new Trigger();
            pressed.Property = ButtonBase.IsPressedProperty;
            pressed.Value = true;
            pressed.Setters.Add(new Setter(UIElement.RenderTransformProperty, new ScaleTransform(0.95, 0.95), "root"));
            pressed.Setters.Add(new Setter(UIElement.OpacityProperty, 0.9, "hv"));
            tpl.Triggers.Add(pressed);

            Trigger disabled = new Trigger();
            disabled.Property = UIElement.IsEnabledProperty;
            disabled.Value = false;
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "root"));
            tpl.Triggers.Add(disabled);

            style.Setters.Add(new Setter(Control.TemplateProperty, tpl));
            style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
            style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
            return style;
        }

        private Button MakeIconMiniBtn(string pathData, string tip, Action onClick)
        {
            Button b = new Button();
            b.Content = MakeVectorIcon(pathData, 14, "icon-stroke");
            SetFastTooltip(b, tip);
            b.Width = 28;
            b.Height = 28;
            b.Margin = new Thickness(4, 0, 0, 0);
            b.Padding = new Thickness(0);
            b.Cursor = Cursors.Hand;
            b.BorderThickness = new Thickness(1);
            b.Style = _roundedBtnStyle;
            b.Tag = "0";
            b.Click += delegate(object s, RoutedEventArgs e) { onClick(); };
            return b;
        }

        private Button MakeGhostIconBtn(string pathData, double size, string tip, Action onClick)
        {
            Button b = new Button();
            b.Content = MakeVectorIcon(pathData, size, "icon-muted");
            if (!string.IsNullOrEmpty(tip)) SetFastTooltip(b, tip);
            b.Width = size + 10;
            b.Height = size + 10;
            b.Padding = new Thickness(0);
            b.Cursor = Cursors.Hand;
            b.BorderThickness = new Thickness(0);
            b.Background = Brushes.Transparent;
            b.Style = _roundedBtnStyle;
            b.Tag = "ghost";
            b.Click += delegate(object s, RoutedEventArgs e) { onClick(); };
            return b;
        }

        private Button MakeIconMediaBtn(string pathData, string tip, Action onClick)
        {
            Button b = new Button();
            b.Content = MakeVectorIcon(pathData, 14, "icon-stroke");
            SetFastTooltip(b, tip);
            b.Height = 30;
            b.Margin = new Thickness(3, 0, 3, 0);
            b.Cursor = Cursors.Hand;
            b.BorderThickness = new Thickness(1);
            b.Style = _roundedBtnStyle;
            b.Tag = "0";
            b.Click += delegate(object s, RoutedEventArgs e) { onClick(); };
            return b;
        }

        /// <summary>Vertical tile: icon over label.</summary>
        private Button MakeQuickActionBtn(string pathData, string label, string tip, Action onClick)
        {
            Button b = new Button();
            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Vertical;
            sp.HorizontalAlignment = HorizontalAlignment.Center;
            sp.VerticalAlignment = VerticalAlignment.Center;

            UIElement ico = MakeVectorIcon(pathData, 17, "icon-stroke");
            ((FrameworkElement)ico).Margin = new Thickness(0, 0, 0, 3);
            TextBlock tb = new TextBlock();
            tb.Text = label;
            tb.FontSize = 10.5;
            tb.FontWeight = FontWeights.SemiBold;
            tb.HorizontalAlignment = HorizontalAlignment.Center;
            tb.Tag = "primary";

            sp.Children.Add(ico);
            sp.Children.Add(tb);

            b.Content = sp;
            SetFastTooltip(b, tip);
            b.Height = 50;
            b.Margin = new Thickness(3, 0, 3, 0);
            b.Padding = new Thickness(2);
            b.Cursor = Cursors.Hand;
            b.BorderThickness = new Thickness(1);
            b.Style = _roundedBtnStyle;
            b.Tag = "0";
            b.Click += delegate(object s, RoutedEventArgs e) { onClick(); };
            return b;
        }

        private Button MakeTextBtn(string text, string tip, Action onClick)
        {
            Button b = new Button();
            b.Content = text;
            if (!string.IsNullOrEmpty(tip)) SetFastTooltip(b, tip);
            b.Height = 28;
            b.MinWidth = 52;
            b.Margin = new Thickness(4, 0, 4, 0);
            b.Padding = new Thickness(12, 0, 12, 0);
            b.FontSize = 11.5;
            b.FontWeight = FontWeights.SemiBold;
            b.Cursor = Cursors.Hand;
            b.BorderThickness = new Thickness(1);
            b.Style = _roundedBtnStyle;
            b.Tag = "0";
            b.Click += delegate(object s, RoutedEventArgs e) { onClick(); };
            return b;
        }

        private Button MakePrimaryBtn(string text, string iconPath, string tip, Action onClick)
        {
            Button b = new Button();
            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            if (iconPath != null)
            {
                UIElement ico = MakeVectorIcon(iconPath, 13, "icon-onaccent");
                ((FrameworkElement)ico).Margin = new Thickness(0, 0, 6, 0);
                sp.Children.Add(ico);
            }
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontSize = 12;
            tb.FontWeight = FontWeights.Bold;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.Tag = "on-accent";
            sp.Children.Add(tb);
            b.Content = sp;
            if (!string.IsNullOrEmpty(tip)) SetFastTooltip(b, tip);
            b.Height = 32;
            b.Padding = new Thickness(16, 0, 16, 0);
            b.Margin = new Thickness(4, 0, 4, 0);
            b.Cursor = Cursors.Hand;
            b.BorderThickness = new Thickness(0);
            b.Style = _roundedBtnStyle;
            b.Background = AccentGrad();
            b.Tag = "primary-btn";
            b.Click += delegate(object s, RoutedEventArgs e) { onClick(); };
            return b;
        }

        private void SetButtonSelected(Button btn, bool selected)
        {
            if (btn == null) return;
            string want = selected ? "1" : "0";
            if (!want.Equals(btn.Tag))
            {
                btn.Tag = want;
                btn.Background = new SolidColorBrush(selected ? _btnHoverCol : _btnBgCol);
                btn.BorderBrush = new SolidColorBrush(selected ? _accentCol : _btnBorderCol);
            }
        }

        private Border MakeHelpBadge(string helpText)
        {
            Border b = new Border();
            b.Width = 15;
            b.Height = 15;
            b.CornerRadius = new CornerRadius(8);
            b.Margin = new Thickness(5, 0, 0, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.Cursor = Cursors.Help;
            b.Tag = "badge";
            b.Background = new SolidColorBrush(_badgeBgCol);
            TextBlock q = new TextBlock();
            q.Text = "?";
            q.FontSize = 10;
            q.FontWeight = FontWeights.Bold;
            q.HorizontalAlignment = HorizontalAlignment.Center;
            q.VerticalAlignment = VerticalAlignment.Center;
            q.Tag = "accent-text";
            b.Child = q;
            SetFastTooltip(b, helpText);
            return b;
        }

        /// <summary>Small caption row: [icon] TITLE ............ [right]</summary>
        private DockPanel MakeSectionLabel(string iconPath, string title, UIElement right)
        {
            DockPanel dp = new DockPanel();
            dp.LastChildFill = true;
            dp.Margin = new Thickness(2, 0, 2, 7);
            if (right != null)
            {
                DockPanel.SetDock(right, Dock.Right);
                dp.Children.Add(right);
            }
            StackPanel left = new StackPanel();
            left.Orientation = Orientation.Horizontal;
            left.VerticalAlignment = VerticalAlignment.Center;
            if (iconPath != null)
            {
                UIElement ico = MakeVectorIcon(iconPath, 12.5, "icon-accent");
                ((FrameworkElement)ico).Margin = new Thickness(0, 0, 6, 0);
                left.Children.Add(ico);
            }
            TextBlock t = new TextBlock();
            t.Text = title;
            t.FontSize = 11;
            t.FontWeight = FontWeights.Bold;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Tag = "muted";
            left.Children.Add(t);
            dp.Children.Add(left);
            return dp;
        }

        private Border MakeSectionCard()
        {
            Border b = new Border();
            b.CornerRadius = new CornerRadius(16);
            b.BorderThickness = new Thickness(1);
            b.Padding = new Thickness(11, 9, 11, 10);
            b.Margin = new Thickness(0, 0, 0, 9);
            b.Background = new SolidColorBrush(_surfaceCol);
            b.BorderBrush = new SolidColorBrush(_surfaceBorderCol);
            return b;
        }

        private TextBlock MakeText(string text, double size, string tag, FontWeight weight)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontSize = size;
            tb.FontWeight = weight;
            tb.Tag = tag;
            tb.VerticalAlignment = VerticalAlignment.Center;
            Color c = tag == "muted" ? _fgMutedCol : (tag == "faint" ? _fgFaintCol : (tag == "accent-text" ? _accentTextCol : _fgPrimaryCol));
            tb.Foreground = new SolidColorBrush(c);
            return tb;
        }

        private TextBlock MakeHintText(string text)
        {
            TextBlock tb = MakeText(text, 10.5, "muted", FontWeights.Normal);
            tb.Margin = new Thickness(0, 3, 0, 2);
            tb.TextWrapping = TextWrapping.Wrap;
            tb.LineHeight = 15;
            return tb;
        }

        private Grid MakeFormRow(string label, UIElement rightContent)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(0, 4, 0, 4);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(84) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock lbl = MakeText(label, 11.5, "muted", FontWeights.Medium);
            lbl.VerticalAlignment = VerticalAlignment.Top;
            lbl.Margin = new Thickness(0, 5, 6, 0);
            Grid.SetColumn(lbl, 0);
            g.Children.Add(lbl);

            FrameworkElement fe = rightContent as FrameworkElement;
            if (fe != null && fe.VerticalAlignment == VerticalAlignment.Stretch) fe.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(rightContent, 1);
            g.Children.Add(rightContent);
            return g;
        }

        /// <summary>Settings line with a switch on the right.</summary>
        private Grid MakeToggleRow(string title, string hint, bool isOn, Action<bool> onChange)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(0, 5, 0, 5);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel txt = new StackPanel();
            txt.VerticalAlignment = VerticalAlignment.Center;
            TextBlock t = MakeText(title, 12, "primary", FontWeights.SemiBold);
            txt.Children.Add(t);
            if (!string.IsNullOrEmpty(hint))
            {
                TextBlock h = MakeHintText(hint);
                h.Margin = new Thickness(0, 1, 8, 0);
                txt.Children.Add(h);
            }
            Grid.SetColumn(txt, 0);
            g.Children.Add(txt);

            CheckBox sw = new CheckBox();
            sw.IsChecked = isOn;
            sw.VerticalAlignment = VerticalAlignment.Center;
            sw.Checked += delegate(object s, RoutedEventArgs e) { onChange(true); };
            sw.Unchecked += delegate(object s, RoutedEventArgs e) { onChange(false); };
            Grid.SetColumn(sw, 1);
            g.Children.Add(sw);
            return g;
        }

        private Slider MakeSlider(double min, double max, double value, double width)
        {
            Slider s = new Slider();
            s.Minimum = min;
            s.Maximum = max;
            s.Value = value;
            if (width > 0) s.Width = width;
            s.VerticalAlignment = VerticalAlignment.Center;
            s.IsMoveToPointEnabled = true;
            return s;
        }

        /// <summary>Slider + live value label on one row.</summary>
        private StackPanel MakeSliderRow(double min, double max, double value, Func<double, string> fmt, Action<double> onChange)
        {
            StackPanel row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            Slider sl = MakeSlider(min, max, value, 176);
            TextBlock val = MakeText(fmt(value), 11, "muted", FontWeights.SemiBold);
            val.Margin = new Thickness(10, 0, 0, 0);
            val.MinWidth = 40;
            sl.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> ev)
            {
                val.Text = fmt(ev.NewValue);
                onChange(ev.NewValue);
            };
            row.Children.Add(sl);
            row.Children.Add(val);
            return row;
        }

        private ComboBox MakeCombo(string[] pairs, string selectedKey, double width)
        {
            ComboBox cb = new ComboBox();
            cb.Width = width;
            cb.FontSize = 11.5;
            cb.HorizontalAlignment = HorizontalAlignment.Left;
            int selIdx = 0;
            for (int i = 0; i < pairs.Length; i++)
            {
                string[] kv = pairs[i].Split('|');
                ComboBoxItem item = new ComboBoxItem();
                item.Tag = kv[0];
                item.Content = kv.Length > 1 ? kv[1] : kv[0];
                cb.Items.Add(item);
                if (kv[0] == selectedKey) selIdx = i;
            }
            cb.SelectedIndex = selIdx;
            return cb;
        }

        private string GetComboKey(ComboBox cb, string def)
        {
            ComboBoxItem item = cb.SelectedItem as ComboBoxItem;
            return (item != null && item.Tag != null) ? item.Tag.ToString() : def;
        }

        private TextBox MakeTextBox(string val, double width)
        {
            TextBox tb = new TextBox();
            tb.Text = val;
            if (width > 0) tb.Width = width;
            tb.FontSize = 11.5;
            tb.Height = 26;
            tb.VerticalContentAlignment = VerticalAlignment.Center;
            return tb;
        }

        private static string[] BuildTimeSlotPairs(int startHour, int endHour, int stepMinutes, string ensureValue)
        {
            List<string> list = new List<string>();
            bool found = false;
            for (int h = startHour; h <= endHour; h++)
            {
                for (int m = 0; m < 60; m += stepMinutes)
                {
                    if (h == endHour && m > 0) break;
                    string t = string.Format("{0:00}:{1:00}", h, m);
                    if (t == ensureValue) found = true;
                    list.Add(t + "|" + t);
                }
            }
            if (!found && !string.IsNullOrEmpty(ensureValue))
            {
                list.Insert(0, ensureValue + "|" + ensureValue);
            }
            return list.ToArray();
        }

        private static string[] EnsureOptionInPairs(string[] basePairs, string currentKey, string suffix)
        {
            if (string.IsNullOrEmpty(currentKey)) return basePairs;
            for (int i = 0; i < basePairs.Length; i++)
            {
                string[] kv = basePairs[i].Split('|');
                if (kv.Length > 0 && kv[0] == currentKey) return basePairs;
            }
            List<string> extended = new List<string>(basePairs);
            extended.Insert(0, currentKey + "|" + currentKey + suffix);
            return extended.ToArray();
        }

        private static void AttachNumericOnlyFilter(TextBox tb)
        {
            tb.PreviewTextInput += delegate(object s, TextCompositionEventArgs ev)
            {
                string input = ev.Text ?? "";
                for (int i = 0; i < input.Length; i++)
                {
                    char c = input[i];
                    if (c >= '0' && c <= '9') continue;
                    if (c == '.' && !tb.Text.Contains(".")) continue;
                    ev.Handled = true;
                    return;
                }
            };
        }

        private System.Windows.Shapes.Path CreateArcPath(double cx, double cy, double r, double angleDeg)
        {
            double rad = (angleDeg - 90.0) * Math.PI / 180.0;
            Point start = new Point(cx, cy - r);
            Point end = new Point(cx + r * Math.Cos(rad), cy + r * Math.Sin(rad));
            bool largeArc = angleDeg > 180.0;

            PathFigure fig = new PathFigure();
            fig.StartPoint = start;
            ArcSegment seg = new ArcSegment();
            seg.Point = end;
            seg.Size = new Size(r, r);
            seg.IsLargeArc = largeArc;
            seg.SweepDirection = SweepDirection.Clockwise;
            fig.Segments.Add(seg);

            PathGeometry geo = new PathGeometry();
            geo.Figures.Add(fig);
            System.Windows.Shapes.Path p = new System.Windows.Shapes.Path();
            p.Data = geo;
            return p;
        }

        private static void FadeIn(UIElement el, double ms)
        {
            DoubleAnimation a = new DoubleAnimation(0.0, 1.0, new Duration(TimeSpan.FromMilliseconds(ms)));
            el.BeginAnimation(UIElement.OpacityProperty, a);
        }
    }
}
