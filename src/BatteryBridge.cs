using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace CyberBarn
{
    /// <summary>
    /// Host side of the bundled battery engine (engine/server.py, protocol schema 2).
    ///
    /// * The engine is a private child process talking JSON lines over stdin/stdout.
    /// * Whole-vendor "family" probing is on by default; what the engine learns about
    ///   each receiver (its read memory) is persisted to family-memory.json and handed
    ///   back on the next start, so recognised devices come back instantly.
    /// * Windows Bluetooth batteries are read natively through SetupAPI
    ///   (NativeBatteryScanner); the engine's PowerShell Bluetooth reader is opt-in.
    /// * The engine is restarted automatically (with back-off) if it ever exits.
    /// </summary>
    public class BatteryBridge
    {
        private class CachedReading
        {
            public DeviceBattery Device;
            public DateTime UpdatedUtc;
        }

        private static readonly TimeSpan StaleRetention = TimeSpan.FromMinutes(30);
        private const int MaxLogBytes = 512 * 1024;

        private readonly string _baseDir;
        private readonly string _logPath;
        private readonly string _familyMemoryPath;
        private readonly object _lock = new object();
        private readonly object _ioLock = new object();
        private readonly JavaScriptSerializer _ser;

        private Process _proc;
        private StreamWriter _stdin;
        private int _generation = 0;
        private List<DeviceBattery> _engineDevices = new List<DeviceBattery>();
        private List<DeviceBattery> _nativeBtDevices = new List<DeviceBattery>();
        private List<UnadaptedDevice> _unadapted = new List<UnadaptedDevice>();
        private readonly Dictionary<string, CachedReading> _cache = new Dictionary<string, CachedReading>(StringComparer.OrdinalIgnoreCase);
        private BatterySnapshot _latest;
        private int _reqId = 10;
        private volatile bool _running = true;
        private volatile bool _engineAlive = false;
        private string _engineStatus = "引擎启动中…";
        private string _lastFamilyMemoryJson = null;
        private int _restartCount = 0;
        private DateTime _lastStartUtc = DateTime.MinValue;
        private readonly AutoResetEvent _pollNow = new AutoResetEvent(false);

        public bool EngineBluetooth { get; set; }
        public bool ProbeFamilies { get; set; }
        public int PollSeconds { get; set; }

        public event Action<BatterySnapshot> OnSnapshotUpdated;

        public BatteryBridge(string baseDir)
        {
            _baseDir = baseDir;
            _logPath = Path.Combine(baseDir, "battery-debug.log");
            _familyMemoryPath = Path.Combine(baseDir, "family-memory.json");
            _ser = new JavaScriptSerializer();
            _ser.MaxJsonLength = 16 * 1024 * 1024;
            _latest = new BatterySnapshot();
            ProbeFamilies = true;
            EngineBluetooth = false;
            PollSeconds = 20;
        }

        public BatterySnapshot GetLatest()
        {
            lock (_lock) { return _latest; }
        }

        public string GetDiagnosticLog()
        {
            try
            {
                if (File.Exists(_logPath)) return File.ReadAllText(_logPath, Encoding.UTF8);
            }
            catch { }
            return "暂无诊断日志。";
        }

        public string LogPath { get { return _logPath; } }

        private void Log(string msg)
        {
            try
            {
                lock (_ioLock)
                {
                    FileInfo fi = new FileInfo(_logPath);
                    if (fi.Exists && fi.Length > MaxLogBytes)
                    {
                        string old = _logPath + ".1";
                        try { if (File.Exists(old)) File.Delete(old); File.Move(_logPath, old); } catch { }
                    }
                    string line = string.Format("[{0:MM-dd HH:mm:ss}] {1}{2}", DateTime.Now, msg, Environment.NewLine);
                    File.AppendAllText(_logPath, line, Encoding.UTF8);
                }
            }
            catch { }
        }

        // ================================================================ lifecycle

        public void Start()
        {
            try { File.WriteAllText(_logPath, "", Encoding.UTF8); } catch { }
            Log("CyberBarn battery bridge start. probeFamilies=" + ProbeFamilies + " engineBluetooth=" + EngineBluetooth);

            Thread nativeThread = new Thread(NativeBtLoop);
            nativeThread.IsBackground = true;
            nativeThread.Name = "native-bt";
            nativeThread.Start();

            Thread supervisor = new Thread(SupervisorLoop);
            supervisor.IsBackground = true;
            supervisor.Name = "engine-supervisor";
            supervisor.Start();
        }

        /// <summary>Restart the engine so changed engine options take effect.</summary>
        public void Restart()
        {
            Log("Engine restart requested by settings change.");
            _restartCount = 0;
            ThreadPool.QueueUserWorkItem(delegate(object st) { KillEngine(); });
        }

        public void Shutdown()
        {
            _running = false;
            SaveFamilyMemoryNow();
            SendLine("{\"command\":\"exit\"}");
            try
            {
                if (_proc != null && !_proc.HasExited)
                {
                    if (!_proc.WaitForExit(800)) _proc.Kill();
                }
            }
            catch { }
            _pollNow.Set();
        }

        private void KillEngine()
        {
            Process p = _proc;
            if (p == null) return;
            try
            {
                SendLine("{\"command\":\"exit\"}");
                if (!p.WaitForExit(800)) p.Kill();
            }
            catch { }
        }

        private void SupervisorLoop()
        {
            while (_running)
            {
                bool started = StartEngineOnce();
                if (!started)
                {
                    SetStatus(false, "未找到电量引擎（engine/runtime），仅使用系统蓝牙电量");
                    return;
                }

                // Poll until the process exits
                Thread readerThread = new Thread(ReadLoop);
                readerThread.IsBackground = true;
                readerThread.Name = "engine-reader";
                readerThread.Start();
                PollLoop();
                if (!_running) return;

                // Engine died: back off and restart (fast first, slower later)
                _restartCount++;
                int wait = Math.Min(60, 2 * _restartCount * _restartCount);
                if ((DateTime.UtcNow - _lastStartUtc) > TimeSpan.FromMinutes(10)) { _restartCount = 1; wait = 2; }
                SetStatus(false, string.Format("引擎已退出，{0} 秒后自动重启…", wait));
                Log(string.Format("Engine exited; restart #{0} in {1}s", _restartCount, wait));
                for (int s = 0; s < wait && _running; s++) Thread.Sleep(1000);
            }
        }

        private bool StartEngineOnce()
        {
            string engineDir = Path.Combine(_baseDir, "engine");
            string serverPy = Path.Combine(engineDir, "server.py");
            string pyExe = Path.Combine(engineDir, "runtime", "python.exe");
            if (!File.Exists(pyExe)) pyExe = Path.Combine(engineDir, "runtime", "pythonw.exe");

            if (!File.Exists(serverPy) || !File.Exists(pyExe))
            {
                Log("Engine not found: " + pyExe + " / " + serverPy);
                return false;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = pyExe;
                psi.Arguments = string.Format("-I -B -u \"{0}\" --probe-families {1}", serverPy, ProbeFamilies ? "on" : "off");
                psi.WorkingDirectory = engineDir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.RedirectStandardInput = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                psi.EnvironmentVariables["CYBERBARN_ENGINE_BT"] = EngineBluetooth ? "1" : "0";
                psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

                Log("Starting engine: " + psi.FileName + " " + psi.Arguments);
                Process p = Process.Start(psi);
                if (p == null)
                {
                    Log("Process.Start returned null");
                    return false;
                }
                _lastStartUtc = DateTime.UtcNow;
                Interlocked.Increment(ref _generation);

                p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs ev)
                {
                    if (!string.IsNullOrEmpty(ev.Data)) Log("ENGINE STDERR: " + ev.Data);
                };
                p.BeginErrorReadLine();

                lock (_ioLock)
                {
                    _proc = p;
                    _stdin = new StreamWriter(p.StandardInput.BaseStream, new UTF8Encoding(false));
                    _stdin.AutoFlush = true;
                }
                SetStatus(true, "引擎运行中");
                return true;
            }
            catch (Exception ex)
            {
                Log("Engine start exception: " + ex.Message);
                return false;
            }
        }

        private void PollLoop()
        {
            Process p = _proc;
            int gen = _generation;

            SendLine(string.Format("{{\"command\":\"ready\",\"requestId\":{0},\"generation\":{1}}}", NextId(), gen));
            RestoreFamilyMemory(gen);
            Thread.Sleep(300);

            bool firstPoll = true;
            while (_running && p != null && !p.HasExited)
            {
                int id = NextId();
                SendLine(string.Format("{{\"command\":\"poll\",\"requestId\":{0},\"generation\":{1},\"force\":{2},\"parkEmptyReaders\":{2}}}",
                    id, gen, firstPoll ? "true" : "false"));
                firstPoll = false;

                int waitSec = Math.Max(10, Math.Min(120, PollSeconds));
                for (int s = 0; s < waitSec * 4 && _running && !p.HasExited; s++)
                {
                    if (_pollNow.WaitOne(250)) break;
                }
            }
            _engineAlive = false;
        }

        private int NextId()
        {
            return Interlocked.Increment(ref _reqId);
        }

        public void ForcePoll()
        {
            ThreadPool.QueueUserWorkItem(delegate(object st) { RunNativeBtOnce(); });
            Process p = _proc;
            if (p == null || p.HasExited) return;
            SendLine(string.Format("{{\"command\":\"poll\",\"requestId\":{0},\"generation\":{1},\"force\":true,\"parkEmptyReaders\":true}}",
                NextId(), _generation));
        }

        private void SendLine(string json)
        {
            try
            {
                lock (_ioLock)
                {
                    if (_stdin != null && _proc != null && !_proc.HasExited)
                    {
                        _stdin.WriteLine(json);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("SendLine failed: " + ex.Message);
            }
        }

        private void SetStatus(bool alive, string text)
        {
            _engineAlive = alive;
            _engineStatus = text;
            PublishMerged();
        }

        // ================================================================ family memory

        private void RestoreFamilyMemory(int gen)
        {
            try
            {
                if (!File.Exists(_familyMemoryPath)) return;
                string json = File.ReadAllText(_familyMemoryPath, Encoding.UTF8).Trim();
                if (json.Length < 2 || json[0] != '{') return;
                // validate it parses before handing it over
                object parsed = _ser.DeserializeObject(json);
                if (!(parsed is Dictionary<string, object>)) return;
                _lastFamilyMemoryJson = json;
                SendLine(string.Format("{{\"command\":\"family_memory\",\"op\":\"set\",\"requestId\":{0},\"generation\":{1},\"familyMemory\":{2}}}",
                    NextId(), gen, json));
                Log("Restored family memory (" + json.Length + " bytes)");
            }
            catch (Exception ex)
            {
                Log("Family memory restore skipped: " + ex.Message);
            }
        }

        private void MaybeSaveFamilyMemory(Dictionary<string, object> snapshotObj)
        {
            object fm;
            if (!snapshotObj.TryGetValue("familyMemory", out fm) || fm == null) return;
            Dictionary<string, object> dict = fm as Dictionary<string, object>;
            if (dict == null) return;
            try
            {
                string json = _ser.Serialize(dict);
                if (json == _lastFamilyMemoryJson) return;
                if (dict.Count == 0 && !string.IsNullOrEmpty(_lastFamilyMemoryJson) && _lastFamilyMemoryJson.Length > 2)
                    return; // never wipe learned memory with an empty snapshot from a fresh engine
                _lastFamilyMemoryJson = json;
                string tmp = _familyMemoryPath + ".tmp";
                File.WriteAllText(tmp, json, Encoding.UTF8);
                if (File.Exists(_familyMemoryPath)) File.Replace(tmp, _familyMemoryPath, null);
                else File.Move(tmp, _familyMemoryPath);
            }
            catch (Exception ex)
            {
                Log("Family memory save failed: " + ex.Message);
            }
        }

        private void SaveFamilyMemoryNow()
        {
            // The engine attaches familyMemory to every complete poll, which we already persist.
        }

        // ================================================================ native Bluetooth

        private void NativeBtLoop()
        {
            while (_running)
            {
                RunNativeBtOnce();
                for (int s = 0; s < 30 && _running; s++) Thread.Sleep(1000);
            }
        }

        private void RunNativeBtOnce()
        {
            try
            {
                string diag;
                List<DeviceBattery> btDevs = NativeBatteryScanner.ScanBluetoothPnP(out diag);
                for (int i = 0; i < btDevs.Count; i++)
                {
                    if (string.IsNullOrEmpty(btDevs[i].Provider)) btDevs[i].Provider = "windows-bluetooth";
                }
                Log("NATIVE-BT (" + btDevs.Count + " devs): " + diag);
                lock (_lock)
                {
                    _nativeBtDevices = btDevs;
                }
                PublishMerged();
            }
            catch (Exception ex)
            {
                Log("NATIVE-BT error: " + ex.Message);
            }
        }

        // ================================================================ engine output

        private void ReadLoop()
        {
            Process p = _proc;
            try
            {
                string line;
                while (_running && p != null && (line = p.StandardOutput.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (line.Length == 0 || line[0] != '{') continue;
                    try
                    {
                        Dictionary<string, object> obj = _ser.DeserializeObject(line) as Dictionary<string, object>;
                        if (obj == null) continue;

                        if (obj.ContainsKey("reply"))
                        {
                            Log("ENGINE-REPLY: " + GetStr(obj, "reply", "") + " ok=" + GetBool(obj, "ok", false) + " " + GetStr(obj, "error", ""));
                            continue;
                        }
                        if (!obj.ContainsKey("devices")) continue;

                        object[] devArr = obj["devices"] as object[];
                        if (devArr == null) continue;
                        bool complete = GetBool(obj, "complete", true);

                        List<DeviceBattery> parsed = new List<DeviceBattery>();
                        StringBuilder summary = new StringBuilder();
                        for (int i = 0; i < devArr.Length; i++)
                        {
                            Dictionary<string, object> d = devArr[i] as Dictionary<string, object>;
                            if (d == null) continue;
                            DeviceBattery item = ParseEngineDevice(d, i);
                            parsed.Add(item);

                            if (summary.Length > 0) summary.Append(" | ");
                            summary.AppendFormat("{0}({1}, {2}%, {3}, {4}{5})",
                                item.Name, item.Kind,
                                item.Percent.HasValue ? item.Percent.Value.ToString() : "null",
                                item.Provider, item.Transport, item.Stale ? ", cached" : "");
                        }

                        if (complete)
                        {
                            Log(string.Format("ENGINE-POLL#{0} ({1} devs): {2}",
                                GetNullableInt(obj, "requestId") ?? 0, parsed.Count, summary.Length > 0 ? summary.ToString() : "none"));
                            LogHealth(obj);
                            ParseUnadapted(obj);
                            MaybeSaveFamilyMemory(obj);
                        }

                        lock (_lock)
                        {
                            // A partial (progress) snapshot never clears devices we already know.
                            if (!complete && parsed.Count == 0 && _engineDevices.Count > 0) continue;
                            if (!complete && parsed.Count < _engineDevices.Count)
                            {
                                // progress frames only carry readers finished so far: merge instead of replace
                                Dictionary<string, DeviceBattery> byId = new Dictionary<string, DeviceBattery>(StringComparer.OrdinalIgnoreCase);
                                for (int i = 0; i < _engineDevices.Count; i++) byId[_engineDevices[i].Id ?? ("#" + i)] = _engineDevices[i];
                                for (int i = 0; i < parsed.Count; i++) byId[parsed[i].Id ?? ("p" + i)] = parsed[i];
                                parsed = new List<DeviceBattery>(byId.Values);
                            }
                            _engineDevices = parsed;
                        }
                        _engineAlive = true;
                        _engineStatus = "引擎运行中";
                        PublishMerged();
                    }
                    catch (Exception ex)
                    {
                        Log("Parse error: " + ex.Message);
                    }
                }
                if (p != null && p.HasExited) Log("Engine exited with code " + p.ExitCode);
            }
            catch (Exception ex)
            {
                Log("ReadLoop error: " + ex.Message);
            }
        }

        private DeviceBattery ParseEngineDevice(Dictionary<string, object> d, int index)
        {
            DeviceBattery item = new DeviceBattery();
            item.Id = GetStr(d, "id", "dev-" + index);
            item.Name = GetStr(d, "name", "无线外设");
            string rawKind = GetStr(d, "kind", "device").ToLowerInvariant();
            item.Provider = GetStr(d, "provider", "").ToLowerInvariant();
            item.Kind = NormalizeKind(rawKind, item.Name, item.Provider);
            item.Percent = GetNullableInt(d, "percent");
            if (item.Percent.HasValue && (item.Percent.Value < 0 || item.Percent.Value > 100)) item.Percent = null;
            item.Charging = GetNullableBool(d, "charging");

            string conn = GetStr(d, "connectionState", "");
            bool online = GetBool(d, "online", false);
            item.Online = online || conn == "connected";

            string mstate = GetStr(d, "measurementState", "");
            item.Stale = (mstate == "cached");
            item.ConfirmedAtUtc = GetStr(d, "confirmedAtUtc", null);
            item.Transport = GetStr(d, "transport", "USB / 2.4G");
            string vl = GetStr(d, "verificationLevel", "");
            string vlab = GetStr(d, "verificationLabel", "");
            item.Verification = string.IsNullOrEmpty(vl) ? vlab : (vl + (string.IsNullOrEmpty(vlab) ? "" : " · " + vlab));
            return item;
        }

        private void ParseUnadapted(Dictionary<string, object> obj)
        {
            object unadaptedObj;
            List<UnadaptedDevice> list = new List<UnadaptedDevice>();
            if (obj.TryGetValue("unadapted", out unadaptedObj))
            {
                object[] arr = unadaptedObj as object[];
                if (arr != null)
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < arr.Length; i++)
                    {
                        Dictionary<string, object> u = arr[i] as Dictionary<string, object>;
                        if (u == null) continue;
                        UnadaptedDevice ud = new UnadaptedDevice();
                        ud.VendorId = GetNullableInt(u, "vendorId") ?? 0;
                        ud.ProductId = GetNullableInt(u, "productId") ?? 0;
                        ud.Product = GetStr(u, "product", "");
                        list.Add(ud);
                        if (sb.Length > 0) sb.Append(" | ");
                        sb.AppendFormat("VID={0:X4} PID={1:X4} \"{2}\"", ud.VendorId, ud.ProductId, ud.Product);
                    }
                    if (sb.Length > 0) Log("UNADAPTED: " + sb.ToString());
                }
            }
            lock (_lock) { _unadapted = list; }
        }

        private void LogHealth(Dictionary<string, object> obj)
        {
            object healthObj;
            if (!obj.TryGetValue("health", out healthObj)) return;
            object[] harr = healthObj as object[];
            if (harr == null || harr.Length == 0) return;
            StringBuilder hsb = new StringBuilder();
            for (int i = 0; i < harr.Length; i++)
            {
                Dictionary<string, object> h = harr[i] as Dictionary<string, object>;
                if (h == null) continue;
                string state = GetStr(h, "state", "");
                string err = GetStr(h, "errorCode", "");
                if ((state == "no_devices" || state == "ok") && string.IsNullOrEmpty(err)) continue;
                if (hsb.Length > 0) hsb.Append(" | ");
                hsb.AppendFormat("{0}({1}/{2}{3})", GetStr(h, "provider", ""), state, GetStr(h, "reason", ""),
                    string.IsNullOrEmpty(err) ? "" : ":" + err);
            }
            if (hsb.Length > 0) Log("ENGINE-HEALTH: " + hsb.ToString());
        }

        // ================================================================ merge

        private static DeviceBattery CloneDevice(DeviceBattery src)
        {
            DeviceBattery c = new DeviceBattery();
            c.Id = src.Id;
            c.Name = src.Name;
            c.Kind = src.Kind;
            c.Percent = src.Percent;
            c.Charging = src.Charging;
            c.Online = src.Online;
            c.Transport = src.Transport;
            c.Provider = src.Provider;
            c.Stale = src.Stale;
            c.ConfirmedAtUtc = src.ConfirmedAtUtc;
            c.Verification = src.Verification;
            return c;
        }

        private static bool IsSpecificKind(string kind)
        {
            return kind == "keyboard" || kind == "mouse" || kind == "headset" || kind == "gamepad";
        }

        private void PublishMerged()
        {
            BatterySnapshot snap = new BatterySnapshot();
            DateTime nowUtc = DateTime.UtcNow;
            snap.CheckedAtUtc = nowUtc.ToString("o");
            snap.EngineRunning = _engineAlive;
            snap.EngineStatus = _engineStatus;

            List<DeviceBattery> merged = new List<DeviceBattery>();
            Dictionary<string, DeviceBattery> byNameKey = new Dictionary<string, DeviceBattery>(StringComparer.OrdinalIgnoreCase);

            lock (_lock)
            {
                // 1. engine devices (USB / 2.4G receivers, vendor protocols, families)
                for (int i = 0; i < _engineDevices.Count; i++)
                {
                    DeviceBattery d = CloneDevice(_engineDevices[i]);
                    string nk = NormalizeNameKey(d.Name);
                    string cacheKey = !string.IsNullOrEmpty(d.Id) ? d.Id : nk;

                    if (d.Percent.HasValue && !d.Stale)
                    {
                        CachedReading cr = new CachedReading();
                        cr.Device = CloneDevice(d);
                        cr.UpdatedUtc = nowUtc;
                        _cache[cacheKey] = cr;
                    }
                    else if (!d.Percent.HasValue)
                    {
                        // sleeping 2.4G devices answer null: show the last reading (≤30 min) greyed out
                        CachedReading old;
                        if (_cache.TryGetValue(cacheKey, out old) && (nowUtc - old.UpdatedUtc) <= StaleRetention)
                        {
                            d.Percent = old.Device.Percent;
                            d.Online = false;
                            d.Stale = true;
                            if (!IsSpecificKind(d.Kind) && IsSpecificKind(old.Device.Kind)) d.Kind = old.Device.Kind;
                        }
                    }

                    merged.Add(d);
                    if (!string.IsNullOrEmpty(nk) && !byNameKey.ContainsKey(nk)) byNameKey[nk] = d;
                }

                // 2. native Windows Bluetooth devices (never overwrite a valid engine reading)
                for (int i = 0; i < _nativeBtDevices.Count; i++)
                {
                    DeviceBattery bt = CloneDevice(_nativeBtDevices[i]);
                    string nk = NormalizeNameKey(bt.Name);
                    DeviceBattery existing;
                    if (!string.IsNullOrEmpty(nk) && byNameKey.TryGetValue(nk, out existing))
                    {
                        if ((!existing.Percent.HasValue || existing.Stale) && bt.Percent.HasValue)
                        {
                            existing.Percent = bt.Percent;
                            existing.Online = bt.Online;
                            existing.Stale = false;
                            existing.Transport = bt.Transport;
                        }
                        if (!IsSpecificKind(existing.Kind) && IsSpecificKind(bt.Kind)) existing.Kind = bt.Kind;
                    }
                    else
                    {
                        merged.Add(bt);
                        if (!string.IsNullOrEmpty(nk)) byNameKey[nk] = bt;
                    }

                    if (bt.Percent.HasValue && !string.IsNullOrEmpty(bt.Id))
                    {
                        CachedReading cr = new CachedReading();
                        cr.Device = CloneDevice(bt);
                        cr.UpdatedUtc = nowUtc;
                        _cache[bt.Id] = cr;
                    }
                }

                // 3. bring back 2.4G devices that dropped out of this poll while asleep (≤30 min, greyed)
                HashSet<string> presentIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < merged.Count; i++)
                {
                    if (!string.IsNullOrEmpty(merged[i].Id)) presentIds.Add(merged[i].Id);
                }

                List<string> expiredKeys = new List<string>();
                foreach (KeyValuePair<string, CachedReading> kv in _cache)
                {
                    if ((nowUtc - kv.Value.UpdatedUtc) > StaleRetention)
                    {
                        expiredKeys.Add(kv.Key);
                        continue;
                    }
                    DeviceBattery cachedDev = kv.Value.Device;
                    if (cachedDev == null || !cachedDev.Percent.HasValue) continue;
                    if (presentIds.Contains(kv.Key)) continue;
                    if (string.Equals(cachedDev.Transport, "Bluetooth", StringComparison.OrdinalIgnoreCase)) continue;

                    string nk = NormalizeNameKey(cachedDev.Name);
                    if (!string.IsNullOrEmpty(nk) && byNameKey.ContainsKey(nk)) continue;

                    DeviceBattery stale = CloneDevice(cachedDev);
                    stale.Online = false;
                    stale.Charging = false;
                    stale.Stale = true;
                    merged.Add(stale);
                    if (!string.IsNullOrEmpty(nk)) byNameKey[nk] = stale;
                }
                for (int i = 0; i < expiredKeys.Count; i++) _cache.Remove(expiredKeys[i]);

                snap.Devices = merged;
                snap.Unadapted = new List<UnadaptedDevice>(_unadapted);
                _latest = snap;
            }

            Action<BatterySnapshot> handler = OnSnapshotUpdated;
            if (handler != null)
            {
                try { handler(snap); } catch { }
            }
        }

        private static string NormalizeNameKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        private static string NormalizeKind(string rawKind, string name, string provider)
        {
            if (rawKind == "mouse" || rawKind == "keyboard" || rawKind == "headset" || rawKind == "gamepad")
                return rawKind;

            string n = (name ?? "").ToLowerInvariant();
            string p = (provider ?? "").ToLowerInvariant();

            if (p.Contains("keyboard") || p == "keychron" || p == "lofree" || p == "cherry")
                return "keyboard";
            if (p.Contains("headset") || p == "audeze" || p == "jbl" || p == "hyperx" || p == "moondrop" ||
                p == "zhuaudio" || p == "barracuda" || p == "astro" || p == "sony_inzone")
                return "headset";

            if (NativeBatteryScanner.IsMouseName(n)) return "mouse";
            if (NativeBatteryScanner.IsKeyboardName(n)) return "keyboard";
            if (NativeBatteryScanner.IsHeadsetName(n)) return "headset";

            return rawKind;
        }

        // ================================================================ json helpers

        private static string GetStr(Dictionary<string, object> d, string k, string def)
        {
            object v;
            if (d.TryGetValue(k, out v) && v != null) return v.ToString();
            return def;
        }

        private static int? GetNullableInt(Dictionary<string, object> d, string k)
        {
            object v;
            if (d.TryGetValue(k, out v) && v != null && !(v is bool))
            {
                try { return Convert.ToInt32(v); } catch { }
            }
            return null;
        }

        private static bool? GetNullableBool(Dictionary<string, object> d, string k)
        {
            object v;
            if (d.TryGetValue(k, out v) && v != null)
            {
                if (v is bool) return (bool)v;
                try { return Convert.ToBoolean(v); } catch { }
            }
            return null;
        }

        private static bool GetBool(Dictionary<string, object> d, string k, bool def)
        {
            bool? b = GetNullableBool(d, k);
            return b.HasValue ? b.Value : def;
        }
    }
}
