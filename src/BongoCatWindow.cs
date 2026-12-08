using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;

namespace CyberBarn
{
    /// <summary>
    /// Desktop Bongo Cat, merged from the bongo-cat project.
    ///
    /// The Live2D model was pre-rendered offline into a small grid of frames
    /// (cursor position x paw states), so no Live2D / OpenGL / Python runtime is needed:
    /// each frame is a plain PNG under assets/bongo/&lt;model&gt;/. Key overlays are the
    /// original left-keys / right-keys artwork.
    ///
    /// Input comes from Raw Input (RIDEV_INPUTSINK) registered only while the cat is on:
    /// no global hooks, nothing logged or stored — only "a key on the left/right paw side
    /// is down" and mouse-button state are used to pick the frame.
    /// </summary>
    public class BongoCatWindow : Window
    {
        private const double CanvasW = 612.0;
        private const double CanvasH = 354.0;

        private readonly string _assetRoot;
        private readonly WidgetConfig _cfg;
        private readonly Action _saveConfig;

        private IntPtr _hwnd = IntPtr.Zero;
        private Grid _stage;
        private Image _bgImage;
        private Image _frameImage;
        private Grid _overlayLayer;
        private ScaleTransform _mirror;
        private DispatcherTimer _frameTimer;

        // model data
        private string _model;
        private string _skinDir;   // assets/bongo/skins/<skin>/<model>, or null for the classic white cat
        private int _cols = 5, _rows = 3;
        private Dictionary<string, string> _keyArt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); // name -> path
        private Dictionary<string, bool> _keyIsLeft = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        // input state
        private readonly Dictionary<int, string> _downVk = new Dictionary<int, string>();   // vk -> art name
        private readonly Dictionary<int, DateTime> _downAt = new Dictionary<int, DateTime>();
        private string _leftArt = null, _rightArt = null;
        private bool _mouseDown = false;
        private double _smX = -1, _smY = -1;

        // frame cache (LRU)
        private readonly Dictionary<string, BitmapSource> _cache = new Dictionary<string, BitmapSource>();
        private readonly LinkedList<string> _lru = new LinkedList<string>();
        private const int CacheMax = 48;
        private int _decodeWidth = 306;
        private string _shownFrame = null;
        private string _shownOverlayKey = null;

        public event Action<string> OnMenuCommand;

