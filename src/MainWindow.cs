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
    /// <summary>
    /// The widget window. Split into partial files:
    ///   MainWindow.cs         – lifecycle, theme, timers, tray, hotkeys, actions
    ///   MainWindow.Card.cs    – the main card (header, batteries, media, dashboard, notes)
    ///   MainWindow.Panels.cs  – flyout panels (settings, sound, notes, devices)
    ///   MainWindow.Kit.cs     – small UI builders (icons, buttons, rows)
    /// </summary>
    public partial class MainWindow : Window
    {
        private const int HOTKEY_CLICK_THROUGH = 9001;
        private const int HOTKEY_BOSS_KEY = 9002;
        private const double BASE_WIDTH = 392.0;
        public const string AppVersion = "2.0.0";

        private readonly string _baseDir;
        private readonly string _configPath;
        private readonly WidgetConfig _cfg;
        private readonly BatteryBridge _battery;
        private readonly SoundscapeEngine _sound;
        private readonly Random _rng = new Random();

        private IntPtr _hwnd = IntPtr.Zero;
        private HwndSource _hwndSource;
        private WinForms.NotifyIcon _tray;
        private BongoCatWindow _bongo;

        // flyout window (settings / sound / notes / devices)
        private Window _flyoutWin;
        private Border _flyoutBorder;
        private TranslateTransform _flyoutSlide;
        private string _activeFlyout = "none";
        private string _settingsTab = "general";

        // runtime state
        private BatterySnapshot _snap;
        private int _sysVol = 50;
        private bool _sysMuted = false;
        private bool _updatingSlider = false;
        private int _countdownMode = 0; // 0=offwork, 1=friday/payday
        private HolidayInfo _nextHoliday;
        private bool _bossMode = false;
        private int _cpuPct = 12;
        private int _ramPct = 48;
        private bool _caffeineOn = false;

        private bool _slackRunning = false;
        private int _slackSessionSec = 0;
        private int _healthElapsedSec = 0;
        private bool _healthAlert = false;
        private int _healthMsgIdx = 0;
        private readonly string[] _healthMsgs = new string[] {
            "连肝到点啦 · 喝口水顺便提个肛",
            "牛马也要活动脖子 · 扭一扭",
            "远眺窗外 20 秒 · 保护钛合金狗眼"
        };
        private string _mealPickText = null;
        private DateTime _mealPickUntil = DateTime.MinValue;
        private bool _pomoRunning = false;
        private int _pomoRemainingSec = 1500;
        private string _toastText = null;
        private DateTime _toastUntil = DateTime.MinValue;

        // palette
        private ThemePalette _pal;
        private Style _roundedBtnStyle;
        private Color _fgPrimaryCol, _fgMutedCol, _fgFaintCol, _accentCol, _accent2Col, _accentTextCol;
        private Color _btnBgCol, _btnHoverCol, _btnBorderCol, _badgeBgCol, _ringTrackCol, _barTrackCol, _divCol;
        private Color _surfaceCol, _surfaceBorderCol;
        private bool _isLightTheme = true;

        private DispatcherTimer _tickTimer;
        private DispatcherTimer _syncTimer;

        private static readonly string[] HolidayRegions = new string[] {
            "CN/|中国大陆 (法定节假日含调休)",
            "AU/AU-QLD|澳大利亚 · 昆士兰 (AU-QLD)",
            "AU/AU-NSW|澳大利亚 · 新南威尔士 (AU-NSW)",
            "AU/AU-VIC|澳大利亚 · 维多利亚 (AU-VIC)",
            "HK/|中国香港 (HK)",
            "TW/|中国台湾 (TW)",
            "SG/|新加坡 (SG)",
            "JP/|日本 (JP)",
            "US/|美国 (US)",
            "GB/|英国 (GB)",
            "CA/|加拿大 (CA)"
        };

        public MainWindow(string baseDir)
        {
            _baseDir = baseDir;
            _configPath = System.IO.Path.Combine(baseDir, "widget-config.json");
            _cfg = WidgetConfig.Load(_configPath);
            _pomoRemainingSec = _cfg.FocusMinutes * 60;

            _battery = new BatteryBridge(baseDir);
            _battery.ProbeFamilies = _cfg.ProbeFamilies;
            _battery.EngineBluetooth = _cfg.EngineBluetooth;
            _battery.PollSeconds = _cfg.BatteryPollSeconds;
            _snap = _battery.GetLatest();
            _battery.OnSnapshotUpdated += delegate(BatterySnapshot s)
            {
                Dispatcher.BeginInvoke(new Action(delegate()
                {
                    _snap = s;
                    RefreshBatteryRings();
                    if (_activeFlyout == "devices") OpenOrRefreshFlyout("devices", false);
                }));
            };

            _sound = new SoundscapeEngine(baseDir);
            _sound.Volume = _cfg.SoundVolume;
            _sound.PlayMode = _cfg.PlayMode;
            _sound.ChapterMinutes = _cfg.ChapterMinutes;
            _sound.OnThemeChanged += delegate(string t)
            {
                _cfg.SoundTheme = t;
                Dispatcher.BeginInvoke(new Action(delegate()
                {
                    if (_activeFlyout == "sound") OpenOrRefreshFlyout("sound", false);
                    UpdateCompanionBar();
                }));
            };

            if (Application.Current != null)
            {
                ThemeKit.InstallStyles(Application.Current.Resources);
            }
            _roundedBtnStyle = CreateRoundedButtonStyle();
            LoadPalette();
            ConfigureWindow();
            BuildUI();
            ApplyThemeColors();
            SetupTray();

            this.SourceInitialized += OnSourceInitialized;
            this.Closing += OnWindowClosing;
            this.Loaded += delegate(object s, RoutedEventArgs e) { PlayEntrance(); };

            _battery.Start();
            LoadHolidayAsync();
            StartTimers();
            if (_cfg.BongoEnabled) SetBongoEnabled(true, false);
            AutoStart.RepairPathIfEnabled();
        }

        private void ConfigureWindow()
        {
            this.Title = "赛博牛棚 · CyberBarn";
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.ResizeMode = ResizeMode.NoResize;
            this.ShowInTaskbar = false;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.FontFamily = UiFont;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);

            this.WindowStartupLocation = WindowStartupLocation.Manual;
            if (_cfg.HasSavedPos)
            {
                this.Left = _cfg.PosX;
                this.Top = _cfg.PosY;
                double vl = SystemParameters.VirtualScreenLeft, vt = SystemParameters.VirtualScreenTop;
                double vr = vl + SystemParameters.VirtualScreenWidth, vb = vt + SystemParameters.VirtualScreenHeight;
                if (this.Left < vl - 200 || this.Left > vr - 60 || this.Top < vt - 20 || this.Top > vb - 60)
                {
                    this.Left = Math.Max(40, SystemParameters.WorkArea.Right - 450);
                    this.Top = Math.Max(40, SystemParameters.WorkArea.Bottom - 520);
                }
            }
            else
            {
                this.Left = Math.Max(40, SystemParameters.WorkArea.Right - 450);
                this.Top = Math.Max(40, SystemParameters.WorkArea.Bottom - 520);
            }

            string icoPath = System.IO.Path.Combine(_baseDir, "assets", "icon.ico");
            if (File.Exists(icoPath))
            {
                try { this.Icon = new BitmapImage(new Uri(icoPath, UriKind.Absolute)); } catch { }
            }
        }

        private static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI, Segoe UI, Microsoft YaHei");

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(_hwnd);
            if (_hwndSource != null) _hwndSource.AddHook(WndProc);

            Win32Native.RegisterHotKey(_hwnd, HOTKEY_CLICK_THROUGH, Win32Native.MOD_CONTROL | Win32Native.MOD_ALT, 0x4C);
            Win32Native.RegisterHotKey(_hwnd, HOTKEY_BOSS_KEY, Win32Native.MOD_CONTROL | Win32Native.MOD_ALT, 0x42);

            Win32Native.ApplyPinMode(_hwnd, _cfg.PinMode, _cfg.ClickThrough);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32Native.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_CLICK_THROUGH)
                {
                    ToggleClickThrough();
                    handled = true;
                }
                else if (id == HOTKEY_BOSS_KEY)
                {
                    ToggleBossMode();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void PlayEntrance()
        {
            try
            {
                _cardBorder.Opacity = 0;
                TranslateTransform tt = new TranslateTransform(0, 14);
                _cardBorder.RenderTransform = tt;
                Duration d = new Duration(TimeSpan.FromMilliseconds(420));
                CubicEase ease = new CubicEase();
                ease.EasingMode = EasingMode.EaseOut;
                DoubleAnimation op = new DoubleAnimation(0, _cfg.Opacity, d);
                op.EasingFunction = ease;
                op.FillBehavior = FillBehavior.Stop;
                op.Completed += delegate(object s, EventArgs e) { _cardBorder.Opacity = _cfg.Opacity; };
                DoubleAnimation y = new DoubleAnimation(14, 0, d);
                y.EasingFunction = ease;
                _cardBorder.BeginAnimation(UIElement.OpacityProperty, op);
                tt.BeginAnimation(TranslateTransform.YProperty, y);
            }
            catch { _cardBorder.Opacity = _cfg.Opacity; }
        }

        // ================================================================ theme

        private void LoadPalette()
        {
            _pal = ThemeKit.Get(_cfg.Background ?? "cream");
            _cfg.Background = _pal.Key;
            _isLightTheme = _pal.IsLight;
            _fgPrimaryCol = _pal.Text;
            _fgMutedCol = _pal.Muted;
            _fgFaintCol = _pal.Faint;
            _accentCol = _pal.Accent;
            _accent2Col = _pal.Accent2;
            _accentTextCol = _pal.AccentText;
            _btnBgCol = _pal.BtnBg;
            _btnHoverCol = _pal.BtnHover;
            _btnBorderCol = _pal.BtnBorder;
            _badgeBgCol = _pal.AccentSoft;
            _ringTrackCol = _pal.Track;
            _barTrackCol = _pal.Track;
            _divCol = _pal.Divider;
            _surfaceCol = _pal.Surface;
            _surfaceBorderCol = _pal.SurfaceBorder;
            if (Application.Current != null) ThemeKit.ApplyBrushes(Application.Current.Resources, _pal);
        }

        private Brush AccentGrad()
        {
            return new LinearGradientBrush(_accentCol, _accent2Col, new Point(0, 0.5), new Point(1, 0.5));
        }

        private void ApplyThemeColors()
        {
            LoadPalette();

            _cardBorder.Background = new LinearGradientBrush(_pal.CardTop, _pal.CardBottom, new Point(0.1, 0), new Point(0.9, 1));
            Color edge = (_healthAlert && !_bossMode) ? _pal.Good : _pal.CardBorder;
            _cardBorder.BorderBrush = new SolidColorBrush(edge);
            _cardGlow.BorderBrush = new LinearGradientBrush(_pal.CardGlow, Color.FromArgb(0, 255, 255, 255), new Point(0.5, 0), new Point(0.5, 0.35));
            DropShadowEffect sh = _cardBorder.Effect as DropShadowEffect;
            if (sh != null)
            {
                sh.Color = (_healthAlert && !_bossMode) ? _pal.Good : _pal.Shadow;
                sh.Opacity = _isLightTheme ? 0.22 : 0.40;
            }
            _cardBorder.Opacity = _cfg.Opacity;

            Brush surf = new SolidColorBrush(_surfaceCol);
            Brush surfBd = new SolidColorBrush(_surfaceBorderCol);
            Border[] sections = new Border[] { _batterySectionBorder, _audioSectionBorder, _dashBorder, _notesBorder };
            for (int i = 0; i < sections.Length; i++)
            {
                if (sections[i] == null) continue;
                sections[i].Background = surf;
                sections[i].BorderBrush = surfBd;
            }
            _earnProgressTrack.Background = new SolidColorBrush(_barTrackCol);
            _toastBorder.Background = new SolidColorBrush(_isLightTheme ? Color.FromArgb(240, 34, 30, 40) : Color.FromArgb(245, 245, 247, 252));
            _toastLabel.Foreground = new SolidColorBrush(_isLightTheme ? Colors.White : Color.FromRgb(24, 26, 36));

            _earnRollingNum.SetPalette(
                new SolidColorBrush(_fgPrimaryCol),
                new SolidColorBrush(_btnBgCol),
                new SolidColorBrush(_btnBorderCol),
                16.0);

            ApplyPaletteToTree(_rootStack);
            if (_flyoutBorder != null)
            {
                StyleFlyoutBorder();
                ApplyPaletteToTree(_flyoutBorder);
            }

            RefreshBatteryRings();
            SyncAudioUIFromFields();
            RefreshNotesPreview();
            UpdateCompanionBar();
        }

        /// <summary>Recolour tagged elements. Stops at templated controls, whose look comes from ThemeKit.</summary>
        private void ApplyPaletteToTree(DependencyObject parent)
        {
            if (parent == null) return;
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);

                if (child is CheckBox || child is ComboBox || child is TextBox || child is Slider || child is RollingNumberControl)
                    continue;

                TextBlock tb = child as TextBlock;
                if (tb != null && tb != _toastLabel)
                {
                    string tag = tb.Tag as string;
                    if (tag == "muted") tb.Foreground = new SolidColorBrush(_fgMutedCol);
                    else if (tag == "faint") tb.Foreground = new SolidColorBrush(_fgFaintCol);
                    else if (tag == "accent-text") tb.Foreground = new SolidColorBrush(_accentTextCol);
                    else if (tag == "on-accent") tb.Foreground = (Brush)FindBrush("CB.OnAccent", Colors.White);
                    else if (tag == "keep") { }
                    else tb.Foreground = new SolidColorBrush(_fgPrimaryCol);
                }

                System.Windows.Shapes.Path p = child as System.Windows.Shapes.Path;
                if (p != null)
                {
                    string pTag = p.Tag as string;
                    if (pTag == "icon-stroke") p.Stroke = new SolidColorBrush(_fgPrimaryCol);
                    else if (pTag == "icon-muted") p.Stroke = new SolidColorBrush(_fgMutedCol);
                    else if (pTag == "icon-accent") p.Stroke = new SolidColorBrush(_accentTextCol);
                    else if (pTag == "icon-white") p.Stroke = Brushes.White;
                    else if (pTag == "icon-onaccent") p.Stroke = (Brush)FindBrush("CB.OnAccent", Colors.White);
                }

                Border bd = child as Border;
                if (bd != null)
                {
                    string bt = bd.Tag as string;
                    if (bt == "divider") bd.Background = new SolidColorBrush(_divCol);
                    else if (bt == "badge") bd.Background = new SolidColorBrush(_badgeBgCol);
                    else if (bt == "pill-card")
                    {
                        bd.Background = new SolidColorBrush(_btnBgCol);
                        bd.BorderBrush = new SolidColorBrush(_btnBorderCol);
                    }
                    else if (bt == "surface")
                    {
                        bd.Background = new SolidColorBrush(_surfaceCol);
                        bd.BorderBrush = new SolidColorBrush(_surfaceBorderCol);
                    }
                    else if (bt == "accent-fill") bd.Background = AccentGrad();
                }

                Button btn = child as Button;
                if (btn != null)
                {
                    string bt = btn.Tag as string;
                    if (bt == "0" || bt == "1")
                    {
                        bool selected = bt == "1";
                        btn.Foreground = new SolidColorBrush(_fgPrimaryCol);
                        btn.Background = new SolidColorBrush(selected ? _btnHoverCol : _btnBgCol);
                        btn.BorderBrush = new SolidColorBrush(selected ? _accentCol : _btnBorderCol);
                    }
                    else if (bt == "primary-btn")
                    {
                        btn.Background = AccentGrad();
                        btn.BorderBrush = Brushes.Transparent;
                        btn.Foreground = (Brush)FindBrush("CB.OnAccent", Colors.White);
                        ColorizePrimaryContent(btn);
                        continue;
                    }
                    else if (bt == "ghost")
                    {
                        btn.Foreground = new SolidColorBrush(_fgPrimaryCol);
                    }
                }

                ApplyPaletteToTree(child);
            }
        }

        private void ColorizePrimaryContent(DependencyObject parent)
        {
            Brush on = (Brush)FindBrush("CB.OnAccent", Colors.White);
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject c = VisualTreeHelper.GetChild(parent, i);
                TextBlock tb = c as TextBlock;
                if (tb != null) tb.Foreground = on;
                System.Windows.Shapes.Path p = c as System.Windows.Shapes.Path;
                if (p != null) p.Stroke = on;
                ColorizePrimaryContent(c);
            }
        }

        private object FindBrush(string key, Color fallback)
        {
            try
            {
                object o = Application.Current != null ? Application.Current.TryFindResource(key) : null;
                if (o is Brush) return o;
            }
            catch { }
            return new SolidColorBrush(fallback);
        }

        // ================================================================ window dragging & audio

        private void OnDragMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            try
            {
                this.DragMove();
                _cfg.PosX = this.Left;
                _cfg.PosY = this.Top;
                _cfg.HasSavedPos = true;
                SaveConfig();
                if (_flyoutWin != null && _flyoutWin.IsVisible) PositionFlyoutWindow();
            }
            catch { }
        }

        private void SaveConfig()
        {
            _cfg.Save(_configPath);
        }

        private void OnVolumeWheel(object sender, MouseWheelEventArgs e)
        {
            int next = _sysVol + (e.Delta > 0 ? 2 : -2);
            if (next < 0) next = 0;
            if (next > 100) next = 100;
            _sysVol = next;
            Win32Native.SetAudioVolume(next);
            SyncAudioUIFromFields();
            e.Handled = true;
        }

        private void SyncAudioFromOS()
        {
            int v; bool m;
            Win32Native.GetAudioState(out v, out m);
            _sysVol = v; _sysMuted = m;
            SyncAudioUIFromFields();
        }

        private void ToggleMute()
        {
            _sysMuted = Win32Native.ToggleAudioMute();
            SyncAudioUIFromFields();
        }

        private void ToggleExactNumbers()
        {
            _cfg.ShowExactNumbers = !_cfg.ShowExactNumbers;
            SaveConfig();
            _numToggleBtn.Content = MakeVectorIcon(_cfg.ShowExactNumbers ? ICO_EYE : ICO_EYE_OFF, 14, "icon-stroke");
            _numToggleBtn.Tag = _cfg.ShowExactNumbers ? "1" : "0";
            ApplyPaletteToTree(_rootStack);
            UpdateCompanionBar();
            ShowToast(_cfg.ShowExactNumbers ? "已切换：显示精确工时与金额" : "已切换：防窥脱敏模式");
        }

        private void SetTodayOverride(string mode)
        {
            if (string.IsNullOrEmpty(mode))
            {
                _cfg.TodayOverrideDate = "";
                _cfg.TodayOverrideMode = "";
                SaveConfig();
                UpdateCompanionBar();
                ShowToast("已恢复按默认工作日计薪");
            }
            else
            {
                _cfg.TodayOverrideDate = DateTime.Today.ToString("yyyy-MM-dd");
                _cfg.TodayOverrideMode = mode;
                SaveConfig();
                UpdateCompanionBar();
                ShowToast(mode == "off" ? "已标记：今天请假（不计薪）" : "已标记：今天要上班（调休补班）");
            }
        }

        // ================================================================ actions

        private void ToggleClickThrough()
        {
            _cfg.ClickThrough = !_cfg.ClickThrough;
            Win32Native.SetClickThrough(_hwnd, _cfg.ClickThrough);
            SaveConfig();
            UpdateCompanionBar();
            ShowToast(_cfg.ClickThrough ? "穿透已开 (Ctrl+Alt+L 解锁)" : "已关闭穿透");
        }

        private void ToggleBossMode()
        {
            _bossMode = !_bossMode;
            if (_bossMode)
            {
                _sound.Stop();
                _pomoRunning = false;
                CloseFlyout();
                if (_bongo != null) _bongo.Hide();
            }
            else if (_bongo != null && _cfg.BongoEnabled)
            {
                _bongo.Show();
            }
            ApplyThemeColors();
            UpdateCompanionBar();
        }

        private void ToggleCaffeine()
        {
            _caffeineOn = !_caffeineOn;
            Win32Native.SetCaffeine(_caffeineOn);
            UpdateCompanionBar();
            ShowToast(_caffeineOn ? "防锁屏保活已开启" : "防锁屏已关闭");
        }

        private void PurifyClipboard()
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string clean = Clipboard.GetText().Trim();
                    Clipboard.SetText(clean);
                    ShowToast("剪贴板富文本已洗为纯文本");
                }
                else
                {
                    ShowToast("剪贴板当前没有文本内容");
                }
            }
            catch
            {
                ShowToast("剪贴板正被占用，请重试");
            }
        }

        private void ToggleSlackTimer()
        {
            if (_slackRunning)
            {
                _slackRunning = false;
                _cfg.WeeklySlackSeconds += _slackSessionSec;
                double yuan = _slackSessionSec * SalaryCalculator.GetPerSecondSalary(_cfg);
                DesensitizedResult gained = Desensitizer.Format(yuan);
                _slackSessionSec = 0;
                SaveConfig();
                ShowToast(_cfg.ShowExactNumbers
                    ? string.Format("本次摸鱼回血 {0}", SalaryCalculator.FormatMoney(_cfg, yuan))
                    : string.Format("本次回血 {0} ({1})", gained.RatioText, gained.Label));
            }
            else
            {
                _slackRunning = true;
                _slackSessionSec = 0;
                ShowToast("带薪摸鱼计时已开始");
            }
            UpdateCompanionBar();
        }

        private void RollMealBlindBox()
        {
            string[] opts = (_cfg.MealOptionsCsv ?? "").Split(new char[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries);
            if (opts.Length == 0) return;
            _mealPickText = opts[_rng.Next(opts.Length)].Trim();
            _mealPickUntil = DateTime.Now.AddSeconds(12);
            UpdateCompanionBar();
        }

        private bool IsMealWindowNow(DateTime now)
        {
            if (_cfg.MealAlwaysShow) return true;
            int m = now.Hour * 60 + now.Minute;
            return (m >= 11 * 60 + 30 && m <= 13 * 60) || (m >= 17 * 60 + 30 && m <= 19 * 60);
        }

        private void ShowToast(string msg)
        {
            _toastText = msg;
            _toastUntil = DateTime.Now.AddSeconds(2.4);
            UpdateCompanionBar();
        }

        private SoundThemeInfo GetThemeInfo(string id)
        {
            for (int i = 0; i < SoundscapeEngine.Themes.Length; i++)
            {
                if (SoundscapeEngine.Themes[i].Id == id) return SoundscapeEngine.Themes[i];
            }
            return SoundscapeEngine.Themes[0];
        }

        // ================================================================ Bongo Cat

        private void SetBongoEnabled(bool on, bool announce)
        {
            if (on)
            {
                if (!BongoCatWindow.AssetsPresent(_baseDir))
                {
                    _cfg.BongoEnabled = false;
                    SaveConfig();
                    if (announce) ShowToast("缺少 assets\\bongo 素材，无法启动 Bongo Cat");
                    UpdateCompanionBar();
                    return;
                }
                _cfg.BongoEnabled = true;
                if (_bongo == null)
                {
                    try
                    {
                        _bongo = new BongoCatWindow(_baseDir, _cfg, SaveConfig);
                        _bongo.OnMenuCommand += delegate(string cmd)
                        {
                            if (cmd == "disable") SetBongoEnabled(false, true);
                        };
                        _bongo.Closed += delegate(object s, EventArgs e) { _bongo = null; };
                    }
                    catch (Exception ex)
                    {
                        _bongo = null;
                        _cfg.BongoEnabled = false;
                        if (announce) ShowToast("Bongo Cat 启动失败：" + ex.Message);
                    }
                }
                if (_bongo != null && !_bossMode) _bongo.Show();
                if (announce && _bongo != null) ShowToast("Bongo Cat 已上岗（右键猫猫可调整）");
            }
            else
            {
                _cfg.BongoEnabled = false;
                if (_bongo != null)
                {
                    try { _bongo.Close(); } catch { }
                    _bongo = null;
                }
                if (announce) ShowToast("Bongo Cat 已下班");
            }
            SaveConfig();
            UpdateCompanionBar();
            if (_activeFlyout == "settings") OpenOrRefreshFlyout("settings", false);
        }

        private void ApplyBongoSettings()
        {
            if (_bongo != null) _bongo.ApplyLayout();
            SaveConfig();
        }

        // ================================================================ holiday

        private HolidayInfo ResolveHolidaySafe(HolidayInfo h)
        {
            DateTime today = DateTime.Today;
            if (h != null && !string.IsNullOrEmpty(h.Date))
            {
                DateTime dt;
                if (DateTime.TryParseExact(h.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt) ||
                    DateTime.TryParse(h.Date, out dt))
                {
                    int days = (int)(dt.Date - today).TotalDays;
                    if (days >= 0)
                    {
                        h.DaysLeft = days;
                        return h;
                    }
                }
                else if (h.DaysLeft >= 0)
                {
                    return h;
                }
            }

            try
            {
                string cachePath = System.IO.Path.Combine(_baseDir, "holidays-cache.json");
                if (File.Exists(cachePath))
                {
                    string json = File.ReadAllText(cachePath, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> root = ser.DeserializeObject(json) as Dictionary<string, object>;
                    if (root != null && root.ContainsKey("Items"))
                    {
                        object[] items = root["Items"] as object[];
                        if (items != null)
                        {
                            HolidayInfo best = null;
                            int bestDays = int.MaxValue;
                            for (int i = 0; i < items.Length; i++)
                            {
                                Dictionary<string, object> it = items[i] as Dictionary<string, object>;
                                if (it == null) continue;
                                string ds = it.ContainsKey("Date") && it["Date"] != null ? it["Date"].ToString() : null;
                                string nm = it.ContainsKey("Name") && it["Name"] != null ? it["Name"].ToString() : null;
                                DateTime dt;
                                if (!string.IsNullOrEmpty(ds) && !string.IsNullOrEmpty(nm) && DateTime.TryParse(ds, out dt))
                                {
                                    int d = (int)(dt.Date - today).TotalDays;
                                    if (d >= 0 && d < bestDays)
                                    {
                                        bestDays = d;
                                        best = new HolidayInfo();
                                        best.Date = ds;
                                        best.Name = nm;
                                        best.DaysLeft = d;
                                    }
                                }
                            }
                            if (best != null)
                            {
                                _nextHoliday = best;
                                return best;
                            }
                        }
                    }
                }
            }
            catch { }

            DateTime nextNY = new DateTime(today.Year + 1, 1, 1);
            HolidayInfo fb = new HolidayInfo();
            fb.Name = "元旦";
            fb.Date = nextNY.ToString("yyyy-MM-dd");
            fb.DaysLeft = (int)(nextNY - today).TotalDays;
            return fb;
        }

        private void LoadHolidayAsync()
        {
            string cc = _cfg.HolidayCountry;
            string sub = _cfg.HolidaySubdivision;
            Thread t = new Thread(delegate()
            {
                HolidayInfo h = HolidayService.GetNextHoliday(_baseDir, cc, sub);
                Dispatcher.BeginInvoke(new Action(delegate()
                {
                    _nextHoliday = ResolveHolidaySafe(h);
                    UpdateCompanionBar();
                }));
            });
            t.IsBackground = true;
            t.Start();
        }

        // ================================================================ timers

        private void StartTimers()
        {
            _tickTimer = new DispatcherTimer();
            _tickTimer.Interval = TimeSpan.FromSeconds(1);
            _tickTimer.Tick += delegate(object s, EventArgs e)
            {
                if (_slackRunning) _slackSessionSec++;
                if (_pomoRunning)
                {
                    _pomoRemainingSec--;
                    if (_pomoRemainingSec <= 0)
                    {
                        _pomoRunning = false;
                        _pomoRemainingSec = _cfg.FocusMinutes * 60;
                        _sound.Stop();
                        ShowToast("本轮专注完成！牛马该歇会啦");
                        if (_activeFlyout == "sound") OpenOrRefreshFlyout("sound", false);
                    }
                    else if (_activeFlyout == "sound" && _pomoClockText != null)
                    {
                        _pomoClockText.Text = string.Format("{0:00}:{1:00}", _pomoRemainingSec / 60, _pomoRemainingSec % 60);
                    }
                }
                if (_cfg.HealthEnabled && !_healthAlert)
                {
                    _healthElapsedSec++;
                    if (_healthElapsedSec >= _cfg.HealthIntervalMinutes * 60)
                    {
                        _healthAlert = true;
                        ApplyThemeColors();
                    }
                }
                UpdateCompanionBar();
            };
            _tickTimer.Start();

            _syncTimer = new DispatcherTimer();
            _syncTimer.Interval = TimeSpan.FromSeconds(2);
            _syncTimer.Tick += delegate(object s, EventArgs e)
            {
                SyncAudioFromOS();
                if (_bossMode) Win32Native.GetSystemStats(out _cpuPct, out _ramPct);
                if (_cfg.PinMode == "desktop" && _hwnd != IntPtr.Zero && _activeFlyout == "none")
                {
                    Win32Native.SendToBottom(_hwnd);
                }
            };
            _syncTimer.Start();
        }

        // ================================================================ tray

        private void SetupTray()
        {
            _tray = new WinForms.NotifyIcon();
            _tray.Text = "赛博牛棚 · CyberBarn";
            string icoPath = System.IO.Path.Combine(_baseDir, "assets", "icon.ico");
            if (File.Exists(icoPath))
            {
                try { _tray.Icon = new Drawing.Icon(icoPath); } catch { }
            }
            if (_tray.Icon == null) _tray.Icon = Drawing.SystemIcons.Application;

            _tray.MouseUp += delegate(object s, WinForms.MouseEventArgs e)
            {
                if (e.Button == WinForms.MouseButtons.Right) ShowTrayMenu();
                else if (e.Button == WinForms.MouseButtons.Left) ShowMainWindow();
            };
            _tray.Visible = true;
        }

        private void ShowMainWindow()
        {
            this.Show();
            Win32Native.ApplyPinMode(_hwnd, _cfg.PinMode, _cfg.ClickThrough);
        }

        private void ShowTrayMenu()
        {
            try
            {
                ContextMenu cm = new ContextMenu();
                cm.FontFamily = UiFont;
                cm.Items.Add(MenuItemOf(this.IsVisible ? "隐藏牛棚" : "显示牛棚", delegate()
                {
                    if (this.IsVisible) { CloseFlyout(); this.Hide(); }
                    else ShowMainWindow();
                }));
                cm.Items.Add(MenuItemOf("打开设置面板", delegate()
                {
                    ShowMainWindow();
                    if (_cfg.ClickThrough) ToggleClickThrough();
                    OpenOrRefreshFlyout("settings", true);
                }));
                cm.Items.Add(MenuItemOf("便签", delegate() { ShowMainWindow(); OpenOrRefreshFlyout("notes", true); }));
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuCheck("Bongo Cat 桌面猫猫", _cfg.BongoEnabled, delegate() { SetBongoEnabled(!_cfg.BongoEnabled, true); }));
                if (_cfg.BongoEnabled && _cfg.BongoClickThrough)
                    cm.Items.Add(MenuItemOf("关闭猫猫点击穿透", delegate() { _cfg.BongoClickThrough = false; ApplyBongoSettings(); }));
                cm.Items.Add(MenuCheck("点击穿透 (Ctrl+Alt+L)", _cfg.ClickThrough, delegate() { ToggleClickThrough(); }));
                cm.Items.Add(MenuCheck("老板键伪装 (Ctrl+Alt+B)", _bossMode, delegate() { ToggleBossMode(); }));
                cm.Items.Add(MenuCheck("精确数字显示", _cfg.ShowExactNumbers, delegate() { ToggleExactNumbers(); }));
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuCheck("今天请假（今日不计薪）", IsTodayOverride("off"), delegate() { SetTodayOverride(IsTodayOverride("off") ? "" : "off"); }));
                cm.Items.Add(MenuCheck("今天要上班（调休补班）", IsTodayOverride("work"), delegate() { SetTodayOverride(IsTodayOverride("work") ? "" : "work"); }));
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuCheck("始终置顶", _cfg.PinMode == "top", delegate() { SetPinMode("top"); }));
                cm.Items.Add(MenuCheck("固定在桌面底层", _cfg.PinMode == "desktop", delegate() { SetPinMode("desktop"); }));
                cm.Items.Add(MenuCheck("开机自启动", AutoStart.IsEnabled(), delegate()
                {
                    bool on = !AutoStart.IsEnabled();
                    string err = AutoStart.SetEnabled(on);
                    ShowToast(err != null ? "设置开机自启动失败：" + err : (on ? "已开启开机自启动" : "已关闭开机自启动"));
                }));
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuItemOf("彻底退出赛博牛棚", delegate() { CleanExit(); }));

                cm.Placement = PlacementMode.MousePoint;
                cm.StaysOpen = false;
                if (_hwnd != IntPtr.Zero) Win32Native.SetForegroundWindow(_hwnd);
                cm.IsOpen = true;
            }
            catch
            {
                ShowMainWindow();
            }
        }

        private bool IsTodayOverride(string mode)
        {
            return _cfg.TodayOverrideDate == DateTime.Today.ToString("yyyy-MM-dd") && _cfg.TodayOverrideMode == mode;
        }

        private void SetPinMode(string mode)
        {
            _cfg.PinMode = mode;
            Win32Native.ApplyPinMode(_hwnd, mode, _cfg.ClickThrough);
            if (_flyoutWin != null) _flyoutWin.Topmost = (mode == "top");
            SaveConfig();
        }

        private static MenuItem MenuItemOf(string header, Action onClick)
        {
            MenuItem mi = new MenuItem();
            mi.Header = header;
            mi.Click += delegate(object s, RoutedEventArgs e) { onClick(); };
            return mi;
        }

        private static MenuItem MenuCheck(string header, bool isChecked, Action onClick)
        {
            MenuItem mi = MenuItemOf(header, onClick);
            mi.IsCheckable = true;
            mi.IsChecked = isChecked;
            return mi;
        }

        private ContextMenu BuildMainContextMenu()
        {
            ContextMenu cm = new ContextMenu();
            cm.Opened += delegate(object s, RoutedEventArgs ev)
            {
                cm.Items.Clear();
                cm.Items.Add(MenuCheck("今天请假（今日不计薪）", IsTodayOverride("off"), delegate() { SetTodayOverride(IsTodayOverride("off") ? "" : "off"); }));
                cm.Items.Add(MenuCheck("今天要上班（调休补班）", IsTodayOverride("work"), delegate() { SetTodayOverride(IsTodayOverride("work") ? "" : "work"); }));
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuCheck("显示精确工时与金额", _cfg.ShowExactNumbers, delegate() { ToggleExactNumbers(); }));
                cm.Items.Add(MenuCheck("Bongo Cat 桌面猫猫", _cfg.BongoEnabled, delegate() { SetBongoEnabled(!_cfg.BongoEnabled, true); }));
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuItemOf("便签", delegate() { OpenOrRefreshFlyout("notes", true); }));
                cm.Items.Add(MenuItemOf("全部外设电量", delegate() { OpenOrRefreshFlyout("devices", true); }));
                cm.Items.Add(MenuItemOf("打开设置面板", delegate() { OpenOrRefreshFlyout("settings", true); }));
            };
            return cm;
        }

        // ================================================================ exit

        private bool _exiting = false;

        private void CleanExit()
        {
            if (_exiting) return;
            _exiting = true;
            CloseFlyout();
            if (_bongo != null) { try { _bongo.Close(); } catch { } _bongo = null; }
            _sound.Stop();
            _battery.Shutdown();
            Win32Native.SetCaffeine(false);
            if (_hwnd != IntPtr.Zero)
            {
                Win32Native.UnregisterHotKey(_hwnd, HOTKEY_CLICK_THROUGH);
                Win32Native.UnregisterHotKey(_hwnd, HOTKEY_BOSS_KEY);
            }
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            SaveConfig();
            Application.Current.Shutdown();
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            CleanExit();
        }
    }
}
