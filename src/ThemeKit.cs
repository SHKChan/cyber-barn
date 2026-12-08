using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace CyberBarn
{
    /// <summary>One complete colour set for the widget and every popup it owns.</summary>
    public class ThemePalette
    {
        public string Key;
        public string Label;
        public bool IsLight;

        public Color CardTop, CardBottom, CardBorder, CardGlow;
        public Color Surface, SurfaceBorder;
        public Color Text, Muted, Faint;
        public Color Accent, Accent2, AccentSoft, AccentText;
        public Color BtnBg, BtnHover, BtnBorder;
        public Color Track, Divider;
        public Color PopupBg, PopupBorder;
        public Color InputBg, InputBorder;
        public Color Good, Warn, Bad, Charge;
        public Color Shadow;
    }

    /// <summary>
    /// Palettes plus the app-wide control templates (slider, toggle switch, chips, combo box,
    /// text box, scroll bar, tooltip, context menu). Templates read their colours from
    /// DynamicResource keys ("CB.*"), so switching theme only swaps brushes.
    /// Every template block is parsed on its own: if one ever fails, the rest still load
    /// and that control simply falls back to the stock Windows look.
    /// </summary>
    public static class ThemeKit
    {
        public static readonly string[] ThemeOrder = new string[] { "cream", "dark", "aurora", "ghost", "solid", "sakura" };

        private static Color C(byte r, byte g, byte b) { return Color.FromRgb(r, g, b); }
        private static Color A(byte a, byte r, byte g, byte b) { return Color.FromArgb(a, r, g, b); }

        public static ThemePalette Get(string key)
        {
            ThemePalette p = new ThemePalette();
            p.Key = key;
            p.Good = C(16, 185, 129);
            p.Warn = C(245, 158, 11);
            p.Bad = C(244, 63, 94);
            p.Charge = C(56, 189, 248);
            p.Shadow = C(15, 18, 28);

            switch (key)
            {
                case "dark":
                    p.Label = "赛博暗夜 · 深空霓虹";
                    p.IsLight = false;
                    p.CardTop = A(250, 22, 27, 44); p.CardBottom = A(252, 11, 14, 26);
                    p.CardBorder = A(120, 94, 234, 212); p.CardGlow = A(60, 94, 234, 212);
                    p.Surface = A(150, 32, 40, 64); p.SurfaceBorder = A(70, 120, 140, 180);
                    p.Text = C(241, 245, 255); p.Muted = C(150, 163, 190); p.Faint = A(120, 150, 163, 190);
                    p.Accent = C(45, 212, 191); p.Accent2 = C(129, 140, 248); p.AccentSoft = A(48, 45, 212, 191); p.AccentText = C(94, 234, 212);
                    p.BtnBg = A(36, 148, 163, 200); p.BtnHover = A(70, 45, 212, 191); p.BtnBorder = A(50, 148, 163, 200);
                    p.Track = A(55, 148, 163, 200); p.Divider = A(45, 148, 163, 200);
                    p.PopupBg = A(252, 20, 25, 40); p.PopupBorder = A(110, 94, 234, 212);
                    p.InputBg = A(255, 30, 36, 56); p.InputBorder = A(255, 64, 76, 104);
                    break;
                case "aurora":
                    p.Label = "极光幻紫 · 梦核渐变";
                    p.IsLight = false;
                    p.CardTop = A(250, 40, 24, 74); p.CardBottom = A(252, 16, 14, 40);
                    p.CardBorder = A(130, 196, 148, 255); p.CardGlow = A(70, 236, 130, 255);
                    p.Surface = A(130, 70, 46, 120); p.SurfaceBorder = A(70, 196, 160, 255);
                    p.Text = C(250, 245, 255); p.Muted = C(196, 181, 230); p.Faint = A(120, 196, 181, 230);
                    p.Accent = C(232, 121, 249); p.Accent2 = C(96, 165, 250); p.AccentSoft = A(55, 232, 121, 249); p.AccentText = C(240, 171, 252);
                    p.BtnBg = A(40, 216, 180, 254); p.BtnHover = A(80, 232, 121, 249); p.BtnBorder = A(55, 216, 180, 254);
                    p.Track = A(60, 216, 180, 254); p.Divider = A(50, 216, 180, 254);
                    p.PopupBg = A(252, 34, 22, 62); p.PopupBorder = A(120, 232, 121, 249);
                    p.InputBg = A(255, 48, 32, 86); p.InputBorder = A(255, 98, 72, 150);
                    break;
                case "ghost":
                    p.Label = "极简磨砂 · 通透玻璃";
                    p.IsLight = false;
                    p.CardTop = A(170, 22, 26, 38); p.CardBottom = A(190, 12, 15, 24);
                    p.CardBorder = A(110, 255, 255, 255); p.CardGlow = A(50, 255, 255, 255);
                    p.Surface = A(60, 255, 255, 255); p.SurfaceBorder = A(45, 255, 255, 255);
                    p.Text = C(255, 255, 255); p.Muted = C(214, 222, 235); p.Faint = A(140, 214, 222, 235);
                    p.Accent = C(125, 211, 252); p.Accent2 = C(167, 243, 208); p.AccentSoft = A(55, 125, 211, 252); p.AccentText = C(186, 230, 253);
                    p.BtnBg = A(40, 255, 255, 255); p.BtnHover = A(80, 125, 211, 252); p.BtnBorder = A(60, 255, 255, 255);
                    p.Track = A(60, 255, 255, 255); p.Divider = A(50, 255, 255, 255);
                    p.PopupBg = A(246, 24, 28, 40); p.PopupBorder = A(100, 255, 255, 255);
                    p.InputBg = A(255, 38, 44, 60); p.InputBorder = A(255, 84, 94, 120);
                    break;
                case "solid":
                    p.Label = "莫兰迪抹茶 · 护眼柔绿";
                    p.IsLight = true;
                    p.CardTop = A(252, 246, 250, 244); p.CardBottom = A(252, 226, 238, 228);
                    p.CardBorder = A(150, 74, 160, 120); p.CardGlow = A(80, 255, 255, 255);
                    p.Surface = A(200, 255, 255, 255); p.SurfaceBorder = A(110, 160, 196, 172);
                    p.Text = C(28, 56, 44); p.Muted = C(86, 120, 104); p.Faint = A(130, 86, 120, 104);
                    p.Accent = C(22, 138, 98); p.Accent2 = C(132, 204, 22); p.AccentSoft = A(40, 22, 138, 98); p.AccentText = C(14, 116, 80);
                    p.BtnBg = A(150, 255, 255, 255); p.BtnHover = A(60, 52, 211, 153); p.BtnBorder = A(80, 120, 170, 140);
                    p.Track = A(50, 52, 102, 78); p.Divider = A(45, 52, 102, 78);
                    p.PopupBg = A(254, 248, 252, 247); p.PopupBorder = A(140, 74, 160, 120);
                    p.InputBg = C(255, 255, 255); p.InputBorder = C(186, 214, 196);
                    break;
                case "sakura":
                    p.Label = "樱花奶霜 · 软糯粉调";
                    p.IsLight = true;
                    p.CardTop = A(252, 255, 249, 251); p.CardBottom = A(252, 253, 232, 240);
                    p.CardBorder = A(150, 244, 114, 182); p.CardGlow = A(90, 255, 255, 255);
                    p.Surface = A(205, 255, 255, 255); p.SurfaceBorder = A(110, 249, 168, 212);
                    p.Text = C(80, 30, 56); p.Muted = C(150, 90, 120); p.Faint = A(130, 150, 90, 120);
                    p.Accent = C(219, 39, 119); p.Accent2 = C(251, 146, 60); p.AccentSoft = A(36, 219, 39, 119); p.AccentText = C(190, 24, 93);
                    p.BtnBg = A(160, 255, 255, 255); p.BtnHover = A(55, 244, 114, 182); p.BtnBorder = A(90, 244, 160, 200);
                    p.Track = A(50, 190, 80, 130); p.Divider = A(45, 190, 80, 130);
                    p.PopupBg = A(254, 255, 250, 252); p.PopupBorder = A(140, 244, 114, 182);
                    p.InputBg = C(255, 255, 255); p.InputBorder = C(245, 196, 220);
                    break;
                default: // cream
                    p.Key = "cream";
                    p.Label = "奶油牧场 · 暖心奶茶";
                    p.IsLight = true;
                    p.CardTop = A(252, 255, 252, 246); p.CardBottom = A(252, 246, 234, 216);
                    p.CardBorder = A(160, 45, 190, 170); p.CardGlow = A(90, 255, 255, 255);
                    p.Surface = A(195, 255, 255, 255); p.SurfaceBorder = A(110, 214, 186, 152);
                    p.Text = C(59, 38, 29); p.Muted = C(128, 96, 76); p.Faint = A(130, 128, 96, 76);
                    p.Accent = C(13, 148, 136); p.Accent2 = C(245, 158, 11); p.AccentSoft = A(38, 13, 148, 136); p.AccentText = C(15, 118, 110);
                    p.BtnBg = A(150, 255, 255, 255); p.BtnHover = A(60, 45, 212, 191); p.BtnBorder = A(90, 200, 168, 132);
                    p.Track = A(50, 142, 106, 80); p.Divider = A(45, 142, 106, 80);
                    p.PopupBg = A(254, 255, 252, 246); p.PopupBorder = A(150, 45, 190, 170);
                    p.InputBg = C(255, 255, 255); p.InputBorder = C(224, 204, 178);
                    break;
            }
            return p;
        }

        public static string LabelOf(string key)
        {
            return Get(key).Label;
        }

        private static bool _stylesInstalled = false;

        /// <summary>Push the palette into the app resources that the templates read.</summary>
        public static void ApplyBrushes(ResourceDictionary res, ThemePalette p)
        {
            if (res == null) return;
            Set(res, "CB.Text", p.Text);
            Set(res, "CB.Muted", p.Muted);
            Set(res, "CB.Faint", p.Faint);
            Set(res, "CB.Accent", p.Accent);
            Set(res, "CB.Accent2", p.Accent2);
            Set(res, "CB.AccentSoft", p.AccentSoft);
            Set(res, "CB.AccentText", p.AccentText);
            Set(res, "CB.BtnBg", p.BtnBg);
            Set(res, "CB.BtnHover", p.BtnHover);
            Set(res, "CB.BtnBorder", p.BtnBorder);
            Set(res, "CB.Track", p.Track);
            Set(res, "CB.Divider", p.Divider);
            Set(res, "CB.PopupBg", p.PopupBg);
            Set(res, "CB.PopupBorder", p.PopupBorder);
            Set(res, "CB.InputBg", p.InputBg);
            Set(res, "CB.InputBorder", p.InputBorder);
            Set(res, "CB.Surface", p.Surface);
            Set(res, "CB.SurfaceBorder", p.SurfaceBorder);
            Set(res, "CB.OnAccent", p.IsLight ? Colors.White : Color.FromRgb(12, 16, 28));
            LinearGradientBrush g = new LinearGradientBrush(p.Accent, p.Accent2, new Point(0, 0.5), new Point(1, 0.5));
            g.Freeze();
            res["CB.AccentGrad"] = g;
        }

        private static void Set(ResourceDictionary res, string key, Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            res[key] = b;
        }

        public static List<string> InstallErrors = new List<string>();

        /// <summary>Install implicit control styles once (idempotent).</summary>
        public static void InstallStyles(ResourceDictionary res)
        {
            if (_stylesInstalled || res == null) return;
            _stylesInstalled = true;
            string[] blocks = new string[] { SliderXaml, ScrollBarXaml, ToggleXaml, ChipXaml, ComboXaml, TextBoxXaml, ToolTipXaml, MenuXaml };
            for (int i = 0; i < blocks.Length; i++)
            {
                try
                {
                    ResourceDictionary rd = (ResourceDictionary)XamlReader.Parse(Wrap(blocks[i]));
                    res.MergedDictionaries.Add(rd);
                }
                catch (Exception ex)
                {
                    InstallErrors.Add("style block " + i + ": " + ex.Message);
                }
            }
        }

        private static string Wrap(string inner)
        {
            return "<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
                   "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" + inner + "</ResourceDictionary>";
        }

        // ---------------------------------------------------------------- templates

        private const string SliderXaml = @"
<Style x:Key='CB.SliderFill' TargetType='RepeatButton'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Focusable' Value='False'/>
  <Setter Property='IsTabStop' Value='False'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='RepeatButton'>
        <Border Height='5' CornerRadius='2.5' Background='{DynamicResource CB.AccentGrad}'/>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
<Style x:Key='CB.SliderBlank' TargetType='RepeatButton'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Focusable' Value='False'/>
  <Setter Property='IsTabStop' Value='False'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='RepeatButton'>
        <Border Background='Transparent'/>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
<Style x:Key='CB.SliderThumb' TargetType='Thumb'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='Thumb'>
        <Grid Width='16' Height='16'>
          <Ellipse x:Name='Halo' Fill='{DynamicResource CB.AccentSoft}' Width='16' Height='16' Opacity='0'/>
          <Ellipse Width='12' Height='12' Fill='White' Stroke='{DynamicResource CB.Accent}' StrokeThickness='2.4'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='Halo' Property='Opacity' Value='1'/>
          </Trigger>
          <Trigger Property='IsDragging' Value='True'>
            <Setter TargetName='Halo' Property='Opacity' Value='1'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
<Style TargetType='Slider'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='IsMoveToPointEnabled' Value='True'/>
  <Setter Property='Focusable' Value='False'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='Slider'>
        <Grid Height='20' Background='Transparent'>
          <Border Height='5' CornerRadius='2.5' Background='{DynamicResource CB.Track}' VerticalAlignment='Center' Margin='2,0'/>
          <Track x:Name='PART_Track' VerticalAlignment='Center'>
            <Track.DecreaseRepeatButton>
              <RepeatButton Command='Slider.DecreaseLarge' Style='{StaticResource CB.SliderFill}'/>
            </Track.DecreaseRepeatButton>
            <Track.IncreaseRepeatButton>
              <RepeatButton Command='Slider.IncreaseLarge' Style='{StaticResource CB.SliderBlank}'/>
            </Track.IncreaseRepeatButton>
            <Track.Thumb>
              <Thumb Style='{StaticResource CB.SliderThumb}'/>
            </Track.Thumb>
          </Track>
        </Grid>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";

        private const string ScrollBarXaml = @"
<Style x:Key='CB.ScrollThumb' TargetType='Thumb'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='Thumb'>
        <Border x:Name='T' CornerRadius='3' Background='{DynamicResource CB.Muted}' Opacity='0.35'/>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='T' Property='Opacity' Value='0.65'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
<Style x:Key='CB.ScrollPage' TargetType='RepeatButton'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Focusable' Value='False'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='RepeatButton'>
        <Border Background='Transparent'/>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
<Style TargetType='ScrollBar'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Width' Value='7'/>
  <Setter Property='MinWidth' Value='7'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='ScrollBar'>
        <Track x:Name='PART_Track' IsDirectionReversed='True' Margin='1,2'>
          <Track.DecreaseRepeatButton>
            <RepeatButton Command='ScrollBar.PageUpCommand' Style='{StaticResource CB.ScrollPage}'/>
          </Track.DecreaseRepeatButton>
          <Track.IncreaseRepeatButton>
            <RepeatButton Command='ScrollBar.PageDownCommand' Style='{StaticResource CB.ScrollPage}'/>
          </Track.IncreaseRepeatButton>
          <Track.Thumb>
            <Thumb Style='{StaticResource CB.ScrollThumb}'/>
          </Track.Thumb>
        </Track>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
  <Style.Triggers>
    <Trigger Property='Orientation' Value='Horizontal'>
      <Setter Property='Width' Value='Auto'/>
      <Setter Property='MinWidth' Value='0'/>
      <Setter Property='Height' Value='7'/>
      <Setter Property='MinHeight' Value='7'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='ScrollBar'>
            <Track x:Name='PART_Track' Margin='2,1'>
              <Track.DecreaseRepeatButton>
                <RepeatButton Command='ScrollBar.PageLeftCommand' Style='{StaticResource CB.ScrollPage}'/>
              </Track.DecreaseRepeatButton>
              <Track.IncreaseRepeatButton>
                <RepeatButton Command='ScrollBar.PageRightCommand' Style='{StaticResource CB.ScrollPage}'/>
              </Track.IncreaseRepeatButton>
              <Track.Thumb>
                <Thumb Style='{StaticResource CB.ScrollThumb}'/>
              </Track.Thumb>
            </Track>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Trigger>
  </Style.Triggers>
</Style>";

        // CheckBox rendered as an iOS-style switch
        private const string ToggleXaml = @"
<Style TargetType='CheckBox'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Foreground' Value='{DynamicResource CB.Text}'/>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='CheckBox'>
        <Grid Background='Transparent'>
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width='Auto'/>
            <ColumnDefinition Width='*'/>
          </Grid.ColumnDefinitions>
          <Grid Width='34' Height='19' VerticalAlignment='Center'>
            <Border x:Name='Track' CornerRadius='9.5' Background='{DynamicResource CB.Track}'/>
            <Border x:Name='On' CornerRadius='9.5' Background='{DynamicResource CB.AccentGrad}' Opacity='0'/>
            <Ellipse x:Name='Knob' Width='15' Height='15' Fill='White' HorizontalAlignment='Left' Margin='2,0,0,0'>
              <Ellipse.Effect>
                <DropShadowEffect BlurRadius='4' ShadowDepth='1' Opacity='0.25'/>
              </Ellipse.Effect>
            </Ellipse>
          </Grid>
          <ContentPresenter Grid.Column='1' Margin='9,0,0,0' VerticalAlignment='Center' RecognizesAccessKey='True'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='On' Property='Opacity' Value='1'/>
            <Setter TargetName='Knob' Property='HorizontalAlignment' Value='Right'/>
            <Setter TargetName='Knob' Property='Margin' Value='0,0,2,0'/>
          </Trigger>
          <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='Track' Property='Opacity' Value='0.8'/>
          </Trigger>
          <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.45'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";

        // Keyed: pill-shaped check chip (weekday pickers, filters)
        private const string ChipXaml = @"
<Style x:Key='CB.Chip' TargetType='CheckBox'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Foreground' Value='{DynamicResource CB.Text}'/>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='CheckBox'>
        <Border x:Name='Bd' CornerRadius='9' Padding='9,3' Background='{DynamicResource CB.BtnBg}' BorderBrush='{DynamicResource CB.BtnBorder}' BorderThickness='1'>
          <ContentPresenter x:Name='Cp' HorizontalAlignment='Center' VerticalAlignment='Center'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='Bd' Property='Background' Value='{DynamicResource CB.AccentGrad}'/>
            <Setter TargetName='Bd' Property='BorderBrush' Value='Transparent'/>
            <Setter Property='Foreground' Value='{DynamicResource CB.OnAccent}'/>
          </Trigger>
          <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='Bd' Property='Opacity' Value='0.88'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";

        private const string ComboXaml = @"
<Style TargetType='ComboBoxItem'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Foreground' Value='{DynamicResource CB.Text}'/>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='ComboBoxItem'>
        <Border x:Name='Bd' CornerRadius='7' Padding='9,5' Margin='0,1' Background='Transparent'>
          <ContentPresenter/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsSelected' Value='True'>
            <Setter TargetName='Bd' Property='Background' Value='{DynamicResource CB.AccentSoft}'/>
          </Trigger>
          <Trigger Property='IsHighlighted' Value='True'>
            <Setter TargetName='Bd' Property='Background' Value='{DynamicResource CB.BtnHover}'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
<Style TargetType='ComboBox'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Foreground' Value='{DynamicResource CB.Text}'/>
  <Setter Property='Height' Value='26'/>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
  <Setter Property='MaxDropDownHeight' Value='260'/>
  <Setter Property='ScrollViewer.HorizontalScrollBarVisibility' Value='Disabled'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='ComboBox'>
        <Grid>
          <ToggleButton Focusable='False' ClickMode='Press'
              IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
            <ToggleButton.Template>
              <ControlTemplate TargetType='ToggleButton'>
                <Border x:Name='Bd' CornerRadius='8' Background='{DynamicResource CB.InputBg}' BorderBrush='{DynamicResource CB.InputBorder}' BorderThickness='1'>
                  <Path HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,9,0' Data='M0,0 L4,4 L8,0'
                        Stroke='{DynamicResource CB.Muted}' StrokeThickness='1.6' StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
                </Border>
                <ControlTemplate.Triggers>
                  <Trigger Property='IsMouseOver' Value='True'>
                    <Setter TargetName='Bd' Property='BorderBrush' Value='{DynamicResource CB.Accent}'/>
                  </Trigger>
                  <Trigger Property='IsChecked' Value='True'>
                    <Setter TargetName='Bd' Property='BorderBrush' Value='{DynamicResource CB.Accent}'/>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </ToggleButton.Template>
          </ToggleButton>
          <ContentPresenter IsHitTestVisible='False' Margin='10,0,24,0' VerticalAlignment='Center' HorizontalAlignment='Left'
              Content='{TemplateBinding SelectionBoxItem}'
              ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
              ContentTemplateSelector='{TemplateBinding ItemTemplateSelector}'/>
          <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}'
                 AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
            <Border Margin='0,4,0,0' MinWidth='{TemplateBinding ActualWidth}' MaxHeight='{TemplateBinding MaxDropDownHeight}'
                    CornerRadius='10' Background='{DynamicResource CB.PopupBg}' BorderBrush='{DynamicResource CB.PopupBorder}'
                    BorderThickness='1' Padding='4'>
              <ScrollViewer SnapsToDevicePixels='True' VerticalScrollBarVisibility='Auto'>
                <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/>
              </ScrollViewer>
            </Border>
          </Popup>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.45'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";

        private const string TextBoxXaml = @"
<Style TargetType='TextBox'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Background' Value='{DynamicResource CB.InputBg}'/>
  <Setter Property='Foreground' Value='{DynamicResource CB.Text}'/>
  <Setter Property='BorderBrush' Value='{DynamicResource CB.InputBorder}'/>
  <Setter Property='CaretBrush' Value='{DynamicResource CB.Text}'/>
  <Setter Property='SelectionBrush' Value='{DynamicResource CB.Accent}'/>
  <Setter Property='Padding' Value='8,4'/>
  <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
  <Setter Property='KeyboardNavigation.TabNavigation' Value='None'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='TextBox'>
        <Border x:Name='Bd' CornerRadius='8' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'
                BorderThickness='1' Padding='{TemplateBinding Padding}'>
          <ScrollViewer x:Name='PART_ContentHost' Focusable='False'
                        HorizontalScrollBarVisibility='{TemplateBinding HorizontalScrollBarVisibility}'
                        VerticalScrollBarVisibility='{TemplateBinding VerticalScrollBarVisibility}'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsKeyboardFocused' Value='True'>
            <Setter TargetName='Bd' Property='BorderBrush' Value='{DynamicResource CB.Accent}'/>
          </Trigger>
          <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.5'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";

        private const string ToolTipXaml = @"
<Style TargetType='ToolTip'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='HasDropShadow' Value='False'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='ToolTip'>
        <Border CornerRadius='10' Background='{DynamicResource CB.PopupBg}' BorderBrush='{DynamicResource CB.PopupBorder}'
                BorderThickness='1' Padding='11,8' Margin='4,4,10,10' MaxWidth='340'>
          <Border.Effect>
            <DropShadowEffect BlurRadius='12' ShadowDepth='3' Opacity='0.22'/>
          </Border.Effect>
          <ContentPresenter TextElement.Foreground='{DynamicResource CB.Text}' TextElement.FontSize='11.5'>
            <ContentPresenter.Resources>
              <Style TargetType='TextBlock'>
                <Setter Property='TextWrapping' Value='Wrap'/>
                <Setter Property='LineHeight' Value='17'/>
              </Style>
            </ContentPresenter.Resources>
          </ContentPresenter>
        </Border>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";

        private const string MenuXaml = @"
<Style TargetType='ContextMenu'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='HasDropShadow' Value='False'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='ContextMenu'>
        <Border CornerRadius='12' Background='{DynamicResource CB.PopupBg}' BorderBrush='{DynamicResource CB.PopupBorder}'
                BorderThickness='1' Padding='5' Margin='4,4,12,12' MinWidth='190'>
          <Border.Effect>
            <DropShadowEffect BlurRadius='14' ShadowDepth='3' Opacity='0.25'/>
          </Border.Effect>
          <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>
        </Border>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
<Style x:Key='{x:Static MenuItem.SeparatorStyleKey}' TargetType='Separator'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='Separator'>
        <Border Height='1' Margin='8,4' Background='{DynamicResource CB.Divider}'/>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>
<Style TargetType='MenuItem'>
  <Setter Property='OverridesDefaultStyle' Value='True'/>
  <Setter Property='Foreground' Value='{DynamicResource CB.Text}'/>
  <Setter Property='FontSize' Value='12'/>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='MenuItem'>
        <Border x:Name='Bd' CornerRadius='8' Padding='8,6,16,6' Background='Transparent'>
          <Grid>
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width='20'/>
              <ColumnDefinition Width='*'/>
            </Grid.ColumnDefinitions>
            <Path x:Name='Chk' Data='M1,5 L4.5,8.5 L11,1.5' Stroke='{DynamicResource CB.Accent}' StrokeThickness='2'
                  StrokeStartLineCap='Round' StrokeEndLineCap='Round' VerticalAlignment='Center' Visibility='Hidden'/>
            <ContentPresenter Grid.Column='1' ContentSource='Header' RecognizesAccessKey='True' VerticalAlignment='Center'/>
          </Grid>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsHighlighted' Value='True'>
            <Setter TargetName='Bd' Property='Background' Value='{DynamicResource CB.BtnHover}'/>
          </Trigger>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='Chk' Property='Visibility' Value='Visible'/>
          </Trigger>
          <Trigger Property='IsEnabled' Value='False'>
            <Setter Property='Opacity' Value='0.45'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>";
    }
}
