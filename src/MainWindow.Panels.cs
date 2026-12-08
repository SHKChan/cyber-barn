using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace CyberBarn
{
    public partial class MainWindow
    {
        private TextBlock _pomoClockText;
        private TextBox _noteInput;
        private string _newNoteColor = "amber";
        private string _editingNoteId = null;

        // ================================================================ flyout host

        private void CloseFlyout()
        {
            _activeFlyout = "none";
            _editingNoteId = null;
            if (_flyoutWin != null)
            {
                try { _flyoutWin.Close(); } catch { }
                _flyoutWin = null;
                _flyoutBorder = null;
            }
            if (_earnRow != null) UpdateCompanionBar();
        }

        private void ToggleFlyout(string which)
        {
            if (_activeFlyout == which && _flyoutWin != null && _flyoutWin.IsVisible)
            {
                CloseFlyout();
                return;
            }
            OpenOrRefreshFlyout(which, true);
        }

        private void StyleFlyoutBorder()
        {
            if (_flyoutBorder == null) return;
            _flyoutBorder.Background = new LinearGradientBrush(_pal.CardTop, _pal.CardBottom, new Point(0.1, 0), new Point(0.9, 1));
            _flyoutBorder.BorderBrush = new SolidColorBrush(_pal.CardBorder);
            DropShadowEffect sh = _flyoutBorder.Effect as DropShadowEffect;
            if (sh != null)
            {
                sh.Color = _pal.Shadow;
                sh.Opacity = _isLightTheme ? 0.24 : 0.42;
            }
        }

        private void OpenOrRefreshFlyout(string which, bool reposition)
        {
            if (_bossMode && which != "settings") return;
            string prev = _activeFlyout;
            _activeFlyout = which;
            UIElement content;
            if (which == "sound") content = BuildSoundContent();
            else if (which == "notes") content = BuildNotesContent();
            else if (which == "devices") content = BuildDevicesContent();
            else content = BuildSettingsContent();

            bool fresh = false;
            if (_flyoutWin == null)
            {
                fresh = true;
                _flyoutWin = new Window();
                _flyoutWin.WindowStyle = WindowStyle.None;
                _flyoutWin.AllowsTransparency = true;
                _flyoutWin.Background = Brushes.Transparent;
                _flyoutWin.ResizeMode = ResizeMode.NoResize;
                _flyoutWin.ShowInTaskbar = false;
                _flyoutWin.SizeToContent = SizeToContent.WidthAndHeight;
                _flyoutWin.Owner = this;
                _flyoutWin.Topmost = (_cfg.PinMode == "top");
                _flyoutWin.FontFamily = UiFont;
                _flyoutWin.KeyDown += delegate(object s, KeyEventArgs e)
                {
                    if (e.Key == Key.Escape && _editingNoteId == null) CloseFlyout();
                };

                Grid scaleHost = new Grid();
                scaleHost.LayoutTransform = new ScaleTransform(_cfg.Scale, _cfg.Scale);

                _flyoutBorder = new Border();
                _flyoutBorder.Width = 404;
                _flyoutBorder.CornerRadius = new CornerRadius(22);
                _flyoutBorder.BorderThickness = new Thickness(1.3);
                _flyoutBorder.Padding = new Thickness(16, 14, 16, 16);
                _flyoutBorder.Margin = new Thickness(16);
                DropShadowEffect sh = new DropShadowEffect();
                sh.BlurRadius = 26;
                sh.ShadowDepth = 5;
                sh.Direction = 270;
                sh.Opacity = 0.3;
                _flyoutBorder.Effect = sh;
                _flyoutSlide = new TranslateTransform(0, 0);
                _flyoutBorder.RenderTransform = _flyoutSlide;

                scaleHost.Children.Add(_flyoutBorder);
                _flyoutWin.Content = scaleHost;
            }

            _flyoutBorder.Child = content;
            StyleFlyoutBorder();

            if (!_flyoutWin.IsVisible)
            {
                _flyoutWin.Opacity = 0;
                _flyoutWin.Show();
                _flyoutWin.UpdateLayout();
                ApplyPaletteToTree(_flyoutBorder);
                PositionFlyoutWindow();
                AnimateFlyoutIn();
            }
            else
            {
                _flyoutWin.UpdateLayout();
                ApplyPaletteToTree(_flyoutBorder);
                if (reposition || prev != which) PositionFlyoutWindow();
                if (prev != which && !fresh) FadeIn(_flyoutBorder, 160);
            }
            UpdateCompanionBar();
        }

        private void AnimateFlyoutIn()
        {
            Duration d = new Duration(TimeSpan.FromMilliseconds(230));
            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseOut;
            DoubleAnimation op = new DoubleAnimation(0, 1, d);
            op.EasingFunction = ease;
            _flyoutWin.BeginAnimation(UIElement.OpacityProperty, op);
            DoubleAnimation y = new DoubleAnimation(10, 0, d);
            y.EasingFunction = ease;
            _flyoutSlide.BeginAnimation(TranslateTransform.YProperty, y);
        }

        private void PositionFlyoutWindow()
        {
            if (_flyoutWin == null) return;

            Rect workArea = SystemParameters.WorkArea;
            try
            {
                if (_hwnd != IntPtr.Zero)
                {
                    Drawing.Rectangle waPx = WinForms.Screen.FromHandle(_hwnd).WorkingArea;
                    PresentationSource src = PresentationSource.FromVisual(this);
                    if (src != null && src.CompositionTarget != null)
                    {
                        Matrix m = src.CompositionTarget.TransformFromDevice;
                        Point tl = m.Transform(new Point(waPx.Left, waPx.Top));
                        Point br = m.Transform(new Point(waPx.Right, waPx.Bottom));
                        workArea = new Rect(tl, br);
                    }
                }
            }
            catch { }

            double mw = this.ActualWidth > 0 ? this.ActualWidth : BASE_WIDTH + 32;
            double mh = this.ActualHeight > 0 ? this.ActualHeight : 520;
            double fw = _flyoutWin.ActualWidth > 0 ? _flyoutWin.ActualWidth : 436;
            double fh = _flyoutWin.ActualHeight > 0 ? _flyoutWin.ActualHeight : 520;

            // both windows carry a 16px transparent shadow margin: let them overlap that much
            double gap = -22.0;
            double spaceAbove = this.Top - workArea.Top;
            double spaceBelow = workArea.Bottom - (this.Top + mh);
            double spaceLeft = this.Left - workArea.Left;
            double spaceRight = workArea.Right - (this.Left + mw);

            double x, y;
            if (spaceLeft >= fw + gap)
            {
                x = this.Left - fw - gap;
                y = this.Top;
            }
            else if (spaceRight >= fw + gap)
            {
                x = this.Left + mw + gap;
                y = this.Top;
            }
            else if (spaceAbove >= fh + gap)
            {
                y = this.Top - fh - gap;
                x = this.Left + (mw - fw) * 0.5;
            }
            else if (spaceBelow >= fh + gap)
            {
                y = this.Top + mh + gap;
                x = this.Left + (mw - fw) * 0.5;
            }
            else
            {
                y = (spaceAbove >= spaceBelow) ? (this.Top - fh - gap) : (this.Top + mh + gap);
                x = this.Left;
            }

            if (x < workArea.Left) x = workArea.Left;
            if (x + fw > workArea.Right) x = workArea.Right - fw;
            if (y < workArea.Top) y = workArea.Top;
            if (y + fh > workArea.Bottom) y = workArea.Bottom - fh;

            _flyoutWin.Left = x;
            _flyoutWin.Top = y;
        }

        /// <summary>Flyout title bar: [icon] Title / subtitle ............ [x]</summary>
        private Grid MakeFlyoutHeader(string iconPath, string title, string subtitle)
        {
            Grid head = new Grid();
            head.Margin = new Thickness(0, 0, 0, 12);
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border icoBox = new Border();
            icoBox.Width = 32;
            icoBox.Height = 32;
            icoBox.CornerRadius = new CornerRadius(10);
            icoBox.Tag = "accent-fill";
            icoBox.Background = AccentGrad();
            icoBox.Child = MakeVectorIcon(iconPath, 16, "icon-onaccent");
            icoBox.Margin = new Thickness(0, 0, 10, 0);
            Grid.SetColumn(icoBox, 0);
            head.Children.Add(icoBox);

            StackPanel tcol = new StackPanel();
            tcol.VerticalAlignment = VerticalAlignment.Center;
            tcol.Children.Add(MakeText(title, 14, "primary", FontWeights.Bold));
            if (!string.IsNullOrEmpty(subtitle))
            {
                TextBlock st = MakeText(subtitle, 10.5, "muted", FontWeights.Normal);
                st.Margin = new Thickness(0, 1, 0, 0);
                st.TextTrimming = TextTrimming.CharacterEllipsis;
                tcol.Children.Add(st);
            }
            Grid.SetColumn(tcol, 1);
            head.Children.Add(tcol);

            Button close = MakeGhostIconBtn(ICO_CLOSE, 13, "关闭 (Esc)", delegate() { CloseFlyout(); });
            close.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(close, 2);
            head.Children.Add(close);
            return head;
        }

        private Border MakePanelCard(string iconPath, string title, UIElement body)
        {
            Border card = MakeSectionCard();
            card.Tag = "surface";
            card.Margin = new Thickness(0, 0, 0, 10);
            card.Padding = new Thickness(12, 10, 12, 10);
            StackPanel sp = new StackPanel();
            if (title != null) sp.Children.Add(MakeSectionLabel(iconPath, title, null));
            sp.Children.Add(body);
            card.Child = sp;
            return card;
        }

        private ScrollViewer MakeScroll(UIElement content, double maxHeight)
        {
            ScrollViewer sv = new ScrollViewer();
            sv.MaxHeight = maxHeight;
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            sv.Padding = new Thickness(0, 0, 6, 0);
            sv.Margin = new Thickness(0, 0, -6, 0);
            sv.Content = content;
            return sv;
        }

        // ================================================================ sound & pomodoro

        private UIElement BuildSoundContent()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(MakeFlyoutHeader(ICO_FOCUS, "番茄专注 · 声景", "10 种纯算法实时演化白噪音，单主题 5~10 分钟不重复"));

            // big timer
            Border timerCard = MakeSectionCard();
            timerCard.Tag = "surface";
            timerCard.Padding = new Thickness(14, 12, 14, 12);
            Grid tg = new Grid();
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel tl = new StackPanel();
            tl.Children.Add(MakeText(_pomoRunning ? "专注进行中" : "准备开始专注", 11, "muted", FontWeights.SemiBold));
            _pomoClockText = MakeText(string.Format("{0:00}:{1:00}", _pomoRemainingSec / 60, _pomoRemainingSec % 60), 30, "primary", FontWeights.Bold);
            tl.Children.Add(_pomoClockText);
            SoundThemeInfo cur = GetThemeInfo(_sound.CurrentTheme ?? _cfg.SoundTheme);
            tl.Children.Add(MakeText((_sound.IsPlaying ? "正在播放：" : "当前主题：") + cur.Icon + " " + cur.Label, 11, "accent-text", FontWeights.SemiBold));
            Grid.SetColumn(tl, 0);
            tg.Children.Add(tl);

            StackPanel tbtns = new StackPanel();
            tbtns.VerticalAlignment = VerticalAlignment.Center;
            Button playBtn = MakePrimaryBtn(_sound.IsPlaying || _pomoRunning ? "暂停" : "开始专注", _sound.IsPlaying || _pomoRunning ? null : ICO_PLAY_PAUSE,
                "启动或暂停番茄钟与当前声景", delegate()
            {
                if (_sound.IsPlaying || _pomoRunning)
                {
                    _pomoRunning = false;
                    _sound.Stop();
                }
                else
                {
                    _pomoRunning = true;
                    _pomoRemainingSec = _cfg.FocusMinutes * 60;
                    _sound.Start(_cfg.SoundTheme);
                }
                OpenOrRefreshFlyout("sound", false);
                UpdateCompanionBar();
            });
            Button nextBtn = MakeTextBtn("换个主题", "立即切换到下一个白噪音主题", delegate()
            {
                _sound.NextTheme();
                _cfg.SoundTheme = _sound.CurrentTheme;
                SaveConfig();
                OpenOrRefreshFlyout("sound", false);
            });
            nextBtn.Margin = new Thickness(4, 6, 4, 0);
            tbtns.Children.Add(playBtn);
            tbtns.Children.Add(nextBtn);
            Grid.SetColumn(tbtns, 1);
            tg.Children.Add(tbtns);
            timerCard.Child = tg;
            sp.Children.Add(timerCard);

            // play mode segmented + focus length
            DockPanel modeRow = new DockPanel();
            modeRow.Margin = new Thickness(2, 0, 2, 8);
            TextBlock ml = MakeText("播放方式", 11, "muted", FontWeights.SemiBold);
            modeRow.Children.Add(ml);
            StackPanel modeBox = new StackPanel();
            modeBox.Orientation = Orientation.Horizontal;
            modeBox.HorizontalAlignment = HorizontalAlignment.Right;
            string[][] modes = new string[][] { new string[] { "single", "单曲" }, new string[] { "list", "循环" }, new string[] { "shuffle", "随机" } };
            for (int i = 0; i < modes.Length; i++)
            {
                string mKey = modes[i][0];
                CheckBox chip = MakeChip(modes[i][1], _cfg.PlayMode == mKey);
                chip.Margin = new Thickness(5, 0, 0, 0);
                SetFastTooltip(chip, mKey == "single" ? "单曲循环当前主题" : (mKey == "list" ? "每 5~10 分钟自动平滑切到下一主题" : "随机漫游切换不同声景"));
                chip.Click += delegate(object s, RoutedEventArgs ev)
                {
                    _cfg.PlayMode = mKey;
                    _sound.PlayMode = mKey;
                    SaveConfig();
                    OpenOrRefreshFlyout("sound", false);
                };
                modeBox.Children.Add(chip);
            }
            DockPanel.SetDock(modeBox, Dock.Right);
            modeRow.Children.Insert(0, modeBox);
            sp.Children.Add(modeRow);

            UniformGrid ug = new UniformGrid();
            ug.Columns = 2;
            ug.Margin = new Thickness(-3, 0, -3, 4);
            for (int i = 0; i < SoundscapeEngine.Themes.Length; i++)
            {
                SoundThemeInfo info = SoundscapeEngine.Themes[i];
                bool isSel = (_sound.CurrentTheme == info.Id && _sound.IsPlaying);
                Button tb = new Button();
                StackPanel row = new StackPanel();
                row.Orientation = Orientation.Horizontal;
                TextBlock em = MakeText(info.Icon, 14, "keep", FontWeights.Normal);
                em.Margin = new Thickness(0, 0, 7, 0);
                row.Children.Add(em);
                row.Children.Add(MakeText(info.Label, 11.5, "primary", isSel ? FontWeights.Bold : FontWeights.Medium));
                tb.Content = row;
                SetFastTooltip(tb, info.Desc);
                tb.Height = 34;
                tb.Margin = new Thickness(3);
                tb.Padding = new Thickness(10, 0, 8, 0);
                tb.HorizontalContentAlignment = HorizontalAlignment.Left;
                tb.BorderThickness = new Thickness(1);
                tb.Cursor = Cursors.Hand;
                tb.Style = _roundedBtnStyle;
                tb.Tag = isSel ? "1" : "0";
                tb.Click += delegate(object s, RoutedEventArgs ev)
                {
                    _cfg.SoundTheme = info.Id;
                    _sound.Start(info.Id);
                    if (!_pomoRunning)
                    {
                        _pomoRunning = true;
                        _pomoRemainingSec = _cfg.FocusMinutes * 60;
                    }
                    SaveConfig();
                    OpenOrRefreshFlyout("sound", false);
                };
                ug.Children.Add(tb);
            }
            sp.Children.Add(ug);

            StackPanel vol = MakeSliderRow(0, 100, _cfg.SoundVolume * 100.0, delegate(double v) { return string.Format("{0:0}%", v); }, delegate(double v)
            {
                _cfg.SoundVolume = v / 100.0;
                _sound.Volume = _cfg.SoundVolume;
                SaveConfig();
            });
            StackPanel volWrap = new StackPanel();
            volWrap.Orientation = Orientation.Horizontal;
            volWrap.Children.Add(vol);
            volWrap.Children.Add(MakeHelpBadge("独立调节白噪音音量，不影响系统音乐或会议声音"));
            sp.Children.Add(MakeFormRow("声景音量", volWrap));

            ComboBox focusCb = MakeCombo(new string[] { "15|15 分钟", "25|25 分钟 (经典)", "35|35 分钟", "45|45 分钟", "50|50 分钟", "60|60 分钟", "90|90 分钟" },
                _cfg.FocusMinutes.ToString(), 150);
            focusCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                int m;
                if (int.TryParse(GetComboKey(focusCb, "25"), out m))
                {
                    _cfg.FocusMinutes = m;
                    if (!_pomoRunning) _pomoRemainingSec = m * 60;
                    SaveConfig();
                    if (_pomoClockText != null && !_pomoRunning) _pomoClockText.Text = string.Format("{0:00}:00", m);
                }
            };
            sp.Children.Add(MakeFormRow("专注时长", focusCb));
            return sp;
        }

        private CheckBox MakeChip(string text, bool isChecked)
        {
            CheckBox chip = new CheckBox();
            chip.Content = text;
            chip.FontSize = 11;
            chip.FontWeight = FontWeights.SemiBold;
            chip.IsChecked = isChecked;
            object st = Application.Current != null ? Application.Current.TryFindResource("CB.Chip") : null;
            if (st is Style) chip.Style = (Style)st;
            return chip;
        }

        // ================================================================ notes

        private void FocusNoteInput()
        {
            if (_noteInput == null || _flyoutWin == null) return;
            try
            {
                _flyoutWin.Activate();
                _noteInput.Focus();
                Keyboard.Focus(_noteInput);
            }
            catch { }
        }

        private NoteItem FindNote(string id)
        {
            if (_cfg.Notes == null) return null;
            for (int i = 0; i < _cfg.Notes.Count; i++) if (_cfg.Notes[i].Id == id) return _cfg.Notes[i];
            return null;
        }

        private void NotesChanged()
        {
            SaveConfig();
            RefreshNotesPreview();
            if (_activeFlyout == "notes") OpenOrRefreshFlyout("notes", false);
            UpdateCompanionBar();
        }

        private void AddNote(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0) return;
            if (_cfg.Notes == null) _cfg.Notes = new List<NoteItem>();
            NoteItem n = NoteItem.Create(text);
            n.Color = _newNoteColor;
            _cfg.Notes.Add(n);
            NotesChanged();
            FocusNoteInput();
        }

        private void DeleteNote(string id)
        {
            NoteItem n = FindNote(id);
            if (n == null) return;
            _cfg.Notes.Remove(n);
            NotesChanged();
            ShowToast("便签已删除");
        }

        private void ToggleNoteDone(string id)
        {
            NoteItem n = FindNote(id);
            if (n == null) return;
            n.Done = !n.Done;
            NotesChanged();
        }

        private void ToggleNotePin(string id)
        {
            NoteItem n = FindNote(id);
            if (n == null) return;
            n.Pinned = !n.Pinned;
            NotesChanged();
        }

        private void CycleNoteColor(string id)
        {
            NoteItem n = FindNote(id);
            if (n == null) return;
            int idx = Array.IndexOf(NoteColorKeys, n.Color);
            n.Color = NoteColorKeys[(idx + 1 + NoteColorKeys.Length) % NoteColorKeys.Length];
            NotesChanged();
        }

        private UIElement BuildNotesContent()
        {
            List<NoteItem> notes = SortedNotes();
            int open = 0, done = 0;
            for (int i = 0; i < notes.Count; i++) { if (notes[i].Done) done++; else open++; }

            StackPanel sp = new StackPanel();
            sp.Children.Add(MakeFlyoutHeader(ICO_NOTE, "便签", notes.Count == 0 ? "随手记，回车保存" : string.Format("{0} 条待办 · {1} 条已完成", open, done)));

            // composer
            Border composer = MakeSectionCard();
            composer.Tag = "surface";
            composer.Padding = new Thickness(10, 10, 10, 9);
            StackPanel cst = new StackPanel();
            Grid inputRow = new Grid();
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _noteInput = MakeTextBox("", 0);
            _noteInput.Height = 32;
            _noteInput.FontSize = 12;
            _noteInput.MaxLength = 500;
            TextBlock placeholder = MakeText("写点什么… 回车添加，Shift+回车换行", 11.5, "faint", FontWeights.Normal);
            placeholder.IsHitTestVisible = false;
            placeholder.Margin = new Thickness(10, 0, 0, 0);
            _noteInput.TextChanged += delegate(object s, TextChangedEventArgs e)
            {
                placeholder.Visibility = _noteInput.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                _noteInput.Height = _noteInput.Text.Contains("\n") ? double.NaN : 32;
            };
            _noteInput.AcceptsReturn = false;
            _noteInput.TextWrapping = TextWrapping.Wrap;
            _noteInput.MaxHeight = 96;
            TextBox inputRef = _noteInput;
            _noteInput.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
                    {
                        int ci = inputRef.CaretIndex;
                        inputRef.Text = inputRef.Text.Insert(ci, "\n");
                        inputRef.CaretIndex = ci + 1;
                    }
                    else
                    {
                        AddNote(inputRef.Text);
                    }
                    e.Handled = true;
                }
            };
            Grid inputHost = new Grid();
            inputHost.Children.Add(_noteInput);
            inputHost.Children.Add(placeholder);
            Grid.SetColumn(inputHost, 0);
            inputRow.Children.Add(inputHost);
            Button addBtn = MakePrimaryBtn("添加", ICO_PLUS, "添加便签 (Enter)", delegate() { AddNote(inputRef.Text); });
            addBtn.Margin = new Thickness(8, 0, 0, 0);
            addBtn.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(addBtn, 1);
            inputRow.Children.Add(addBtn);
            cst.Children.Add(inputRow);

            StackPanel colorRow = new StackPanel();
            colorRow.Orientation = Orientation.Horizontal;
            colorRow.Margin = new Thickness(2, 8, 0, 0);
            TextBlock cl = MakeText("颜色", 10.5, "muted", FontWeights.SemiBold);
            cl.Margin = new Thickness(0, 0, 8, 0);
            colorRow.Children.Add(cl);
            for (int i = 0; i < NoteColorKeys.Length; i++)
            {
                string key = NoteColorKeys[i];
                Color c = NoteColor(key);
                Ellipse dot = new Ellipse();
                dot.Width = 15;
                dot.Height = 15;
                dot.Margin = new Thickness(0, 0, 7, 0);
                dot.Fill = new SolidColorBrush(c);
                dot.Cursor = Cursors.Hand;
                dot.StrokeThickness = key == _newNoteColor ? 2.5 : 0;
                dot.Stroke = new SolidColorBrush(_fgPrimaryCol);
                dot.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    _newNoteColor = key;
                    string keep = inputRef.Text;
                    OpenOrRefreshFlyout("notes", false);
                    if (_noteInput != null) { _noteInput.Text = keep; _noteInput.CaretIndex = keep.Length; }
                    FocusNoteInput();
                };
                colorRow.Children.Add(dot);
            }
            cst.Children.Add(colorRow);
            composer.Child = cst;
            sp.Children.Add(composer);

            // list
            StackPanel list = new StackPanel();
            if (notes.Count == 0)
            {
                StackPanel empty = new StackPanel();
                empty.Margin = new Thickness(0, 18, 0, 18);
                UIElement ico = MakeVectorIcon(ICO_NOTE, 28, "icon-muted");
                ((FrameworkElement)ico).Opacity = 0.6;
                empty.Children.Add(ico);
                TextBlock et = MakeText("还没有便签，写下第一条吧", 11.5, "muted", FontWeights.Medium);
                et.HorizontalAlignment = HorizontalAlignment.Center;
                et.Margin = new Thickness(0, 8, 0, 0);
                empty.Children.Add(et);
                list.Children.Add(empty);
            }
            for (int i = 0; i < notes.Count; i++) list.Children.Add(BuildNoteCard(notes[i]));
            sp.Children.Add(MakeScroll(list, 340));

            // footer
            if (notes.Count > 0)
            {
                DockPanel foot = new DockPanel();
                foot.Margin = new Thickness(0, 8, 0, 0);
                ComboBox showCb = MakeCombo(new string[] { "0|主页不显示", "1|主页显示 1 条", "2|主页显示 2 条", "3|主页显示 3 条", "4|主页显示 4 条", "5|主页显示 5 条" },
                    _cfg.NotesShownOnCard.ToString(), 132);
                showCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
                {
                    int n;
                    if (int.TryParse(GetComboKey(showCb, "3"), out n))
                    {
                        _cfg.NotesShownOnCard = n;
                        SaveConfig();
                        RefreshNotesPreview();
                    }
                };
                foot.Children.Add(showCb);
                if (done > 0)
                {
                    Button clr = MakeTextBtn(string.Format("清除已完成 ({0})", done), "删除所有已勾选完成的便签", delegate()
                    {
                        _cfg.Notes.RemoveAll(delegate(NoteItem n) { return n.Done; });
                        NotesChanged();
                        ShowToast("已清除完成的便签");
                    });
                    clr.HorizontalAlignment = HorizontalAlignment.Right;
                    clr.Margin = new Thickness(0);
                    foot.Children.Add(clr);
                }
                sp.Children.Add(foot);
            }
            return sp;
        }

        private UIElement BuildNoteCard(NoteItem n)
        {
            string id = n.Id;
            Color c = NoteColor(n.Color);
            Border card = new Border();
            card.CornerRadius = new CornerRadius(12);
            card.Margin = new Thickness(0, 0, 0, 7);
            card.BorderThickness = new Thickness(1);
            card.Tag = "surface";
            card.Background = new SolidColorBrush(_surfaceCol);
            card.BorderBrush = new SolidColorBrush(_surfaceBorderCol);
            card.Opacity = n.Done ? 0.7 : 1.0;

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border bar = new Border();
            bar.CornerRadius = new CornerRadius(12, 0, 0, 12);
            bar.Background = new SolidColorBrush(c);
            Grid.SetColumn(bar, 0);
            g.Children.Add(bar);

            UIElement check = MakeNoteCheck(n, 18);
            ((FrameworkElement)check).Margin = new Thickness(10, 10, 0, 10);
            ((FrameworkElement)check).VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(check, 1);
            g.Children.Add(check);

            StackPanel body = new StackPanel();
            body.Margin = new Thickness(10, 9, 6, 9);
            if (_editingNoteId == id)
            {
                TextBox editor = MakeTextBox(n.Text, 0);
                editor.Height = double.NaN;
                editor.MinHeight = 30;
                editor.TextWrapping = TextWrapping.Wrap;
                editor.AcceptsReturn = true;
                editor.MaxHeight = 140;
                editor.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                editor.PreviewKeyDown += delegate(object s, KeyEventArgs e)
                {
                    if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
                    {
                        e.Handled = true;
                        SaveNoteEdit(id, editor.Text);
                    }
                    else if (e.Key == Key.Escape)
                    {
                        e.Handled = true;
                        _editingNoteId = null;
                        OpenOrRefreshFlyout("notes", false);
                    }
                };
                editor.Loaded += delegate(object s, RoutedEventArgs e)
                {
                    try { _flyoutWin.Activate(); editor.Focus(); editor.CaretIndex = editor.Text.Length; } catch { }
                };
                body.Children.Add(editor);
                TextBlock hint = MakeText("回车保存 · Shift+回车换行 · Esc 取消", 10, "faint", FontWeights.Normal);
                hint.Margin = new Thickness(2, 4, 0, 0);
                body.Children.Add(hint);
            }
            else
            {
                TextBlock t = MakeText(n.Text, 12, n.Done ? "faint" : "primary", FontWeights.Medium);
                t.TextWrapping = TextWrapping.Wrap;
                t.LineHeight = 18;
                t.Cursor = Cursors.IBeam;
                if (n.Done) t.TextDecorations = TextDecorations.Strikethrough;
                t.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    if (e.ClickCount >= 2) { _editingNoteId = id; OpenOrRefreshFlyout("notes", false); e.Handled = true; }
                };
                SetFastTooltip(t, "双击编辑");
                body.Children.Add(t);

                StackPanel meta = new StackPanel();
                meta.Orientation = Orientation.Horizontal;
                meta.Margin = new Thickness(0, 4, 0, 0);
                if (n.Pinned)
                {
                    UIElement pin = MakeVectorIcon(ICO_PIN, 10, "icon-accent");
                    ((FrameworkElement)pin).Margin = new Thickness(0, 0, 3, 0);
                    meta.Children.Add(pin);
                    meta.Children.Add(MakeText("置顶 · ", 10, "accent-text", FontWeights.SemiBold));
                }
                meta.Children.Add(MakeText(FriendlyTime(n.CreatedTicks), 10, "faint", FontWeights.Normal));
                body.Children.Add(meta);
            }
            Grid.SetColumn(body, 2);
            g.Children.Add(body);

            StackPanel actions = new StackPanel();
            actions.Orientation = Orientation.Horizontal;
            actions.VerticalAlignment = VerticalAlignment.Top;
            actions.Margin = new Thickness(0, 5, 5, 0);
            Button pinB = MakeGhostIconBtn(ICO_PIN, 11, n.Pinned ? "取消置顶" : "置顶", delegate() { ToggleNotePin(id); });
            Button colB = MakeGhostIconBtn(ICO_PALETTE, 11, "换个颜色", delegate() { CycleNoteColor(id); });
            Button edB = MakeGhostIconBtn(ICO_EDIT, 11, "编辑", delegate() { _editingNoteId = id; OpenOrRefreshFlyout("notes", false); });
            Button delB = MakeGhostIconBtn(ICO_TRASH, 11, "删除", delegate() { DeleteNote(id); });
            actions.Children.Add(pinB);
            actions.Children.Add(colB);
            actions.Children.Add(edB);
            actions.Children.Add(delB);
            actions.Opacity = 0.35;
            card.MouseEnter += delegate(object s, MouseEventArgs e) { actions.Opacity = 1; };
            card.MouseLeave += delegate(object s, MouseEventArgs e) { actions.Opacity = 0.35; };
            if (_editingNoteId == id) actions.Visibility = Visibility.Collapsed;
            Grid.SetColumn(actions, 3);
            g.Children.Add(actions);

            card.Child = g;
            return card;
        }

        private void SaveNoteEdit(string id, string text)
        {
            NoteItem n = FindNote(id);
            _editingNoteId = null;
            if (n != null)
            {
                text = (text ?? "").Trim();
                if (text.Length == 0) { _cfg.Notes.Remove(n); ShowToast("内容为空，便签已删除"); }
                else n.Text = text;
            }
            NotesChanged();
        }

        private static string FriendlyTime(long ticks)
        {
            if (ticks <= 0) return "";
            DateTime t = new DateTime(ticks);
            TimeSpan ago = DateTime.Now - t;
            if (ago.TotalMinutes < 1) return "刚刚";
            if (ago.TotalHours < 1) return string.Format("{0} 分钟前", (int)ago.TotalMinutes);
            if (t.Date == DateTime.Today) return "今天 " + t.ToString("HH:mm");
            if (t.Date == DateTime.Today.AddDays(-1)) return "昨天 " + t.ToString("HH:mm");
            if (t.Year == DateTime.Now.Year) return t.ToString("M月d日 HH:mm");
            return t.ToString("yyyy-MM-dd");
        }

        // ================================================================ devices

        private UIElement BuildDevicesContent()
        {
            List<DeviceBattery> all = (_snap != null && _snap.Devices != null) ? new List<DeviceBattery>(_snap.Devices) : new List<DeviceBattery>();
            all.Sort(delegate(DeviceBattery a, DeviceBattery b)
            {
                int r = KindRank(a.Kind).CompareTo(KindRank(b.Kind));
                return r != 0 ? r : string.Compare(a.Name, b.Name, StringComparison.CurrentCulture);
            });
            string status = _snap == null ? "" : (_snap.EngineRunning ? "电量引擎运行中" : _snap.EngineStatus);

            StackPanel sp = new StackPanel();
            sp.Children.Add(MakeFlyoutHeader(ICO_BATTERY, "外设电量", string.Format("{0} 台设备 · {1}", all.Count, status)));

            StackPanel list = new StackPanel();
            if (all.Count == 0)
            {
                TextBlock et = MakeHintText("还没有读到任何外设电量。\n· 2.4G 鼠标/键盘：动一动让它从休眠醒来，再点「立即刷新」\n· 蓝牙设备：需要先在 Windows 设置里配对并连接\n· 仍然没有？到 设置 → 外设 打开「全品牌协议探测」，或查看诊断日志");
                et.Margin = new Thickness(4, 6, 4, 10);
                list.Children.Add(et);
            }
            for (int i = 0; i < all.Count; i++) list.Children.Add(BuildDeviceRow(all[i]));
            sp.Children.Add(MakeScroll(list, 330));

            if (_snap != null && _snap.Unadapted != null && _snap.Unadapted.Count > 0)
            {
                StackPanel ua = new StackPanel();
                for (int i = 0; i < _snap.Unadapted.Count && i < 6; i++)
                {
                    UnadaptedDevice u = _snap.Unadapted[i];
                    ua.Children.Add(MakeText(string.Format("{0:X4}:{1:X4}  {2}", u.VendorId, u.ProductId, string.IsNullOrEmpty(u.Product) ? "(未命名接收器)" : u.Product), 10.5, "muted", FontWeights.Normal));
                }
                ua.Children.Add(MakeHintText("这些无线接收器暂未适配私有电量协议。可以把 VID:PID 反馈给上游 MyFinder Device Battery 项目。"));
                Border uc = MakePanelCard(ICO_CHIP, "检测到但未适配", ua);
                uc.Margin = new Thickness(0, 6, 0, 0);
                sp.Children.Add(uc);
            }

            StackPanel btns = new StackPanel();
            btns.Orientation = Orientation.Horizontal;
            btns.HorizontalAlignment = HorizontalAlignment.Right;
            btns.Margin = new Thickness(0, 10, 0, 0);
            btns.Children.Add(MakeTextBtn("诊断日志", "打开 battery-debug.log", delegate() { OpenPath(_battery.LogPath); }));
            btns.Children.Add(MakePrimaryBtn("立即刷新", ICO_REFRESH, "唤醒所有外设并重新读取", delegate()
            {
                _battery.ForcePoll();
                ShowToast("正在唤醒外设刷新电量…");
            }));
            sp.Children.Add(btns);
            return sp;
        }

        private UIElement BuildDeviceRow(DeviceBattery d)
        {
            Border row = new Border();
            row.CornerRadius = new CornerRadius(12);
            row.BorderThickness = new Thickness(1);
            row.Padding = new Thickness(10, 8, 12, 8);
            row.Margin = new Thickness(0, 0, 0, 6);
            row.Tag = "surface";
            row.Background = new SolidColorBrush(_surfaceCol);
            row.BorderBrush = new SolidColorBrush(_surfaceBorderCol);
            row.Opacity = d.Online && !d.Stale ? 1.0 : 0.7;

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border ib = new Border();
            ib.Width = 30;
            ib.Height = 30;
            ib.CornerRadius = new CornerRadius(9);
            ib.Tag = "badge";
            ib.Background = new SolidColorBrush(_badgeBgCol);
            ib.Child = MakeVectorIcon(d.Charging == true ? ICO_BOLT : KindIcon(d.Kind), 15, "icon-accent");
            ib.Margin = new Thickness(0, 0, 10, 0);
            Grid.SetColumn(ib, 0);
            g.Children.Add(ib);

            StackPanel mid = new StackPanel();
            mid.VerticalAlignment = VerticalAlignment.Center;
            TextBlock name = MakeText(string.IsNullOrEmpty(d.Name) ? KindLabel(d.Kind) : d.Name, 12, "primary", FontWeights.SemiBold);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            mid.Children.Add(name);
            List<string> meta = new List<string>();
            meta.Add(KindLabel(d.Kind));
            meta.Add(string.Equals(d.Transport, "Bluetooth", StringComparison.OrdinalIgnoreCase) ? "蓝牙" : (string.IsNullOrEmpty(d.Transport) ? "--" : d.Transport));
            meta.Add(d.Charging == true ? "充电中" : (d.Stale ? "上次读数" : (d.Online ? "在线" : "离线")));
            if (!string.IsNullOrEmpty(d.Provider)) meta.Add(d.Provider);
            TextBlock mt = MakeText(string.Join(" · ", meta.ToArray()), 10, "muted", FontWeights.Normal);
            mt.TextTrimming = TextTrimming.CharacterEllipsis;
            mid.Children.Add(mt);
            Grid.SetColumn(mid, 1);
            g.Children.Add(mid);

            StackPanel right = new StackPanel();
            right.VerticalAlignment = VerticalAlignment.Center;
            right.Width = 74;
            TextBlock pct = MakeText(d.Percent.HasValue ? d.Percent.Value + "%" : "--", 14, "primary", FontWeights.Bold);
            pct.HorizontalAlignment = HorizontalAlignment.Right;
            right.Children.Add(pct);
            Border track = new Border();
            track.Height = 5;
            track.CornerRadius = new CornerRadius(2.5);
            track.Background = new SolidColorBrush(_ringTrackCol);
            track.Margin = new Thickness(0, 4, 0, 0);
            Grid tg = new Grid();
            double p = d.Percent.HasValue ? Math.Max(0, Math.Min(100, d.Percent.Value)) / 100.0 : 0;
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p, GridUnitType.Star) });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - p, GridUnitType.Star) });
            Border fill = new Border();
            fill.CornerRadius = new CornerRadius(2.5);
            Color ca, cb;
            LevelColors(d, out ca, out cb);
            fill.Background = new LinearGradientBrush(ca, cb, new Point(0, 0.5), new Point(1, 0.5));
            tg.Children.Add(fill);
            track.Child = tg;
            right.Children.Add(track);
            Grid.SetColumn(right, 2);
            g.Children.Add(right);

            string tip = d.Name;
            if (!string.IsNullOrEmpty(d.Verification)) tip += "\n适配等级：" + d.Verification;
            if (!string.IsNullOrEmpty(d.ConfirmedAtUtc))
            {
                DateTime t;
                if (DateTime.TryParse(d.ConfirmedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t))
                    tip += "\n最近确认：" + t.ToLocalTime().ToString("HH:mm:ss");
            }
            SetFastTooltip(row, tip);
            row.Child = g;
            return row;
        }

        private void OpenPath(string path)
        {
            try
            {
                if (File.Exists(path) || Directory.Exists(path))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(path);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                else ShowToast("文件还不存在：" + System.IO.Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                ShowToast("无法打开：" + ex.Message);
            }
        }

        // ================================================================ settings

        private UIElement BuildSettingsContent()
        {
            StackPanel root = new StackPanel();
            root.Children.Add(MakeFlyoutHeader(ICO_SETTINGS, "设置", "实时生效 · 自动保存"));

            // tab strip
            Border tabs = new Border();
            tabs.CornerRadius = new CornerRadius(12);
            tabs.Padding = new Thickness(3);
            tabs.Margin = new Thickness(0, 0, 0, 12);
            tabs.Tag = "pill-card";
            tabs.BorderThickness = new Thickness(1);
            tabs.Background = new SolidColorBrush(_btnBgCol);
            tabs.BorderBrush = new SolidColorBrush(_btnBorderCol);
            UniformGrid tg = new UniformGrid();
            tg.Columns = 4;
            string[][] tabDefs = new string[][] {
                new string[] { "general", "常规" }, new string[] { "work", "薪资时间" },
                new string[] { "devices", "外设电量" }, new string[] { "cat", "Bongo 猫" } };
            for (int i = 0; i < tabDefs.Length; i++)
            {
                string key = tabDefs[i][0];
                bool sel = _settingsTab == key;
                Button tb;
                if (sel)
                {
                    tb = MakePrimaryBtn(tabDefs[i][1], null, null, delegate() { });
                    tb.Height = 28;
                    tb.Padding = new Thickness(4, 0, 4, 0);
                }
                else
                {
                    tb = MakeTextBtn(tabDefs[i][1], null, delegate() { _settingsTab = key; OpenOrRefreshFlyout("settings", false); });
                    tb.BorderThickness = new Thickness(0);
                    tb.Background = Brushes.Transparent;
                    tb.Tag = "ghost";
                    tb.Padding = new Thickness(4, 0, 4, 0);
                }
                tb.Margin = new Thickness(1);
                tb.MinWidth = 0;
                tg.Children.Add(tb);
            }
            tabs.Child = tg;
            root.Children.Add(tabs);

            StackPanel body = new StackPanel();
            if (_settingsTab == "work") BuildSettingsWork(body);
            else if (_settingsTab == "devices") BuildSettingsDevices(body);
            else if (_settingsTab == "cat") BuildSettingsCat(body);
            else BuildSettingsGeneral(body);
            root.Children.Add(MakeScroll(body, 470));
            return root;
        }

        // ---- 常规

        private void BuildSettingsGeneral(StackPanel sp)
        {
            // theme swatches
            WrapPanel sw = new WrapPanel();
            for (int i = 0; i < ThemeKit.ThemeOrder.Length; i++)
            {
                string key = ThemeKit.ThemeOrder[i];
                ThemePalette tp = ThemeKit.Get(key);
                bool sel = _cfg.Background == key;
                StackPanel cell = new StackPanel();
                cell.Margin = new Thickness(0, 0, 8, 8);
                cell.Cursor = Cursors.Hand;
                cell.Background = Brushes.Transparent;
                Border chip = new Border();
                chip.Width = 104;
                chip.Height = 44;
                chip.CornerRadius = new CornerRadius(12);
                chip.BorderThickness = new Thickness(sel ? 2.4 : 1);
                chip.BorderBrush = new SolidColorBrush(sel ? _accentCol : _surfaceBorderCol);
                chip.Background = new LinearGradientBrush(tp.CardTop, tp.CardBottom, new Point(0, 0), new Point(1, 1));
                Grid inner = new Grid();
                Border bar = new Border();
                bar.Height = 6;
                bar.Width = 48;
                bar.CornerRadius = new CornerRadius(3);
                bar.HorizontalAlignment = HorizontalAlignment.Left;
                bar.VerticalAlignment = VerticalAlignment.Bottom;
                bar.Margin = new Thickness(10, 0, 0, 10);
                bar.Background = new LinearGradientBrush(tp.Accent, tp.Accent2, new Point(0, 0.5), new Point(1, 0.5));
                TextBlock aa = new TextBlock();
                aa.Text = "Aa";
                aa.FontSize = 13;
                aa.FontWeight = FontWeights.Bold;
                aa.Foreground = new SolidColorBrush(tp.Text);
                aa.Margin = new Thickness(10, 6, 0, 0);
                aa.Tag = "keep";
                inner.Children.Add(aa);
                inner.Children.Add(bar);
                chip.Child = inner;
                cell.Children.Add(chip);
                string label = tp.Label;
                int dotIdx = label.IndexOf(" · ", StringComparison.Ordinal);
                TextBlock lt = MakeText(dotIdx > 0 ? label.Substring(0, dotIdx) : label, 10.5, sel ? "accent-text" : "muted", sel ? FontWeights.Bold : FontWeights.Medium);
                lt.HorizontalAlignment = HorizontalAlignment.Center;
                lt.Margin = new Thickness(0, 4, 0, 0);
                cell.Children.Add(lt);
                SetFastTooltip(cell, label);
                cell.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                {
                    _cfg.Background = key;
                    SaveConfig();
                    ApplyThemeColors();
                    OpenOrRefreshFlyout("settings", false);
                };
                sw.Children.Add(cell);
            }
            StackPanel look = new StackPanel();
            look.Children.Add(sw);

            ComboBox pinCb = MakeCombo(new string[] { "top|始终置顶 (默认)", "desktop|固定桌面底层", "normal|普通窗口" }, _cfg.PinMode, 190);
            pinCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev) { SetPinMode(GetComboKey(pinCb, "top")); };
            look.Children.Add(MakeFormRow("窗口层级", pinCb));
            look.Children.Add(MakeFormRow("界面缩放", MakeSliderRow(75, 140, _cfg.Scale * 100.0, delegate(double v) { return string.Format("{0:0}%", v); }, delegate(double v)
            {
                _cfg.Scale = v / 100.0;
                _scaleTransform.ScaleX = _cfg.Scale;
                _scaleTransform.ScaleY = _cfg.Scale;
                SaveConfig();
            })));
            look.Children.Add(MakeFormRow("整体透明", MakeSliderRow(35, 100, _cfg.Opacity * 100.0, delegate(double v) { return string.Format("{0:0}%", v); }, delegate(double v)
            {
                _cfg.Opacity = v / 100.0;
                _cardBorder.Opacity = _cfg.Opacity;
                SaveConfig();
            })));
            sp.Children.Add(MakePanelCard(ICO_PALETTE, "外观", look));

            // display
            StackPanel disp = new StackPanel();
            ComboBox numCb = MakeCombo(new string[] { "0|防窥脱敏 (奶茶/盲盒)", "1|显示精确数字 (工时+金额)" }, _cfg.ShowExactNumbers ? "1" : "0", 190);
            numCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                bool exact = GetComboKey(numCb, "0") == "1";
                if (exact != _cfg.ShowExactNumbers) ToggleExactNumbers();
            };
            disp.Children.Add(MakeFormRow("收益显示", numCb));
            ComboBox decCb = MakeCombo(new string[] { "0|0 位小数", "1|1 位小数", "2|2 位小数", "3|3 位小数", "4|4 位小数" }, _cfg.DecimalPlaces.ToString(), 120);
            decCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                int d;
                if (int.TryParse(GetComboKey(decCb, "2"), out d)) { _cfg.DecimalPlaces = d; SaveConfig(); UpdateCompanionBar(); }
            };
            disp.Children.Add(MakeFormRow("金额精度", decCb));
            disp.Children.Add(MakeToggleRow("滚轮翻牌数字", "精确模式下金额逐位翻动", _cfg.RollingDigits, delegate(bool on)
            {
                _cfg.RollingDigits = on; SaveConfig(); UpdateCompanionBar();
            }));
            sp.Children.Add(MakePanelCard(ICO_EYE, "显示", disp));

            // reminders
            StackPanel rem = new StackPanel();
            ComboBox hlCb = MakeCombo(new string[] { "30|每 30 分钟", "45|每 45 分钟", "50|每 50 分钟 (推荐)", "60|每 60 分钟", "90|每 90 分钟" },
                _cfg.HealthIntervalMinutes.ToString(), 150);
            hlCb.IsEnabled = _cfg.HealthEnabled;
            rem.Children.Add(MakeToggleRow("续命提醒", "连续工作到点，外框变绿提醒喝水/活动", _cfg.HealthEnabled, delegate(bool on)
            {
                _cfg.HealthEnabled = on;
                hlCb.IsEnabled = on;
                if (!on && _healthAlert) { _healthAlert = false; ApplyThemeColors(); }
                _healthElapsedSec = 0;
                SaveConfig();
            }));
            hlCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                int m;
                if (int.TryParse(GetComboKey(hlCb, "50"), out m)) { _cfg.HealthIntervalMinutes = m; _healthElapsedSec = 0; SaveConfig(); }
            };
            rem.Children.Add(MakeFormRow("提醒间隔", hlCb));
            rem.Children.Add(MakeToggleRow("「吃啥」全天高亮", "关闭则只在 11:30-13:00 / 17:30-19:00 高亮", _cfg.MealAlwaysShow, delegate(bool on)
            {
                _cfg.MealAlwaysShow = on; SaveConfig(); UpdateCompanionBar();
            }));
            TextBox mealBox = MakeTextBox(_cfg.MealOptionsCsv ?? WidgetConfig.DefaultMeals, 0);
            mealBox.Height = 74;
            mealBox.TextWrapping = TextWrapping.Wrap;
            mealBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            mealBox.VerticalContentAlignment = VerticalAlignment.Top;
            mealBox.FontSize = 11;
            mealBox.LostFocus += delegate(object s, RoutedEventArgs e)
            {
                string cleaned = mealBox.Text.Trim();
                if (!string.IsNullOrEmpty(cleaned) && cleaned != _cfg.MealOptionsCsv)
                {
                    _cfg.MealOptionsCsv = cleaned;
                    SaveConfig();
                    ShowToast("外卖菜单已更新");
                }
            };
            StackPanel mealCol = new StackPanel();
            mealCol.Children.Add(mealBox);
            StackPanel mealBtns = new StackPanel();
            mealBtns.Orientation = Orientation.Horizontal;
            mealBtns.Margin = new Thickness(0, 6, 0, 0);
            TextBlock mh = MakeText("逗号分隔，失焦自动保存", 10, "faint", FontWeights.Normal);
            mealBtns.Children.Add(mh);
            Button resetMeal = MakeTextBtn("恢复默认", null, delegate()
            {
                mealBox.Text = WidgetConfig.DefaultMeals;
                _cfg.MealOptionsCsv = WidgetConfig.DefaultMeals;
                SaveConfig();
                ShowToast("外卖菜单已恢复默认");
            });
            resetMeal.Height = 24;
            resetMeal.Margin = new Thickness(10, 0, 0, 0);
            mealBtns.Children.Add(resetMeal);
            mealCol.Children.Add(mealBtns);
            rem.Children.Add(MakeFormRow("外卖菜单", mealCol));
            sp.Children.Add(MakePanelCard(ICO_CLOCK, "提醒", rem));

            // holiday & notes
            StackPanel misc = new StackPanel();
            string curRegKey = (_cfg.HolidayCountry ?? "CN") + "/" + (_cfg.HolidaySubdivision ?? "");
            ComboBox regCb = MakeCombo(HolidayRegions, curRegKey, 210);
            regCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                string val = GetComboKey(regCb, "CN/");
                string[] p = val.Split('/');
                _cfg.HolidayCountry = p[0];
                _cfg.HolidaySubdivision = p.Length > 1 ? p[1] : "";
                SaveConfig();
                LoadHolidayAsync();
            };
            misc.Children.Add(MakeFormRow("假期地区", regCb));
            ComboBox showCb = MakeCombo(new string[] { "0|主页不显示", "1|显示 1 条", "2|显示 2 条", "3|显示 3 条", "4|显示 4 条", "5|显示 5 条" },
                _cfg.NotesShownOnCard.ToString(), 150);
            showCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                int n;
                if (int.TryParse(GetComboKey(showCb, "3"), out n)) { _cfg.NotesShownOnCard = n; SaveConfig(); RefreshNotesPreview(); }
            };
            misc.Children.Add(MakeFormRow("便签预览", showCb));
            sp.Children.Add(MakePanelCard(ICO_CALENDAR, "假期与便签", misc));

            StackPanel sys = new StackPanel();
            sys.Children.Add(MakeToggleRow("开机自启动", "登录 Windows 后自动打开赛博牛棚（仅当前用户，无需管理员）", AutoStart.IsEnabled(), delegate(bool on)
            {
                string err = AutoStart.SetEnabled(on);
                if (err != null) ShowToast("设置开机自启动失败：" + err);
                else ShowToast(on ? "已开启开机自启动" : "已关闭开机自启动");
            }));
            sp.Children.Add(MakePanelCard(ICO_SETTINGS, "系统", sys));

            TextBlock about = MakeHintText(string.Format("赛博牛棚 v{0} · 配置保存在程序目录 widget-config.json\n快捷键：Ctrl+Alt+L 点击穿透 · Ctrl+Alt+B 老板键", AppVersion));
            about.HorizontalAlignment = HorizontalAlignment.Center;
            about.TextAlignment = TextAlignment.Center;
            about.Margin = new Thickness(0, 2, 0, 4);
            sp.Children.Add(about);
        }

        // ---- 薪资时间

        private void BuildSettingsWork(StackPanel sp)
        {
            TextBlock convPreview = MakeText(SalaryCalculator.FormatConversionSummary(_cfg), 11, "accent-text", FontWeights.SemiBold);
            convPreview.TextWrapping = TextWrapping.Wrap;
            convPreview.LineHeight = 17;
            Action refreshPreview = delegate()
            {
                convPreview.Text = SalaryCalculator.FormatConversionSummary(_cfg);
                UpdateCompanionBar();
            };

            StackPanel sal = new StackPanel();
            StackPanel salRow = new StackPanel();
            salRow.Orientation = Orientation.Horizontal;
            ComboBox salModeCb = MakeCombo(new string[] { "monthly|月薪", "daily|日薪", "hourly|时薪" }, _cfg.SalaryMode ?? "monthly", 68);
            TextBox salAmtBox = MakeTextBox(_cfg.SalaryAmount.ToString("0.##", CultureInfo.InvariantCulture), 92);
            salAmtBox.Margin = new Thickness(6, 0, 6, 0);
            AttachNumericOnlyFilter(salAmtBox);
            string curSym = string.IsNullOrEmpty(_cfg.CurrencySymbol) ? "¥" : _cfg.CurrencySymbol;
            string[] curPairs = EnsureOptionInPairs(new string[] {
                "¥|¥ CNY", "A$|A$ AUD", "$|$ USD", "HK$|HK$", "NT$|NT$", "S$|S$", "€|€ EUR", "£|£ GBP", "₩|₩ KRW"
            }, curSym, "");
            ComboBox curCb = MakeCombo(curPairs, curSym, 84);
            salModeCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                _cfg.SalaryMode = GetComboKey(salModeCb, "monthly");
                SaveConfig();
                refreshPreview();
            };
            salAmtBox.TextChanged += delegate(object s, TextChangedEventArgs ev)
            {
                double v;
                if (double.TryParse(salAmtBox.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out v) && v > 0)
                {
                    _cfg.SalaryAmount = v;
                    if (_cfg.SalaryMode == "monthly") _cfg.MonthlySalary = v;
                    SaveConfig();
                    refreshPreview();
                }
            };
            salAmtBox.LostFocus += delegate(object s, RoutedEventArgs ev)
            {
                double v;
                if (!double.TryParse(salAmtBox.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out v) || v <= 0)
                    salAmtBox.Text = _cfg.SalaryAmount.ToString("0.##", CultureInfo.InvariantCulture);
            };
            curCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                _cfg.CurrencySymbol = GetComboKey(curCb, "¥");
                SaveConfig();
                refreshPreview();
            };
            salRow.Children.Add(salModeCb);
            salRow.Children.Add(salAmtBox);
            salRow.Children.Add(curCb);
            sal.Children.Add(MakeFormRow("薪资", salRow));

            string curDaysKey = _cfg.WorkDaysPerMonth.ToString("0.##", CultureInfo.InvariantCulture);
            string[] dayPairs = EnsureOptionInPairs(new string[] {
                "21.75|21.75 天 (法定)", "20|20 天", "21|21 天", "22|22 天", "23|23 天", "24|24 天", "25|25 天", "26|26 天", "28|28 天", "30|30 天", "31|31 天"
            }, curDaysKey, " 天");
            ComboBox daysCb = MakeCombo(dayPairs, curDaysKey, 150);
            daysCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                double d;
                if (double.TryParse(GetComboKey(daysCb, "21.75"), NumberStyles.Any, CultureInfo.InvariantCulture, out d) && d >= 1 && d <= 31)
                {
                    _cfg.WorkDaysPerMonth = d;
                    SaveConfig();
                    refreshPreview();
                }
            };
            StackPanel daysCol = new StackPanel();
            daysCol.Children.Add(daysCb);
            daysCol.Children.Add(MakeHintText("月薪模式：日薪 = 月薪 ÷ 计薪天数"));
            sal.Children.Add(MakeFormRow("月计薪天数", daysCol));

            Border prevBox = new Border();
            prevBox.CornerRadius = new CornerRadius(10);
            prevBox.Padding = new Thickness(10, 7, 10, 7);
            prevBox.Margin = new Thickness(0, 4, 0, 0);
            prevBox.Tag = "badge";
            prevBox.Background = new SolidColorBrush(_badgeBgCol);
            prevBox.Child = convPreview;
            sal.Children.Add(prevBox);

            List<string> payDays = new List<string>();
            for (int d = 1; d <= 31; d++) payDays.Add(string.Format("{0}|每月 {0} 日", d));
            ComboBox payCb = MakeCombo(payDays.ToArray(), _cfg.Payday.ToString(), 120);
            payCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                int d;
                if (int.TryParse(GetComboKey(payCb, "15"), out d)) { _cfg.Payday = d; SaveConfig(); UpdateCompanionBar(); }
            };
            sal.Children.Add(MakeFormRow("发薪日", payCb));
            sp.Children.Add(MakePanelCard(ICO_WALLET, "薪资", sal));

            // schedule
            StackPanel sch = new StackPanel();
            StackPanel whRow = new StackPanel();
            whRow.Orientation = Orientation.Horizontal;
            string curStart = _cfg.StartTime ?? "09:00";
            string curEnd = _cfg.EndTime ?? "18:00";
            ComboBox startCb = MakeCombo(BuildTimeSlotPairs(0, 23, 15, curStart), curStart, 82);
            ComboBox endCb = MakeCombo(BuildTimeSlotPairs(0, 23, 15, curEnd), curEnd, 82);
            TextBlock to1 = MakeText("  至  ", 11.5, "muted", FontWeights.Normal);
            startCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev) { _cfg.StartTime = GetComboKey(startCb, "09:00"); SaveConfig(); refreshPreview(); };
            endCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev) { _cfg.EndTime = GetComboKey(endCb, "18:00"); SaveConfig(); refreshPreview(); };
            whRow.Children.Add(startCb);
            whRow.Children.Add(to1);
            whRow.Children.Add(endCb);
            sch.Children.Add(MakeFormRow("上下班", whRow));

            StackPanel lunchRow = new StackPanel();
            lunchRow.Orientation = Orientation.Horizontal;
            string curLStart = _cfg.LunchStart ?? "12:00";
            string curLEnd = _cfg.LunchEnd ?? "13:00";
            ComboBox lStartCb = MakeCombo(BuildTimeSlotPairs(11, 15, 15, curLStart), curLStart, 82);
            ComboBox lEndCb = MakeCombo(BuildTimeSlotPairs(11, 15, 15, curLEnd), curLEnd, 82);
            TextBlock to2 = MakeText("  至  ", 11.5, "muted", FontWeights.Normal);
            lStartCb.IsEnabled = _cfg.DeductLunch;
            lEndCb.IsEnabled = _cfg.DeductLunch;
            lStartCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev) { _cfg.LunchStart = GetComboKey(lStartCb, "12:00"); SaveConfig(); refreshPreview(); };
            lEndCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev) { _cfg.LunchEnd = GetComboKey(lEndCb, "13:00"); SaveConfig(); refreshPreview(); };
            lunchRow.Children.Add(lStartCb);
            lunchRow.Children.Add(to2);
            lunchRow.Children.Add(lEndCb);
            sch.Children.Add(MakeToggleRow("扣除午休", "午休时段不计薪", _cfg.DeductLunch, delegate(bool on)
            {
                _cfg.DeductLunch = on;
                lStartCb.IsEnabled = on;
                lEndCb.IsEnabled = on;
                SaveConfig();
                refreshPreview();
            }));
            sch.Children.Add(MakeFormRow("午休时段", lunchRow));

            WrapPanel wd = new WrapPanel();
            string[] dayNames = new string[] { "一", "二", "三", "四", "五", "六", "日" };
            for (int i = 0; i < 7; i++)
            {
                int dayIdx = i;
                bool on = (_cfg.WorkDays != null && _cfg.WorkDays.Length == 7) ? _cfg.WorkDays[dayIdx] : (dayIdx < 5);
                CheckBox chip = MakeChip(dayNames[i], on);
                chip.Margin = new Thickness(0, 0, 5, 4);
                chip.Width = 34;
                chip.Checked += delegate(object s, RoutedEventArgs ev) { _cfg.WorkDays[dayIdx] = true; SaveConfig(); UpdateCompanionBar(); };
                chip.Unchecked += delegate(object s, RoutedEventArgs ev) { _cfg.WorkDays[dayIdx] = false; SaveConfig(); UpdateCompanionBar(); };
                wd.Children.Add(chip);
            }
            StackPanel wdCol = new StackPanel();
            wdCol.Children.Add(wd);
            wdCol.Children.Add(MakeHintText("单次调休：主窗口右键 → 今天请假 / 今天要上班"));
            sch.Children.Add(MakeFormRow("工作日", wdCol));

            string curMulKey = _cfg.OvertimeMultiplier.ToString("0.##", CultureInfo.InvariantCulture);
            string[] mulPairs = EnsureOptionInPairs(new string[] {
                "1|1.0x", "1.2|1.2x", "1.5|1.5x (常规)", "2|2.0x (周末)", "2.5|2.5x", "3|3.0x (法定)"
            }, curMulKey, "x");
            ComboBox mulCb = MakeCombo(mulPairs, curMulKey, 120);
            mulCb.IsEnabled = _cfg.OvertimeEnabled;
            mulCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                double m;
                if (double.TryParse(GetComboKey(mulCb, "1.5"), NumberStyles.Any, CultureInfo.InvariantCulture, out m) && m > 0)
                {
                    _cfg.OvertimeMultiplier = m;
                    SaveConfig();
                    UpdateCompanionBar();
                }
            };
            sch.Children.Add(MakeToggleRow("加班计薪", "下班后继续按倍率累计", _cfg.OvertimeEnabled, delegate(bool on)
            {
                _cfg.OvertimeEnabled = on;
                mulCb.IsEnabled = on;
                SaveConfig();
                UpdateCompanionBar();
            }));
            sch.Children.Add(MakeFormRow("加班倍率", mulCb));
            sp.Children.Add(MakePanelCard(ICO_CLOCK, "上班时间", sch));
        }

        // ---- 外设电量

        private void BuildSettingsDevices(StackPanel sp)
        {
            StackPanel eng = new StackPanel();
            string status = _snap == null ? "--" : (_snap.EngineRunning ? "运行中" : _snap.EngineStatus);
            int devCount = (_snap != null && _snap.Devices != null) ? _snap.Devices.Count : 0;
            int unadapted = (_snap != null && _snap.Unadapted != null) ? _snap.Unadapted.Count : 0;
            Border st = new Border();
            st.CornerRadius = new CornerRadius(10);
            st.Padding = new Thickness(10, 7, 10, 7);
            st.Margin = new Thickness(0, 0, 0, 6);
            st.Tag = "badge";
            st.Background = new SolidColorBrush(_badgeBgCol);
            TextBlock stt = MakeText(string.Format("引擎：{0} · 已识别 {1} 台{2}", status, devCount,
                unadapted > 0 ? string.Format(" · {0} 个接收器未适配", unadapted) : ""), 11, "accent-text", FontWeights.SemiBold);
            stt.TextWrapping = TextWrapping.Wrap;
            st.Child = stt;
            eng.Children.Add(st);

            eng.Children.Add(MakeToggleRow("全品牌协议探测",
                "对未知 2.4G 接收器按厂商协议族安全试探（只读电量），识别结果会记住，下次秒出。关闭后只读内置型号表。",
                _cfg.ProbeFamilies, delegate(bool on)
            {
                _cfg.ProbeFamilies = on;
                _battery.ProbeFamilies = on;
                SaveConfig();
                _battery.Restart();
                ShowToast("电量引擎正在按新设置重启…");
            }));
            eng.Children.Add(MakeToggleRow("增强蓝牙读取（PowerShell）",
                "默认用系统 SetupAPI 读蓝牙电量。开启后引擎额外调用 PowerShell 读取连接状态，更准但少数杀毒软件会误报。",
                _cfg.EngineBluetooth, delegate(bool on)
            {
                _cfg.EngineBluetooth = on;
                _battery.EngineBluetooth = on;
                SaveConfig();
                _battery.Restart();
                ShowToast("电量引擎正在按新设置重启…");
            }));
            ComboBox pollCb = MakeCombo(new string[] { "10|每 10 秒", "20|每 20 秒 (推荐)", "30|每 30 秒", "60|每 60 秒", "120|每 2 分钟" },
                _cfg.BatteryPollSeconds.ToString(), 150);
            pollCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                int v;
                if (int.TryParse(GetComboKey(pollCb, "20"), out v)) { _cfg.BatteryPollSeconds = v; _battery.PollSeconds = v; SaveConfig(); }
            };
            eng.Children.Add(MakeFormRow("刷新频率", pollCb));

            StackPanel btns = new StackPanel();
            btns.Orientation = Orientation.Horizontal;
            btns.Margin = new Thickness(0, 6, 0, 0);
            btns.Children.Add(MakeTextBtn("查看全部外设", null, delegate() { OpenOrRefreshFlyout("devices", false); }));
            btns.Children.Add(MakeTextBtn("诊断日志", "打开 battery-debug.log", delegate() { OpenPath(_battery.LogPath); }));
            btns.Children.Add(MakeTextBtn("重启引擎", null, delegate() { _battery.Restart(); ShowToast("电量引擎正在重启…"); }));
            eng.Children.Add(btns);
            sp.Children.Add(MakePanelCard(ICO_CHIP, "电量引擎", eng));

            TextBlock info = MakeHintText("引擎来自 MyFinder Device Battery 定制版（含 ATK A9 Plus 等补丁），覆盖罗技、雷蛇、赛睿、海盗船、华硕、HyperX、VGN、迈从、ATK、狼蛛、雷柏、达尔优、Keychron 等数十个品牌协议，蓝牙设备读取 Windows 系统电量。所有读取均为只读，不会改写外设设置。");
            sp.Children.Add(MakePanelCard(ICO_SPARK, "关于兼容性", info));
        }

        // ---- Bongo Cat

        private void BuildSettingsCat(StackPanel sp)
        {
            bool assets = BongoCatWindow.AssetsPresent(_baseDir);
            StackPanel main = new StackPanel();
            main.Children.Add(MakeToggleRow("启用 Bongo Cat",
                assets ? "一只跟着你敲键盘、点鼠标的桌面猫猫。只在开启时监听按键状态，不记录任何内容。" : "缺少 assets\\bongo 素材文件夹，无法启用。",
                _cfg.BongoEnabled, delegate(bool on) { SetBongoEnabled(on, true); }));

            ComboBox modelCb = MakeCombo(new string[] { "keyboard|键盘猫（双爪敲键盘）", "standard|标准猫（键盘 + 鼠标）" }, _cfg.BongoModel, 210);
            modelCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                _cfg.BongoModel = GetComboKey(modelCb, "keyboard");
                if (_bongo != null) _bongo.LoadModel(_cfg.BongoModel);
                SaveConfig();
            };
            main.Children.Add(MakeFormRow("猫猫模型", modelCb));
            List<string> skinItems = new List<string>();
            foreach (KeyValuePair<string, string> sk in BongoCatWindow.ListSkins(_baseDir)) skinItems.Add(sk.Key + "|" + sk.Value);
            ComboBox skinCb = MakeCombo(skinItems.ToArray(), _cfg.BongoSkin ?? "classic", 210);
            skinCb.SelectionChanged += delegate(object s, SelectionChangedEventArgs ev)
            {
                string id = GetComboKey(skinCb, "classic");
                if (_bongo != null) _bongo.SwitchSkin(id);
                else { _cfg.BongoSkin = id; SaveConfig(); }
            };
            main.Children.Add(MakeFormRow("猫猫皮肤", skinCb));
            main.Children.Add(MakeFormRow("大小", MakeSliderRow(25, 150, _cfg.BongoScale * 100.0, delegate(double v) { return string.Format("{0:0}%", v); }, delegate(double v)
            {
                _cfg.BongoScale = Math.Round(v) / 100.0;
                ApplyBongoSettings();
            })));
            main.Children.Add(MakeFormRow("不透明度", MakeSliderRow(30, 100, _cfg.BongoOpacity * 100.0, delegate(double v) { return string.Format("{0:0}%", v); }, delegate(double v)
            {
                _cfg.BongoOpacity = v / 100.0;
                ApplyBongoSettings();
            })));
            sp.Children.Add(MakePanelCard(ICO_CAT, "Bongo Cat", main));

            StackPanel beh = new StackPanel();
            beh.Children.Add(MakeToggleRow("始终置顶", null, _cfg.BongoTopmost, delegate(bool on) { _cfg.BongoTopmost = on; ApplyBongoSettings(); }));
            beh.Children.Add(MakeToggleRow("点击穿透", "开启后鼠标会穿过猫猫，可在这里或托盘菜单关闭", _cfg.BongoClickThrough, delegate(bool on) { _cfg.BongoClickThrough = on; ApplyBongoSettings(); }));
            beh.Children.Add(MakeToggleRow("镜像翻转", null, _cfg.BongoMirror, delegate(bool on) { _cfg.BongoMirror = on; ApplyBongoSettings(); }));
            beh.Children.Add(MakeToggleRow("显示桌子与键盘", "关闭后只保留猫猫本体", _cfg.BongoShowBackground, delegate(bool on) { _cfg.BongoShowBackground = on; ApplyBongoSettings(); }));
            StackPanel posRow = new StackPanel();
            posRow.Orientation = Orientation.Horizontal;
            posRow.Margin = new Thickness(0, 6, 0, 0);
            posRow.Children.Add(MakeTextBtn("复位到屏幕左下角", null, delegate()
            {
                _cfg.BongoHasPos = false;
                SaveConfig();
                if (_bongo != null) { SetBongoEnabled(false, false); SetBongoEnabled(true, false); }
            }));
            beh.Children.Add(posRow);
            sp.Children.Add(MakePanelCard(ICO_SETTINGS, "行为", beh));

            TextBlock tips = MakeHintText("拖动猫猫移动位置 · 在猫猫上滚轮缩放 · 右键猫猫打开菜单\n美术素材来自 BongoCat（ayangweb，MIT），已预渲染为静态帧，无需额外运行库。");
            sp.Children.Add(tips);
        }
    }
}
