using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;

namespace CyberBarn
{
    public class SoundThemeInfo
    {
        public string Id;
        public string Label;
        public string Icon;
        public string Desc;

        public SoundThemeInfo(string id, string label, string icon, string desc)
        {
            Id = id; Label = label; Icon = icon; Desc = desc;
        }
    }

    // Fast allocation-free RBJ Biquad filter (LowPass / HighPass / BandPass)
    internal struct Biquad
    {
        private double _b0, _b1, _b2, _a1, _a2;
        private double _x1, _x2, _y1, _y2;

        public void SetLowPass(double sr, double freq, double q)
        {
            if (freq < 20) freq = 20;
            if (freq > sr * 0.45) freq = sr * 0.45;
            double w0 = 6.28318530718 * freq / sr;
            double cosw = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2.0 * q);
            double a0 = 1.0 + alpha;
            _b0 = ((1.0 - cosw) * 0.5) / a0;
            _b1 = (1.0 - cosw) / a0;
            _b2 = _b0;
            _a1 = (-2.0 * cosw) / a0;
            _a2 = (1.0 - alpha) / a0;
        }

        public void SetHighPass(double sr, double freq, double q)
        {
            if (freq < 20) freq = 20;
            if (freq > sr * 0.45) freq = sr * 0.45;
            double w0 = 6.28318530718 * freq / sr;
            double cosw = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2.0 * q);
            double a0 = 1.0 + alpha;
            _b0 = ((1.0 + cosw) * 0.5) / a0;
            _b1 = -(1.0 + cosw) / a0;
            _b2 = _b0;
            _a1 = (-2.0 * cosw) / a0;
            _a2 = (1.0 - alpha) / a0;
        }

        public void SetBandPass(double sr, double freq, double q)
        {
            if (freq < 30) freq = 30;
            if (freq > sr * 0.45) freq = sr * 0.45;
            double w0 = 6.28318530718 * freq / sr;
            double cosw = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2.0 * q);
            double a0 = 1.0 + alpha;
            _b0 = alpha / a0;
            _b1 = 0.0;
            _b2 = -alpha / a0;
            _a1 = (-2.0 * cosw) / a0;
            _a2 = (1.0 - alpha) / a0;
        }

        public double Process(double x)
        {
            double y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
            _x2 = _x1; _x1 = x;
            _y2 = _y1; _y1 = y;
            return y;
        }
    }

    // Independent stereo Paul Kellet pink noise generator
    internal struct PinkGen
    {
        private double _b0, _b1, _b2, _b3, _b4, _b5, _b6;

        public double Next(double white)
        {
            _b0 = 0.99886 * _b0 + white * 0.0555179;
            _b1 = 0.99332 * _b1 + white * 0.0750759;
            _b2 = 0.96900 * _b2 + white * 0.1538520;
            _b3 = 0.86650 * _b3 + white * 0.3104856;
            _b4 = 0.55000 * _b4 + white * 0.5329522;
            _b5 = -0.7616 * _b5 - white * 0.0168980;
            double p = (_b0 + _b1 + _b2 + _b3 + _b4 + _b5 + _b6 + white * 0.5362) * 0.055;
            _b6 = white * 0.115926;
            return p;
        }
    }

    // Short physical micro-droplet / granular voice (3ms - 25ms)
    internal struct MicroVoice
    {
        public bool Active;
        public int Kind; // 0=tin-drop, 1=leaf-pat, 2=window-tap, 3=water-bubble, 4=crackle, 5=bird/cup
        public double Env;
        public double Decay;
        public double Pan;
        public double Freq;
        public double FreqSlide;
        public double Phase;
        public double Phase2;
        public double NoiseMix;
        public Biquad Filter;
    }

    public class SoundscapeEngine
    {
        public static readonly SoundThemeInfo[] Themes = new SoundThemeInfo[]
        {
            new SoundThemeInfo("rain-tin", "雨夜打铁皮棚", "🌧️", "4层立体声雨幕 + 高频细密雨点 + 铁皮棚清脆击打"),
            new SoundThemeInfo("rain-leaves", "雨夜落芭蕉叶", "🌿", "层次感雨幕 + 叶片扑簌拍打 + 偶发远方低沉闷雷"),
            new SoundThemeInfo("beach-sand", "海边踩沙漫步", "🏖️", "非对称海浪拍岸退潮 + 细沙颗粒脚步 + 驻足听海"),
            new SoundThemeInfo("snow-walk", "雪夜踏雪独行", "❄️", "凛冽微风 + 颗粒合成咯吱压雪脚步 + 停顿留白"),
            new SoundThemeInfo("rain-window", "雨打玻璃窗", "🪟", "室内隔窗沉稳雨幕 + 窗面细碎雨滴敲击"),
            new SoundThemeInfo("fireplace", "深夜壁炉木柴", "🔥", "温暖棕噪底噪 + 木炭噼啪爆裂 + 偶尔木块塌落"),
            new SoundThemeInfo("night-train", "深夜绿皮火车", "🚆", "低沉车厢风噪 + 铁轨双节拍哐当声 + 缓慢变速"),
            new SoundThemeInfo("cafe-afternoon", "午后老咖啡馆", "☕", "温暖模糊人声氛围 + 瓷杯轻碰 + 远处蒸汽短鸣"),
            new SoundThemeInfo("forest-stream", "林间溪流与风", "🌲", "潺潺溪水 + 树梢阵风 + 远山稀疏鸟鸣"),
            new SoundThemeInfo("deep-brown", "深空专注棕噪", "🌌", "纯净立体声呼吸棕噪，深度编码防打扰")
        };

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEFORMATEX
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEHDR
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        private const uint WHDR_DONE = 0x00000001;

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr hWaveOut, int uDeviceID, ref WAVEFORMATEX lpFormat, IntPtr dwCallback, IntPtr dwInstance, uint fdwOpen);
        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr hWaveOut, IntPtr lpWaveOutHdr, int uSize);
        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr hWaveOut, IntPtr lpWaveOutHdr, int uSize);
        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr hWaveOut, IntPtr lpWaveOutHdr, int uSize);
        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr hWaveOut);
        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr hWaveOut);

        private readonly string _baseDir;
        private volatile bool _playing;
        private volatile string _theme = "rain-tin";
        private volatile string _playMode = "list";
        private double _volume = 0.35;
        private int _chapterMinutes = 7;
        private Thread _audioThread;
        private SoundPlayer _wavPlayer;
        private readonly List<string> _shuffleBag = new List<string>();
        private readonly Random _rng = new Random();

        public event Action<string> OnThemeChanged;

        public SoundscapeEngine(string baseDir)
        {
            _baseDir = baseDir;
        }

        public bool IsPlaying { get { return _playing; } }
        public string CurrentTheme { get { return _theme; } }
        public string PlayMode { get { return _playMode; } set { _playMode = value ?? "list"; } }
        public double Volume { get { return _volume; } set { _volume = Math.Max(0.0, Math.Min(1.0, value)); } }
        public int ChapterMinutes { get { return _chapterMinutes; } set { _chapterMinutes = Math.Max(5, Math.Min(10, value)); } }

        public void Start(string themeId)
        {
            if (!string.IsNullOrEmpty(themeId)) _theme = themeId;
            Stop();

            string wavPath = Path.Combine(_baseDir, "sounds", _theme + ".wav");
            if (File.Exists(wavPath))
            {
                try
                {
                    _wavPlayer = new SoundPlayer(wavPath);
                    _wavPlayer.PlayLooping();
                    _playing = true;
                    FireThemeChanged(_theme);
                    return;
                }
                catch { }
            }

            _playing = true;
            _audioThread = new Thread(AudioLoop);
            _audioThread.IsBackground = true;
            _audioThread.Start();
            FireThemeChanged(_theme);
        }

        public void Stop()
        {
            _playing = false;
            if (_wavPlayer != null)
            {
                try { _wavPlayer.Stop(); _wavPlayer.Dispose(); } catch { }
                _wavPlayer = null;
            }
            if (_audioThread != null && _audioThread.IsAlive)
            {
                try { _audioThread.Join(600); } catch { }
            }
            _audioThread = null;
        }

        public void NextTheme()
        {
            string next = PickNextTheme();
            _theme = next;
            FireThemeChanged(next);
        }

        private string PickNextTheme()
        {
            if (_playMode == "shuffle")
            {
                if (_shuffleBag.Count == 0)
                {
                    for (int i = 0; i < Themes.Length; i++) _shuffleBag.Add(Themes[i].Id);
                    for (int i = _shuffleBag.Count - 1; i > 0; i--)
                    {
                        int j = _rng.Next(i + 1);
                        string tmp = _shuffleBag[i]; _shuffleBag[i] = _shuffleBag[j]; _shuffleBag[j] = tmp;
                    }
                    if (_shuffleBag.Count > 1 && _shuffleBag[0] == _theme)
                    {
                        string first = _shuffleBag[0];
                        _shuffleBag.RemoveAt(0);
                        _shuffleBag.Add(first);
                    }
                }
                string pick = _shuffleBag[0];
                _shuffleBag.RemoveAt(0);
                return pick;
            }
            int idx = 0;
            for (int i = 0; i < Themes.Length; i++)
            {
                if (Themes[i].Id == _theme) { idx = i; break; }
            }
            return Themes[(idx + 1) % Themes.Length].Id;
        }

        private void FireThemeChanged(string t)
        {
            Action<string> h = OnThemeChanged;
            if (h != null) h(t);
        }

        private void AudioLoop()
        {
            const int sampleRate = 44100;
            const int channels = 2;
            const int framesPerBuf = 8820; // 0.2s per chunk
            const int bufBytes = framesPerBuf * channels * 2;
            const int numBufs = 3;

            WAVEFORMATEX fmt = new WAVEFORMATEX();
            fmt.wFormatTag = 1;
            fmt.nChannels = channels;
            fmt.nSamplesPerSec = sampleRate;
            fmt.wBitsPerSample = 16;
            fmt.nBlockAlign = (ushort)(channels * 2);
            fmt.nAvgBytesPerSec = (uint)(sampleRate * fmt.nBlockAlign);
            fmt.cbSize = 0;

            IntPtr hWaveOut;
            if (waveOutOpen(out hWaveOut, -1, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0)
            {
                _playing = false;
                return;
            }

            IntPtr[] hdrPtrs = new IntPtr[numBufs];
            IntPtr[] dataPtrs = new IntPtr[numBufs];
            short[] pcm = new short[framesPerBuf * channels];
            int hdrSize = Marshal.SizeOf(typeof(WAVEHDR));

            for (int i = 0; i < numBufs; i++)
            {
                dataPtrs[i] = Marshal.AllocHGlobal(bufBytes);
                WAVEHDR hdr = new WAVEHDR();
                hdr.lpData = dataPtrs[i];
                hdr.dwBufferLength = (uint)bufBytes;
                hdrPtrs[i] = Marshal.AllocHGlobal(hdrSize);
                Marshal.StructureToPtr(hdr, hdrPtrs[i], false);
                waveOutPrepareHeader(hWaveOut, hdrPtrs[i], hdrSize);
            }

            SynthState st = new SynthState(sampleRate);

            for (int b = 0; b < numBufs && _playing; b++)
            {
                st.FillChunk(pcm, framesPerBuf, _theme, _volume);
                Marshal.Copy(pcm, 0, dataPtrs[b], pcm.Length);
                waveOutWrite(hWaveOut, hdrPtrs[b], hdrSize);
            }

            int nextBuf = 0;
            while (_playing)
            {
                WAVEHDR cur = (WAVEHDR)Marshal.PtrToStructure(hdrPtrs[nextBuf], typeof(WAVEHDR));
                if ((cur.dwFlags & WHDR_DONE) == 0)
                {
                    Thread.Sleep(15);
                    continue;
                }

                long chapterLimit = (long)_chapterMinutes * 60L * sampleRate;
                if (_playMode != "single" && st.ChapterSamples >= chapterLimit)
                {
                    st.ChapterSamples = 0;
                    st.FadeGain = 0.05;
                    string nextTheme = PickNextTheme();
                    _theme = nextTheme;
                    FireThemeChanged(nextTheme);
                }

                st.FillChunk(pcm, framesPerBuf, _theme, _volume);
                Marshal.Copy(pcm, 0, dataPtrs[nextBuf], pcm.Length);
                waveOutWrite(hWaveOut, hdrPtrs[nextBuf], hdrSize);
                nextBuf = (nextBuf + 1) % numBufs;
            }

            waveOutReset(hWaveOut);
            for (int i = 0; i < numBufs; i++)
            {
                waveOutUnprepareHeader(hWaveOut, hdrPtrs[i], hdrSize);
                Marshal.FreeHGlobal(hdrPtrs[i]);
                Marshal.FreeHGlobal(dataPtrs[i]);
            }
            waveOutClose(hWaveOut);
        }

        private class SynthState
        {
            private readonly int _sr;
            private readonly double _invSr;
            private readonly Random _rnd = new Random();
            private PinkGen _pinkL, _pinkR;
            private double _brownL, _brownR;
            private Biquad _bedLpL, _bedLpR, _bedHpL, _bedHpR;
            private Biquad _boilHiL, _boilHiR, _boilMidL, _boilMidR;
            private Biquad _stepCompF, _stepGrainF;
            private Biquad _thunderLp;
            private string _lastTheme = "";

            private readonly MicroVoice[] _voices = new MicroVoice[16];
            private int _voiceCursor = 0;

            public long TotalSamples;
            public long ChapterSamples;
            public double FadeGain;

            // Granular boiling / footstep / wave state
            private double _boilGainL = 0.5, _boilGainR = 0.5;
            private int _boilHold = 0;
            private double _thunderEnv = 0.0;
            private double _steamEnv = 0.0;

            // Footstep granular envelope (snow / sand)
            private int _stepCountdown;
            private int _stepSamplesLeft = 0;
            private int _stepDuration = 10000;
            private int _stepsInBurst = 0;
            private bool _walking = true;
            private double _footPan = 0.25;

            // Ocean wave cycle
            private double _wavePhase = 0.0;
            private double _wavePeriod = 9.2;

            // Train rhythm
            private int _railCountdown = 20000;
            private int _railBeat = 0;
            private double _railEnv = 0.0;

            public SynthState(int sr)
            {
                _sr = sr;
                _invSr = 1.0 / sr;
                _stepCountdown = sr;
                _thunderLp.SetLowPass(sr, 110, 0.7);
                _stepCompF.SetBandPass(sr, 240, 1.1);
                _stepGrainF.SetBandPass(sr, 4200, 0.9);
            }

            private void SetupThemeFilters(string theme)
            {
                _lastTheme = theme;
                FadeGain = 0.05;
                for (int i = 0; i < _voices.Length; i++) _voices[i].Active = false;

                if (theme == "rain-tin")
                {
                    _bedHpL.SetHighPass(_sr, 380, 0.7);
                    _bedHpR.SetHighPass(_sr, 380, 0.7);
                    _bedLpL.SetLowPass(_sr, 4800, 0.7);
                    _bedLpR.SetLowPass(_sr, 4800, 0.7);
                    _boilHiL.SetBandPass(_sr, 5200, 1.2);
                    _boilHiR.SetBandPass(_sr, 5500, 1.2);
                    _boilMidL.SetBandPass(_sr, 1650, 1.1);
                    _boilMidR.SetBandPass(_sr, 1850, 1.1);
                }
                else if (theme == "rain-leaves")
                {
                    _bedHpL.SetHighPass(_sr, 280, 0.7);
                    _bedHpR.SetHighPass(_sr, 280, 0.7);
                    _bedLpL.SetLowPass(_sr, 3200, 0.7);
                    _bedLpR.SetLowPass(_sr, 3200, 0.7);
                    _boilHiL.SetBandPass(_sr, 3800, 1.0);
                    _boilHiR.SetBandPass(_sr, 4100, 1.0);
                    _boilMidL.SetBandPass(_sr, 1100, 1.0);
                    _boilMidR.SetBandPass(_sr, 1250, 1.0);
                }
                else if (theme == "rain-window")
                {
                    _bedHpL.SetHighPass(_sr, 120, 0.7);
                    _bedHpR.SetHighPass(_sr, 120, 0.7);
                    _bedLpL.SetLowPass(_sr, 680, 0.7);
                    _bedLpR.SetLowPass(_sr, 680, 0.7);
                    _boilHiL.SetBandPass(_sr, 1600, 1.4);
                    _boilHiR.SetBandPass(_sr, 1800, 1.4);
                    _boilMidL.SetBandPass(_sr, 480, 1.0);
                    _boilMidR.SetBandPass(_sr, 520, 1.0);
                }
                else if (theme == "beach-sand")
                {
                    _bedHpL.SetHighPass(_sr, 70, 0.7);
                    _bedHpR.SetHighPass(_sr, 70, 0.7);
                    _bedLpL.SetLowPass(_sr, 900, 0.7);
                    _bedLpR.SetLowPass(_sr, 900, 0.7);
                    _boilHiL.SetBandPass(_sr, 3200, 0.8);
                    _boilHiR.SetBandPass(_sr, 3500, 0.8);
                    _stepCompF.SetBandPass(_sr, 950, 0.9);
                    _stepGrainF.SetBandPass(_sr, 5400, 0.8);
                }
                else if (theme == "snow-walk")
                {
                    _bedHpL.SetHighPass(_sr, 90, 0.7);
                    _bedHpR.SetHighPass(_sr, 90, 0.7);
                    _bedLpL.SetLowPass(_sr, 480, 0.8);
                    _bedLpR.SetLowPass(_sr, 480, 0.8);
                    _boilMidL.SetBandPass(_sr, 380, 2.2);
                    _boilMidR.SetBandPass(_sr, 410, 2.2);
                    _stepCompF.SetBandPass(_sr, 260, 1.2);
                    _stepGrainF.SetBandPass(_sr, 3800, 0.75);
                }
                else if (theme == "fireplace")
                {
                    _bedLpL.SetLowPass(_sr, 320, 0.7);
                    _bedLpR.SetLowPass(_sr, 320, 0.7);
                    _boilMidL.SetBandPass(_sr, 140, 0.9);
                    _boilMidR.SetBandPass(_sr, 160, 0.9);
                }
                else if (theme == "night-train")
                {
                    _bedLpL.SetLowPass(_sr, 240, 0.7);
                    _bedLpR.SetLowPass(_sr, 240, 0.7);
                    _boilMidL.SetBandPass(_sr, 160, 1.2);
                    _boilMidR.SetBandPass(_sr, 175, 1.2);
                }
                else if (theme == "cafe-afternoon")
                {
                    _bedHpL.SetHighPass(_sr, 180, 0.7);
                    _bedHpR.SetHighPass(_sr, 180, 0.7);
                    _bedLpL.SetLowPass(_sr, 1050, 0.7);
                    _bedLpR.SetLowPass(_sr, 1050, 0.7);
                    _boilMidL.SetBandPass(_sr, 520, 1.6);
                    _boilMidR.SetBandPass(_sr, 680, 1.6);
                    _boilHiL.SetBandPass(_sr, 2800, 1.1);
                }
                else if (theme == "forest-stream")
                {
                    _bedHpL.SetHighPass(_sr, 240, 0.7);
                    _bedHpR.SetHighPass(_sr, 240, 0.7);
                    _bedLpL.SetLowPass(_sr, 2600, 0.7);
                    _bedLpR.SetLowPass(_sr, 2600, 0.7);
                    _boilMidL.SetBandPass(_sr, 1050, 1.1);
                    _boilMidR.SetBandPass(_sr, 1200, 1.1);
                }
                else // deep-brown
                {
                    _bedLpL.SetLowPass(_sr, 260, 0.7);
                    _bedLpR.SetLowPass(_sr, 260, 0.7);
                }
            }

            private void SpawnVoice(int kind, double env, double decay, double freq, double slide, double pan, double noiseMix, double bpFreq, double bpQ)
            {
                int idx = _voiceCursor;
                _voiceCursor = (_voiceCursor + 1) % _voices.Length;
                _voices[idx].Active = true;
                _voices[idx].Kind = kind;
                _voices[idx].Env = env;
                _voices[idx].Decay = decay;
                _voices[idx].Freq = freq;
                _voices[idx].FreqSlide = slide;
                _voices[idx].Phase = 0.0;
                _voices[idx].Phase2 = 0.0;
                _voices[idx].Pan = pan;
                _voices[idx].NoiseMix = noiseMix;
                _voices[idx].Filter.SetBandPass(_sr, bpFreq, bpQ);
            }

            public void FillChunk(short[] pcm, int frames, string theme, double vol)
            {
                if (theme != _lastTheme) SetupThemeFilters(theme);

                // Update slow-varying biquads once per 0.2s chunk (zero overhead)
                double tChunk = TotalSamples * _invSr;
                double slowA = Math.Sin(6.2831853 * tChunk / 73.0);
                double slowB = Math.Sin(6.2831853 * tChunk / 131.0 + 1.1);
                double slowC = Math.Sin(6.2831853 * tChunk / 211.0 + 2.4);

                if (theme == "rain-tin")
                {
                    double cut = 4000.0 + 1200.0 * (0.5 + 0.5 * slowB);
                    _bedLpL.SetLowPass(_sr, cut, 0.7);
                    _bedLpR.SetLowPass(_sr, cut * 1.04, 0.7);
                    _boilMidL.SetBandPass(_sr, 1400.0 + 500.0 * slowA, 1.1);
                    _boilMidR.SetBandPass(_sr, 1600.0 - 450.0 * slowC, 1.1);
                }
                else if (theme == "rain-leaves")
                {
                    double cut = 2600.0 + 900.0 * (0.5 + 0.5 * slowB);
                    _bedLpL.SetLowPass(_sr, cut, 0.7);
                    _bedLpR.SetLowPass(_sr, cut * 0.96, 0.7);
                }
                else if (theme == "snow-walk")
                {
                    double windF = 280.0 + 260.0 * Math.Max(0.0, 0.5 + 0.5 * slowA + 0.3 * slowB);
                    _boilMidL.SetBandPass(_sr, windF, 2.4);
                    _boilMidR.SetBandPass(_sr, windF * 1.08, 2.4);
                }
                else if (theme == "forest-stream")
                {
                    _boilMidL.SetBandPass(_sr, 950.0 + 350.0 * slowA, 1.2);
                    _boilMidR.SetBandPass(_sr, 1100.0 + 300.0 * slowC, 1.2);
                }

                for (int i = 0; i < frames; i++)
                {
                    double t = TotalSamples * _invSr;
                    TotalSamples++;
                    ChapterSamples++;
                    if (FadeGain < 1.0) FadeGain = Math.Min(1.0, FadeGain + 0.000022);

                    double wL = _rnd.NextDouble() * 2.0 - 1.0;
                    double wR = _rnd.NextDouble() * 2.0 - 1.0;
                    double pL = _pinkL.Next(wL);
                    double pR = _pinkR.Next(wR);
                    _brownL = (_brownL + 0.014 * wL) / 1.014;
                    _brownR = (_brownR + 0.014 * wR) / 1.014;

                    // Granular boiling modulation (~45 Hz random gain step) for realistic rain sizzle
                    _boilHold--;
                    if (_boilHold <= 0)
                    {
                        _boilHold = 600 + _rnd.Next(900);
                        _boilGainL = 0.35 + _rnd.NextDouble() * 0.95;
                        _boilGainR = 0.35 + _rnd.NextDouble() * 0.95;
                    }

                    double sL = 0.0, sR = 0.0;

                    if (theme == "rain-tin")
                    {
                        double inten = 0.80 + 0.22 * slowA + 0.12 * slowC;
                        // Layer 1: Stereo rain curtain (HP + LP pink noise)
                        double bedL = _bedLpL.Process(_bedHpL.Process(pL)) * 1.15;
                        double bedR = _bedLpR.Process(_bedHpR.Process(pR)) * 1.15;
                        // Layer 2: High-freq sizzle/boiling
                        double hiL = _boilHiL.Process(wL) * _boilGainL * 0.24;
                        double hiR = _boilHiR.Process(wR) * _boilGainR * 0.24;
                        // Layer 3: Mid-freq tin roof patter
                        double midL = _boilMidL.Process(pL) * 0.65;
                        double midR = _boilMidR.Process(pR) * 0.65;
                        sL = (bedL + hiL + midL) * inten;
                        sR = (bedR + hiR + midR) * inten;

                        // Layer 4: Dense short physical raindrops hitting tin roof (4-12ms damped noise+modal)
                        if (_rnd.NextDouble() < 0.0022 * inten)
                        {
                            double bp = 1800.0 + _rnd.NextDouble() * 3200.0;
                            SpawnVoice(0, 0.14 + _rnd.NextDouble() * 0.14, 0.9925, bp * 0.55, 1.0, (_rnd.NextDouble() - 0.5) * 1.6, 0.78, bp, 2.2);
                        }
                        // Occasional eaves Minnaert water drop (very short 12ms upward chirp, subtle)
                        if (_rnd.NextDouble() < 0.000045)
                        {
                            SpawnVoice(3, 0.08 + _rnd.NextDouble() * 0.05, 0.9965, 750.0 + _rnd.NextDouble() * 650.0, 1.00035, (_rnd.NextDouble() - 0.5) * 1.4, 0.15, 1200, 1.0);
                        }
                    }
                    else if (theme == "rain-leaves")
                    {
                        double inten = 0.82 + 0.20 * slowA;
                        double bedL = _bedLpL.Process(_bedHpL.Process(pL)) * 1.25;
                        double bedR = _bedLpR.Process(_bedHpR.Process(pR)) * 1.25;
                        double hiL = _boilHiL.Process(wL) * _boilGainL * 0.18;
                        double hiR = _boilHiR.Process(wR) * _boilGainR * 0.18;
                        sL = (bedL + hiL) * inten;
                        sR = (bedR + hiR) * inten;

                        // Soft leaf-patter droplets (pure filtered noise slap, 8-16ms, no sine!)
                        if (_rnd.NextDouble() < 0.0018 * inten)
                        {
                            double bp = 750.0 + _rnd.NextDouble() * 1400.0;
                            SpawnVoice(1, 0.20 + _rnd.NextDouble() * 0.18, 0.9945, 0, 1.0, (_rnd.NextDouble() - 0.5) * 1.6, 1.0, bp, 1.4);
                        }
                        // Rare distant rolling thunder
                        if (_thunderEnv < 0.001 && _rnd.NextDouble() < 0.0000009)
                        {
                            _thunderEnv = 0.85;
                        }
                        if (_thunderEnv > 0.0005)
                        {
                            double th = _thunderLp.Process(_brownL * 4.5) * _thunderEnv;
                            sL += th; sR += th * 0.95;
                            _thunderEnv *= 0.999965;
                        }
                    }
                    else if (theme == "rain-window")
                    {
                        double inten = 0.86 + 0.16 * slowB;
                        double bedL = _bedLpL.Process(_bedHpL.Process(pL + _brownL * 0.5)) * 1.35;
                        double bedR = _bedLpR.Process(_bedHpR.Process(pR + _brownR * 0.5)) * 1.35;
                        double midL = _boilMidL.Process(pL) * 0.45;
                        double midR = _boilMidR.Process(pR) * 0.45;
                        sL = (bedL + midL) * inten;
                        sR = (bedR + midR) * inten;

                        // Soft muffled glass-pane taps (5-10ms bandpass noise)
                        if (_rnd.NextDouble() < 0.00085 * inten)
                        {
                            double bp = 1300.0 + _rnd.NextDouble() * 1300.0;
                            SpawnVoice(2, 0.12 + _rnd.NextDouble() * 0.10, 0.991, 0, 1.0, (_rnd.NextDouble() - 0.5) * 1.4, 1.0, bp, 2.5);
                        }
                    }
                    else if (theme == "beach-sand")
                    {
                        // Asymmetric ocean surf wave: rises faster (0..0.3), recedes gently (0.3..1.0)
                        _wavePhase += _invSr / _wavePeriod;
                        if (_wavePhase >= 1.0)
                        {
                            _wavePhase -= 1.0;
                            _wavePeriod = 7.8 + _rnd.NextDouble() * 4.2;
                        }
                        double surf;
                        if (_wavePhase < 0.28)
                        {
                            double u = _wavePhase / 0.28;
                            surf = u * u * (3.0 - 2.0 * u);
                        }
                        else
                        {
                            double u = (_wavePhase - 0.28) / 0.72;
                            surf = Math.Pow(1.0 - u, 1.8);
                        }
                        double tide = 0.72 + 0.28 * slowC;
                        double roarL = _bedLpL.Process(_brownL * 1.6 + pL * 0.7) * (0.32 + 0.95 * surf * tide);
                        double roarR = _bedLpR.Process(_brownR * 1.6 + pR * 0.7) * (0.32 + 0.95 * surf * tide);
                        // White-water foam fizz peaks during crash & early recession
                        double foamEnv = Math.Pow(surf, 1.6) * tide;
                        double foamL = _boilHiL.Process(wL) * foamEnv * 0.28;
                        double foamR = _boilHiR.Process(wR) * foamEnv * 0.28;
                        sL = roarL + foamL;
                        sR = roarR + foamR;

                        // Granular sand footsteps with natural pauses
                        UpdateFootstepTrigger(0.74, 0.24, 11000);
                        if (_stepSamplesLeft > 0)
                        {
                            double prog = 1.0 - (_stepSamplesLeft / (double)_stepDuration);
                            // Heel sink + toe brush envelope
                            double heel = Math.Exp(-Math.Pow((prog - 0.25) / 0.18, 2.0));
                            double toe = 0.75 * Math.Exp(-Math.Pow((prog - 0.72) / 0.20, 2.0));
                            double env = (heel + toe) * 0.42;
                            double comp = _stepCompF.Process(pL) * env * 0.8;
                            double grain = _stepGrainF.Process(wL) * env * (0.4 + 0.6 * _rnd.NextDouble());
                            double stepSig = comp + grain;
                            sL += stepSig * (0.5 - _footPan * 0.45);
                            sR += stepSig * (0.5 + _footPan * 0.45);
                            _stepSamplesLeft--;
                        }
                    }
                    else if (theme == "snow-walk")
                    {
                        double gust = Math.Max(0.0, 0.45 + 0.55 * slowA + 0.25 * slowB);
                        double windL = (_bedLpL.Process(_brownL * 1.3) + _boilMidL.Process(pL) * 0.65) * (0.40 + 0.55 * gust);
                        double windR = (_bedLpR.Process(_brownR * 1.3) + _boilMidR.Process(pR) * 0.65) * (0.40 + 0.55 * gust);
                        sL = windL;
                        sR = windR;

                        // Granular snow crunch (Chirag footfall model: low compression + 50 micro ice-crackle grains)
                        UpdateFootstepTrigger(0.68, 0.24, 10200);
                        if (_stepSamplesLeft > 0)
                        {
                            double prog = 1.0 - (_stepSamplesLeft / (double)_stepDuration);
                            double heel = Math.Exp(-Math.Pow((prog - 0.26) / 0.16, 2.0));
                            double toe = 0.85 * Math.Exp(-Math.Pow((prog - 0.68) / 0.18, 2.0));
                            double pressure = heel + toe;

                            // Low-frequency snow layer compression
                            double comp = _stepCompF.Process(pL) * pressure * 0.55;
                            // Stochastic high-freq crystalline crunch bursts
                            double crunch = 0.0;
                            if (_rnd.NextDouble() < 0.018 * pressure)
                            {
                                double bp = 1800.0 + _rnd.NextDouble() * 5600.0;
                                SpawnVoice(4, (0.14 + _rnd.NextDouble() * 0.14) * pressure, 0.986, 0, 1.0, _footPan, 1.0, bp, 1.6);
                            }
                            crunch = _stepGrainF.Process(wL) * pressure * 0.22;
                            double stepSig = comp + crunch;
                            sL += stepSig * (0.5 - _footPan * 0.45);
                            sR += stepSig * (0.5 + _footPan * 0.45);
                            _stepSamplesLeft--;
                        }
                    }
                    else if (theme == "fireplace")
                    {
                        double warm = 0.88 + 0.14 * slowA;
                        sL = (_bedLpL.Process(_brownL * 2.1) + _boilMidL.Process(pL) * 0.25) * warm;
                        sR = (_bedLpR.Process(_brownR * 2.1) + _boilMidR.Process(pR) * 0.25) * (0.88 + 0.14 * slowB);
                        // Crisp wood crackles & pops
                        if (_rnd.NextDouble() < 0.00022)
                        {
                            double bp = 2400.0 + _rnd.NextDouble() * 4200.0;
                            SpawnVoice(4, 0.24 + _rnd.NextDouble() * 0.28, 0.988, 0, 1.0, (_rnd.NextDouble() - 0.5) * 1.1, 1.0, bp, 2.0);
                        }
                        // Occasional warm log settle thud
                        if (_rnd.NextDouble() < 0.000004)
                        {
                            SpawnVoice(4, 0.30, 0.9988, 0, 1.0, (_rnd.NextDouble() - 0.5) * 0.6, 1.0, 140, 1.2);
                        }
                    }
                    else if (theme == "night-train")
                    {
                        double rumble = 0.90 + 0.10 * slowC;
                        sL = (_bedLpL.Process(_brownL * 2.2) + _boilMidL.Process(pL) * 0.25) * rumble;
                        sR = (_bedLpR.Process(_brownR * 2.2) + _boilMidR.Process(pR) * 0.25) * rumble;

                        // Classic rail-joint rhythm: da-dum ... da-dum
                        _railCountdown--;
                        if (_railCountdown <= 0)
                        {
                            _railBeat = (_railBeat + 1) % 4;
                            double gapSec = (_railBeat == 1 || _railBeat == 3) ? 0.19 : ((_railBeat == 2) ? 0.52 : (0.95 + slowB * 0.12));
                            _railCountdown = (int)(_sr * gapSec);
                            _railEnv = (_railBeat == 0 || _railBeat == 2) ? 0.34 : 0.24;
                        }
                        if (_railEnv > 0.001)
                        {
                            double clack = _boilMidL.Process(_brownL * 2.4 + pL * 0.5) * _railEnv;
                            sL += clack; sR += clack * 0.95;
                            _railEnv *= 0.9988;
                        }
                    }
                    else if (theme == "cafe-afternoon")
                    {
                        double murmurL = _bedLpL.Process(_bedHpL.Process(pL * 0.75 + _brownL * 0.5)) * (0.85 + 0.15 * slowA);
                        double murmurR = _bedLpR.Process(_bedHpR.Process(pR * 0.75 + _brownR * 0.5)) * (0.85 + 0.15 * slowC);
                        double formL = _boilMidL.Process(pL) * (0.40 + 0.25 * _boilGainL);
                        double formR = _boilMidR.Process(pR) * (0.40 + 0.25 * _boilGainR);
                        sL = murmurL + formL;
                        sR = murmurR + formR;

                        // Occasional ceramic cup clink (subtle)
                        if (_rnd.NextDouble() < 0.000018)
                        {
                            SpawnVoice(5, 0.06, 0.9985, 2200.0 + _rnd.NextDouble() * 900.0, 0.99998, (_rnd.NextDouble() - 0.5) * 1.2, 0.1, 2500, 1.5);
                        }
                        // Distant espresso steam hiss
                        if (_steamEnv < 0.001 && _rnd.NextDouble() < 0.0000025) _steamEnv = 0.20;
                        if (_steamEnv > 0.0005)
                        {
                            double stSig = _boilHiL.Process(wL) * _steamEnv;
                            sL += stSig * 0.4; sR += stSig * 0.6;
                            _steamEnv *= 0.99993;
                        }
                    }
                    else if (theme == "forest-stream")
                    {
                        double flowL = _bedLpL.Process(_bedHpL.Process(pL)) * (0.82 + 0.18 * slowA);
                        double flowR = _bedLpR.Process(_bedHpR.Process(pR)) * (0.82 + 0.18 * slowB);
                        double babbleL = _boilMidL.Process(pL) * (0.35 + 0.35 * _boilGainL);
                        double babbleR = _boilMidR.Process(pR) * (0.35 + 0.35 * _boilGainR);
                        sL = flowL + babbleL;
                        sR = flowR + babbleR;

                        // Subtle stream bubble glug
                        if (_rnd.NextDouble() < 0.00014)
                        {
                            SpawnVoice(3, 0.045, 0.9968, 450.0 + _rnd.NextDouble() * 600.0, 1.0003, (_rnd.NextDouble() - 0.5) * 1.3, 0.1, 800, 1.0);
                        }
                        // Sparse distant forest bird chirp
                        if (_rnd.NextDouble() < 0.000012)
                        {
                            SpawnVoice(5, 0.032, 0.9991, 2500.0 + _rnd.NextDouble() * 1200.0, 1.00008, (_rnd.NextDouble() - 0.5) * 1.4, 0.0, 3000, 1.0);
                        }
                    }
                    else // deep-brown
                    {
                        sL = _bedLpL.Process(_brownL * 2.5) * (0.92 + 0.08 * slowA);
                        sR = _bedLpR.Process(_brownR * 2.5) * (0.92 + 0.08 * slowB);
                    }

                    // Mix active micro-voices
                    for (int v = 0; v < _voices.Length; v++)
                    {
                        if (!_voices[v].Active) continue;
                        double vSig = 0.0;
                        if (_voices[v].NoiseMix > 0.0)
                        {
                            double n = _voices[v].Filter.Process(_rnd.NextDouble() * 2.0 - 1.0);
                            vSig += n * _voices[v].NoiseMix;
                        }
                        if (_voices[v].NoiseMix < 1.0)
                        {
                            _voices[v].Phase += 6.2831853 * _voices[v].Freq * _invSr;
                            double tone = Math.Sin(_voices[v].Phase);
                            if (_voices[v].Kind == 0)
                            {
                                // Tin modal pair (inharmonic metallic overtone)
                                _voices[v].Phase2 += 6.2831853 * (_voices[v].Freq * 1.47) * _invSr;
                                tone = 0.6 * tone + 0.4 * Math.Sin(_voices[v].Phase2);
                            }
                            vSig += tone * (1.0 - _voices[v].NoiseMix);
                            _voices[v].Freq *= _voices[v].FreqSlide;
                        }
                        vSig *= _voices[v].Env;
                        double pan = _voices[v].Pan;
                        sL += vSig * (0.5 - pan * 0.4);
                        sR += vSig * (0.5 + pan * 0.4);

                        _voices[v].Env *= _voices[v].Decay;
                        if (_voices[v].Env < 0.0004) _voices[v].Active = false;
                    }

                    // Soft tanh-like limiter to keep output warm and click-free
                    double gain = vol * FadeGain * 0.90;
                    double outL = Math.Tanh(sL * gain);
                    double outR = Math.Tanh(sR * gain);
                    pcm[i * 2] = (short)(outL * 32000.0);
                    pcm[i * 2 + 1] = (short)(outR * 32000.0);
                }
            }

            private void UpdateFootstepTrigger(double minGapSec, double randGapSec, int stepDurSamples)
            {
                _stepCountdown--;
                if (_stepCountdown <= 0)
                {
                    _stepCountdown = (int)(_sr * (minGapSec + _rnd.NextDouble() * randGapSec));
                    if (!_walking)
                    {
                        if (_rnd.NextDouble() < 0.28) { _walking = true; _stepsInBurst = 0; }
                    }
                    else
                    {
                        _stepsInBurst++;
                        _footPan = (_footPan > 0 ? -1.0 : 1.0) * (0.22 + _rnd.NextDouble() * 0.14);
                        _stepDuration = stepDurSamples + _rnd.Next(2400);
                        _stepSamplesLeft = _stepDuration;
                        if (_stepsInBurst > 10 + _rnd.Next(12)) _walking = false;
                    }
                }
            }
        }
    }
}