        public BongoCatWindow(string baseDir, WidgetConfig cfg, Action saveConfig)
        {
            _assetRoot = Path.Combine(baseDir, "assets", "bongo");
            _cfg = cfg;
            _saveConfig = saveConfig;

            this.Title = "Bongo Cat · 赛博牛棚";
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.ResizeMode = ResizeMode.NoResize;
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.Topmost = _cfg.BongoTopmost;
            this.WindowStartupLocation = WindowStartupLocation.Manual;

            _stage = new Grid();
            _stage.Background = Brushes.Transparent;
            _mirror = new ScaleTransform(1, 1);
            _stage.RenderTransformOrigin = new Point(0.5, 0.5);
            _stage.RenderTransform = _mirror;

            _bgImage = new Image();
            _bgImage.Stretch = Stretch.Fill;
            _frameImage = new Image();
            _frameImage.Stretch = Stretch.Fill;
            _overlayLayer = new Grid();
            RenderOptions.SetBitmapScalingMode(_bgImage, BitmapScalingMode.HighQuality);
            RenderOptions.SetBitmapScalingMode(_frameImage, BitmapScalingMode.HighQuality);

            _stage.Children.Add(_bgImage);
            _stage.Children.Add(_frameImage);
            _stage.Children.Add(_overlayLayer);
            this.Content = _stage;

            this.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                try { this.DragMove(); } catch { }
                _cfg.BongoX = this.Left;
                _cfg.BongoY = this.Top;
                _cfg.BongoHasPos = true;
                _saveConfig();
            };
            this.MouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                double next = _cfg.BongoScale + (e.Delta > 0 ? 0.05 : -0.05);
                next = Math.Max(0.25, Math.Min(1.5, Math.Round(next, 2)));
                if (Math.Abs(next - _cfg.BongoScale) > 0.001)
                {
                    _cfg.BongoScale = next;
                    ApplyLayout();
                    _saveConfig();
                }
            };
            this.ContextMenu = BuildMenu();
            this.SourceInitialized += OnSourceInitialized;
            this.Closed += delegate(object s, EventArgs e) { Teardown(); };

            LoadModel(_cfg.BongoModel);
            ApplyLayout();
            PlaceInitially();

            _frameTimer = new DispatcherTimer(DispatcherPriority.Render);
            _frameTimer.Interval = TimeSpan.FromMilliseconds(33);
            _frameTimer.Tick += delegate(object s, EventArgs e) { Tick(); };
            _frameTimer.Start();
        }

        // ================================================================ model & layout

        public static bool AssetsPresent(string baseDir)
        {
            string root = Path.Combine(baseDir, "assets", "bongo");
            return File.Exists(Path.Combine(root, "keyboard", "frames.json")) || File.Exists(Path.Combine(root, "standard", "frames.json"));
        }

        public void LoadModel(string model)
        {
            if (model != "standard" && model != "keyboard") model = "keyboard";
            string dir = Path.Combine(_assetRoot, model);
            if (!File.Exists(Path.Combine(dir, "frames.json")))
            {
                string other = model == "keyboard" ? "standard" : "keyboard";
                if (File.Exists(Path.Combine(_assetRoot, other, "frames.json"))) { model = other; dir = Path.Combine(_assetRoot, model); }
            }
            _model = model;
            _cols = 5; _rows = 3;
            try
            {
                Dictionary<string, object> meta = new JavaScriptSerializer().DeserializeObject(
                    File.ReadAllText(Path.Combine(dir, "frames.json"))) as Dictionary<string, object>;
                if (meta != null)
                {
                    _cols = Math.Max(1, Convert.ToInt32(meta["cols"]));
                    _rows = Math.Max(1, Convert.ToInt32(meta["rows"]));
                }
            }
            catch { }

            _skinDir = null;
            string skin = _cfg.BongoSkin;
            if (!string.IsNullOrEmpty(skin) && skin != "classic")
            {
                string sd = Path.Combine(_assetRoot, "skins", skin, model);
                if (Directory.Exists(sd)) _skinDir = sd;
            }

            _keyArt.Clear();
            _keyIsLeft.Clear();
            LoadKeyFolder(Path.Combine(dir, "left-keys"), true);
            LoadKeyFolder(Path.Combine(dir, "right-keys"), false);
            if (_skinDir != null)
            {
                // skinned paws replace the classic ones key by key (missing ones fall back)
                OverrideKeyFolder(Path.Combine(_skinDir, "left-keys"));
                OverrideKeyFolder(Path.Combine(_skinDir, "right-keys"));
            }

            ClearCache();
            _bgImage.Source = LoadBitmap(Path.Combine(dir, "background.png"), _decodeWidth);
            _downVk.Clear();
            _downAt.Clear();
            _leftArt = _rightArt = null;
            _shownFrame = null;
            _shownOverlayKey = null;
            _overlayLayer.Children.Clear();
        }

        private void LoadKeyFolder(string folder, bool left)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string f in Directory.GetFiles(folder, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                _keyArt[name] = f;
                _keyIsLeft[name] = left;
            }
        }

        private void OverrideKeyFolder(string folder)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string f in Directory.GetFiles(folder, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                if (_keyArt.ContainsKey(name)) _keyArt[name] = f;
            }
        }

        /// <summary>Skins found under assets/bongo/skins (folder name -> display name). "classic" is always first.</summary>
        public static List<KeyValuePair<string, string>> ListSkins(string baseDir)
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            list.Add(new KeyValuePair<string, string>("classic", "经典白猫"));
            try
            {
                string root = Path.Combine(baseDir, "assets", "bongo", "skins");
                if (!Directory.Exists(root)) return list;
                foreach (string d in Directory.GetDirectories(root))
                {
                    string id = Path.GetFileName(d);
                    string name = id == "silver" ? "银虎斑（照片同款）" : id;
                    try
                    {
                        string sj = Path.Combine(d, "keyboard", "skin.json");
                        if (!File.Exists(sj)) sj = Path.Combine(d, "standard", "skin.json");
                        Dictionary<string, object> meta = File.Exists(sj) ? new JavaScriptSerializer().DeserializeObject(File.ReadAllText(sj)) as Dictionary<string, object> : null;
                        if (meta != null && meta.ContainsKey("name") && id != "silver") name = Convert.ToString(meta["name"]);
                    }
                    catch { }
                    list.Add(new KeyValuePair<string, string>(id, name));
                }
            }
            catch { }
            return list;
        }

        public void ApplyLayout()
        {
            double s = Math.Max(0.25, Math.Min(1.5, _cfg.BongoScale));
            this.Width = Math.Round(CanvasW * s);
            this.Height = Math.Round(CanvasH * s);
            this.Opacity = Math.Max(0.3, Math.Min(1.0, _cfg.BongoOpacity));
            this.Topmost = _cfg.BongoTopmost;
            _mirror.ScaleX = _cfg.BongoMirror ? -1 : 1;
            _bgImage.Visibility = _cfg.BongoShowBackground ? Visibility.Visible : Visibility.Collapsed;

            double dpi = 1.0;
            try
            {
                PresentationSource src = PresentationSource.FromVisual(this);
                if (src != null && src.CompositionTarget != null) dpi = src.CompositionTarget.TransformToDevice.M11;
            }
            catch { }
            int want = (int)Math.Round(CanvasW * s * dpi);
            want = Math.Max(120, Math.Min(612, want));
            if (Math.Abs(want - _decodeWidth) > 8)
            {
                _decodeWidth = want;
                ClearCache();
                _bgImage.Source = LoadBitmap(Path.Combine(_assetRoot, _model, "background.png"), _decodeWidth);
                _shownFrame = null;
                _shownOverlayKey = null;
            }
            ApplyClickThrough();
        }

        private void PlaceInitially()
        {
            Rect wa = SystemParameters.WorkArea;
            if (_cfg.BongoHasPos)
            {
                double x = _cfg.BongoX, y = _cfg.BongoY;
                // keep it reachable if the monitor layout changed
                double vl = SystemParameters.VirtualScreenLeft, vt = SystemParameters.VirtualScreenTop;
                double vr = vl + SystemParameters.VirtualScreenWidth, vb = vt + SystemParameters.VirtualScreenHeight;
                if (x < vl - this.Width * 0.6 || x > vr - 40 || y < vt - 20 || y > vb - 40)
                {
                    x = wa.Left + 40; y = wa.Bottom - this.Height - 20;
                }
                this.Left = x; this.Top = y;
            }
            else
            {
                this.Left = wa.Left + 40;
                this.Top = wa.Bottom - this.Height;
            }
        }

        public void ApplyClickThrough()
        {
            if (_hwnd == IntPtr.Zero) return;
            int ex = GetWindowLong(_hwnd, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            if (_cfg.BongoClickThrough) ex |= WS_EX_TRANSPARENT; else ex &= ~WS_EX_TRANSPARENT;
            SetWindowLong(_hwnd, GWL_EXSTYLE, ex);
        }

        // ================================================================ menu

        private ContextMenu BuildMenu()
        {
            ContextMenu cm = new ContextMenu();
            cm.Opened += delegate(object s, RoutedEventArgs e)
            {
                cm.Items.Clear();
                cm.Items.Add(MenuCheck("键盘猫（双爪敲键盘）", _cfg.BongoModel == "keyboard", delegate() { SwitchModel("keyboard"); }));
                cm.Items.Add(MenuCheck("标准猫（键盘 + 鼠标）", _cfg.BongoModel == "standard", delegate() { SwitchModel("standard"); }));
                cm.Items.Add(new Separator());
                foreach (KeyValuePair<string, string> sk in ListSkins(Path.GetDirectoryName(Path.GetDirectoryName(_assetRoot))))
                {
                    string id = sk.Key;
                    cm.Items.Add(MenuCheck("皮肤：" + sk.Value, (_cfg.BongoSkin ?? "classic") == id, delegate() { SwitchSkin(id); }));
                }
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuCheck("始终置顶", _cfg.BongoTopmost, delegate() { _cfg.BongoTopmost = !_cfg.BongoTopmost; ApplyLayout(); _saveConfig(); }));
                cm.Items.Add(MenuCheck("镜像翻转", _cfg.BongoMirror, delegate() { _cfg.BongoMirror = !_cfg.BongoMirror; ApplyLayout(); _saveConfig(); }));
                cm.Items.Add(MenuCheck("显示桌子与键盘", _cfg.BongoShowBackground, delegate() { _cfg.BongoShowBackground = !_cfg.BongoShowBackground; ApplyLayout(); _saveConfig(); }));
                cm.Items.Add(MenuCheck("点击穿透（在牛棚设置里关闭）", _cfg.BongoClickThrough, delegate() { _cfg.BongoClickThrough = !_cfg.BongoClickThrough; ApplyLayout(); _saveConfig(); }));
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuItemOf("大一点", delegate() { _cfg.BongoScale = Math.Min(1.5, _cfg.BongoScale + 0.1); ApplyLayout(); _saveConfig(); }));
                cm.Items.Add(MenuItemOf("小一点", delegate() { _cfg.BongoScale = Math.Max(0.25, _cfg.BongoScale - 0.1); ApplyLayout(); _saveConfig(); }));
                cm.Items.Add(new Separator());
                cm.Items.Add(MenuItemOf("关闭 Bongo Cat", delegate() { Fire("disable"); }));
            };
            return cm;
        }

        private void Fire(string cmd)
        {
            Action<string> h = OnMenuCommand;
            if (h != null) h(cmd);
        }

        private void SwitchModel(string model)
        {
            _cfg.BongoModel = model;
            LoadModel(model);
            _saveConfig();
        }

        public void SwitchSkin(string skin)
        {
            _cfg.BongoSkin = string.IsNullOrEmpty(skin) ? "classic" : skin;
            LoadModel(_cfg.BongoModel);
            _saveConfig();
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

        // ================================================================ frame selection

        private void Tick()
        {
            // cursor (physical pixels) -> smoothed ratio inside the monitor under the cursor
            POINT pt;
            if (GetCursorPos(out pt))
            {
                double rx = 0.5, ry = 0.5;
                try
                {
                    System.Drawing.Rectangle b = WinForms.Screen.FromPoint(new System.Drawing.Point(pt.X, pt.Y)).Bounds;
                    if (b.Width > 0 && b.Height > 0)
                    {
                        rx = (pt.X - b.Left) / (double)b.Width;
                        ry = (pt.Y - b.Top) / (double)b.Height;
                    }
                }
                catch { }
                rx = Math.Max(0, Math.Min(1, rx));
                ry = Math.Max(0, Math.Min(1, ry));
                if (_smX < 0) { _smX = rx; _smY = ry; }
                _smX += (rx - _smX) * 0.35;
                _smY += (ry - _smY) * 0.35;
            }

            // safety: drop keys that never reported "up" (e.g. lost while the secure desktop was active)
            if (_downAt.Count > 0)
            {
                DateTime now = DateTime.UtcNow;
                List<int> expired = null;
                foreach (KeyValuePair<int, DateTime> kv in _downAt)
                {
                    if ((now - kv.Value).TotalSeconds > 6)
                    {
                        if (expired == null) expired = new List<int>();
                        expired.Add(kv.Key);
                    }
                }
                if (expired != null) for (int i = 0; i < expired.Count; i++) ReleaseVk(expired[i]);
            }

            int xi = (int)Math.Round(_smX * (_cols - 1));
            int yi = (int)Math.Round(_smY * (_rows - 1));
            xi = Math.Max(0, Math.Min(_cols - 1, xi));
            yi = Math.Max(0, Math.Min(_rows - 1, yi));

            string suffix = "";
            if (_model == "keyboard")
            {
                if (_leftArt != null && _rightArt != null) suffix = "_LR";
                else if (_leftArt != null) suffix = "_L";
                else if (_rightArt != null) suffix = "_R";
            }
            else
            {
                bool l = _leftArt != null;
                if (l && _mouseDown) suffix = "_LC";
                else if (l) suffix = "_L";
                else if (_mouseDown) suffix = "_C";
            }

            string frame = string.Format("f{0}{1}{2}", xi, yi, suffix);
            if (frame != _shownFrame)
            {
                BitmapSource bmp = GetFrame(frame);
                if (bmp != null)
                {
                    _frameImage.Source = bmp;
                    _shownFrame = frame;
                }
            }

            string overlayKey = (_leftArt ?? "") + "|" + (_rightArt ?? "");
            if (overlayKey != _shownOverlayKey)
            {
                _shownOverlayKey = overlayKey;
                _overlayLayer.Children.Clear();
                AddOverlay(_leftArt);
                AddOverlay(_rightArt);
            }
        }

        private void AddOverlay(string art)
        {
            if (art == null) return;
            string path;
            if (!_keyArt.TryGetValue(art, out path)) return;
            BitmapSource bmp = GetCached("key:" + art, path);
            if (bmp == null) return;
            Image img = new Image();
            img.Stretch = Stretch.Fill;
            img.Source = bmp;
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            _overlayLayer.Children.Add(img);
        }

        private BitmapSource GetFrame(string frame)
        {
            string path = Path.Combine(_assetRoot, _model, frame + ".png");
            if (_skinDir != null)
            {
                string sp = Path.Combine(_skinDir, frame + ".png");
                if (File.Exists(sp)) path = sp;
            }
            return GetCached("frame:" + frame, path);
        }

        private BitmapSource GetCached(string key, string path)
        {
            BitmapSource bmp;
            if (_cache.TryGetValue(key, out bmp))
            {
                _lru.Remove(key);
                _lru.AddFirst(key);
                return bmp;
            }
            bmp = LoadBitmap(path, _decodeWidth);
            if (bmp == null) return null;
            _cache[key] = bmp;
            _lru.AddFirst(key);
            while (_lru.Count > CacheMax)
            {
                string last = _lru.Last.Value;
                _lru.RemoveLast();
                _cache.Remove(last);
            }
            return bmp;
        }

        private void ClearCache()
        {
            _cache.Clear();
            _lru.Clear();
        }

        private static BitmapSource LoadBitmap(string path, int decodeWidth)
        {
            try
            {
                if (!File.Exists(path)) return null;
                BitmapImage bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bi.UriSource = new Uri(path, UriKind.Absolute);
                if (decodeWidth > 0) bi.DecodePixelWidth = decodeWidth;
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch
            {
                return null;
            }
        }

        // ================================================================ key mapping (same art names as bongo-cat)

        private static string ArtName(int vk)
        {
            if (vk >= 0x41 && vk <= 0x5A) return "Key" + (char)vk;
            if (vk >= 0x30 && vk <= 0x39) return "Num" + (char)vk;
            if (vk >= 0x60 && vk <= 0x69) return "Num" + (vk - 0x60);
            if (vk >= 0x70 && vk <= 0x87) return "Fn";
            switch (vk)
            {
                case 0x08: return "Backspace";
                case 0x09: return "Tab";
                case 0x0D: return "Return";
                case 0x13: return "Pause";
                case 0x14: return "CapsLock";
                case 0x1B: return "Escape";
                case 0x20: return "Space";
                case 0x25: return "LeftArrow";
                case 0x26: return "UpArrow";
                case 0x27: return "RightArrow";
                case 0x28: return "DownArrow";
                case 0x2E: return "Delete";
                case 0x10: return "Shift";
                case 0xA0: return "ShiftLeft";
                case 0xA1: return "ShiftRight";
                case 0x11: return "Control";
                case 0xA2: return "ControlLeft";
                case 0xA3: return "ControlRight";
                case 0x12: return "Alt";
                case 0xA4: return "Alt";
                case 0xA5: return "AltGr";
                case 0x5B: return "Meta";
                case 0x5C: return "Meta";
                case 0xBF: return "Slash";
                case 0xC0: return "BackQuote";
            }
            return null;
        }

        private string ResolveArt(int vk)
        {
            string name = ArtName(vk);
            if (name == null) return null;
            if (_keyArt.ContainsKey(name)) return name;
            string fb = null;
            if (name == "ShiftLeft" || name == "ShiftRight") fb = "Shift";
            else if (name == "ControlLeft" || name == "ControlRight") fb = "Control";
            else if (name == "AltGr") fb = "Alt";
            if (fb != null && _keyArt.ContainsKey(fb)) return fb;
            return null;
        }

        private void PressVk(int vk)
        {
            string art = ResolveArt(vk);
            if (art == null) return; // keys without artwork don't move a paw (same as the original app)
            _downVk[vk] = art;
            _downAt[vk] = DateTime.UtcNow;
            bool left;
            if (!_keyIsLeft.TryGetValue(art, out left)) left = true;
            if (left) _leftArt = art; else _rightArt = art;
        }

        private void ReleaseVk(int vk)
        {
            string art;
            if (!_downVk.TryGetValue(vk, out art)) { _downAt.Remove(vk); return; }
            _downVk.Remove(vk);
            _downAt.Remove(vk);
            bool left;
            if (!_keyIsLeft.TryGetValue(art, out left)) left = true;
            // fall back to another key still held on that side
            string other = null;
            foreach (KeyValuePair<int, string> kv in _downVk)
            {
                bool l2;
                if (_keyIsLeft.TryGetValue(kv.Value, out l2) && l2 == left) other = kv.Value;
            }
            if (left) { if (_leftArt == art || other == null) _leftArt = other; }
            else { if (_rightArt == art || other == null) _rightArt = other; }
        }

        // ================================================================ raw input

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            HwndSource src = HwndSource.FromHwnd(_hwnd);
            if (src != null) src.AddHook(WndProc);
            ApplyClickThrough();
            RegisterRawInput(true);
            ApplyLayout();
        }

        private void RegisterRawInput(bool on)
        {
            if (_hwnd == IntPtr.Zero && on) return;
            RAWINPUTDEVICE[] devs = new RAWINPUTDEVICE[2];
            devs[0].usUsagePage = 0x01; devs[0].usUsage = 0x06; // keyboard
            devs[1].usUsagePage = 0x01; devs[1].usUsage = 0x02; // mouse
            for (int i = 0; i < 2; i++)
            {
                devs[i].dwFlags = on ? RIDEV_INPUTSINK : RIDEV_REMOVE;
                devs[i].hwndTarget = on ? _hwnd : IntPtr.Zero;
            }
            try { RegisterRawInputDevices(devs, (uint)devs.Length, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE))); } catch { }
        }

        private void Teardown()
        {
            try { if (_frameTimer != null) _frameTimer.Stop(); } catch { }
            RegisterRawInput(false);
            ClearCache();
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_INPUT)
            {
                try { HandleRawInput(lParam); } catch { }
            }
            return IntPtr.Zero;
        }

        private readonly byte[] _rawBuf = new byte[128];

        private void HandleRawInput(IntPtr hRawInput)
        {
            int headerSize = Marshal.SizeOf(typeof(RAWINPUTHEADER));
            uint size = 0;
            GetRawInputData(hRawInput, RID_INPUT, null, ref size, (uint)headerSize);
            if (size == 0 || size > _rawBuf.Length) return;
            uint got = GetRawInputData(hRawInput, RID_INPUT, _rawBuf, ref size, (uint)headerSize);
            if (got == unchecked((uint)-1) || got < headerSize) return;

            uint type = BitConverter.ToUInt32(_rawBuf, 0);
            int o = headerSize;
            if (type == RIM_TYPEKEYBOARD)
            {
                // RAWKEYBOARD: MakeCode(2) Flags(2) Reserved(2) VKey(2) Message(4) Extra(4)
                ushort flags = BitConverter.ToUInt16(_rawBuf, o + 2);
                int vk = BitConverter.ToUInt16(_rawBuf, o + 6);
                if (vk == 0 || vk == 0xFF) return;
                // split generic modifiers into left/right like the original art expects
                bool e0 = (flags & RI_KEY_E0) != 0;
                if (vk == 0x10) vk = (BitConverter.ToUInt16(_rawBuf, o) == 0x36) ? 0xA1 : 0xA0;
                else if (vk == 0x11) vk = e0 ? 0xA3 : 0xA2;
                else if (vk == 0x12) vk = e0 ? 0xA5 : 0xA4;
                bool up = (flags & RI_KEY_BREAK) != 0;
                if (up) ReleaseVk(vk);
                else if (!_downVk.ContainsKey(vk)) PressVk(vk);
                else _downAt[vk] = DateTime.UtcNow;
            }
            else if (type == RIM_TYPEMOUSE)
            {
                // RAWMOUSE: usFlags(2) pad(2) usButtonFlags(2) usButtonData(2) ...
                ushort bf = BitConverter.ToUInt16(_rawBuf, o + 4);
                if ((bf & (RI_MOUSE_LEFT_DOWN | RI_MOUSE_RIGHT_DOWN)) != 0) _mouseDown = true;
                if ((bf & (RI_MOUSE_LEFT_UP | RI_MOUSE_RIGHT_UP)) != 0) _mouseDown = false;
            }
        }

        // ================================================================ interop

        private const int WM_INPUT = 0x00FF;
        private const uint RID_INPUT = 0x10000003;
        private const uint RIM_TYPEMOUSE = 0;
        private const uint RIM_TYPEKEYBOARD = 1;
        private const uint RIDEV_REMOVE = 0x00000001;
        private const uint RIDEV_INPUTSINK = 0x00000100;
        private const ushort RI_KEY_BREAK = 0x01;
        private const ushort RI_KEY_E0 = 0x02;
        private const ushort RI_MOUSE_LEFT_DOWN = 0x0001;
        private const ushort RI_MOUSE_LEFT_UP = 0x0002;
        private const ushort RI_MOUSE_RIGHT_DOWN = 0x0004;
        private const ushort RI_MOUSE_RIGHT_UP = 0x0008;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTDEVICE
        {
            public ushort usUsagePage;
            public ushort usUsage;
            public uint dwFlags;
            public IntPtr hwndTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTHEADER
        {
            public uint dwType;
            public uint dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices([In] RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, [Out] byte[] pData, ref uint pcbSize, uint cbSizeHeader);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    }
}
