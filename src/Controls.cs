using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace CyberBarn
{
    public class RollingNumberControl : StackPanel
    {
        private class DigitSlot
        {
            public Border Frame;
            public TextBlock OutText;
            public TextBlock InText;
            public TranslateTransform OutTrans;
            public TranslateTransform InTrans;
            public char CurrentChar;
        }

        private string _lastText = "";
        private bool _rolling = true;
        private Brush _fgBrush = Brushes.Black;
        private Brush _cardBgBrush = Brushes.Transparent;
        private Brush _cardBorderBrush = Brushes.Transparent;
        private double _fontSize = 13.0;
        private readonly List<DigitSlot> _slots = new List<DigitSlot>();
        private TextBlock _plainBlock;

        public RollingNumberControl()
        {
            this.Orientation = Orientation.Horizontal;
            this.VerticalAlignment = VerticalAlignment.Center;
        }

        public void SetPalette(Brush fg, Brush cardBg, Brush cardBorder, double fontSize)
        {
            _fgBrush = fg;
            _cardBgBrush = cardBg;
            _cardBorderBrush = cardBorder;
            _fontSize = fontSize;
            if (_plainBlock != null)
            {
                _plainBlock.Foreground = _fgBrush;
                _plainBlock.FontSize = _fontSize;
            }
            for (int i = 0; i < this.Children.Count; i++)
            {
                TextBlock tb = this.Children[i] as TextBlock;
                if (tb != null)
                {
                    tb.Foreground = _fgBrush;
                    tb.FontSize = _fontSize;
                }
            }
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].Frame.Background = _cardBgBrush;
                _slots[i].Frame.BorderBrush = _cardBorderBrush;
                _slots[i].OutText.Foreground = _fgBrush;
                _slots[i].InText.Foreground = _fgBrush;
                _slots[i].OutText.FontSize = _fontSize;
                _slots[i].InText.FontSize = _fontSize;
            }
        }

        public void SetValue(string text, bool rolling)
        {
            if (text == null) text = "";
            bool modeChanged = (rolling != _rolling);
            _rolling = rolling;

            if (!rolling)
            {
                if (modeChanged || _plainBlock == null || this.Children.Count != 1 || this.Children[0] != _plainBlock)
                {
                    this.Children.Clear();
                    _slots.Clear();
                    _plainBlock = new TextBlock();
                    _plainBlock.FontSize = _fontSize;
                    _plainBlock.FontWeight = FontWeights.Bold;
                    _plainBlock.Foreground = _fgBrush;
                    _plainBlock.VerticalAlignment = VerticalAlignment.Center;
                    this.Children.Add(_plainBlock);
                }
                _plainBlock.Text = text;
                _lastText = text;
                return;
            }

            if (modeChanged || text.Length != _lastText.Length || !SameStructure(_lastText, text))
            {
                RebuildRolling(text);
                _lastText = text;
                return;
            }

            if (text == _lastText) return;

            int slotIdx = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch >= '0' && ch <= '9')
                {
                    DigitSlot slot = _slots[slotIdx++];
                    if (slot.CurrentChar != ch)
                    {
                        AnimateDigit(slot, slot.CurrentChar, ch);
                        slot.CurrentChar = ch;
                    }
                }
            }
            _lastText = text;
        }

        private static bool SameStructure(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                bool da = a[i] >= '0' && a[i] <= '9';
                bool db = b[i] >= '0' && b[i] <= '9';
                if (da != db) return false;
                if (!da && a[i] != b[i]) return false;
            }
            return true;
        }

        private void RebuildRolling(string text)
        {
            this.Children.Clear();
            _slots.Clear();
            _plainBlock = null;

            double slotH = _fontSize + 5.5;
            double slotW = _fontSize * 0.72 + 2.5;

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch >= '0' && ch <= '9')
                {
                    DigitSlot slot = new DigitSlot();
                    slot.CurrentChar = ch;

                    Border frame = new Border();
                    frame.Width = slotW;
                    frame.Height = slotH;
                    frame.CornerRadius = new CornerRadius(3.5);
                    frame.BorderThickness = new Thickness(0.8);
                    frame.Background = _cardBgBrush;
                    frame.BorderBrush = _cardBorderBrush;
                    frame.Margin = new Thickness(0.6, 0, 0.6, 0);
                    frame.ClipToBounds = true;

                    Grid g = new Grid();

                    TextBlock outTb = new TextBlock();
                    outTb.Text = ch.ToString();
                    outTb.FontSize = _fontSize;
                    outTb.FontWeight = FontWeights.Bold;
                    outTb.Foreground = _fgBrush;
                    outTb.HorizontalAlignment = HorizontalAlignment.Center;
                    outTb.VerticalAlignment = VerticalAlignment.Center;
                    outTb.Opacity = 0.0;
                    TranslateTransform outTr = new TranslateTransform(0, 0);
                    outTb.RenderTransform = outTr;

                    TextBlock inTb = new TextBlock();
                    inTb.Text = ch.ToString();
                    inTb.FontSize = _fontSize;
                    inTb.FontWeight = FontWeights.Bold;
                    inTb.Foreground = _fgBrush;
                    inTb.HorizontalAlignment = HorizontalAlignment.Center;
                    inTb.VerticalAlignment = VerticalAlignment.Center;
                    TranslateTransform inTr = new TranslateTransform(0, 0);
                    inTb.RenderTransform = inTr;

                    g.Children.Add(outTb);
                    g.Children.Add(inTb);
                    frame.Child = g;

                    slot.Frame = frame;
                    slot.OutText = outTb;
                    slot.InText = inTb;
                    slot.OutTrans = outTr;
                    slot.InTrans = inTr;
                    _slots.Add(slot);
                    this.Children.Add(frame);
                }
                else
                {
                    TextBlock sep = new TextBlock();
                    sep.Text = ch.ToString();
                    sep.FontSize = _fontSize;
                    sep.FontWeight = FontWeights.Bold;
                    sep.Foreground = _fgBrush;
                    sep.VerticalAlignment = VerticalAlignment.Center;
                    sep.Margin = new Thickness(0.5, 0, 0.5, 0);
                    this.Children.Add(sep);
                }
            }
        }

        private void AnimateDigit(DigitSlot slot, char oldCh, char newCh)
        {
            double dist = _fontSize + 5.0;
            Duration dur = new Duration(TimeSpan.FromMilliseconds(260));
            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseOut;

            slot.OutText.Text = oldCh.ToString();
            slot.InText.Text = newCh.ToString();

            DoubleAnimation outY = new DoubleAnimation(0, -dist, dur);
            outY.EasingFunction = ease;
            DoubleAnimation outOp = new DoubleAnimation(1.0, 0.0, dur);

            DoubleAnimation inY = new DoubleAnimation(dist, 0, dur);
            inY.EasingFunction = ease;
            DoubleAnimation inOp = new DoubleAnimation(0.15, 1.0, dur);

            slot.OutTrans.BeginAnimation(TranslateTransform.YProperty, outY);
            slot.OutText.BeginAnimation(UIElement.OpacityProperty, outOp);
            slot.InTrans.BeginAnimation(TranslateTransform.YProperty, inY);
            slot.InText.BeginAnimation(UIElement.OpacityProperty, inOp);
        }
    }
}
