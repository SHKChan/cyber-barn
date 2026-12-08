using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace CyberBarn
{
    public partial class MainWindow
    {
        // card chrome
        private ScaleTransform _scaleTransform;
        private Border _cardBorder;
        private Border _cardGlow;
        private StackPanel _rootStack;
        private TextBlock _subTagText;
        private Ellipse _statusDot;
        private TextBlock _clockText;

        // header buttons
        private Button _numToggleBtn;
        private Button _ctBtn;
        private Button _cafBtn;
        private Button _catBtn;
        private Button _setBtn;

        // batteries
        private Border _batterySectionBorder;
        private Grid _batteryGrid;
        private TextBlock _batteryCountText;
        private Ellipse _engineDot;

        // audio
        private Border _audioSectionBorder;
        private Slider _volSlider;
        private TextBlock _volNumText;
        private Button _volIconBtn;
        private Button _muteBtn;

        // dashboard
        private Border _dashBorder;
        private Border _eventBannerBorder;
        private TextBlock _eventBannerText;
        private Grid _earnRow;
        private TextBlock _earnPrefixText;
        private RollingNumberControl _earnRollingNum;
        private TextBlock _earnBigText;
        private Border _earnSubChip;
        private TextBlock _earnSubText;
        private Border _earnProgressTrack;
        private Grid _earnProgressGrid;
        private Border _earnProgressFill;
        private Border _offworkPill;
        private TextBlock _offworkText;
        private Border _holidayPill;
        private TextBlock _holidayText;

        // quick actions
        private UniformGrid _quickActionGrid;
        private Button _qaNoteBtn;
        private Button _qaCleanBtn;
        private Button _qaSlackBtn;
        private Button _qaPomoBtn;
        private Button _qaMealBtn;
        private Button _bossExitBtn;

        // notes preview
        private Border _notesBorder;
        private StackPanel _notesList;
        private TextBlock _notesCountText;

        // toast
        private Border _toastBorder;
        private TextBlock _toastLabel;
        private bool _toastShown = false;

        private void BuildUI()
        {
            Grid outer = new Grid();
            outer.Margin = new Thickness(16);
            _scaleTransform = new ScaleTransform(_cfg.Scale, _cfg.Scale);
            outer.LayoutTransform = _scaleTransform;

            _cardBorder = new Border();
            _cardBorder.Width = BASE_WIDTH;
            _cardBorder.CornerRadius = new CornerRadius(24);
            _cardBorder.BorderThickness = new Thickness(1.3);
            _cardBorder.Opacity = _cfg.Opacity;
            _cardBorder.ContextMenu = BuildMainContextMenu();

            DropShadowEffect shadow = new DropShadowEffect();
            shadow.Color = Color.FromRgb(15, 18, 28);
            shadow.BlurRadius = 28;
            shadow.ShadowDepth = 6;
            shadow.Direction = 270;
            shadow.Opacity = 0.3;
            _cardBorder.Effect = shadow;

            Grid cardGrid = new Grid();
            _cardGlow = new Border();
            _cardGlow.CornerRadius = new CornerRadius(23);
            _cardGlow.BorderThickness = new Thickness(1.2, 1.2, 1.2, 0);
            _cardGlow.IsHitTestVisible = false;
            cardGrid.Children.Add(_cardGlow);

            _rootStack = new StackPanel();
            _rootStack.Orientation = Orientation.Vertical;
            _rootStack.Margin = new Thickness(14, 13, 14, 12);
            cardGrid.Children.Add(_rootStack);
            _cardBorder.Child = cardGrid;

            BuildHeader();
            BuildBatterySection();
            BuildAudioSection();
            BuildDashboard();
            BuildQuickActions();
            BuildNotesSection();
            BuildToast();

            outer.Children.Add(_cardBorder);
            this.Content = outer;

            RefreshBatteryRings();
            SyncAudioFromOS();
            RefreshNotesPreview();
            UpdateCompanionBar();
        }

        // ---------------------------------------------------------------- header

        private void BuildHeader()
        {
            Grid header = new Grid();
            header.Margin = new Thickness(0, 0, 0, 12);
            header.Background = Brushes.Transparent;
            header.Cursor = Cursors.SizeAll;
            header.MouseLeftButtonDown += OnDragMouseDown;
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleLeft = new StackPanel();
            titleLeft.Orientation = Orientation.Horizontal;
            titleLeft.VerticalAlignment = VerticalAlignment.Center;

            Border avFrame = new Border();
            avFrame.Width = 36;
            avFrame.Height = 36;
            avFrame.CornerRadius = new CornerRadius(12);
            avFrame.Margin = new Thickness(0, 0, 10, 0);
            avFrame.Tag = "accent-fill";
            avFrame.Background = AccentGrad();
            string pngPath = System.IO.Path.Combine(_baseDir, "assets", "icon.png");
            bool hasAvatar = false;
            if (File.Exists(pngPath))
            {
                try
                {
                    ImageBrush ib = new ImageBrush(new BitmapImage(new Uri(pngPath, UriKind.Absolute)));
                    ib.Stretch = Stretch.UniformToFill;
                    Border pic = new Border();
                    pic.CornerRadius = new CornerRadius(10.5);
                    pic.Margin = new Thickness(1.5);
                    pic.Background = ib;
                    avFrame.Child = pic;
                    hasAvatar = true;
                }
                catch { }
            }
            if (!hasAvatar)
            {
                avFrame.Child = MakeVectorIcon(ICO_SPARK, 18, "icon-onaccent");
            }
            titleLeft.Children.Add(avFrame);

            StackPanel titleCol = new StackPanel();
            titleCol.VerticalAlignment = VerticalAlignment.Center;
            TextBlock titleTxt = MakeText("赛博牛棚", 15.5, "primary", FontWeights.Bold);
            titleCol.Children.Add(titleTxt);

            StackPanel statusRow = new StackPanel();
            statusRow.Orientation = Orientation.Horizontal;
            statusRow.Margin = new Thickness(0, 2, 0, 0);
            _statusDot = new Ellipse();
            _statusDot.Width = 7;
            _statusDot.Height = 7;
            _statusDot.Margin = new Thickness(1, 0, 6, 0);
            _statusDot.VerticalAlignment = VerticalAlignment.Center;
            _statusDot.Fill = new SolidColorBrush(Color.FromRgb(16, 185, 129));
            _subTagText = MakeText("满电待宰", 10.5, "accent-text", FontWeights.SemiBold);
            _clockText = MakeText("", 10.5, "faint", FontWeights.Normal);
            _clockText.Margin = new Thickness(6, 0, 0, 0);
            statusRow.Children.Add(_statusDot);
            statusRow.Children.Add(_subTagText);
            statusRow.Children.Add(_clockText);
            titleCol.Children.Add(statusRow);
            titleLeft.Children.Add(titleCol);
            Grid.SetColumn(titleLeft, 0);
            header.Children.Add(titleLeft);

            StackPanel topTools = new StackPanel();
            topTools.Orientation = Orientation.Horizontal;
            topTools.VerticalAlignment = VerticalAlignment.Center;

            _numToggleBtn = MakeIconMiniBtn(_cfg.ShowExactNumbers ? ICO_EYE : ICO_EYE_OFF,
                "切换显示精确工时/金额 或 隐私脱敏模式", delegate() { ToggleExactNumbers(); });
            _ctBtn = MakeIconMiniBtn(ICO_GHOST, "点击穿透（穿透后防误触，按 Ctrl+Alt+L 或托盘右键解锁）", delegate() { ToggleClickThrough(); });
            _cafBtn = MakeIconMiniBtn(ICO_COFFEE, "摸鱼防锁屏保活（离开工位不自动熄屏/锁屏）", delegate() { ToggleCaffeine(); });
            _catBtn = MakeIconMiniBtn(ICO_CAT, "Bongo Cat 桌面猫猫（开/关）\n右键猫猫可切换模型、镜像、大小", delegate() { SetBongoEnabled(!_cfg.BongoEnabled, true); });
            _setBtn = MakeIconMiniBtn(ICO_SETTINGS, "打开设置（自动选择屏幕空闲方向弹出）", delegate() { ToggleFlyout("settings"); });
            topTools.Children.Add(_numToggleBtn);
            topTools.Children.Add(_ctBtn);
            topTools.Children.Add(_cafBtn);
            topTools.Children.Add(_catBtn);
            topTools.Children.Add(_setBtn);
            Grid.SetColumn(topTools, 1);
            header.Children.Add(topTools);

            _rootStack.Children.Add(header);
        }

        // ---------------------------------------------------------------- batteries

        private void BuildBatterySection()
        {
            _batterySectionBorder = MakeSectionCard();
            _batterySectionBorder.Padding = new Thickness(10, 9, 10, 9);

            StackPanel stack = new StackPanel();

            StackPanel right = new StackPanel();
            right.Orientation = Orientation.Horizontal;
            right.VerticalAlignment = VerticalAlignment.Center;
            _engineDot = new Ellipse();
            _engineDot.Width = 6;
            _engineDot.Height = 6;
            _engineDot.Margin = new Thickness(0, 0, 5, 0);
            _engineDot.VerticalAlignment = VerticalAlignment.Center;
            _batteryCountText = MakeText("", 10.5, "muted", FontWeights.SemiBold);
            _batteryCountText.Cursor = Cursors.Hand;
            _batteryCountText.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { ToggleFlyout("devices"); e.Handled = true; };
            SetFastTooltip(_batteryCountText, "查看全部外设电量与引擎状态");
            Button refresh = MakeGhostIconBtn(ICO_REFRESH, 12, "立即唤醒外设刷新电量", delegate()
            {
                _battery.ForcePoll();
                ShowToast("正在唤醒外设刷新电量…");
            });
            refresh.Margin = new Thickness(4, -4, -4, -4);
            right.Children.Add(_engineDot);
            right.Children.Add(_batteryCountText);
            right.Children.Add(refresh);
            DockPanel label = MakeSectionLabel(ICO_BATTERY, "外设电量", right);
            label.Cursor = Cursors.Hand;
            label.Background = Brushes.Transparent;
            label.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { ToggleFlyout("devices"); };
            stack.Children.Add(label);

            _batteryGrid = new Grid();
            _batteryGrid.Background = Brushes.Transparent;
            stack.Children.Add(_batteryGrid);

            _batterySectionBorder.Child = stack;
            _rootStack.Children.Add(_batterySectionBorder);
        }

        private void RefreshBatteryRings()
        {
            if (_batteryGrid == null) return;
            _batteryGrid.Children.Clear();
            _batteryGrid.ColumnDefinitions.Clear();

            List<DeviceBattery> all = (_snap != null && _snap.Devices != null) ? _snap.Devices : new List<DeviceBattery>();
            List<DeviceBattery> show = PickRingDevices(all, 4);
            int real = 0;
            for (int i = 0; i < all.Count; i++) if (all[i].Percent.HasValue) real++;

            if (show.Count == 0)
            {
                show.Add(MakePlaceholder("mouse", "鼠标"));
                show.Add(MakePlaceholder("keyboard", "键盘"));
            }
            else if (show.Count == 1)
            {
                show.Add(MakePlaceholder(show[0].Kind == "mouse" ? "keyboard" : "mouse", show[0].Kind == "mouse" ? "键盘" : "鼠标"));
            }

            for (int i = 0; i < show.Count; i++)
            {
                _batteryGrid.ColumnDefinitions.Add(new ColumnDefinition());
                UIElement ringCard = BuildRingCard(show[i]);
                Grid.SetColumn(ringCard, i);
                _batteryGrid.Children.Add(ringCard);
            }

            if (_batteryCountText != null)
            {
                int extra = Math.Max(0, all.Count - Math.Min(all.Count, 4));
                _batteryCountText.Text = all.Count == 0 ? "未发现外设" : (extra > 0 ? string.Format("{0} 台 · 还有 {1}", all.Count, extra) : string.Format("{0} 台", all.Count));
                bool running = _snap != null && _snap.EngineRunning;
                _engineDot.Fill = new SolidColorBrush(running ? _pal.Good : _pal.Warn);
                SetFastTooltip(_engineDot, running ? "电量引擎运行中" : ("电量引擎：" + (_snap != null ? _snap.EngineStatus : "启动中")));
            }
        }

        private static int KindRank(string kind)
        {
            if (kind == "mouse") return 0;
            if (kind == "keyboard") return 1;
            if (kind == "headset") return 2;
            if (kind == "gamepad") return 3;
            return 4;
        }

        /// <summary>One device per kind first (mouse, keyboard, headset, gamepad), live readings before cached ones.</summary>
        private List<DeviceBattery> PickRingDevices(List<DeviceBattery> all, int max)
        {
            List<DeviceBattery> sorted = new List<DeviceBattery>(all);
            sorted.Sort(delegate(DeviceBattery a, DeviceBattery b)
            {
                int pa = a.Percent.HasValue ? (a.Stale ? 1 : 0) : 2;
                int pb = b.Percent.HasValue ? (b.Stale ? 1 : 0) : 2;
                if (pa != pb) return pa.CompareTo(pb);
                return KindRank(a.Kind).CompareTo(KindRank(b.Kind));
            });
            List<DeviceBattery> pick = new List<DeviceBattery>();
            HashSet<string> kinds = new HashSet<string>();
            for (int i = 0; i < sorted.Count && pick.Count < max; i++)
            {
                if (kinds.Add(sorted[i].Kind ?? "")) pick.Add(sorted[i]);
            }
            for (int i = 0; i < sorted.Count && pick.Count < max; i++)
            {
                if (!pick.Contains(sorted[i])) pick.Add(sorted[i]);
            }
            pick.Sort(delegate(DeviceBattery a, DeviceBattery b) { return KindRank(a.Kind).CompareTo(KindRank(b.Kind)); });
            return pick;
        }

        private DeviceBattery MakePlaceholder(string kind, string label)
        {
            DeviceBattery d = new DeviceBattery();
            d.Id = "ph-" + kind; d.Kind = kind; d.Name = label; d.Percent = null; d.Online = false; d.Transport = "--";
            return d;
        }

        private static string KindLabel(string kind)
        {
            if (kind == "mouse") return "鼠标";
            if (kind == "keyboard") return "键盘";
            if (kind == "headset") return "耳机";
            if (kind == "gamepad") return "手柄";
            return "外设";
        }

        private static string ShortDeviceLabel(DeviceBattery dev)
        {
            if (dev.Id != null && dev.Id.StartsWith("ph-")) return KindLabel(dev.Kind);
            string n = (dev.Name ?? "").Trim();
            if (n.Length == 0) return KindLabel(dev.Kind);
            return n.Length > 9 ? n.Substring(0, 8) + "…" : n;
        }

        private static string KindIcon(string kind)
        {
            if (kind == "mouse") return ICO_MOUSE;
            if (kind == "keyboard") return ICO_KEYBOARD;
            if (kind == "headset") return ICO_HEADSET;
            if (kind == "gamepad") return ICO_GAMEPAD;
            return ICO_BATTERY;
        }

        private void LevelColors(DeviceBattery dev, out Color a, out Color b)
        {
            int pct = dev.Percent.HasValue ? dev.Percent.Value : 0;
            if (dev.Charging == true) { a = Color.FromRgb(56, 189, 248); b = Color.FromRgb(99, 102, 241); }
            else if (!dev.Percent.HasValue) { a = _ringTrackCol; b = _ringTrackCol; }
            else if (pct <= 20) { a = Color.FromRgb(251, 113, 133); b = Color.FromRgb(225, 29, 72); }
            else if (pct <= 45) { a = Color.FromRgb(251, 191, 36); b = Color.FromRgb(249, 115, 22); }
            else { a = _accentCol; b = _accent2Col; }
        }

        private UIElement BuildRingCard(DeviceBattery dev)
        {
            bool placeholder = dev.Id != null && dev.Id.StartsWith("ph-");
            StackPanel sp = new StackPanel();
            sp.HorizontalAlignment = HorizontalAlignment.Center;
            sp.Cursor = Cursors.Hand;
            sp.Background = Brushes.Transparent;
            sp.Opacity = placeholder ? 0.55 : (dev.Online && !dev.Stale ? 1.0 : 0.62);

            string state = placeholder ? "未检测到" : (dev.Charging == true ? "充电中" : (dev.Stale ? "休眠（显示上次读数）" : (dev.Online ? "在线" : "离线")));
            SetFastTooltip(sp, placeholder
                ? string.Format("暂未检测到{0}\n点击唤醒外设重新检测（2.4G 外设请先动一动）", KindLabel(dev.Kind))
                : string.Format("{0}\n{1} · {2}{3}\n点击唤醒外设刷新 · 点标题查看全部",
                    dev.Name, string.IsNullOrEmpty(dev.Transport) ? "--" : dev.Transport, state,
                    string.IsNullOrEmpty(dev.Verification) ? "" : "\n适配等级：" + dev.Verification));
            sp.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs ev)
            {
                ev.Handled = true;
                _battery.ForcePoll();
                ShowToast("正在唤醒外设刷新电量…");
            };

            const double size = 70, stroke = 6.5;
            double r = (size - stroke) / 2.0;
            Grid ring = new Grid();
            ring.Width = size;
            ring.Height = size;

            Ellipse track = new Ellipse();
            track.Width = size;
            track.Height = size;
            track.Stroke = new SolidColorBrush(_ringTrackCol);
            track.StrokeThickness = stroke;
            ring.Children.Add(track);

            int pct = dev.Percent.HasValue ? dev.Percent.Value : 0;
            Color ca, cb;
            LevelColors(dev, out ca, out cb);
            if (dev.Percent.HasValue && pct > 0)
            {
                System.Windows.Shapes.Path arc = CreateArcPath(size / 2, size / 2, r, pct >= 100 ? 359.9 : Math.Max(4, pct * 3.6));
                arc.Stroke = new LinearGradientBrush(ca, cb, new Point(0, 0), new Point(1, 1));
                arc.StrokeThickness = stroke;
                arc.StrokeStartLineCap = PenLineCap.Round;
                arc.StrokeEndLineCap = PenLineCap.Round;
                ring.Children.Add(arc);
            }

            StackPanel center = new StackPanel();
            center.VerticalAlignment = VerticalAlignment.Center;
            center.HorizontalAlignment = HorizontalAlignment.Center;

            UIElement ico = MakeVectorIcon(dev.Charging == true ? ICO_BOLT : KindIcon(dev.Kind), 11.5, dev.Charging == true ? "icon-accent" : "icon-muted");
            ((FrameworkElement)ico).Margin = new Thickness(0, 0, 0, 1);
            center.Children.Add(ico);

            StackPanel valRow = new StackPanel();
            valRow.Orientation = Orientation.Horizontal;
            valRow.HorizontalAlignment = HorizontalAlignment.Center;
            TextBlock val = MakeText(dev.Percent.HasValue ? dev.Percent.Value.ToString() : "--", 15, "primary", FontWeights.Bold);
            valRow.Children.Add(val);
            if (dev.Percent.HasValue)
            {
                TextBlock unit = MakeText("%", 9.5, "muted", FontWeights.SemiBold);
                unit.VerticalAlignment = VerticalAlignment.Bottom;
                unit.Margin = new Thickness(1, 0, 0, 2);
                valRow.Children.Add(unit);
            }
            center.Children.Add(valRow);
            ring.Children.Add(center);

            TextBlock lbl = MakeText(ShortDeviceLabel(dev), 10.5, "primary", FontWeights.SemiBold);
            lbl.HorizontalAlignment = HorizontalAlignment.Center;
            lbl.Margin = new Thickness(0, 4, 0, 0);
            lbl.MaxWidth = 84;
            lbl.TextTrimming = TextTrimming.CharacterEllipsis;

            string sub = placeholder ? "--" : (dev.Stale ? "上次读数" : (dev.Charging == true ? "充电中" :
                (string.Equals(dev.Transport, "Bluetooth", StringComparison.OrdinalIgnoreCase) ? "蓝牙" : (dev.Online ? "2.4G / USB" : "离线"))));
            TextBlock subTb = MakeText(sub, 9.5, "faint", FontWeights.Normal);
            subTb.HorizontalAlignment = HorizontalAlignment.Center;

            sp.Children.Add(ring);
            sp.Children.Add(lbl);
            sp.Children.Add(subTb);
            return sp;
        }

        // ---------------------------------------------------------------- audio

        private void BuildAudioSection()
        {
            _audioSectionBorder = MakeSectionCard();
            _audioSectionBorder.Padding = new Thickness(10, 8, 10, 9);
            StackPanel audioStack = new StackPanel();

            DockPanel volRow = new DockPanel();
            volRow.LastChildFill = true;
            volRow.MouseWheel += OnVolumeWheel;
            SetFastTooltip(volRow, "拖动或在此滚动鼠标滚轮微调系统主音量 (±2%)");

            _volIconBtn = MakeIconMiniBtn(ICO_VOL_HIGH, "一键静音 / 恢复声音", delegate() { ToggleMute(); });
            _volIconBtn.Margin = new Thickness(0);
            DockPanel.SetDock(_volIconBtn, Dock.Left);
            volRow.Children.Add(_volIconBtn);

            _volNumText = MakeText("50%", 12, "primary", FontWeights.Bold);
            _volNumText.Width = 44;
            _volNumText.TextAlignment = TextAlignment.Right;
            DockPanel.SetDock(_volNumText, Dock.Right);
            volRow.Children.Add(_volNumText);

            _volSlider = MakeSlider(0, 100, 50, 0);
            _volSlider.Margin = new Thickness(10, 0, 4, 0);
            _volSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> ev)
            {
                if (_updatingSlider) return;
                int v = (int)Math.Round(ev.NewValue);
                _sysVol = v;
                _volNumText.Text = _sysMuted ? "静音" : (v + "%");
                Win32Native.SetAudioVolume(v);
            };
            volRow.Children.Add(_volSlider);
            audioStack.Children.Add(volRow);

            UniformGrid mediaRow = new UniformGrid();
            mediaRow.Columns = 4;
            mediaRow.Margin = new Thickness(-3, 8, -3, 0);
            mediaRow.Children.Add(MakeIconMediaBtn(ICO_PREV, "上一首", delegate() { Win32Native.SendVirtualKey(Win32Native.VK_MEDIA_PREV_TRACK); }));
            mediaRow.Children.Add(MakeIconMediaBtn(ICO_PLAY_PAUSE, "播放 / 暂停", delegate() { Win32Native.SendVirtualKey(Win32Native.VK_MEDIA_PLAY_PAUSE); }));
            mediaRow.Children.Add(MakeIconMediaBtn(ICO_NEXT, "下一首", delegate() { Win32Native.SendVirtualKey(Win32Native.VK_MEDIA_NEXT_TRACK); }));
            _muteBtn = MakeIconMediaBtn(ICO_VOL_MUTE, "系统静音切换", delegate() { ToggleMute(); });
            mediaRow.Children.Add(_muteBtn);
            audioStack.Children.Add(mediaRow);

            _audioSectionBorder.Child = audioStack;
            _rootStack.Children.Add(_audioSectionBorder);
        }

        private void SyncAudioUIFromFields()
        {
            if (_volSlider == null) return;
            _updatingSlider = true;
            _volSlider.Value = _sysVol;
            _updatingSlider = false;
            _volNumText.Text = _sysMuted ? "静音" : (_sysVol + "%");
            _volNumText.Foreground = new SolidColorBrush(_sysMuted ? _pal.Bad : _fgPrimaryCol);

            string volPath = (_sysMuted || _sysVol == 0) ? ICO_VOL_MUTE : (_sysVol < 45 ? ICO_VOL_LOW : ICO_VOL_HIGH);
            _volIconBtn.Content = MakeVectorIcon(volPath, 14, "icon-stroke");

            _muteBtn.Content = MakeVectorIcon(ICO_VOL_MUTE, 14, _sysMuted ? "icon-white" : "icon-stroke");
            _muteBtn.Tag = _sysMuted ? "muted-on" : "0";
            _muteBtn.Background = _sysMuted ? (Brush)new SolidColorBrush(Color.FromRgb(225, 29, 72)) : new SolidColorBrush(_btnBgCol);
            _muteBtn.BorderBrush = _sysMuted ? (Brush)new SolidColorBrush(Color.FromRgb(225, 29, 72)) : new SolidColorBrush(_btnBorderCol);
        }

        // ---------------------------------------------------------------- dashboard

        private void BuildDashboard()
        {
            _dashBorder = MakeSectionCard();
            _dashBorder.Padding = new Thickness(12, 10, 12, 10);
            StackPanel dashStack = new StackPanel();

            _eventBannerBorder = new Border();
            _eventBannerBorder.CornerRadius = new CornerRadius(10);
            _eventBannerBorder.Padding = new Thickness(10, 5, 10, 5);
            _eventBannerBorder.Margin = new Thickness(0, 0, 0, 9);
            _eventBannerBorder.Cursor = Cursors.Hand;
            _eventBannerBorder.Visibility = Visibility.Collapsed;
            _eventBannerBorder.Tag = "badge";
            _eventBannerBorder.MouseLeftButtonUp += OnEventBannerClick;
            StackPanel bannerRow = new StackPanel();
            bannerRow.Orientation = Orientation.Horizontal;
            UIElement spark = MakeVectorIcon(ICO_SPARK, 12, "icon-accent");
            ((FrameworkElement)spark).Margin = new Thickness(0, 0, 6, 0);
            _eventBannerText = MakeText("", 11.5, "accent-text", FontWeights.SemiBold);
            _eventBannerText.TextTrimming = TextTrimming.CharacterEllipsis;
            _eventBannerText.MaxWidth = 320;
            bannerRow.Children.Add(spark);
            bannerRow.Children.Add(_eventBannerText);
            _eventBannerBorder.Child = bannerRow;
            dashStack.Children.Add(_eventBannerBorder);

            // earnings row
            _earnRow = new Grid();
            _earnRow.Cursor = Cursors.Hand;
            _earnRow.Background = Brushes.Transparent;
            _earnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _earnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _earnRow.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs ev)
            {
                if (!_bossMode) ToggleExactNumbers();
            };

            StackPanel earnLeft = new StackPanel();
            earnLeft.VerticalAlignment = VerticalAlignment.Center;
            _earnPrefixText = MakeText("", 10.5, "muted", FontWeights.SemiBold);
            earnLeft.Children.Add(_earnPrefixText);
            Grid bigLine = new Grid();
            bigLine.Margin = new Thickness(0, 2, 0, 0);
            _earnRollingNum = new RollingNumberControl();
            _earnRollingNum.HorizontalAlignment = HorizontalAlignment.Left;
            _earnBigText = MakeText("", 17, "primary", FontWeights.Bold);
            _earnBigText.TextTrimming = TextTrimming.CharacterEllipsis;
            bigLine.Children.Add(_earnRollingNum);
            bigLine.Children.Add(_earnBigText);
            earnLeft.Children.Add(bigLine);
            Grid.SetColumn(earnLeft, 0);
            _earnRow.Children.Add(earnLeft);

            _earnSubChip = new Border();
            _earnSubChip.CornerRadius = new CornerRadius(9);
            _earnSubChip.Padding = new Thickness(8, 3, 8, 3);
            _earnSubChip.VerticalAlignment = VerticalAlignment.Bottom;
            _earnSubChip.Tag = "badge";
            _earnSubText = MakeText("", 10.5, "accent-text", FontWeights.Bold);
            _earnSubChip.Child = _earnSubText;
            Grid.SetColumn(_earnSubChip, 1);
            _earnRow.Children.Add(_earnSubChip);
            dashStack.Children.Add(_earnRow);

            // progress bar (star-sized grid: never depends on measured widths)
            _earnProgressTrack = new Border();
            _earnProgressTrack.Height = 7;
            _earnProgressTrack.CornerRadius = new CornerRadius(3.5);
            _earnProgressTrack.Margin = new Thickness(0, 9, 0, 10);
            _earnProgressTrack.ClipToBounds = true;
            _earnProgressGrid = new Grid();
            _earnProgressGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0, GridUnitType.Star) });
            _earnProgressGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _earnProgressFill = new Border();
            _earnProgressFill.CornerRadius = new CornerRadius(3.5);
            Grid.SetColumn(_earnProgressFill, 0);
            _earnProgressGrid.Children.Add(_earnProgressFill);
            _earnProgressTrack.Child = _earnProgressGrid;
            dashStack.Children.Add(_earnProgressTrack);

            // countdown pills
            Grid pillGrid = new Grid();
            pillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            pillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _offworkPill = MakePill(ICO_CLOCK, out _offworkText);
            _offworkPill.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs ev)
            {
                if (_bossMode) return;
                _countdownMode = (_countdownMode + 1) % 2;
                UpdateCompanionBar();
            };
            Grid.SetColumn(_offworkPill, 0);
            pillGrid.Children.Add(_offworkPill);

            _holidayPill = MakePill(ICO_CALENDAR, out _holidayText);
            _holidayPill.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs ev)
            {
                if (_bossMode) return;
                LoadHolidayAsync();
                ShowToast("正在刷新法定节假日数据…");
            };
            Grid.SetColumn(_holidayPill, 2);
            pillGrid.Children.Add(_holidayPill);

            dashStack.Children.Add(pillGrid);
            _dashBorder.Child = dashStack;
            _rootStack.Children.Add(_dashBorder);
        }

        private Border MakePill(string icon, out TextBlock text)
        {
            Border pill = new Border();
            pill.CornerRadius = new CornerRadius(11);
            pill.BorderThickness = new Thickness(1);
            pill.Padding = new Thickness(9, 6, 9, 6);
            pill.Cursor = Cursors.Hand;
            pill.Tag = "pill-card";
            StackPanel row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            UIElement ico = MakeVectorIcon(icon, 13, "icon-accent");
            ((FrameworkElement)ico).Margin = new Thickness(0, 0, 6, 0);
            text = MakeText("", 11, "primary", FontWeights.SemiBold);
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.MaxWidth = 140;
            row.Children.Add(ico);
            row.Children.Add(text);
            pill.Child = row;
            return pill;
        }

        private void SetProgress(double p, Color a, Color b)
        {
            if (p < 0) p = 0;
            if (p > 1) p = 1;
            if (p > 0 && p < 0.025) p = 0.025;
            _earnProgressGrid.ColumnDefinitions[0].Width = new GridLength(p, GridUnitType.Star);
            _earnProgressGrid.ColumnDefinitions[1].Width = new GridLength(1 - p, GridUnitType.Star);
            _earnProgressFill.Background = new LinearGradientBrush(a, b, new Point(0, 0.5), new Point(1, 0.5));
        }

        // ---------------------------------------------------------------- quick actions

        private void BuildQuickActions()
        {
            _quickActionGrid = new UniformGrid();
            _quickActionGrid.Columns = 5;
            _quickActionGrid.Margin = new Thickness(-3, 0, -3, 0);

            _qaNoteBtn = MakeQuickActionBtn(ICO_NOTE, "便签", "多条便签：新建、勾选完成、置顶、删除", delegate() { ToggleFlyout("notes"); });
            _qaCleanBtn = MakeQuickActionBtn(ICO_CLEAN, "洗文本", "一键将剪贴板富文本洗成干净纯文本", delegate() { PurifyClipboard(); });
            _qaSlackBtn = MakeQuickActionBtn(ICO_TIMER, "摸鱼", "带薪摸鱼 / 如厕计时（一键启停）", delegate() { ToggleSlackTimer(); });
            _qaPomoBtn = MakeQuickActionBtn(ICO_FOCUS, "专注", "番茄专注 & 10 大白噪音", delegate() { ToggleFlyout("sound"); });
            _qaMealBtn = MakeQuickActionBtn(ICO_DICE, "吃啥", "饭点外卖盲盒：治好今天吃什么（点击随机抽一份）", delegate() { RollMealBlindBox(); });

            _quickActionGrid.Children.Add(_qaNoteBtn);
            _quickActionGrid.Children.Add(_qaCleanBtn);
            _quickActionGrid.Children.Add(_qaSlackBtn);
            _quickActionGrid.Children.Add(_qaPomoBtn);
            _quickActionGrid.Children.Add(_qaMealBtn);
            _rootStack.Children.Add(_quickActionGrid);

            _bossExitBtn = MakeTextBtn("退出伪装 (Ctrl+Alt+B)", "退出老板键系统监控伪装", delegate() { ToggleBossMode(); });
            _bossExitBtn.Margin = new Thickness(0, 2, 0, 0);
            _bossExitBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
            _bossExitBtn.Visibility = Visibility.Collapsed;
            _rootStack.Children.Add(_bossExitBtn);
        }

        // ---------------------------------------------------------------- notes preview

        private void BuildNotesSection()
        {
            _notesBorder = MakeSectionCard();
            _notesBorder.Margin = new Thickness(0, 9, 0, 0);
            _notesBorder.Padding = new Thickness(11, 9, 8, 8);
            StackPanel stack = new StackPanel();

            StackPanel right = new StackPanel();
            right.Orientation = Orientation.Horizontal;
            _notesCountText = MakeText("", 10.5, "muted", FontWeights.SemiBold);
            Button add = MakeGhostIconBtn(ICO_PLUS, 12, "新建便签", delegate() { OpenOrRefreshFlyout("notes", true); FocusNoteInput(); });
            add.Margin = new Thickness(4, -4, 0, -4);
            right.Children.Add(_notesCountText);
            right.Children.Add(add);
            DockPanel label = MakeSectionLabel(ICO_NOTE, "便签", right);
            label.Background = Brushes.Transparent;
            label.Cursor = Cursors.Hand;
            label.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { ToggleFlyout("notes"); };
            stack.Children.Add(label);

            _notesList = new StackPanel();
            stack.Children.Add(_notesList);
            _notesBorder.Child = stack;
            _rootStack.Children.Add(_notesBorder);
        }

        private static readonly string[] NoteColorKeys = new string[] { "amber", "mint", "sky", "rose", "lilac" };

        private static Color NoteColor(string key)
        {
            switch (key)
            {
                case "mint": return Color.FromRgb(16, 185, 129);
                case "sky": return Color.FromRgb(56, 189, 248);
                case "rose": return Color.FromRgb(244, 63, 94);
                case "lilac": return Color.FromRgb(168, 85, 247);
                default: return Color.FromRgb(245, 158, 11);
            }
        }

        private List<NoteItem> SortedNotes()
        {
            List<NoteItem> list = new List<NoteItem>(_cfg.Notes ?? new List<NoteItem>());
            list.Sort(delegate(NoteItem a, NoteItem b)
            {
                if (a.Done != b.Done) return a.Done ? 1 : -1;
                if (a.Pinned != b.Pinned) return a.Pinned ? -1 : 1;
                return b.CreatedTicks.CompareTo(a.CreatedTicks);
            });
            return list;
        }

        private void RefreshNotesPreview()
        {
            if (_notesList == null) return;
            _notesList.Children.Clear();
            List<NoteItem> notes = SortedNotes();
            int open = 0;
            for (int i = 0; i < notes.Count; i++) if (!notes[i].Done) open++;

            int max = Math.Max(0, Math.Min(5, _cfg.NotesShownOnCard));
            bool show = notes.Count > 0 && max > 0 && !_bossMode;
            _notesBorder.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            _notesCountText.Text = open == notes.Count ? string.Format("{0} 条", notes.Count) : string.Format("{0} 待办 · {1} 条", open, notes.Count);
            if (!show) return;

            int shown = 0;
            for (int i = 0; i < notes.Count && shown < max; i++)
            {
                _notesList.Children.Add(BuildNotePreviewRow(notes[i]));
                shown++;
            }
            if (notes.Count > shown)
            {
                TextBlock more = MakeText(string.Format("还有 {0} 条 · 点击查看全部", notes.Count - shown), 10.5, "faint", FontWeights.Normal);
                more.Margin = new Thickness(24, 3, 0, 1);
                more.Cursor = Cursors.Hand;
                more.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { OpenOrRefreshFlyout("notes", true); };
                _notesList.Children.Add(more);
            }
        }

        private UIElement BuildNotePreviewRow(NoteItem n)
        {
            Grid row = new Grid();
            row.Margin = new Thickness(0, 1, 0, 1);
            row.Background = Brushes.Transparent;
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            UIElement check = MakeNoteCheck(n, 16);
            Grid.SetColumn(check, 0);
            row.Children.Add(check);

            StackPanel txtRow = new StackPanel();
            txtRow.Orientation = Orientation.Horizontal;
            txtRow.Margin = new Thickness(8, 0, 4, 0);
            txtRow.VerticalAlignment = VerticalAlignment.Center;
            txtRow.Cursor = Cursors.Hand;
            txtRow.Background = Brushes.Transparent;
            if (n.Pinned)
            {
                UIElement pin = MakeVectorIcon(ICO_PIN, 11, "icon-accent");
                ((FrameworkElement)pin).Margin = new Thickness(0, 0, 4, 0);
                txtRow.Children.Add(pin);
            }
            TextBlock t = MakeText(n.Text, 11.5, n.Done ? "faint" : "primary", FontWeights.Medium);
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.MaxWidth = 270;
            if (n.Done) t.TextDecorations = TextDecorations.Strikethrough;
            txtRow.Children.Add(t);
            SetFastTooltip(txtRow, n.Text + "\n\n点击打开便签面板编辑");
            txtRow.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { OpenOrRefreshFlyout("notes", true); };
            Grid.SetColumn(txtRow, 1);
            row.Children.Add(txtRow);

            Button del = MakeGhostIconBtn(ICO_CLOSE, 10, "删除这条便签", delegate() { DeleteNote(n.Id); });
            del.Opacity = 0;
            row.MouseEnter += delegate(object s, MouseEventArgs e) { del.Opacity = 1; };
            row.MouseLeave += delegate(object s, MouseEventArgs e) { del.Opacity = 0; };
            Grid.SetColumn(del, 2);
            row.Children.Add(del);
            return row;
        }

        /// <summary>Round "done" toggle in the note's colour.</summary>
        private UIElement MakeNoteCheck(NoteItem n, double size)
        {
            Grid g = new Grid();
            g.Width = size;
            g.Height = size;
            g.Cursor = Cursors.Hand;
            g.Background = Brushes.Transparent;
            g.VerticalAlignment = VerticalAlignment.Center;
            Color c = NoteColor(n.Color);
            Ellipse e = new Ellipse();
            e.StrokeThickness = 1.8;
            e.Stroke = new SolidColorBrush(c);
            e.Fill = n.Done ? (Brush)new SolidColorBrush(c) : new SolidColorBrush(Color.FromArgb(30, c.R, c.G, c.B));
            g.Children.Add(e);
            if (n.Done)
            {
                UIElement ck = MakeVectorIcon(ICO_CHECK, size * 0.62, "icon-white");
                g.Children.Add(ck);
            }
            SetFastTooltip(g, n.Done ? "标记为未完成" : "标记为已完成");
            string id = n.Id;
            g.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs ev)
            {
                ev.Handled = true;
                ToggleNoteDone(id);
            };
            return g;
        }

        // ---------------------------------------------------------------- toast

        private void BuildToast()
        {
            _toastBorder = new Border();
            _toastBorder.CornerRadius = new CornerRadius(13);
            _toastBorder.Padding = new Thickness(14, 6, 14, 6);
            _toastBorder.Margin = new Thickness(0, 9, 0, 0);
            _toastBorder.HorizontalAlignment = HorizontalAlignment.Center;
            _toastBorder.Visibility = Visibility.Collapsed;
            _toastLabel = new TextBlock();
            _toastLabel.FontSize = 11.5;
            _toastLabel.FontWeight = FontWeights.SemiBold;
            _toastLabel.TextWrapping = TextWrapping.Wrap;
            _toastLabel.MaxWidth = 330;
            _toastLabel.Tag = "keep";
            _toastBorder.Child = _toastLabel;
            _rootStack.Children.Add(_toastBorder);
        }

        // ---------------------------------------------------------------- live update (1 Hz)

        private void UpdateCompanionBar()
        {
            if (_earnRow == null) return;
            DateTime now = DateTime.Now;
            WorkStatusSnapshot ws = SalaryCalculator.ComputeToday(_cfg, now);
            double salSec = SalaryCalculator.GetPerSecondSalary(_cfg);
            DesensitizedResult earned = Desensitizer.Format(ws.EarnedAmount);
            DesensitizedResult weekSlack = Desensitizer.Format(_cfg.WeeklySlackSeconds * salSec);

            _clockText.Text = "· " + now.ToString("ddd HH:mm", CultureInfo.GetCultureInfo("zh-CN"));
            SetButtonSelected(_catBtn, _cfg.BongoEnabled);

            if (_bossMode)
            {
                _subTagText.Text = "SYS MON";
                _statusDot.Fill = new SolidColorBrush(Color.FromRgb(59, 130, 246));
                _eventBannerBorder.Visibility = Visibility.Collapsed;
                _earnPrefixText.Text = "SYSTEM RESOURCE";
                _earnRollingNum.Visibility = Visibility.Collapsed;
                _earnBigText.Visibility = Visibility.Visible;
                _earnBigText.Text = string.Format("CPU {0}%  ·  RAM {1}%", _cpuPct, _ramPct);
                _earnSubText.Text = "LIVE";
                SetProgress(_cpuPct / 100.0, Color.FromRgb(59, 130, 246), Color.FromRgb(99, 102, 241));
                _offworkText.Text = "System Normal";
                _holidayText.Text = "Uptime OK";
                _quickActionGrid.Visibility = Visibility.Collapsed;
                _bossExitBtn.Visibility = Visibility.Visible;
                _notesBorder.Visibility = Visibility.Collapsed;
                UpdateToast(now);
                return;
            }

            Color dot = _pal.Good;
            if (_caffeineOn) { _subTagText.Text = "防锁屏中"; dot = _pal.Charge; }
            else if (!ws.IsWorkDay) { _subTagText.Text = "今日休息"; dot = _pal.Accent2; }
            else if (ws.IsLunchBreak) { _subTagText.Text = "午休回血"; dot = _pal.Charge; }
            else if (ws.IsOvertime) { _subTagText.Text = string.Format("加班 {0:0.#}x", _cfg.OvertimeMultiplier); dot = _pal.Warn; }
            else if (ws.IsBeforeWork) { _subTagText.Text = "还没上班"; dot = _pal.Accent2; }
            else if (ws.IsAfterWork) { _subTagText.Text = "已下班"; dot = _pal.Accent2; }
            else _subTagText.Text = "满电待宰";
            _statusDot.Fill = new SolidColorBrush(dot);

            _quickActionGrid.Visibility = Visibility.Visible;
            _bossExitBtn.Visibility = Visibility.Collapsed;

            int openNotes = 0;
            if (_cfg.Notes != null) for (int i = 0; i < _cfg.Notes.Count; i++) if (!_cfg.Notes[i].Done) openNotes++;
            SetButtonSelected(_qaNoteBtn, openNotes > 0 || _activeFlyout == "notes");
            SetButtonSelected(_qaSlackBtn, _slackRunning);
            SetButtonSelected(_qaPomoBtn, _pomoRunning || _sound.IsPlaying);
            SetButtonSelected(_qaMealBtn, _cfg.MealAlwaysShow || IsMealWindowNow(now));
            SetButtonSelected(_numToggleBtn, _cfg.ShowExactNumbers);
            SetButtonSelected(_cafBtn, _caffeineOn);
            SetButtonSelected(_ctBtn, _cfg.ClickThrough);
            SetButtonSelected(_setBtn, _activeFlyout == "settings");

            // 1. event banner
            if (_healthAlert)
            {
                _eventBannerBorder.Visibility = Visibility.Visible;
                _eventBannerText.Text = _healthMsgs[_healthMsgIdx % _healthMsgs.Length] + "（点此重置）";
                SetFastTooltip(_eventBannerBorder, "已连续工作满设定时长，点击此处重置健康计时");
            }
            else if (!string.IsNullOrEmpty(_mealPickText) && now < _mealPickUntil)
            {
                _eventBannerBorder.Visibility = Visibility.Visible;
                _eventBannerText.Text = "今天吃：" + _mealPickText + "（点此重抽）";
                SetFastTooltip(_eventBannerBorder, "不满意？点击再抽一份！");
            }
            else if (_slackRunning)
            {
                _eventBannerBorder.Visibility = Visibility.Visible;
                double slackYuan = _slackSessionSec * salSec;
                if (_cfg.ShowExactNumbers)
                {
                    _eventBannerText.Text = string.Format("摸鱼中 {0:00}:{1:00} · 已回血 {2}（点此暂停）",
                        _slackSessionSec / 60, _slackSessionSec % 60, SalaryCalculator.FormatMoney(_cfg, slackYuan));
                }
                else
                {
                    DesensitizedResult sess = Desensitizer.Format(slackYuan);
                    _eventBannerText.Text = string.Format("摸鱼中 {0:00}:{1:00} · {2}（点此暂停）",
                        _slackSessionSec / 60, _slackSessionSec % 60, sess.RatioText);
                }
                SetFastTooltip(_eventBannerBorder, "点击暂停摸鱼计时并计入本周总额");
            }
            else if (_pomoRunning)
            {
                _eventBannerBorder.Visibility = Visibility.Visible;
                SoundThemeInfo ti = GetThemeInfo(_sound.CurrentTheme);
                _eventBannerText.Text = string.Format("专注中 {0:00}:{1:00} · {2}",
                    _pomoRemainingSec / 60, _pomoRemainingSec % 60, ti.Label);
                SetFastTooltip(_eventBannerBorder, "点击打开声景与番茄钟面板");
            }
            else
            {
                _eventBannerBorder.Visibility = Visibility.Collapsed;
            }

            // 2. earnings row
            int workedH = (int)(ws.TotalWorkedSeconds / 3600);
            int workedM = (int)((ws.TotalWorkedSeconds % 3600) / 60);
            int pctDone = (int)Math.Round(ws.WorkProgress * 100.0);

            if (!ws.IsWorkDay)
            {
                _earnPrefixText.Text = "今日休息 / 请假中";
                _earnRollingNum.Visibility = Visibility.Collapsed;
                _earnBigText.Visibility = Visibility.Visible;
                _earnBigText.Text = "好好休息 🛋️";
                _earnSubText.Text = "右键可调休";
                SetFastTooltip(_earnRow, "当前非计薪工作日（右键主窗口可切换「今天要上班」）");
            }
            else if (_cfg.ShowExactNumbers)
            {
                string moneyStr = SalaryCalculator.FormatMoney(_cfg, ws.EarnedAmount);
                _earnPrefixText.Text = ws.IsOvertime ? "加班累计收益" : (ws.IsLunchBreak ? "午休暂停计薪" : "今日已赚");
                if (_cfg.RollingDigits)
                {
                    _earnBigText.Visibility = Visibility.Collapsed;
                    _earnRollingNum.Visibility = Visibility.Visible;
                    _earnRollingNum.SetValue(moneyStr, true);
                }
                else
                {
                    _earnRollingNum.Visibility = Visibility.Collapsed;
                    _earnBigText.Visibility = Visibility.Visible;
                    _earnBigText.Text = moneyStr;
                }
                _earnSubText.Text = string.Format("{0}h{1:00}m · {2}%", workedH, workedM, pctDone);
                SetFastTooltip(_earnRow, string.Format(
                    "【精确工时与实时收益】\n工作时段：{0} - {1}{2}\n今日已计薪：{3} 小时 {4} 分钟 ({5}%)\n今日累计收益：{6}\n{7}\n点击切回防窥脱敏模式；右键可标记今天请假/调休",
                    _cfg.StartTime, _cfg.EndTime,
                    _cfg.DeductLunch ? string.Format("（扣午休 {0}-{1}）", _cfg.LunchStart, _cfg.LunchEnd) : "",
                    workedH, workedM, pctDone, moneyStr,
                    SalaryCalculator.FormatConversionSummary(_cfg)));
            }
            else
            {
                _earnPrefixText.Text = "今日搬砖成果 · " + earned.Label;
                _earnRollingNum.Visibility = Visibility.Collapsed;
                _earnBigText.Visibility = Visibility.Visible;
                _earnBigText.Text = earned.RatioText;
                _earnSubText.Text = string.Format("{0}h{1:00}m · {2}%", workedH, workedM, pctDone);
                SetFastTooltip(_earnRow, earned.DetailedTooltip);
            }

            bool offSoon = ws.IsWorkDay && ws.SecondsUntilOffWork <= 600 && !ws.IsAfterWork;
            if (ws.IsOvertime) SetProgress(1.0, Color.FromRgb(251, 191, 36), Color.FromRgb(249, 115, 22));
            else if (ws.IsLunchBreak) SetProgress(ws.WorkProgress, Color.FromRgb(56, 189, 248), Color.FromRgb(99, 102, 241));
            else if (offSoon) SetProgress(ws.WorkProgress, Color.FromRgb(52, 211, 153), Color.FromRgb(16, 185, 129));
            else SetProgress(ws.IsWorkDay ? ws.WorkProgress : 0.0, _accentCol, _accent2Col);

            // 3. off-work / payday pill
            if (_countdownMode == 0)
            {
                if (!ws.IsWorkDay) _offworkText.Text = "今日休息日";
                else if (ws.IsLunchBreak)
                    _offworkText.Text = string.Format("午休 · 距下班 {0:00}:{1:00}", ws.SecondsUntilOffWork / 3600, (ws.SecondsUntilOffWork % 3600) / 60);
                else if (ws.IsOvertime)
                {
                    int otSec = (int)ws.OvertimeWorkedSeconds;
                    _offworkText.Text = string.Format("加班 {0:00}:{1:00} ({2:0.#}x)", otSec / 3600, (otSec % 3600) / 60, _cfg.OvertimeMultiplier);
                }
                else if (ws.SecondsUntilOffWork <= 0) _offworkText.Text = "到点了！快跑";
                else
                    _offworkText.Text = string.Format("距下班 {0:00}:{1:00}", ws.SecondsUntilOffWork / 3600, (ws.SecondsUntilOffWork % 3600) / 60);
                SetFastTooltip(_offworkPill, string.Format("工作时间：{0} - {1}\n点击切换查看：周五 / 发薪日倒计时", _cfg.StartTime, _cfg.EndTime));
            }
            else
            {
                int dow = (int)now.DayOfWeek;
                int toFri = (dow == 5) ? 0 : (5 - dow + 7) % 7;
                DateTime payDt = new DateTime(now.Year, now.Month, Math.Min(DateTime.DaysInMonth(now.Year, now.Month), _cfg.Payday));
                if (payDt < DateTime.Today)
                {
                    DateTime nextM = now.AddMonths(1);
                    payDt = new DateTime(nextM.Year, nextM.Month, Math.Min(DateTime.DaysInMonth(nextM.Year, nextM.Month), _cfg.Payday));
                }
                int toPay = Math.Max(0, (int)(payDt - DateTime.Today).TotalDays);
                _offworkText.Text = string.Format("周五 {0} 天 · 发薪 {1} 天", toFri, toPay);
                SetFastTooltip(_offworkPill, string.Format("距离本周五还有 {0} 天，距离发薪日（每月 {1} 日）还有 {2} 天\n点击切回下班倒计时", toFri, _cfg.Payday, toPay));
            }

            // 4. holiday pill
            HolidayInfo hol = ResolveHolidaySafe(_nextHoliday);
            if (hol != null)
            {
                _holidayText.Text = hol.DaysLeft == 0 ? string.Format("今日 {0}!", hol.Name) : string.Format("{0} 还有 {1} 天", hol.Name, hol.DaysLeft);
                SetFastTooltip(_holidayPill, string.Format("下一个法定节假日：{0} ({1})\n剩余 {2} 天 · 地区：{3}\n点击刷新假期数据",
                    hol.Name, hol.Date, hol.DaysLeft, string.IsNullOrEmpty(_cfg.HolidaySubdivision) ? _cfg.HolidayCountry : _cfg.HolidaySubdivision));
            }
            else
            {
                _holidayText.Text = "假期获取中…";
                SetFastTooltip(_holidayPill, "点击重新获取法定节假日");
            }

            SetFastTooltip(_qaSlackBtn, string.Format("【带薪摸鱼 / 如厕计时】\n点击一键开始或暂停\n本周累计回血：{0} ({1})",
                _cfg.ShowExactNumbers ? SalaryCalculator.FormatMoney(_cfg, _cfg.WeeklySlackSeconds * salSec) : weekSlack.RatioText,
                weekSlack.Label));

            if (_notesBorder.Visibility == Visibility.Collapsed && _cfg.Notes != null && _cfg.Notes.Count > 0 && _cfg.NotesShownOnCard > 0)
                RefreshNotesPreview();

            UpdateToast(now);
        }

        private void UpdateToast(DateTime now)
        {
            bool want = !string.IsNullOrEmpty(_toastText) && now < _toastUntil;
            if (want)
            {
                _toastLabel.Text = _toastText;
                if (!_toastShown)
                {
                    _toastBorder.Visibility = Visibility.Visible;
                    FadeIn(_toastBorder, 180);
                }
            }
            else if (_toastShown)
            {
                _toastBorder.Visibility = Visibility.Collapsed;
            }
            _toastShown = want;
        }

        private void OnEventBannerClick(object sender, MouseButtonEventArgs e)
        {
            if (_bossMode) return;
            if (_healthAlert)
            {
                _healthAlert = false;
                _healthElapsedSec = 0;
                _healthMsgIdx++;
                ApplyThemeColors();
                ShowToast("续命成功，计时已重置");
                return;
            }
            if (!string.IsNullOrEmpty(_mealPickText) && DateTime.Now < _mealPickUntil)
            {
                RollMealBlindBox();
                return;
            }
            if (_slackRunning)
            {
                ToggleSlackTimer();
                return;
            }
            if (_pomoRunning) ToggleFlyout("sound");
        }
    }
}
