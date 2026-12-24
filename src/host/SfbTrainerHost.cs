using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Media;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace SfbTrainerHost
{
    internal static class Program
    {
        public static readonly string BaseDir = AppDomain.CurrentDomain.BaseDirectory;
        public static string ProjectDir
        {
            get
            {
                var d = new DirectoryInfo(BaseDir);
                if (d.Name.Equals("dist", StringComparison.OrdinalIgnoreCase) && d.Parent != null)
                    return d.Parent.FullName;
                return d.FullName;
            }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                try { File.WriteAllText(Path.Combine(ProjectDir, "host_crash.log"), Convert.ToString(e.ExceptionObject)); } catch { }
            };
            bool headless = false;
            bool testChime = false;
            foreach (var a in args)
            {
                if (a.Equals("--headless", StringComparison.OrdinalIgnoreCase))
                    headless = true;
                if (a.Equals("--test-chime", StringComparison.OrdinalIgnoreCase))
                    testChime = true;
                if (a.Equals("--test-inject", StringComparison.OrdinalIgnoreCase))
                {
                    var procs = Process.GetProcessesByName("SFB");
                    if (procs.Length == 0) { Console.WriteLine("SFB not running"); return; }
                    string err;
                    bool ok = MonoInjector.Inject(procs[0], Path.Combine(ProjectDir, "dist", "SfbTrainerBridge.dll"), out err);
                    Console.WriteLine("Inject=" + ok + " Err=" + err);
                    return;
                }
            }

            if (testChime)
            {
                try
                {
                    TrainerAppContext.PlayChimeForTest();
                    Environment.Exit(0);
                }
                catch
                {
                    Environment.Exit(1);
                }
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "SfbMegaTrainerV1", out createdNew))
            {
                if (!createdNew && !headless)
                {
                    try { Process.Start("http://127.0.0.1:28602/"); } catch { }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                var app = new TrainerAppContext(headless);
                Application.Run(app);
            }
        }
    }

    internal sealed class TrainerConfig
    {
        public bool saveMods = true;
        public bool modSound = true;
        public List<string> pinned = new List<string> { "infiniteStamina", "infiniteOxygen", "speedMultiplier", "freezeTime" };
        public Dictionary<string, object> toggles = new Dictionary<string, object>();
        public Dictionary<string, string> hotkeys = new Dictionary<string, string>
        {
            { "infiniteStamina", "F1" },
            { "infiniteOxygen", "F2" },
            { "infiniteFever", "F3" },
            { "speedMultiplier_up", "F4" },
            { "speedMultiplier_down", "Shift+F4" },
            { "gameSpeed_up", "F5" },
            { "gameSpeed_down", "Shift+F5" },
            { "addCoins", "F6" },
            { "freezeTime", "F7" },
            { "growAllCrops", "F8" },
            { "skipDay", "F9" },
            { "removeCropEaters", "F10" },
            { "neverTired", "F11" },
            { "autoGrowCrops", "F12" }
        };
    }

    internal sealed class TrainerAppContext : ApplicationContext
    {
        private const int HttpPort = 28602;
        private const int BridgePort = 28590;
        private const string SteamAppId = "659300";
        private const string GameExePath = @"D:\SteamLibrary\steamapps\common\Super Farming Boy\SFB.exe";

        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly string _configPath;
        private readonly string _bridgeDllPath;
        private readonly string _uiDir;
        private readonly object _cfgLock = new object();
        private readonly object _bridgeLock = new object();

        private TrainerConfig _config;
        private TcpListener _httpListener;
        private Thread _httpThread;
        private Thread _monitorThread;
        private HotkeyWindow _hotkeyWindow;
        private NotifyIcon _trayIcon;
        private Process _uiProcess;
        private volatile bool _running = true;
        private volatile bool _gameRunning = false;
        private volatile bool _bridgeConnected = false;
        private volatile bool _injecting = false;
        private volatile bool _appliedSavedOnGame = false;
        private string _lastInjectError = "";
        private string _lastBridgeJson = "{\"ok\":false,\"inGame\":false}";
        private DateTime _firstSeenGameUtc = DateTime.MinValue;
        private readonly object _webLock = new object();
        private readonly Dictionary<string, Dictionary<string, object>> _webDesired = new Dictionary<string, Dictionary<string, object>>();
        private readonly Dictionary<string, Dictionary<string, object>> _webState = new Dictionary<string, Dictionary<string, object>>();
        private readonly Dictionary<string, DateTime> _webSeen = new Dictionary<string, DateTime>();
        private readonly Dictionary<string, List<Dictionary<string, object>>> _webActions = new Dictionary<string, List<Dictionary<string, object>>>();
        private readonly List<Dictionary<string, object>> _steamGames = new List<Dictionary<string, object>>();

        public TrainerAppContext(bool headless)
        {
            _configPath = Path.Combine(Program.ProjectDir, "config.json");
            _bridgeDllPath = Path.Combine(Program.ProjectDir, "dist", "SfbTrainerBridge.dll");
            _uiDir = Path.Combine(Program.ProjectDir, "ui");

            LoadConfig();
            _webDesired["mare"] = new Dictionary<string, object>();
            _webDesired["spec"] = new Dictionary<string, object>();
            ScanSteam();

            _hotkeyWindow = new HotkeyWindow(OnHotkeyPressed);
            RegisterConfiguredHotkeys();

            _httpListener = new TcpListener(IPAddress.Loopback, HttpPort);
            _httpListener.Start();
            _httpThread = new Thread(HttpLoop) { IsBackground = true };
            _httpThread.Start();

            _monitorThread = new Thread(MonitorLoop) { IsBackground = true };
            _monitorThread.Start();

            if (!headless)
            {
                SetupTray();
                LaunchUiWindow();
            }
        }

        private void SetupTray()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Abrir Trainer (Mega Style)", null, (s, e) => LaunchUiWindow());
            menu.Items.Add("Iniciar Super Farming Boy", null, (s, e) => LaunchGame());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Sair", null, (s, e) => Shutdown());

            Icon appIcon = SystemIcons.Application;
            try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application; } catch { }

            _trayIcon = new NotifyIcon
            {
                Icon = appIcon,
                Text = "Mega Trainer",
                Visible = true,
                ContextMenuStrip = menu
            };
            _trayIcon.DoubleClick += (s, e) => LaunchUiWindow();
        }

        private void LaunchUiWindow()
        {
            try
            {
                if (_uiProcess != null && !_uiProcess.HasExited)
                {
                    return;
                }

                string url = "http://127.0.0.1:" + HttpPort + "/";
                string edgeX86 = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";
                string edgeX64 = @"C:\Program Files\Microsoft\Edge\Application\msedge.exe";
                string edge = File.Exists(edgeX86) ? edgeX86 : (File.Exists(edgeX64) ? edgeX64 : null);

                if (edge != null)
                {
                    string profileDir = Path.Combine(Program.ProjectDir, ".edge-profile");
                    Directory.CreateDirectory(profileDir);
                    var psi = new ProcessStartInfo
                    {
                        FileName = edge,
                        Arguments = string.Format("--user-data-dir=\"{0}\" --app=\"{1}\" --window-size=1290,790 --disable-features=msEdgeSidebarV2", profileDir, url),
                        UseShellExecute = false
                    };
                    _uiProcess = Process.Start(psi);
                    return;
                }

                Process.Start(url);
            }
            catch { }
        }

        private void Shutdown()
        {
            _running = false;
            SetRanchAutoMoney(false);
            SetRanchAutoWater(false);
            try { SetRanchFast(false); } catch { }
            SetRanchOneHit(false);
            try { if (_trayIcon != null) _trayIcon.Visible = false; } catch { }
            try { if (_httpListener != null) _httpListener.Stop(); } catch { }
            try { if (_hotkeyWindow != null) _hotkeyWindow.Dispose(); } catch { }
            ExitThread();
        }

        private void LoadConfig()
        {
            lock (_cfgLock)
            {
                try
                {
                    if (File.Exists(_configPath))
                    {
                        var text = File.ReadAllText(_configPath, Encoding.UTF8);
                        var parsed = _json.Deserialize<TrainerConfig>(text);
                        if (parsed != null)
                        {
                            _config = parsed;
                            if (_config.pinned == null) _config.pinned = new List<string>();
                            if (_config.toggles == null) _config.toggles = new Dictionary<string, object>();
                            if (_config.hotkeys == null) _config.hotkeys = new Dictionary<string, string>();
                            return;
                        }
                    }
                }
                catch { }
                _config = new TrainerConfig();
                SaveConfigInternal();
            }
        }

        private void SaveConfigInternal()
        {
            try
            {
                File.WriteAllText(_configPath, _json.Serialize(_config), new UTF8Encoding(false));
            }
            catch { }
        }

        private static byte[] BuildChimeWav(bool on)
        {
            const int rate = 22050;
            const int durationMs = 170;
            int samples = rate * durationMs / 1000;
            byte[] pcm = new byte[samples * 2];
            double f1 = on ? 740.0 : 620.0;
            double f2 = on ? 1180.0 : 360.0;
            for (int i = 0; i < samples; i++)
            {
                double p = (double)i / samples;
                double t = (double)i / rate;
                double f = f1 + (f2 - f1) * p;
                double env = Math.Sin(Math.PI * p);
                env *= env;
                short s = (short)(Math.Sin(2.0 * Math.PI * f * t) * env * 9000.0);
                pcm[i * 2] = (byte)(s & 0xFF);
                pcm[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
            }
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + pcm.Length);
                w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(rate);
                w.Write(rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(pcm.Length);
                w.Write(pcm);
                w.Flush();
                return ms.ToArray();
            }
        }

        private static void PlayChime(bool on)
        {
            try
            {
                using (var player = new SoundPlayer(new MemoryStream(BuildChimeWav(on))))
                    player.PlaySync();
            }
            catch { }
        }

        private void PlayChimeForMod(bool on)
        {
            bool enabled;
            lock (_cfgLock) enabled = _config.modSound;
            if (enabled) PlayChime(on);
        }

        public static void PlayChimeForTest()
        {
            PlayChime(true);
        }

        private void RegisterConfiguredHotkeys()
        {
            if (_hotkeyWindow == null) return;
            Dictionary<string, string> map;
            lock (_cfgLock)
            {
                map = new Dictionary<string, string>(_config.hotkeys);
            }
            // Share keys with existing shortcuts, choosing the game in focus.
            foreach (string key in new[] { "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12" })
            {
                string previous = null;
                foreach (var item in map) if (string.Equals(item.Value, key, StringComparison.OrdinalIgnoreCase)) { previous = item.Key; break; }
                if (previous != null) map.Remove(previous);
                map["ranchShared:" + key + ":" + (previous ?? "")] = key;
            }
            _hotkeyWindow.RegisterAll(map);
        }

        private void OnHotkeyPressed(string actionId)
        {
            if (actionId.StartsWith("ranchShared:"))
            {
                string[] parts = actionId.Split(':');
                try
                {
                    uint pid;
                    RanchGetWindowThreadProcessId(RanchGetForegroundWindow(), out pid);
                    Process[] apocalypse = Process.GetProcessesByName("Apocalypse");
                    if (apocalypse.Length == 1 && apocalypse[0].Id == (int)pid && (parts[1] == "F1" || parts[1] == "F2" || parts[1] == "F3" || parts[1] == "F4" || parts[1] == "F5"))
                    {
                        string result = ApocalypseTrainer.Command(parts[1] == "F1" ? "health" : parts[1] == "F2" ? "damage" : parts[1] == "F3" ? "money" : parts[1] == "F4" ? "special" : "level");
                        PlayChimeForMod(result != "false"); return;
                    }
                    Process[] blades = Process.GetProcessesByName("BladeAssault");
                    if (blades.Length == 1 && blades[0].Id == (int)pid && (parts[1] == "F1" || parts[1] == "F2" || parts[1] == "F3"))
                    {
                        string result = BladeTrainer.Command(parts[1] == "F1" ? "health" : parts[1] == "F2" ? "damage" : "money");
                        PlayChimeForMod(result != "false"); return;
                    }
                    Process[] games = Process.GetProcessesByName("Battle Ranch");
                    if (games.Length == 1 && games[0].Id == (int)pid)
                    {
                        if (parts[1] == "F1") AddRanchLiveMoney(1000);
                        if (parts[1] == "F2") AddRanchLiveMoney(10000);
                        if (parts[1] == "F3") AddRanchLiveMoney(9999999);
                        if (parts[1] == "F4") SetRanchAutoMoney(!RanchAutoMoneyEnabled);
                        if (parts[1] == "F5") AddRanchLiveScore(1000);
                        if (parts[1] == "F6") AddRanchLiveScore(10000);
                        if (parts[1] == "F7") GrowRanchPlants();
                        if (parts[1] == "F8") SetRanchAutoWater(!RanchAutoWaterEnabled);
                        if (parts[1] == "F9") SetRanchFast(!RanchFastEnabled);
                        if (parts[1] == "F10") SetRanchOneHit(!RanchOneHitEnabled);
                        if (parts[1] == "F11") GrantRanchSteamAchievements();
                        PlayChimeForMod(parts[1] == "F4" ? RanchAutoMoneyEnabled : parts[1] == "F8" ? RanchAutoWaterEnabled : parts[1] == "F9" ? RanchFastEnabled : parts[1] == "F10" ? RanchOneHitEnabled : true);
                        return;
                    }
                    if (parts[1] == "F12" && Process.GetProcessesByName("FIGHT_N_RAGE").Length == 1 && Process.GetProcessesByName("FIGHT_N_RAGE")[0].Id == (int)pid)
                    {
                        GrantFnrSteamAchievements();
                        PlayChimeForMod(true);
                        return;
                    }
                }
                catch { return; }
                actionId = parts.Length > 2 ? parts[2] : "";
                if (actionId.Length == 0) return;
            }
            if (!_bridgeConnected) return;

            var state = ParseBridgeState();
            if (actionId == "speedMultiplier_up")
            {
                float cur = GetFloat(state, "speedMultiplier", 1.0f);
                SendBridgeCommand("{\"cmd\":\"set_number\",\"key\":\"speedMultiplier\",\"floatVal\":" + Math.Min(5.0f, cur + 0.5f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}");
                PlayChimeForMod(true);
                return;
            }
            if (actionId == "speedMultiplier_down")
            {
                float cur = GetFloat(state, "speedMultiplier", 1.0f);
                SendBridgeCommand("{\"cmd\":\"set_number\",\"key\":\"speedMultiplier\",\"floatVal\":" + Math.Max(1.0f, cur - 0.5f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}");
                PlayChimeForMod(true);
                return;
            }
            if (actionId == "gameSpeed_up")
            {
                float cur = GetFloat(state, "gameSpeed", 1.0f);
                SendBridgeCommand("{\"cmd\":\"set_number\",\"key\":\"gameSpeed\",\"floatVal\":" + Math.Min(5.0f, cur + 0.5f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}");
                PlayChimeForMod(true);
                return;
            }
            if (actionId == "gameSpeed_down")
            {
                float cur = GetFloat(state, "gameSpeed", 1.0f);
                SendBridgeCommand("{\"cmd\":\"set_number\",\"key\":\"gameSpeed\",\"floatVal\":" + Math.Max(0.5f, cur - 0.5f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}");
                PlayChimeForMod(true);
                return;
            }
            if (actionId == "coinMultiplier_up")
            {
                float cur = GetFloat(state, "coinMultiplier", 1.0f);
                SendBridgeCommand("{\"cmd\":\"set_number\",\"key\":\"coinMultiplier\",\"floatVal\":" + Math.Min(10.0f, cur + 1.0f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}");
                PlayChimeForMod(true);
                return;
            }
            if (actionId == "coinMultiplier_down")
            {
                float cur = GetFloat(state, "coinMultiplier", 1.0f);
                SendBridgeCommand("{\"cmd\":\"set_number\",\"key\":\"coinMultiplier\",\"floatVal\":" + Math.Max(1.0f, cur - 1.0f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}");
                PlayChimeForMod(true);
                return;
            }

            if (actionId == "addCoins" || actionId == "growAllCrops" || actionId == "skipDay" || actionId == "removeCropEaters")
            {
                int val = actionId == "addCoins" ? 1000 : 0;
                SendBridgeCommand("{\"cmd\":\"action\",\"key\":\"" + actionId + "\",\"intVal\":" + val + "}");
                PlayChimeForMod(true);
                return;
            }

            bool current = GetBool(state, actionId, false);
            bool next = !current;
            SendBridgeCommand("{\"cmd\":\"set_toggle\",\"key\":\"" + actionId + "\",\"boolVal\":" + (next ? "true" : "false") + "}");
            SaveToggleIfEnabled(actionId, next);
            PlayChimeForMod(next);
        }

        private void SaveToggleIfEnabled(string key, object val)
        {
            lock (_cfgLock)
            {
                if (_config.saveMods)
                {
                    _config.toggles[key] = val;
                    SaveConfigInternal();
                }
            }
        }

        private void MonitorLoop()
        {
            while (_running)
            {
                try
                {
                    var procs = Process.GetProcessesByName("SFB");
                    bool running = procs.Length > 0;
                    _gameRunning = running;

                    if (!running)
                    {
                        _bridgeConnected = false;
                        _appliedSavedOnGame = false;
                        _firstSeenGameUtc = DateTime.MinValue;
                        _lastBridgeJson = "{\"ok\":false,\"inGame\":false}";
                    }
                    else
                    {
                        if (_firstSeenGameUtc == DateTime.MinValue)
                            _firstSeenGameUtc = DateTime.UtcNow;

                        string resp = SendBridgeCommand("{\"cmd\":\"get_state\"}");
                        if (resp != null)
                        {
                            _bridgeConnected = true;
                            _lastBridgeJson = resp;
                            _lastInjectError = "";

                            var st = ParseBridgeState();
                            if (GetBool(st, "inGame", false) && !_appliedSavedOnGame)
                            {
                                _appliedSavedOnGame = true;
                                ApplySavedMods();
                            }
                        }
                        else
                        {
                            _bridgeConnected = false;
                            if (!_injecting && (DateTime.UtcNow - _firstSeenGameUtc).TotalSeconds >= 2.0)
                            {
                                TryInjectIntoGame(procs[0]);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _lastInjectError = ex.Message;
                }
                Thread.Sleep(700);
            }
        }

        private void TryInjectIntoGame(Process proc)
        {
            if (!File.Exists(_bridgeDllPath))
            {
                _lastInjectError = "SfbTrainerBridge.dll não encontrada em " + _bridgeDllPath;
                return;
            }
            _injecting = true;
            try
            {
                string err;
                bool ok = MonoInjector.Inject(proc, _bridgeDllPath, out err);
                _lastInjectError = ok ? "" : err;
                if (ok)
                {
                    Thread.Sleep(350);
                    string resp = SendBridgeCommand("{\"cmd\":\"get_state\"}");
                    if (resp != null)
                    {
                        _bridgeConnected = true;
                        _lastBridgeJson = resp;
                    }
                }
            }
            catch (Exception ex)
            {
                _lastInjectError = ex.Message;
            }
            finally
            {
                _injecting = false;
            }
        }

        private void ApplySavedMods()
        {
            Dictionary<string, object> saved;
            lock (_cfgLock)
            {
                if (!_config.saveMods || _config.toggles == null || _config.toggles.Count == 0) return;
                saved = new Dictionary<string, object>(_config.toggles);
            }

            foreach (var kv in saved)
            {
                if (kv.Value is bool)
                {
                    bool b = (bool)kv.Value;
                    if (b)
                        SendBridgeCommand("{\"cmd\":\"set_toggle\",\"key\":\"" + kv.Key + "\",\"boolVal\":true}");
                }
                else if (kv.Value is int || kv.Value is decimal || kv.Value is double || kv.Value is float)
                {
                    double num = Convert.ToDouble(kv.Value, System.Globalization.CultureInfo.InvariantCulture);
                    if (Math.Abs(num - 1.0) > 0.01)
                        SendBridgeCommand("{\"cmd\":\"set_number\",\"key\":\"" + kv.Key + "\",\"floatVal\":" + num.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}");
                }
            }
        }

        private string SendBridgeCommand(string jsonLine)
        {
            lock (_bridgeLock)
            {
                try
                {
                    using (var client = new TcpClient())
                    {
                        var ar = client.BeginConnect(IPAddress.Loopback, BridgePort, null, null);
                        if (!ar.AsyncWaitHandle.WaitOne(400))
                            return null;
                        client.EndConnect(ar);
                        client.ReceiveTimeout = 1500;
                        client.SendTimeout = 1000;

                        using (var stream = client.GetStream())
                        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true })
                        using (var reader = new StreamReader(stream, Encoding.UTF8))
                        {
                            writer.WriteLine(jsonLine);
                            string resp = reader.ReadLine();
                            if (!string.IsNullOrWhiteSpace(resp))
                            {
                                _lastBridgeJson = resp;
                                return resp;
                            }
                        }
                    }
                }
                catch
                {
                    return null;
                }
                return null;
            }
        }

        private Dictionary<string, object> ParseBridgeState()
        {
            try
            {
                return _json.Deserialize<Dictionary<string, object>>(_lastBridgeJson) ?? new Dictionary<string, object>();
            }
            catch
            {
                return new Dictionary<string, object>();
            }
        }

        private static bool GetBool(Dictionary<string, object> d, string k, bool fallback)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v is bool) return (bool)v;
            return fallback;
        }

        private static float GetFloat(Dictionary<string, object> d, string k, float fallback)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                try { return Convert.ToSingle(v, System.Globalization.CultureInfo.InvariantCulture); } catch { }
            }
            return fallback;
        }

        private const string RanchSteamAppId = "340070";
        [DllImport("user32.dll", EntryPoint = "GetForegroundWindow")]
        private static extern IntPtr RanchGetForegroundWindow();
        [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
        private static extern uint RanchGetWindowThreadProcessId(IntPtr window, out uint processId);
        private const string RanchSupportedHash = "4284D177FF72041FFA2124CF7BB5B72451993B564394793CB1FC55154C306D98";
        private const int RanchMoneyRva = 0x40DC60;
        private const int RanchScoreRva = 0x40DC68;
        private const int RanchPlantListRva = 0x40E228;
        private const int RanchPlantClassRva = 0x3FC09C;
        private const int RanchFrameDelayRva = 0x1B31AC;
        private static readonly object RanchLiveLock = new object();
        private static System.Threading.Timer RanchAutoMoneyTimer;
        private static volatile bool RanchAutoMoneyEnabled;
        private static System.Threading.Timer RanchAutoWaterTimer;
        private static volatile bool RanchAutoWaterEnabled;
        private static volatile bool RanchFastEnabled;
        private static int RanchFastPid;
        private static volatile bool RanchOneHitEnabled;
        private static System.Threading.Timer RanchOneHitTimer;
        [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "VirtualProtectEx")]
        private static extern bool RanchProtect(IntPtr process, IntPtr address, UIntPtr size, uint protection, out uint oldProtection);
        [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "FlushInstructionCache")]
        private static extern bool RanchFlushCode(IntPtr process, IntPtr address, UIntPtr size);

        private static void SetRanchFast(bool enabled)
        {
            lock (RanchLiveLock)
            {
                Process[] games = Process.GetProcessesByName("Battle Ranch");
                if (games.Length != 1)
                {
                    RanchFastEnabled = false;
                    RanchFastPid = 0;
                    if (enabled) throw new Exception("Abra o Battle Ranch antes de acelerar a fase.");
                    return;
                }
                using (Process game = games[0])
                {
                    if (!enabled && RanchFastPid != 0 && game.Id != RanchFastPid) { RanchFastEnabled = false; RanchFastPid = 0; return; }
                    string hash;
                    using (var file = File.OpenRead(game.MainModule.FileName))
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                        hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                    if (!string.Equals(hash, RanchSupportedHash, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Esta versão do Battle Ranch não é compatível com a velocidade 2×.");
                    IntPtr handle = RanchOpenProcess(0x0008 | 0x0010 | 0x0020 | 0x0400, false, game.Id);
                    if (handle == IntPtr.Zero) throw new Exception("Não foi possível acessar o Battle Ranch.");
                    try
                    {
                        IntPtr address = IntPtr.Add(game.MainModule.BaseAddress, RanchFrameDelayRva);
                        byte[] current = ReadRanchBytes(handle, address, 10);
                        byte[] expected = new byte[] { 0x6A, enabled ? (byte)0x37 : (byte)0x1B, 0xE8, 0x3D, 0x17, 0xFE, 0xFF, 0x83, 0xC4, 0x04 };
                        bool matches = true;
                        for (int i = 0; i < expected.Length; i++) if (current[i] != expected[i]) matches = false;
                        if (!matches)
                        {
                            if (!enabled && !RanchFastEnabled) return;
                            throw new Exception("A velocidade atual não pôde ser verificada. Reinicie o jogo.");
                        }
                        IntPtr immediate = IntPtr.Add(address, 1);
                        uint previous;
                        if (!RanchProtect(handle, immediate, (UIntPtr)1, 0x40, out previous)) throw new Exception("Não foi possível ajustar a velocidade.");
                        try
                        {
                            byte[] value = new byte[] { enabled ? (byte)0x1B : (byte)0x37 };
                            IntPtr count;
                            if (!RanchWriteMemory(handle, immediate, value, 1, out count) || count.ToInt64() != 1)
                                throw new Exception("Não foi possível confirmar a velocidade.");
                            RanchFastEnabled = enabled;
                            RanchFastPid = enabled ? game.Id : 0;
                            if (!RanchFlushCode(handle, immediate, (UIntPtr)1)) throw new Exception("Não foi possível confirmar a velocidade. Reinicie o jogo.");
                            if (ReadRanchBytes(handle, immediate, 1)[0] != value[0]) throw new Exception("Não foi possível confirmar a velocidade.");
                        }
                        finally { uint ignored; RanchProtect(handle, immediate, (UIntPtr)1, previous, out ignored); }
                    }
                    finally { RanchCloseHandle(handle); }
                }
            }
        }

        // Experimental: weakens regular enemies in memory; does not cover the separate boss health bar.
        private static void SetRanchOneHit(bool enabled)
        {
            lock (RanchLiveLock)
            {
                if (!enabled)
                {
                    RanchOneHitEnabled = false;
                    if (RanchOneHitTimer != null) RanchOneHitTimer.Dispose();
                    RanchOneHitTimer = null;
                    return;
                }
                WeakenRanchEnemies();
                RanchOneHitEnabled = true;
                if (RanchOneHitTimer == null)
                    RanchOneHitTimer = new System.Threading.Timer(_ =>
                    {
                        lock (RanchLiveLock)
                        {
                            if (!RanchOneHitEnabled) return;
                            try { WeakenRanchEnemies(); }
                            catch { SetRanchOneHit(false); }
                        }
                    }, null, 250, 250);
            }
        }
        private static void WeakenRanchEnemies()
        {
            Process[] games = Process.GetProcessesByName("Battle Ranch");
            if (games.Length != 1) throw new Exception("Abra o Battle Ranch e entre em uma fase.");
            using (Process game = games[0])
            {
                string hash;
                using (var file = File.OpenRead(game.MainModule.FileName))
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                if (!string.Equals(hash, RanchSupportedHash, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("Vers?o do Battle Ranch incompat?vel.");
                long module = game.MainModule.BaseAddress.ToInt64();
                IntPtr handle = RanchOpenProcess(0x0008 | 0x0010 | 0x0020 | 0x0400, false, game.Id);
                if (handle == IntPtr.Zero) throw new Exception("N?o foi poss?vel acessar o jogo.");
                try
                {
                    uint list = BitConverter.ToUInt32(ReadRanchBytes(handle, new IntPtr(module + 0x40E258), 4), 0);
                    uint head = BitConverter.ToUInt32(ReadRanchBytes(handle, RanchAddress(list + 8), 4), 0);
                    uint node = BitConverter.ToUInt32(ReadRanchBytes(handle, RanchAddress(head + 12), 4), 0);
                    var seen = new HashSet<uint>();
                    while (node != head)
                    {
                        if (node == 0 || !seen.Add(node) || seen.Count > 200) throw new Exception("Lista de inimigos mudou.");
                        byte[] link = ReadRanchBytes(handle, RanchAddress(node), 20);
                        uint enemy = BitConverter.ToUInt32(link, 8);
                        uint next = BitConverter.ToUInt32(link, 12);
                        byte[] data = ReadRanchBytes(handle, RanchAddress(enemy), 156);
                        uint type = BitConverter.ToUInt32(data, 0);
                        uint id = BitConverter.ToUInt32(data, 148);
                        int health = BitConverter.ToInt32(data, 152);
                        if (type != module + 0x3FFB50) throw new Exception("Tipo de inimigo n?o reconhecido.");
                        if (id != 398 && health > 1 && health <= 100000)
                        {
                            byte[] linkCheck = ReadRanchBytes(handle, RanchAddress(node), 20);
                            byte[] check = ReadRanchBytes(handle, RanchAddress(enemy), 156);
                            if (BitConverter.ToUInt32(linkCheck, 8) != enemy || BitConverter.ToUInt32(check, 0) != type || BitConverter.ToUInt32(check, 148) != id || BitConverter.ToInt32(check, 152) != health)
                                throw new Exception("Um inimigo mudou durante a opera??o.");
                            IntPtr count;
                            if (!RanchWriteMemory(handle, RanchAddress(enemy + 152), BitConverter.GetBytes(1), 4, out count) || count.ToInt64() != 4)
                                throw new Exception("N?o foi poss?vel ajustar um inimigo.");
                        }
                        node = next;
                    }
                }
                finally { RanchCloseHandle(handle); }
            }
        }

        private static void SetRanchAutoWater(bool enabled)
        {
            lock (RanchLiveLock)
            {
                if (!enabled)
                {
                    RanchAutoWaterEnabled = false;
                    if (RanchAutoWaterTimer != null) RanchAutoWaterTimer.Dispose();
                    RanchAutoWaterTimer = null;
                    return;
                }
                ProcessRanchPlants(true);
                RanchAutoWaterEnabled = true;
                if (RanchAutoWaterTimer == null)
                    RanchAutoWaterTimer = new System.Threading.Timer(_ =>
                    {
                        lock (RanchLiveLock)
                        {
                            if (!RanchAutoWaterEnabled) return;
                            try { ProcessRanchPlants(true); }
                            catch { SetRanchAutoWater(false); }
                        }
                    }, null, 1000, 1000);
            }
        }

        private static void SetRanchAutoMoney(bool enabled)
        {
            lock (RanchLiveLock)
            {
                if (!enabled)
                {
                    RanchAutoMoneyEnabled = false;
                    if (RanchAutoMoneyTimer != null) RanchAutoMoneyTimer.Dispose();
                    RanchAutoMoneyTimer = null;
                    return;
                }
                AddRanchLiveMoney(9999999);
                RanchAutoMoneyEnabled = true;
                if (RanchAutoMoneyTimer == null)
                    RanchAutoMoneyTimer = new System.Threading.Timer(_ =>
                    {
                        lock (RanchLiveLock)
                        {
                            if (!RanchAutoMoneyEnabled) return;
                            try { AddRanchLiveMoney(9999999); }
                            catch { SetRanchAutoMoney(false); }
                        }
                    }, null, 1000, 1000);
            }
        }
        [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "OpenProcess")]
        private static extern IntPtr RanchOpenProcess(uint access, bool inherit, int processId);
        [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "ReadProcessMemory")]
        private static extern bool RanchReadMemory(IntPtr process, IntPtr address, byte[] buffer, int size, out IntPtr read);
        [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "WriteProcessMemory")]
        private static extern bool RanchWriteMemory(IntPtr process, IntPtr address, byte[] buffer, int size, out IntPtr written);
        [DllImport("kernel32.dll", EntryPoint = "CloseHandle")]
        private static extern bool RanchCloseHandle(IntPtr handle);

        private static Dictionary<string, object> AddRanchLiveMoney(int amount)
        {
            return AddRanchLiveValue(RanchMoneyRva, 9999999, amount, "money");
        }
        private static Dictionary<string, object> AddRanchLiveScore(int amount)
        {
            return AddRanchLiveValue(RanchScoreRva, 99999, amount, "score");
        }
        private static byte[] ReadRanchBytes(IntPtr handle, IntPtr address, int size)
        {
            byte[] data = new byte[size];
            IntPtr count;
            if (!RanchReadMemory(handle, address, data, size, out count) || count.ToInt64() != size)
                throw new Exception("Não foi possível ler as plantas da fase.");
            return data;
        }
        private static IntPtr RanchAddress(uint address) { return new IntPtr((long)address); }
        private static Dictionary<string, object> GrowRanchPlants()
        {
            return ProcessRanchPlants(false);
        }
        private static Dictionary<string, object> ProcessRanchPlants(bool water)
        {
            lock (RanchLiveLock)
            {
                Process[] games = Process.GetProcessesByName("Battle Ranch");
                if (games.Length != 1) throw new Exception("Abra o Battle Ranch e entre em uma fase.");
                using (Process game = games[0])
                {
                    string hash;
                    using (var file = File.OpenRead(game.MainModule.FileName))
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                        hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                    if (!string.Equals(hash, RanchSupportedHash, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Esta versão do Battle Ranch ainda não é compatível.");
                    IntPtr handle = RanchOpenProcess(0x0008 | 0x0010 | 0x0020 | 0x0400, false, game.Id);
                    if (handle == IntPtr.Zero) throw new Exception("Não foi possível acessar o jogo.");
                    try
                    {
                        long module = game.MainModule.BaseAddress.ToInt64();
                        uint list = BitConverter.ToUInt32(ReadRanchBytes(handle, new IntPtr(module + RanchPlantListRva), 4), 0);
                        uint head = BitConverter.ToUInt32(ReadRanchBytes(handle, RanchAddress(list + 8), 4), 0);
                        uint node = BitConverter.ToUInt32(ReadRanchBytes(handle, RanchAddress(head + 12), 4), 0);
                        var seen = new HashSet<uint>();
                        int changed = 0;
                        while (node != head)
                        {
                            if (node == 0 || !seen.Add(node) || seen.Count > 200) throw new Exception("A lista de plantas mudou. Tente novamente.");
                            byte[] link = ReadRanchBytes(handle, RanchAddress(node), 20);
                            uint plant = BitConverter.ToUInt32(link, 8);
                            uint next = BitConverter.ToUInt32(link, 12);
                            byte[] obj = ReadRanchBytes(handle, RanchAddress(plant), 164);
                            uint type = BitConverter.ToUInt32(obj, 0);
                            uint state = BitConverter.ToUInt32(obj, 76);
                            uint active = BitConverter.ToUInt32(obj, 92);
                            float time = BitConverter.ToSingle(obj, 136);
                            if (type != module + RanchPlantClassRva) throw new Exception("A lista de plantas mudou. Tente novamente.");
                            if (active == 1 && ((water && state == 1) || (!water && state == 3 && time > 1f && time < 86400f)))
                            {
                                byte[] check = ReadRanchBytes(handle, RanchAddress(node), 20);
                                byte[] plantCheck = ReadRanchBytes(handle, RanchAddress(plant), 96);
                                if (BitConverter.ToUInt32(check, 8) != plant || BitConverter.ToUInt32(plantCheck, 0) != type || BitConverter.ToUInt32(plantCheck, 76) != state || BitConverter.ToUInt32(plantCheck, 92) != 1)
                                    throw new Exception("Uma planta mudou durante a operação. Tente novamente.");
                                byte[] zero = water ? new byte[] { obj[132], obj[133], obj[134], obj[135] } : BitConverter.GetBytes(0f);
                                float duration = BitConverter.ToSingle(zero, 0);
                                if (water && (float.IsNaN(duration) || float.IsInfinity(duration) || duration <= 0f || duration > 86400f))
                                    throw new Exception("Tempo de crescimento inesperado.");
                                IntPtr count;
                                if (!RanchWriteMemory(handle, RanchAddress(plant + 136), zero, 4, out count) || count.ToInt64() != 4)
                                    throw new Exception("Não foi possível acelerar todas as plantas.");
                                if (water)
                                {
                                    byte[] watered = BitConverter.GetBytes(3);
                                    byte[] verify = ReadRanchBytes(handle, RanchAddress(plant), 96);
                                    if (BitConverter.ToUInt32(verify, 0) != type || BitConverter.ToUInt32(verify, 76) != 1)
                                        throw new Exception("Uma planta mudou durante a rega.");
                                    if (!RanchWriteMemory(handle, RanchAddress(plant + 76), watered, 4, out count) || count.ToInt64() != 4)
                                        throw new Exception("Não foi possível regar todas as plantas.");
                                }
                                changed++;
                            }
                            node = next;
                        }
                        if (changed == 0 && !water) throw new Exception("Nenhuma planta regada crescendo foi encontrada nesta fase.");
                        return new Dictionary<string, object> { { "ok", true }, { "plants", changed } };
                    }
                    finally { RanchCloseHandle(handle); }
                }
            }
        }
        private static Dictionary<string, object> AddRanchLiveValue(int offset, int limit, int amount, string field)
        {
            lock (RanchLiveLock)
            {
                Process[] games = Process.GetProcessesByName("Battle Ranch");
                if (games.Length != 1) throw new Exception("Abra uma única instância do Battle Ranch e entre em uma fase.");
                using (Process game = games[0])
                {
                    string path = game.MainModule.FileName;
                    string hash;
                    using (var file = File.OpenRead(path))
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                        hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                    if (!string.Equals(hash, RanchSupportedHash, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Esta versão do Battle Ranch ainda não é compatível com o controle durante a fase.");
                    IntPtr handle = RanchOpenProcess(0x0008 | 0x0010 | 0x0020 | 0x0400, false, game.Id);
                    if (handle == IntPtr.Zero) throw new Exception("Não foi possível acessar o Battle Ranch em execução.");
                    try
                    {
                        IntPtr address = IntPtr.Add(game.MainModule.BaseAddress, offset);
                        var bytes = new byte[4];
                        IntPtr count;
                        if (!RanchReadMemory(handle, address, bytes, 4, out count) || count.ToInt64() != 4)
                            throw new Exception("Não foi possível ler o dinheiro da fase.");
                        int current = BitConverter.ToInt32(bytes, 0);
                        if (current < 0 || current > limit) throw new Exception("Valor inesperado. Entre em uma fase e tente novamente.");
                        int next = (int)Math.Min((long)limit, (long)current + Math.Max(0, Math.Min(amount, limit)));
                        byte[] updated = BitConverter.GetBytes(next);
                        if (!RanchWriteMemory(handle, address, updated, 4, out count) || count.ToInt64() != 4)
                            throw new Exception("Não foi possível alterar o dinheiro da fase.");
                        if (!RanchReadMemory(handle, address, bytes, 4, out count) || count.ToInt64() != 4 || BitConverter.ToInt32(bytes, 0) != next)
                            throw new Exception("Não foi possível confirmar o valor. Confira o dinheiro na fase.");
                        return new Dictionary<string, object> { { "ok", true }, { field, next } };
                    }
                    finally { RanchCloseHandle(handle); }
                }
            }
        }
        private static readonly string RanchExePath = @"D:\SteamLibrary\steamapps\common\Battle Ranch\Battle Ranch.exe";
        private static readonly string RanchSaveRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Playboom Entertainment", "Battle Ranch");

        private static bool RanchRunning()
        {
            try { return Process.GetProcessesByName("Battle Ranch").Length > 0; } catch { return false; }
        }

        private static string RanchProfileName()
        {
            try
            {
                string list = Path.Combine(RanchSaveRoot, "profileList.data");
                if (!File.Exists(list)) return "";
                string[] lines = File.ReadAllLines(list);
                if (lines.Length < 4) return "";
                int idx = 1;
                try { idx = Convert.ToInt32(lines[2].Trim()); } catch { idx = 1; }
                if (idx < 1) idx = 1;
                int line = 3 + (idx - 1) * 2; // 0-based: name line
                if (line < lines.Length && !string.IsNullOrWhiteSpace(lines[line]))
                    return lines[line].Trim();
                if (!string.IsNullOrWhiteSpace(lines[3])) return lines[3].Trim();
            }
            catch { }
            return "";
        }

        private static string RanchProfilePath()
        {
            string name = RanchProfileName();
            if (name.Length == 0) return "";
            return Path.Combine(RanchSaveRoot, name, name + ".player");
        }

        private Dictionary<string, object> ReadRanchProfile()
        {
            var snap = new Dictionary<string, object>();
            snap["running"] = RanchRunning();
            snap["ranchAutoMoney"] = RanchAutoMoneyEnabled;
            snap["ranchAutoWater"] = RanchAutoWaterEnabled;
            snap["ranchFast"] = RanchFastEnabled && RanchFastPid != 0 && RanchRunning();
            snap["ranchOneHit"] = RanchOneHitEnabled && RanchRunning();
            snap["profile"] = RanchProfileName();
            snap["money"] = 0;
            snap["exists"] = false;
            try
            {
                string path = RanchProfilePath();
                if (path.Length == 0 || !File.Exists(path)) return snap;
                string[] lines = File.ReadAllLines(path);
                snap["exists"] = true;
                if (lines.Length >= 61)
                {
                    int money = 0;
                    try { money = Convert.ToInt32(lines[60].Trim()); } catch { money = 0; }
                    snap["money"] = money;
                }
            }
            catch { }
            return snap;
        }

        private static string[] ReadRanchLines(out string path)
        {
            path = RanchProfilePath();
            if (path.Length == 0) throw new Exception("Perfil do Battle Ranch não encontrado. Abra o jogo uma vez e crie um perfil.");
            if (!File.Exists(path)) throw new Exception("Save do perfil não encontrado: " + path);
            return File.ReadAllLines(path);
        }

        private static void WriteRanchLines(string path, string[] lines)
        {
            // Preserve CRLF style used by the game
            File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", Encoding.ASCII);
        }

        private Dictionary<string, object> ApplyRanchAction(string key, int intVal)
        {
            // The game keeps its own copy of the profile in memory and can overwrite edits.
            // Enforce this on the host as well as in the interface.
            if (key != "openProfileFolder" && key != "unlockAllTrophies" && RanchRunning())
                throw new Exception("Feche o Battle Ranch antes de alterar o perfil salvo.");
            if (key == "unlockAllTrophies" && RanchRunning())
            {
                GrantRanchSteamAchievements();
                var steamOnly = new Dictionary<string, object>();
                steamOnly["ok"] = true;
                steamOnly["steamOnly"] = true;
                return steamOnly;
            }
            string path;
            string[] lines = ReadRanchLines(out path);
            if (lines.Length < 92) throw new Exception("Arquivo de perfil inesperado (curto demais).");

            if (key == "setMoney")
            {
                int money = Math.Max(0, intVal);
                lines[60] = money.ToString();
            }
            else if (key == "addMoney")
            {
                int cur = 0;
                try { cur = Convert.ToInt32(lines[60].Trim()); } catch { cur = 0; }
                long next = (long)cur + (long)intVal;
                if (next < 0) next = 0;
                if (next > 999999999) next = 999999999;
                lines[60] = ((int)next).ToString();
            }
            else if (key == "unlockAllWeapons")
            {
                // 24 slots (line 64)
                lines[63] = string.Join(",", Repeat("1", 24));
            }
            else if (key == "unlockAllTrophies")
            {
                GrantRanchSteamAchievements();
                // 16 slots (line 90)
                lines[89] = string.Join(",", Repeat("1", 16));
            }
            else if (key == "unlockAllModes")
            {
                // mode states line 62: 9 values -> set to 2 (unlocked)
                lines[61] = string.Join(",", Repeat("2", 9));
                // feature states line 63: 7 values -> set to 1
                lines[62] = string.Join(",", Repeat("1", 7));
                // unlock garden2 line 69
                lines[68] = "1";
                // seeds unlocked line 70: 18 values
                lines[69] = string.Join(",", Repeat("1", 18));
                // sheep/cow/hen unlocked small arrays
                lines[71] = string.Join(",", Repeat("1", 2));
                lines[73] = string.Join(",", Repeat("1", 2));
                lines[75] = string.Join(",", Repeat("1", 2));
            }
            else if (key == "openProfileFolder")
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir + "\"") { UseShellExecute = true });
                var ok = new Dictionary<string, object>();
                ok["ok"] = true;
                ok["profile"] = RanchProfileName();
                ok["path"] = path;
                return ok;
            }
            else
            {
                throw new Exception("Ação desconhecida: " + key);
            }

            // Keep the exact original bytes before every edit. Never write if backup fails.
            if (RanchRunning())
                throw new Exception("Feche o Battle Ranch antes de alterar o perfil salvo.");
            string backupDir = Path.Combine(Path.GetDirectoryName(path), "MegaTrainer-backups");
            Directory.CreateDirectory(backupDir);
            string backupPath = Path.Combine(backupDir, Path.GetFileName(path) + "." + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + ".bak");
            File.Copy(path, backupPath, false);

            WriteRanchLines(path, lines);
            return ReadRanchProfile();
        }

        private static int GrantSteamAchievements(string mode)
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string helper = Path.Combine(dir, "RanchSteamAchievements.exe");
            string modeDir = Path.Combine(dir, "achievements", mode);
            bool okFiles = File.Exists(Path.Combine(modeDir, "steam_api.dll")) && File.Exists(Path.Combine(modeDir, "steam_appid.txt"));
            bool flatFiles = File.Exists(Path.Combine(dir, "steam_api.dll")) && File.Exists(Path.Combine(dir, "steam_appid.txt"));
            if (!File.Exists(helper) || (!okFiles && !flatFiles))
                throw new Exception("Faltam arquivos de conquistas no trainer. Extraia o pacote completo e abra de novo.");
            var start = new ProcessStartInfo(helper, mode)
            {
                WorkingDirectory = dir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (Process helperProcess = Process.Start(start))
            {
                string output = helperProcess.StandardOutput.ReadToEnd();
                string error = helperProcess.StandardError.ReadToEnd();
                if (!helperProcess.WaitForExit(25000))
                {
                    try { helperProcess.Kill(); } catch { }
                    throw new Exception("A Steam demorou demais para responder.");
                }
                if (helperProcess.ExitCode != 0 || output.IndexOf("ok ", StringComparison.Ordinal) < 0)
                {
                    string message = (error ?? "").Trim();
                    if (message.Length == 0) message = "A Steam não liberou as conquistas. Deixe a Steam aberta.";
                    throw new Exception(message);
                }
                int pos = output.IndexOf("ok ", StringComparison.Ordinal);
                int count = 0;
                int.TryParse(output.Substring(pos + 3).Trim().Split(' ')[0], out count);
                return count;
            }
        }

        private static void GrantRanchSteamAchievements()
        {
            GrantSteamAchievements("ranch");
        }

        private static int GrantFnrSteamAchievements()
        {
            return GrantSteamAchievements("fnr");
        }

        private static string[] Repeat(string value, int count)
        {
            string[] arr = new string[count];
            for (int i = 0; i < count; i++) arr[i] = value;
            return arr;
        }

        private void LaunchGame()
        {
            try
            {
                if (Process.GetProcessesByName("SFB").Length > 0) return;
                try
                {
                    Process.Start(new ProcessStartInfo("steam://rungameid/" + SteamAppId) { UseShellExecute = true });
                    return;
                }
                catch { }
                if (File.Exists(GameExePath))
                {
                    Process.Start(new ProcessStartInfo(GameExePath)
                    {
                        WorkingDirectory = Path.GetDirectoryName(GameExePath),
                        UseShellExecute = true
                    });
                }
            }
            catch { }
        }

        private static readonly string FnrRoot = @"D:\SteamLibrary\steamapps\common\fightnrage";
        private static readonly object FnrLock = new object();
        private const string FnrOriginal = "2af451d626765fcd30a3b55ad34585b44e03391705c041096608d5aa6b20fc87";
        private const string FnrNormal = "f737753f422d9ac4a0191342d91d67217570d35fcdfd7bcfe883b612fb524418";
        private const string FnrGod = "69e978711b001bc4fb33338b9e141a40b6593e8bc586b6895db6e98740de1982";
        private static readonly int[] FnrOffsets = { 2856968, 2856985, 2857019 };

        private static string FnrHash(byte[] data)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }
        private static void FnrFloat(byte[] data, int pos, float value)
        {
            Array.Copy(BitConverter.GetBytes(value), 0, data, pos, 4);
        }
        private static string FnrProfile(byte[] data)
        {
            string hash = FnrHash(data);
            if (hash == FnrOriginal) return "original";
            if (data.Length != 2926592) return "unknown";
            foreach (int pos in FnrOffsets) if (data[pos - 1] != 0x22) return "unknown";
            float hp = BitConverter.ToSingle(data, FnrOffsets[0]);
            float hp2 = BitConverter.ToSingle(data, FnrOffsets[1]);
            float power = BitConverter.ToSingle(data, FnrOffsets[2]);
            if (float.IsNaN(hp) || float.IsNaN(power) || hp != hp2 || hp < 100 || hp > 9999 || Math.Floor(hp) != hp || power < 1 || power > 20 || Math.Floor(power * 2) != power * 2) return "unknown";
            byte[] normalized = (byte[])data.Clone();
            FnrFloat(normalized, FnrOffsets[0], 999); FnrFloat(normalized, FnrOffsets[1], 999); FnrFloat(normalized, FnrOffsets[2], 5);
            hash = FnrHash(normalized);
            return hash == FnrNormal ? "normal" : hash == FnrGod ? "god" : "unknown";
        }
        private static void ApplyFnr(string root, int health, float power, bool god, bool restore)
        {
            lock (FnrLock)
            {
                if (Process.GetProcessesByName("FIGHT_N_RAGE").Length != 0) throw new Exception("Feche Fight'N Rage antes de aplicar alterações.");
                string exe = Path.Combine(root, "FIGHT_N_RAGE.exe");
                string backup = Path.Combine(root, "FIGHT_N_RAGE_original.bak");
                if (!File.Exists(exe)) throw new Exception("Jogo não encontrado no caminho configurado.");
                byte[] current = File.ReadAllBytes(exe);
                string profile = FnrProfile(current);
                if (profile == "unknown") throw new Exception("Versão do jogo não reconhecida. Nenhuma alteração foi feita.");
                if (File.Exists(backup) && FnrHash(File.ReadAllBytes(backup)) != FnrOriginal) throw new Exception("O backup original não é reconhecido. Nenhuma alteração foi feita.");
                if (!File.Exists(backup))
                {
                    if (profile != "original") throw new Exception("Backup original não encontrado. Nenhuma alteração foi feita.");
                    File.WriteAllBytes(backup, current);
                    if (FnrHash(File.ReadAllBytes(backup)) != FnrOriginal) throw new Exception("Falha ao verificar o backup original.");
                }
                byte[] next;
                if (restore) next = File.ReadAllBytes(backup);
                else
                {
                    if (health < 100 || health > 9999 || float.IsNaN(power) || power < 1 || power > 20 || Math.Floor(power * 2) != power * 2) throw new Exception("Use vida de 100 a 9999 e força de 1 a 20 em passos de 0,5.");
                    string template = Path.Combine(root, god ? "FIGHT_N_RAGE_trainer_invincible.exe" : "FIGHT_N_RAGE_trainer_999_5x.exe");
                    if (!File.Exists(template)) throw new Exception("Arquivo base do trainer não encontrado.");
                    next = File.ReadAllBytes(template);
                    if (FnrHash(next) != (god ? FnrGod : FnrNormal)) throw new Exception("Arquivo base do trainer não reconhecido.");
                    FnrFloat(next, FnrOffsets[0], health); FnrFloat(next, FnrOffsets[1], health); FnrFloat(next, FnrOffsets[2], power);
                    if (FnrProfile(next) != (god ? "god" : "normal")) throw new Exception("Falha ao validar perfil. Nenhuma alteração foi feita.");
                }
                string temp = Path.Combine(root, ".mega-fnr-" + Guid.NewGuid().ToString("N") + ".tmp");
                string rollback = Path.Combine(root, "FIGHT_N_RAGE_mega_" + Guid.NewGuid().ToString("N") + ".bak");
                bool replaced = false;
                try
                {
                    File.WriteAllBytes(temp, next);
                    if (FnrHash(File.ReadAllBytes(temp)) != FnrHash(next)) throw new Exception("Falha ao verificar arquivo temporário.");
                    File.Replace(temp, exe, rollback, true); replaced = true;
                    if (FnrHash(File.ReadAllBytes(exe)) != FnrHash(next)) throw new Exception("Falha ao verificar executável alterado.");
                }
                catch
                {
                    if (replaced && File.Exists(rollback)) File.Copy(rollback, exe, true);
                    throw;
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
        }

        private static readonly string Ct2Root = @"D:\SteamLibrary\steamapps\common\Cursed Treasure 2";
        private static readonly object Ct2Lock = new object();

        private static void ApplyCt2(string root, string key)
        {
            lock (Ct2Lock)
            {
                if (Process.GetProcessesByName("Cursed TD2").Length != 0)
                    throw new Exception("Feche o Cursed Treasure 2 antes de alterar os arquivos.");
                string actors = Path.Combine(root, "Actors.xml");
                string mission = Path.Combine(root, "MissionSettings.xml");
                string v5 = Path.Combine(root, "CT2-V5");
                string sourceActors, sourceMission;
                if (key == "restore")
                {
                    string previous = Path.Combine(root, "CT2-Backup-V5");
                    if (File.Exists(Path.Combine(previous, "Actors.xml")) && File.Exists(Path.Combine(previous, "MissionSettings.xml")))
                    {
                        sourceActors = Path.Combine(previous, "Actors.xml");
                        sourceMission = Path.Combine(previous, "MissionSettings.xml");
                    }
                    else
                    {
                        sourceActors = Path.Combine(v5, "Actors-V4.xml");
                        sourceMission = Path.Combine(v5, "MissionSettings-V4.xml");
                    }
                }
                else
                {
                    if (key != "MODERADO" && key != "FORTE" && key != "EXTREMO")
                        throw new Exception("Perfil inválido.");
                    sourceActors = Path.Combine(v5, "Actors-" + key + ".xml");
                    sourceMission = Path.Combine(v5, "MissionSettings-V4.xml");
                }
                if (!File.Exists(Path.Combine(root, "Cursed TD2.exe")) || !File.Exists(actors) || !File.Exists(mission) || !File.Exists(sourceActors) || !File.Exists(sourceMission))
                    throw new Exception("Arquivos do Cursed Treasure 2 ou da V5 não encontrados.");
                byte[] oldActors = File.ReadAllBytes(actors), oldMission = File.ReadAllBytes(mission);
                byte[] newActors = File.ReadAllBytes(sourceActors), newMission = File.ReadAllBytes(sourceMission);
                string backup = Path.Combine(root, "CT2-Mega-Backups", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(backup);
                File.WriteAllBytes(Path.Combine(backup, "Actors.xml"), oldActors);
                File.WriteAllBytes(Path.Combine(backup, "MissionSettings.xml"), oldMission);
                if (key != "restore")
                {
                    string previous = Path.Combine(root, "CT2-Backup-V5");
                    Directory.CreateDirectory(previous);
                    if (!File.Exists(Path.Combine(previous, "Actors.xml"))) File.WriteAllBytes(Path.Combine(previous, "Actors.xml"), oldActors);
                    if (!File.Exists(Path.Combine(previous, "MissionSettings.xml"))) File.WriteAllBytes(Path.Combine(previous, "MissionSettings.xml"), oldMission);
                }
                try
                {
                    File.WriteAllBytes(actors, newActors);
                    File.WriteAllBytes(mission, newMission);
                    if (!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(actors), newActors) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(mission), newMission))
                        throw new Exception("A conferência dos arquivos falhou.");
                }
                catch (Exception ex)
                {
                    try { File.WriteAllBytes(actors, oldActors); File.WriteAllBytes(mission, oldMission); }
                    catch { throw new Exception("Falha ao aplicar. Restaure os arquivos da cópia: " + backup); }
                    throw new Exception("Falha ao aplicar; arquivos anteriores restaurados. " + ex.Message);
                }
            }
        }

                private static string WandBundleDir()
        {
            string inProject = Path.Combine(Program.ProjectDir, "trainers-wand");
            if (Directory.Exists(inProject)) return inProject;
            return Path.Combine(Program.BaseDir, "trainers-wand");
        }

        private static string[] WandCacheDirs()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return new string[]
            {
                Path.Combine(appData, "wemod", "App", "trainers"),
                Path.Combine(appData, "Wand", "App", "trainers")
            };
        }

        private static List<string> WandBundleFiles()
        {
            var list = new List<string>();
            string dir = WandBundleDir();
            if (Directory.Exists(dir))
                foreach (string f in Directory.GetFiles(dir, "Trainer_*.dll"))
                    list.Add(Path.GetFileName(f));
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        private static bool IsWandTrainerName(string name)
        {
            return !string.IsNullOrEmpty(name)
                && name.StartsWith("Trainer_", StringComparison.OrdinalIgnoreCase)
                && name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                && name.IndexOfAny(new char[] { '\\', '/', ':' }) < 0;
        }

        private static Dictionary<string, object> WandSnapshot()
        {
            var files = WandBundleFiles();
            var caches = WandCacheDirs();
            int installed = 0;
            foreach (string name in files)
                foreach (string cache in caches)
                    if (File.Exists(Path.Combine(cache, name))) { installed++; break; }
            bool running = Process.GetProcessesByName("Wand").Length > 0 || Process.GetProcessesByName("WeMod").Length > 0;
            return new Dictionary<string, object>
            {
                { "count", files.Count },
                { "installed", installed },
                { "wandRunning", running }
            };
        }

        private static int InstallWandTrainers(string onlyFile)
        {
            string bundle = WandBundleDir();
            if (!Directory.Exists(bundle)) throw new Exception("Os trainers do Wand não estão neste pacote.");
            var files = new List<string>();
            if (!string.IsNullOrEmpty(onlyFile))
            {
                if (!IsWandTrainerName(onlyFile)) throw new Exception("Nome de trainer inválido.");
                if (!File.Exists(Path.Combine(bundle, onlyFile))) throw new Exception("Trainer não encontrado no pacote.");
                files.Add(onlyFile);
            }
            else files = WandBundleFiles();
            int copied = 0;
            foreach (string cache in WandCacheDirs())
            {
                Directory.CreateDirectory(cache);
                foreach (string name in files)
                {
                    string target = Path.Combine(cache, name);
                    if (File.Exists(target)) continue;
                    File.Copy(Path.Combine(bundle, name), target);
                    copied++;
                }
            }
            return copied;
        }

        private static string OpenWand()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] candidates = new string[]
            {
                Path.Combine(local, "Wand", "Wand.exe"),
                Path.Combine(local, "Wand", "Update.exe"),
                Path.Combine(local, "Wand", "app-12.80.0", "Wand.exe"),
                @"C:\Program Files\Epic Games\Wand\WandLaunch.exe"
            };
            foreach (string exe in candidates)
            {
                if (!File.Exists(exe)) continue;
                try
                {
                    var psi = new ProcessStartInfo(exe)
                    {
                        UseShellExecute = true,
                        WorkingDirectory = Path.GetDirectoryName(exe)
                    };
                    if (Path.GetFileName(exe).Equals("Update.exe", StringComparison.OrdinalIgnoreCase))
                        psi.Arguments = "--processStart \"Wand.exe\"";
                    Process.Start(psi);
                    return exe;
                }
                catch { }
            }
            throw new Exception("Não encontrei o Wand instalado neste PC.");
        }

        private void HandleWandAction(NetworkStream stream, HttpReq req)
        {
            try
            {
                var body = ReadBody(req);
                string action = Convert.ToString(body.ContainsKey("action") ? body["action"] : "install");
                string file = Convert.ToString(body.ContainsKey("file") ? body["file"] : "");
                int copied = 0;
                string launched = "";
                if (action == "install" || action == "installAll" || action == "installFile")
                {
                    copied = InstallWandTrainers(action == "installFile" ? file : null);
                }
                else if (action == "open")
                {
                    launched = OpenWand();
                }
                else if (action == "installAndOpen")
                {
                    copied = InstallWandTrainers(null);
                    launched = OpenWand();
                }
                else throw new Exception("Ação desconhecida.");
                var payload = new Dictionary<string, object>
                {
                    { "ok", true },
                    { "copied", copied },
                    { "launched", launched },
                    { "snapshot", WandSnapshot() }
                };
                WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(payload)));
            }
            catch (Exception ex) { WriteJsonOk(stream, false, ex.Message); }
        }

                private void LaunchById(string id)
        {
            if (id == "wand") { OpenWand(); return; }
            if (string.IsNullOrEmpty(id) || id == "sfb")
            {
                LaunchGame();
                return;
            }
            if (id == "mare")
            {
                OpenUrl("http://127.0.0.1:" + HttpPort + "/play/mare/");
                return;
            }
            if (id == "spec")
            {
                OpenUrl("http://127.0.0.1:" + HttpPort + "/play/spec/?wand=1");
                return;
            }
            if (id == "sobrenatural")
            {
                OpenUrl("http://127.0.0.1:" + HttpPort + "/play/sobrenatural/");
                return;
            }
            if (id == "blade") { OpenUrl("steam://rungameid/1367300"); return; }
            if (id == "fnr") { OpenUrl("steam://rungameid/674520"); return; }
            if (id == "ct2")
            {
                string exe = Path.Combine(Ct2Root, "Cursed TD2.exe");
                if (File.Exists(exe) && Process.GetProcessesByName("Cursed TD2").Length == 0)
                    Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Ct2Root, UseShellExecute = true });
                return;
            }
            if (id == "ranch")
            {
                try
                {
                    if (RanchRunning()) return;
                    OpenUrl("steam://rungameid/" + RanchSteamAppId);
                    return;
                }
                catch { }
                if (File.Exists(RanchExePath))
                    OpenUrl(RanchExePath);
                return;
            }
            if (id.StartsWith("steam-"))
            {
                string appId = id.Substring("steam-".Length);
                OpenUrl("steam://rungameid/" + appId);
            }
        }

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch { }
        }

        private void ScanSteam()
        {
            var roots = new List<string>();
            string vdf = @"C:\Program Files (x86)\Steam\config\libraryfolders.vdf";
            if (!File.Exists(vdf))
                vdf = @"C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf";
            if (File.Exists(vdf))
            {
                foreach (string line in File.ReadAllLines(vdf))
                {
                    string t = line.Trim();
                    if (!t.StartsWith("\"path\"")) continue;
                    string folder = BetweenQuotes(t).Replace("\\\\", "\\");
                    if (folder.Length == 0) continue;
                    string apps = Path.Combine(folder, "steamapps");
                    if (Directory.Exists(apps) && !roots.Contains(apps))
                        roots.Add(apps);
                }
            }
            if (roots.Count == 0)
            {
                roots.Add(@"C:\Program Files (x86)\Steam\steamapps");
                roots.Add(@"D:\SteamLibrary\steamapps");
            }

            var seen = new HashSet<string>();
            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                string[] files;
                try { files = Directory.GetFiles(root, "appmanifest_*.acf"); }
                catch { continue; }
                foreach (string file in files)
                {
                    string appId = "";
                    string name = "";
                    foreach (string line in File.ReadAllLines(file))
                    {
                        string t = line.Trim();
                        if (t.StartsWith("\"appid\"")) appId = BetweenQuotes(t);
                        else if (t.StartsWith("\"name\"")) name = BetweenQuotes(t);
                    }
                    if (appId.Length == 0 || name.Length == 0 || seen.Contains(appId)) continue;
                    if (appId == "228980" || appId == "659300" || appId == "2171290") continue;
                    if (name.IndexOf("Redistributable", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    seen.Add(appId);
                    var item = new Dictionary<string, object>();
                    item["id"] = "steam-" + appId;
                    item["name"] = name;
                    item["kind"] = "steam";
                    item["appId"] = appId;
                    item["running"] = false;
                    item["connected"] = false;
                    _steamGames.Add(item);
                }
            }
            _steamGames.Sort((a, b) => string.Compare(Convert.ToString(a["name"]), Convert.ToString(b["name"]), StringComparison.CurrentCultureIgnoreCase));
        }

        private static string BetweenQuotes(string line)
        {
            int last = line.LastIndexOf('"');
            int prev = last > 0 ? line.LastIndexOf('"', last - 1) : -1;
            if (prev < 0 || last <= prev) return "";
            return line.Substring(prev + 1, last - prev - 1);
        }

        private bool WebConnected(string id)
        {
            lock (_webLock)
            {
                DateTime seen;
                if (!_webSeen.TryGetValue(id, out seen)) return false;
                return (DateTime.UtcNow - seen).TotalSeconds < 3.5;
            }
        }

        private Dictionary<string, object> CopyDict(Dictionary<string, object> source)
        {
            var copy = new Dictionary<string, object>();
            if (source == null) return copy;
            foreach (var kv in source) copy[kv.Key] = kv.Value;
            return copy;
        }

                private Dictionary<string, object> BuildCatalog()
        {
            var games = new List<Dictionary<string, object>>();
            games.Add(Featured("sfb", "Super Farming Boy", "unity", _gameRunning, _bridgeConnected));
            games.Add(Featured("mare", "Mar? Perdida", "web", WebConnected("mare"), WebConnected("mare")));
            bool specOn = WebConnected("spec");
            games.Add(Featured("spec", "Operação Spec Hero", "web", specOn, specOn));
            bool ranchOn = RanchRunning();
            var ranch = Featured("ranch", "Battle Ranch: Pigs vs Plants", "save", ranchOn, ranchOn);
            ranch["snapshot"] = ReadRanchProfile();
            games.Add(ranch);
            bool ct2On = Process.GetProcessesByName("Cursed TD2").Length > 0;
            games.Add(Featured("ct2", "Cursed Treasure 2", "save", ct2On, ct2On));
            bool fnrOn = Process.GetProcessesByName("FIGHT_N_RAGE").Length > 0;
            games.Add(Featured("fnr", "Fight'N Rage", "save", fnrOn, fnrOn));
            bool apocOn = Process.GetProcessesByName("Apocalypse").Length > 0;
            games.Add(Featured("apocalypse", "Apocalypse: Party's Over", "save", apocOn, apocOn));
            bool bladeOn = Process.GetProcessesByName("BladeAssault").Length > 0;
            games.Add(Featured("blade", "Blade Assault", "save", bladeOn, bladeOn));
            games.Add(Featured("sobrenatural", "Sobrenatural: Estradas das Trevas", "web", false, false));
            var wand = Featured("wand", "Trainers do Wand", "save", false, true);
            wand["snapshot"] = WandSnapshot();
            games.Add(wand);
            foreach (var steam in _steamGames)
                games.Add(steam);

            return new Dictionary<string, object> { { "games", games } };
        }

        private Dictionary<string, object> Featured(string id, string name, string kind, bool running, bool connected)
        {
            var item = new Dictionary<string, object>();
            item["id"] = id;
            item["name"] = name;
            item["kind"] = kind;
            item["running"] = running;
            item["connected"] = connected;
            lock (_webLock)
            {
                Dictionary<string, object> snap;
                Dictionary<string, object> desired;
                item["snapshot"] = _webState.TryGetValue(id, out snap) ? CopyDict(snap) : new Dictionary<string, object>();
                item["desired"] = _webDesired.TryGetValue(id, out desired) ? CopyDict(desired) : new Dictionary<string, object>();
            }
            return item;
        }

        private Dictionary<string, object> ReadBody(HttpReq req)
        {
            try
            {
                if (req == null || string.IsNullOrWhiteSpace(req.Body))
                    return new Dictionary<string, object>();
                return _json.Deserialize<Dictionary<string, object>>(req.Body) ?? new Dictionary<string, object>();
            }
            catch
            {
                return new Dictionary<string, object>();
            }
        }

        private void HandleWebSync(NetworkStream stream, HttpReq req)
        {
            var body = ReadBody(req);
            string game = Convert.ToString(body.ContainsKey("game") ? body["game"] : "");
            if (game != "mare" && game != "spec")
            {
                WriteJsonOk(stream, false, "jogo sem ponte");
                return;
            }
            var state = body.ContainsKey("state") ? body["state"] as Dictionary<string, object> : null;
            List<Dictionary<string, object>> actions;
            Dictionary<string, object> desired;
            lock (_webLock)
            {
                if (!_webDesired.ContainsKey(game))
                    _webDesired[game] = new Dictionary<string, object>();
                _webState[game] = state ?? new Dictionary<string, object>();
                _webSeen[game] = DateTime.UtcNow;
                if (!_webActions.TryGetValue(game, out actions))
                    actions = new List<Dictionary<string, object>>();
                _webActions[game] = new List<Dictionary<string, object>>();
                desired = CopyDict(_webDesired[game]);
            }
            var payload = new Dictionary<string, object>
            {
                { "ok", true },
                { "desired", desired },
                { "actions", actions }
            };
            WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(payload)));
        }

        private void HandleWebCmd(NetworkStream stream, HttpReq req)
        {
            var body = ReadBody(req);
            string game = Convert.ToString(body.ContainsKey("game") ? body["game"] : "");
            string kind = Convert.ToString(body.ContainsKey("kind") ? body["kind"] : "");
            string key = Convert.ToString(body.ContainsKey("key") ? body["key"] : "");
            if ((game != "mare" && game != "spec") || key.Length == 0)
            {
                WriteJsonOk(stream, false, "comando incompleto");
                return;
            }
            bool chimeOn = true;
            lock (_webLock)
            {
                if (!_webDesired.ContainsKey(game))
                    _webDesired[game] = new Dictionary<string, object>();
                if (kind == "action")
                {
                    if (!_webActions.ContainsKey(game))
                        _webActions[game] = new List<Dictionary<string, object>>();
                    var act = new Dictionary<string, object>();
                    act["key"] = key;
                    int intVal = 0;
                    if (body.ContainsKey("intVal"))
                    {
                        try { intVal = Convert.ToInt32(body["intVal"]); } catch { intVal = 0; }
                    }
                    act["intVal"] = intVal;
                    _webActions[game].Add(act);
                }
                else if (kind == "number")
                {
                    float val = 1f;
                    if (body.ContainsKey("floatVal"))
                    {
                        try { val = Convert.ToSingle(body["floatVal"], System.Globalization.CultureInfo.InvariantCulture); } catch { val = 1f; }
                    }
                    _webDesired[game][key] = val;
                }
                else
                {
                    bool val = body.ContainsKey("boolVal") && Convert.ToBoolean(body["boolVal"]);
                    _webDesired[game][key] = val;
                    chimeOn = val;
                }
            }
            PlayChimeForMod(chimeOn);
            WriteJsonOk(stream, true, "");
        }

        private void ServePlay(NetworkStream stream, string path)
        {
            string rest = path.Substring("/play/".Length).Replace('\\', '/');
            int slash = rest.IndexOf('/');
            string id = slash >= 0 ? rest.Substring(0, slash) : rest;
            string rel = slash >= 0 ? rest.Substring(slash + 1) : "";
            if (rel.Length == 0) rel = "index.html";

            string root = null;
            if (id == "mare") root = @"C:\Users\luis\OpenBot\Shared\mare-perdida\dist";
            else if (id == "spec") root = @"C:\Users\luis\OpenBot\Shared\Operacao-Spec-Hero\dist\client";
            else if (id == "sobrenatural") root = @"C:\Users\luis\OpenBot\Shared\Sobrenatural-Estrada-das-Trevas\dist";
            if (root == null || !Directory.Exists(root))
            {
                WriteHttpResponse(stream, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Jogo não encontrado"));
                return;
            }

            string rootFull = Path.GetFullPath(root);
            if (!rootFull.EndsWith(Path.DirectorySeparatorChar.ToString()))
                rootFull += Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(Path.Combine(rootFull, rel.Replace('/', Path.DirectorySeparatorChar)));
            if (!full.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
            {
                WriteHttpResponse(stream, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Not Found"));
                return;
            }
            WriteHttpResponse(stream, 200, GetMimeType(full), File.ReadAllBytes(full));
        }

        private void HttpLoop()
        {
            while (_running)
            {
                try
                {
                    var client = _httpListener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(_ => HandleHttpClient(client));
                }
                catch
                {
                    if (!_running) break;
                    Thread.Sleep(40);
                }
            }
        }

        private void HandleHttpClient(TcpClient client)
        {
            try
            {
                using (client)
                using (var stream = client.GetStream())
                {
                    client.ReceiveTimeout = 3000;
                    var req = ReadHttpRequest(stream);
                    if (req == null) return;

                    if (req.Method == "OPTIONS")
                    {
                        WriteHttpResponse(stream, 204, "text/plain", new byte[0]);
                        return;
                    }

                    if (req.Method == "GET" && req.Path == "/api/catalog")
                    {
                        WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(BuildCatalog())));
                        return;
                    }

                    if (req.Method == "GET" && req.Path == "/api/wand/trainers")
                    {
                        var files = WandBundleFiles();
                        var caches = WandCacheDirs();
                        var rows = new List<Dictionary<string, object>>();
                        foreach (string name in files)
                        {
                            string full = Path.Combine(WandBundleDir(), name);
                            bool installed = false;
                            foreach (string cache in caches)
                                if (File.Exists(Path.Combine(cache, name))) { installed = true; break; }
                            rows.Add(new Dictionary<string, object>
                            {
                                { "file", name },
                                { "size", new FileInfo(full).Length },
                                { "installed", installed }
                            });
                        }
                        WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(new Dictionary<string, object> { { "ok", true }, { "files", rows }, { "snapshot", WandSnapshot() } })));
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/wand/action")
                    {
                        HandleWandAction(stream, req);
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/web/sync")
                    {
                        HandleWebSync(stream, req);
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/web/cmd")
                    {
                        HandleWebCmd(stream, req);
                        return;
                    }

                    if (req.Method == "GET" && req.Path == "/api/ranch/state")
                    {
                        var snap = ReadRanchProfile();
                        snap["ok"] = true;
                        WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(snap)));
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/apocalypse/action")
                    {
                        try { var body=ReadBody(req); string key=Convert.ToString(body.ContainsKey("key")?body["key"]:"");
                            string message=key=="install"?ApocalypseTrainer.Install():key=="restore"?ApocalypseTrainer.Restore():ApocalypseTrainer.Command(key);
                            WriteHttpResponse(stream,200,"application/json; charset=utf-8",Encoding.UTF8.GetBytes(_json.Serialize(new Dictionary<string,object>{{"ok",true},{"message",message}})));
                        } catch(Exception ex){WriteJsonOk(stream,false,ex.Message);} return;
                    }
                    if (req.Method == "POST" && req.Path == "/api/blade/action")
                    {
                        try {
                            var body = ReadBody(req); string key = Convert.ToString(body.ContainsKey("key") ? body["key"] : "");
                            string message = key == "install" ? BladeTrainer.Install() : key == "restore" ? BladeTrainer.Restore() : BladeTrainer.Command(key);
                            WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(new Dictionary<string, object> { { "ok", true }, { "message", message } })));
                        } catch (Exception ex) { WriteJsonOk(stream, false, ex.Message); }
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/fnr/action")
                    {
                        try
                        {
                            var body = ReadBody(req);
                            bool achievements = body.ContainsKey("achievements") && Convert.ToBoolean(body["achievements"]);
                            if (achievements)
                            {
                                int unlocked = GrantFnrSteamAchievements();
                                WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(new Dictionary<string, object> { { "ok", true }, { "unlocked", unlocked } })));
                                return;
                            }
                            bool restore = body.ContainsKey("restore") && Convert.ToBoolean(body["restore"]);
                            int health = restore ? 999 : Convert.ToInt32(body["health"]);
                            float power = restore ? 5 : Convert.ToSingle(body["power"], System.Globalization.CultureInfo.InvariantCulture);
                            bool god = !restore && body.ContainsKey("god") && Convert.ToBoolean(body["god"]);
                            ApplyFnr(FnrRoot, health, power, god, restore);
                            WriteJsonOk(stream, true, "");
                        }
                        catch (Exception ex) { WriteJsonOk(stream, false, ex.Message); }
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/ct2/action")
                    {
                        try
                        {
                            var body = ReadBody(req);
                            ApplyCt2(Ct2Root, Convert.ToString(body.ContainsKey("key") ? body["key"] : ""));
                            WriteJsonOk(stream, true, "Perfil aplicado. Abra o jogo e inicie uma nova missão.");
                        }
                        catch (Exception ex) { WriteJsonOk(stream, false, ex.Message); }
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/ranch/action")
                    {
                        var body = ReadBody(req);
                        string key = Convert.ToString(body.ContainsKey("key") ? body["key"] : "");
                        int intVal = body.ContainsKey("intVal") ? Convert.ToInt32(body["intVal"]) : 0;
                        try
                        {
                            var snap = ApplyRanchAction(key, intVal);
                            PlayChimeForMod(true);
                            var payload = new Dictionary<string, object>();
                            payload["ok"] = true;
                            payload["snapshot"] = snap;
                            WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(payload)));
                        }
                        catch (Exception ex)
                        {
                            WriteJsonOk(stream, false, ex.Message);
                        }
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/ranch/live-money")
                    {
                        try
                        {
                            var body = ReadBody(req);
                            string kind = Convert.ToString(body.ContainsKey("kind") ? body["kind"] : "add1000");
                            Dictionary<string, object> result;
                            if (kind == "oneHit")
                            {
                                bool enabled = body.ContainsKey("enabled") && Convert.ToBoolean(body["enabled"]);
                                SetRanchOneHit(enabled);
                                result = new Dictionary<string, object> { { "ok", true }, { "enabled", RanchOneHitEnabled } };
                            }
                            else if (kind == "fast")
                            {
                                bool enabled = body.ContainsKey("enabled") && Convert.ToBoolean(body["enabled"]);
                                SetRanchFast(enabled);
                                result = new Dictionary<string, object> { { "ok", true }, { "enabled", RanchFastEnabled } };
                            }
                            else if (kind == "waterAuto")
                            {
                                bool enabled = body.ContainsKey("enabled") && Convert.ToBoolean(body["enabled"]);
                                SetRanchAutoWater(enabled);
                                result = new Dictionary<string, object> { { "ok", true }, { "enabled", RanchAutoWaterEnabled } };
                            }
                            else if (kind == "grow")
                                result = GrowRanchPlants();
                            else if (kind == "auto")
                            {
                                bool enabled = body.ContainsKey("enabled") && Convert.ToBoolean(body["enabled"]);
                                SetRanchAutoMoney(enabled);
                                result = new Dictionary<string, object> { { "ok", true }, { "enabled", RanchAutoMoneyEnabled } };
                            }
                            else
                            {
                                int amount = kind == "add1000" || kind == "score1000" ? 1000 : kind == "add10000" || kind == "score10000" ? 10000 : kind == "max" ? 9999999 : 0;
                                if (amount == 0) throw new Exception("Comando de dinheiro desconhecido.");
                                result = kind.StartsWith("score") ? AddRanchLiveScore(amount) : AddRanchLiveMoney(amount);
                            }
                            PlayChimeForMod(true);
                            WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(result)));
                        }
                        catch (Exception ex) { WriteJsonOk(stream, false, ex.Message); }
                        return;
                    }

                    if (req.Method == "GET" && req.Path.StartsWith("/play/"))
                    {
                        ServePlay(stream, req.Path);
                        return;
                    }

                    if (req.Method == "GET" && req.Path == "/api/state")
                    {
                        var bridge = ParseBridgeState();
                        TrainerConfig cfgCopy;
                        lock (_cfgLock) { cfgCopy = _config; }
                        var payload = new Dictionary<string, object>
                        {
                            { "gameRunning", _gameRunning },
                            { "bridgeConnected", _bridgeConnected },
                            { "injectError", _lastInjectError },
                            { "gameExists", File.Exists(GameExePath) },
                            { "bridge", bridge },
                            { "config", cfgCopy }
                        };
                        WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_json.Serialize(payload)));
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/launch")
                    {
                        var body = ReadBody(req);
                        string id = Convert.ToString(body.ContainsKey("id") ? body["id"] : "sfb");
                        LaunchById(id);
                        WriteJsonOk(stream, true, "");
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/inject")
                    {
                        var procs = Process.GetProcessesByName("SFB");
                        if (procs.Length > 0 && !_bridgeConnected)
                            TryInjectIntoGame(procs[0]);
                        WriteJsonOk(stream, _bridgeConnected, _lastInjectError);
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/toggle")
                    {
                        var body = _json.Deserialize<Dictionary<string, object>>(req.Body) ?? new Dictionary<string, object>();
                        string key = Convert.ToString(body.ContainsKey("key") ? body["key"] : "");
                        bool val = body.ContainsKey("value") && Convert.ToBoolean(body["value"]);
                        SaveToggleIfEnabled(key, val);
                        string resp = SendBridgeCommand("{\"cmd\":\"set_toggle\",\"key\":\"" + EscapeJson(key) + "\",\"boolVal\":" + (val ? "true" : "false") + "}");
                        PlayChimeForMod(val);
                        WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(resp ?? "{\"ok\":false}"));
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/number")
                    {
                        var body = _json.Deserialize<Dictionary<string, object>>(req.Body) ?? new Dictionary<string, object>();
                        string key = Convert.ToString(body.ContainsKey("key") ? body["key"] : "");
                        float val = body.ContainsKey("value") ? Convert.ToSingle(body["value"], System.Globalization.CultureInfo.InvariantCulture) : 1.0f;
                        SaveToggleIfEnabled(key, val);
                        string resp = SendBridgeCommand("{\"cmd\":\"set_number\",\"key\":\"" + EscapeJson(key) + "\",\"floatVal\":" + val.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "}");
                        PlayChimeForMod(true);
                        WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(resp ?? "{\"ok\":false}"));
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/action")
                    {
                        var body = _json.Deserialize<Dictionary<string, object>>(req.Body) ?? new Dictionary<string, object>();
                        string key = Convert.ToString(body.ContainsKey("key") ? body["key"] : "");
                        int intVal = body.ContainsKey("intVal") ? Convert.ToInt32(body["intVal"]) : 0;
                        string strVal = body.ContainsKey("strVal") ? Convert.ToString(body["strVal"]) : "";
                        string resp = SendBridgeCommand("{\"cmd\":\"action\",\"key\":\"" + EscapeJson(key) + "\",\"intVal\":" + intVal + ",\"strVal\":\"" + EscapeJson(strVal) + "\"}");
                        PlayChimeForMod(true);
                        WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(resp ?? "{\"ok\":false}"));
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/reset")
                    {
                        lock (_cfgLock)
                        {
                            _config.toggles.Clear();
                            SaveConfigInternal();
                        }
                        string resp = SendBridgeCommand("{\"cmd\":\"reset_all\"}");
                        PlayChimeForMod(false);
                        WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(resp ?? "{\"ok\":true}"));
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/chime")
                    {
                        PlayChimeForMod(true);
                        WriteJsonOk(stream, true, "");
                        return;
                    }

                    if (req.Method == "POST" && req.Path == "/api/config")
                    {
                        var body = _json.Deserialize<Dictionary<string, object>>(req.Body) ?? new Dictionary<string, object>();
                        bool hotkeysChanged = false;
                        lock (_cfgLock)
                        {
                            if (body.ContainsKey("saveMods"))
                                _config.saveMods = Convert.ToBoolean(body["saveMods"]);
                            if (body.ContainsKey("modSound"))
                                _config.modSound = Convert.ToBoolean(body["modSound"]);
                            if (body.ContainsKey("pinned"))
                            {
                                var arr = body["pinned"] as System.Collections.ArrayList;
                                if (arr != null)
                                {
                                    _config.pinned = new List<string>();
                                    foreach (var item in arr) _config.pinned.Add(Convert.ToString(item));
                                }
                            }
                            if (body.ContainsKey("hotkeys"))
                            {
                                var map = body["hotkeys"] as Dictionary<string, object>;
                                if (map != null)
                                {
                                    foreach (var kv in map)
                                        _config.hotkeys[kv.Key] = Convert.ToString(kv.Value);
                                    hotkeysChanged = true;
                                }
                            }
                            SaveConfigInternal();
                        }
                        if (hotkeysChanged)
                        {
                            _hotkeyWindow.BeginInvoke(new Action(RegisterConfiguredHotkeys));
                        }
                        WriteJsonOk(stream, true, "");
                        return;
                    }

                    // Static files
                    string relPath = req.Path == "/" ? "index.html" : req.Path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                    string fullPath = Path.GetFullPath(Path.Combine(_uiDir, relPath));
                    if (!fullPath.StartsWith(_uiDir, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
                    {
                        WriteHttpResponse(stream, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Not Found"));
                        return;
                    }

                    byte[] fileBytes = File.ReadAllBytes(fullPath);
                    WriteHttpResponse(stream, 200, GetMimeType(fullPath), fileBytes);
                }
            }
            catch { }
        }

        private void WriteJsonOk(NetworkStream stream, bool ok, string err)
        {
            string json = "{\"ok\":" + (ok ? "true" : "false") + ",\"error\":\"" + EscapeJson(err ?? "") + "\"}";
            WriteHttpResponse(stream, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json));
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }

        private static string GetMimeType(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            switch (ext)
            {
                case ".html": return "text/html; charset=utf-8";
                case ".css": return "text/css; charset=utf-8";
                case ".js": return "application/javascript; charset=utf-8";
                case ".json": return "application/json; charset=utf-8";
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".svg": return "image/svg+xml";
                case ".webp": return "image/webp";
                case ".gif": return "image/gif";
                case ".ico": return "image/x-icon";
                case ".wasm": return "application/wasm";
                case ".glb": return "model/gltf-binary";
                case ".woff": return "font/woff";
                case ".woff2": return "font/woff2";
                default: return "application/octet-stream";
            }
        }

        private sealed class HttpReq
        {
            public string Method;
            public string Path;
            public string Body;
        }

        private static HttpReq ReadHttpRequest(NetworkStream stream)
        {
            var ms = new MemoryStream();
            var buf = new byte[4096];
            int headerEnd = -1;
            int total = 0;
            while (total < 65536)
            {
                int n = stream.Read(buf, 0, buf.Length);
                if (n <= 0) break;
                ms.Write(buf, 0, n);
                total += n;
                var arr = ms.ToArray();
                headerEnd = FindHeaderEnd(arr);
                if (headerEnd >= 0) break;
            }
            if (headerEnd < 0) return null;

            var all = ms.ToArray();
            string headerText = Encoding.ASCII.GetString(all, 0, headerEnd);
            string[] lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
            if (lines.Length == 0) return null;

            string[] parts = lines[0].Split(' ');
            if (parts.Length < 2) return null;

            string method = parts[0].ToUpperInvariant();
            string rawPath = parts[1];
            int qIdx = rawPath.IndexOf('?');
            if (qIdx >= 0) rawPath = rawPath.Substring(0, qIdx);

            int contentLength = 0;
            for (int i = 1; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon > 0)
                {
                    string hName = lines[i].Substring(0, colon).Trim();
                    if (hName.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                        int.TryParse(lines[i].Substring(colon + 1).Trim(), out contentLength);
                }
            }

            int bodyOffset = headerEnd + 4;
            int haveBody = all.Length - bodyOffset;
            if (contentLength > haveBody && contentLength < 1048576)
            {
                int remaining = contentLength - haveBody;
                while (remaining > 0)
                {
                    int n = stream.Read(buf, 0, Math.Min(buf.Length, remaining));
                    if (n <= 0) break;
                    ms.Write(buf, 0, n);
                    remaining -= n;
                }
                all = ms.ToArray();
            }

            string body = "";
            if (contentLength > 0 && all.Length >= bodyOffset + contentLength)
                body = Encoding.UTF8.GetString(all, bodyOffset, contentLength);

            return new HttpReq { Method = method, Path = rawPath, Body = body };
        }

        private static int FindHeaderEnd(byte[] b)
        {
            for (int i = 0; i <= b.Length - 4; i++)
            {
                if (b[i] == 13 && b[i + 1] == 10 && b[i + 2] == 13 && b[i + 3] == 10)
                    return i;
            }
            return -1;
        }

        private static void WriteHttpResponse(NetworkStream stream, int code, string contentType, byte[] body)
        {
            string status = code == 200 ? "200 OK" : code == 204 ? "204 No Content" : "404 Not Found";
            string headers = "HTTP/1.1 " + status + "\r\n" +
                             "Content-Type: " + contentType + "\r\n" +
                             "Content-Length: " + body.Length + "\r\n" +
                             "Cache-Control: no-store\r\n" +
                             "Access-Control-Allow-Origin: *\r\n" +
                             "Access-Control-Allow-Methods: GET, POST, OPTIONS\r\n" +
                             "Access-Control-Allow-Headers: Content-Type\r\n" +
                             "Connection: close\r\n\r\n";
            byte[] hBytes = Encoding.ASCII.GetBytes(headers);
            stream.Write(hBytes, 0, hBytes.Length);
            stream.Write(body, 0, body.Length);
        }
    }

    internal sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly Action<string> _onHotkey;
        private readonly Dictionary<int, string> _idToAction = new Dictionary<int, string>();

        public HotkeyWindow(Action<string> onHotkey)
        {
            _onHotkey = onHotkey;
            CreateHandle(new CreateParams());
        }

        public void RegisterAll(Dictionary<string, string> actionToKey)
        {
            UnregisterAll();
            int id = 100;
            foreach (var kv in actionToKey)
            {
                uint mods, vk;
                if (TryParseShortcut(kv.Value, out mods, out vk))
                {
                    if (RegisterHotKey(Handle, id, mods, vk))
                    {
                        _idToAction[id] = kv.Key;
                        id++;
                    }
                }
            }
        }

        private void UnregisterAll()
        {
            foreach (var id in _idToAction.Keys)
            {
                UnregisterHotKey(Handle, id);
            }
            _idToAction.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                string actionId;
                if (_idToAction.TryGetValue(id, out actionId) && _onHotkey != null)
                {
                    _onHotkey(actionId);
                }
            }
            base.WndProc(ref m);
        }

        public void BeginInvoke(Action a)
        {
            if (a != null) a();
        }

        private static bool TryParseShortcut(string shortcut, out uint mods, out uint vk)
        {
            mods = 0x4000; // MOD_NOREPEAT
            vk = 0;
            if (string.IsNullOrWhiteSpace(shortcut)) return false;
            var parts = shortcut.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in parts)
            {
                string p = raw.Trim().ToUpperInvariant();
                if (p == "CTRL" || p == "CONTROL") mods |= 0x0002;
                else if (p == "ALT") mods |= 0x0001;
                else if (p == "SHIFT") mods |= 0x0004;
                else
                {
                    Keys k;
                    if (Enum.TryParse(p, true, out k))
                    {
                        vk = (uint)k;
                    }
                    else if (p.Length == 1 && char.IsDigit(p[0]))
                    {
                        vk = (uint)p[0];
                    }
                }
            }
            return vk != 0;
        }

        public void Dispose()
        {
            UnregisterAll();
            DestroyHandle();
        }
    }

    internal static class MonoInjector
    {
        private const uint PROCESS_ALL_ACCESS = 0x1F0FFF;
        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_READWRITE = 0x04;
        private const uint PAGE_EXECUTE_READWRITE = 0x40;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProc, IntPtr addr, UIntPtr size, uint allocType, uint protect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr hProc, IntPtr addr, UIntPtr size, uint freeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProc, IntPtr baseAddr, byte[] buf, UIntPtr size, out UIntPtr written);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr hProc, IntPtr baseAddr, byte[] buf, UIntPtr size, out UIntPtr read);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateRemoteThread(IntPtr hProc, IntPtr attr, UIntPtr stack, IntPtr start, IntPtr param, uint flags, out uint tid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr h, uint ms);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeThread(IntPtr h, out uint exitCode);

        public static bool Inject(Process proc, string dllPath, out string error)
        {
            error = "";
            string monoLocalPath = null;
            IntPtr monoRemoteBase = IntPtr.Zero;

            foreach (ProcessModule mod in proc.Modules)
            {
                if (mod.ModuleName.IndexOf("mono", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    mod.ModuleName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    monoLocalPath = mod.FileName;
                    monoRemoteBase = mod.BaseAddress;
                    break;
                }
            }

            if (monoRemoteBase == IntPtr.Zero || string.IsNullOrEmpty(monoLocalPath))
            {
                error = "Módulo Mono ainda não carregado em SFB.exe.";
                return false;
            }

            var exports = ReadPeExports(monoLocalPath);
            string[] needed =
            {
                "mono_get_root_domain",
                "mono_thread_attach",
                "mono_image_open_from_data",
                "mono_assembly_load_from_full",
                "mono_assembly_get_image",
                "mono_class_from_name",
                "mono_class_get_method_from_name",
                "mono_runtime_invoke"
            };

            var addrs = new ulong[needed.Length];
            for (int i = 0; i < needed.Length; i++)
            {
                uint rva;
                if (!exports.TryGetValue(needed[i], out rva))
                {
                    error = "Export Mono ausente: " + needed[i];
                    return false;
                }
                addrs[i] = (ulong)monoRemoteBase.ToInt64() + rva;
            }

            byte[] dllBytes = File.ReadAllBytes(dllPath);
            IntPtr hProc = OpenProcess(PROCESS_ALL_ACCESS, false, proc.Id);
            if (hProc == IntPtr.Zero)
            {
                error = "OpenProcess falhou (" + Marshal.GetLastWin32Error() + ").";
                return false;
            }

            IntPtr remoteDll = IntPtr.Zero;
            IntPtr remoteStrings = IntPtr.Zero;
            IntPtr remoteCtx = IntPtr.Zero;
            IntPtr remoteStub = IntPtr.Zero;

            try
            {
                remoteDll = AllocAndWrite(hProc, dllBytes, PAGE_READWRITE);
                if (remoteDll == IntPtr.Zero) { error = "VirtualAllocEx DLL falhou."; return false; }

                byte[] sEmpty = Encoding.ASCII.GetBytes("\0");
                byte[] sNs = Encoding.ASCII.GetBytes("SfbTrainer\0");
                byte[] sCls = Encoding.ASCII.GetBytes("Loader\0");
                byte[] sMth = Encoding.ASCII.GetBytes("Init\0");
                byte[] strBlob = new byte[sEmpty.Length + sNs.Length + sCls.Length + sMth.Length];
                int o0 = 0; Buffer.BlockCopy(sEmpty, 0, strBlob, o0, sEmpty.Length);
                int o1 = o0 + sEmpty.Length; Buffer.BlockCopy(sNs, 0, strBlob, o1, sNs.Length);
                int o2 = o1 + sNs.Length; Buffer.BlockCopy(sCls, 0, strBlob, o2, sCls.Length);
                int o3 = o2 + sCls.Length; Buffer.BlockCopy(sMth, 0, strBlob, o3, sMth.Length);

                remoteStrings = AllocAndWrite(hProc, strBlob, PAGE_READWRITE);
                if (remoteStrings == IntPtr.Zero) { error = "VirtualAllocEx strings falhou."; return false; }

                byte[] ctx = new byte[0x90];
                for (int i = 0; i < 8; i++) WriteU64(ctx, i * 8, addrs[i]);
                WriteU64(ctx, 0x40, (ulong)remoteDll.ToInt64());
                WriteU64(ctx, 0x48, (ulong)dllBytes.Length);
                WriteU64(ctx, 0x50, (ulong)remoteStrings.ToInt64() + (ulong)o0);
                WriteU64(ctx, 0x58, (ulong)remoteStrings.ToInt64() + (ulong)o1);
                WriteU64(ctx, 0x60, (ulong)remoteStrings.ToInt64() + (ulong)o2);
                WriteU64(ctx, 0x68, (ulong)remoteStrings.ToInt64() + (ulong)o3);

                remoteCtx = AllocAndWrite(hProc, ctx, PAGE_READWRITE);
                if (remoteCtx == IntPtr.Zero) { error = "VirtualAllocEx ctx falhou."; return false; }

                byte[] stub = BuildX64Stub();
                remoteStub = AllocAndWrite(hProc, stub, PAGE_EXECUTE_READWRITE);
                if (remoteStub == IntPtr.Zero) { error = "VirtualAllocEx stub falhou."; return false; }

                uint tid;
                IntPtr hThread = CreateRemoteThread(hProc, IntPtr.Zero, UIntPtr.Zero, remoteStub, remoteCtx, 0, out tid);
                if (hThread == IntPtr.Zero)
                {
                    error = "CreateRemoteThread falhou (" + Marshal.GetLastWin32Error() + ").";
                    return false;
                }

                uint wait = WaitForSingleObject(hThread, 5000);
                uint exitCode = 0;
                GetExitCodeThread(hThread, out exitCode);
                CloseHandle(hThread);

                byte[] outCtx = new byte[0x90];
                UIntPtr read;
                ReadProcessMemory(hProc, remoteCtx, outCtx, (UIntPtr)outCtx.Length, out read);
                int status = BitConverter.ToInt32(outCtx, 0x70);
                ulong exc = BitConverter.ToUInt64(outCtx, 0x78);
                uint step = BitConverter.ToUInt32(outCtx, 0x80);

                if (wait != 0 || exitCode == 0 || exc != 0)
                {
                    error = string.Format("Mono stub falhou: wait={0} exit={1} step={2} status={3} exc=0x{4:X}", wait, exitCode, step, status, exc);
                    return false;
                }
                return true;
            }
            finally
            {
                if (remoteStub != IntPtr.Zero) VirtualFreeEx(hProc, remoteStub, UIntPtr.Zero, MEM_RELEASE);
                if (remoteCtx != IntPtr.Zero) VirtualFreeEx(hProc, remoteCtx, UIntPtr.Zero, MEM_RELEASE);
                if (remoteStrings != IntPtr.Zero) VirtualFreeEx(hProc, remoteStrings, UIntPtr.Zero, MEM_RELEASE);
                if (remoteDll != IntPtr.Zero) VirtualFreeEx(hProc, remoteDll, UIntPtr.Zero, MEM_RELEASE);
                CloseHandle(hProc);
            }
        }

        private static IntPtr AllocAndWrite(IntPtr hProc, byte[] data, uint protect)
        {
            IntPtr mem = VirtualAllocEx(hProc, IntPtr.Zero, (UIntPtr)data.Length, MEM_COMMIT | MEM_RESERVE, protect);
            if (mem == IntPtr.Zero) return IntPtr.Zero;
            UIntPtr written;
            if (!WriteProcessMemory(hProc, mem, data, (UIntPtr)data.Length, out written))
            {
                VirtualFreeEx(hProc, mem, UIntPtr.Zero, MEM_RELEASE);
                return IntPtr.Zero;
            }
            return mem;
        }

        private static void WriteU64(byte[] buf, int offset, ulong val)
        {
            byte[] b = BitConverter.GetBytes(val);
            Buffer.BlockCopy(b, 0, buf, offset, 8);
        }

        private static byte[] BuildX64Stub()
        {
            var c = new List<byte>();
            var failFixups = new List<int>();
            var doneFixups = new List<int>();

            Action<byte[]> emit = bs => c.AddRange(bs);
            Action<uint> emitStep = step =>
            {
                // mov dword ptr [rbx+0x80], step
                emit(new byte[] { 0xC7, 0x83, 0x80, 0x00, 0x00, 0x00 });
                emit(BitConverter.GetBytes(step));
            };
            Action emitJzFail = () =>
            {
                // test rax, rax; jz rel32
                emit(new byte[] { 0x48, 0x85, 0xC0, 0x0F, 0x84 });
                failFixups.Add(c.Count);
                emit(new byte[] { 0, 0, 0, 0 });
            };

            // Prologue: push rbx; push r12; sub rsp, 0x28  (ret=8 + 16 + 40 = 64 -> aligned!)
            emit(new byte[] { 0x53, 0x41, 0x54, 0x48, 0x83, 0xEC, 0x28 });
            // mov rbx, rcx
            emit(new byte[] { 0x48, 0x89, 0xCB });

            // 1: mono_get_root_domain()
            emit(new byte[] { 0xFF, 0x13 }); // call qword ptr [rbx]
            emitJzFail();
            emit(new byte[] { 0x49, 0x89, 0xC4 }); // mov r12, rax
            emitStep(1);

            // 2: mono_thread_attach(domain)
            emit(new byte[] { 0x4C, 0x89, 0xE1 }); // mov rcx, r12
            emit(new byte[] { 0xFF, 0x53, 0x08 }); // call [rbx+0x08]
            emitStep(2);

            // 3: mono_image_open_from_data(data, len, 1, &status)
            emit(new byte[] { 0x48, 0x8B, 0x4B, 0x40 }); // mov rcx, [rbx+0x40]
            emit(new byte[] { 0x48, 0x8B, 0x53, 0x48 }); // mov rdx, [rbx+0x48]
            emit(new byte[] { 0x41, 0xB8, 0x01, 0x00, 0x00, 0x00 }); // mov r8d, 1
            emit(new byte[] { 0x4C, 0x8D, 0x4B, 0x70 }); // lea r9, [rbx+0x70]
            emit(new byte[] { 0xFF, 0x53, 0x10 }); // call [rbx+0x10]
            emitJzFail();
            emit(new byte[] { 0x49, 0x89, 0xC4 }); // mov r12, rax
            emitStep(3);

            // 4: mono_assembly_load_from_full(image, "", &status, 0)
            emit(new byte[] { 0x4C, 0x89, 0xE1 }); // mov rcx, r12
            emit(new byte[] { 0x48, 0x8B, 0x53, 0x50 }); // mov rdx, [rbx+0x50]
            emit(new byte[] { 0x4C, 0x8D, 0x43, 0x70 }); // lea r8, [rbx+0x70]
            emit(new byte[] { 0x45, 0x31, 0xC9 }); // xor r9d, r9d
            emit(new byte[] { 0xFF, 0x53, 0x18 }); // call [rbx+0x18]
            emitJzFail();
            emit(new byte[] { 0x49, 0x89, 0xC4 }); // mov r12, rax
            emitStep(4);

            // 5: mono_assembly_get_image(assembly)
            emit(new byte[] { 0x4C, 0x89, 0xE1 }); // mov rcx, r12
            emit(new byte[] { 0xFF, 0x53, 0x20 }); // call [rbx+0x20]
            emitJzFail();
            emit(new byte[] { 0x49, 0x89, 0xC4 }); // mov r12, rax
            emitStep(5);

            // 6: mono_class_from_name(image, ns, cls)
            emit(new byte[] { 0x4C, 0x89, 0xE1 }); // mov rcx, r12
            emit(new byte[] { 0x48, 0x8B, 0x53, 0x58 }); // mov rdx, [rbx+0x58]
            emit(new byte[] { 0x4C, 0x8B, 0x43, 0x60 }); // mov r8, [rbx+0x60]
            emit(new byte[] { 0xFF, 0x53, 0x28 }); // call [rbx+0x28]
            emitJzFail();
            emit(new byte[] { 0x49, 0x89, 0xC4 }); // mov r12, rax
            emitStep(6);

            // 7: mono_class_get_method_from_name(klass, "Init", 0)
            emit(new byte[] { 0x4C, 0x89, 0xE1 }); // mov rcx, r12
            emit(new byte[] { 0x48, 0x8B, 0x53, 0x68 }); // mov rdx, [rbx+0x68]
            emit(new byte[] { 0x45, 0x31, 0xC0 }); // xor r8d, r8d
            emit(new byte[] { 0xFF, 0x53, 0x30 }); // call [rbx+0x30]
            emitJzFail();
            emit(new byte[] { 0x49, 0x89, 0xC4 }); // mov r12, rax
            emitStep(7);

            // 8: mono_runtime_invoke(method, null, null, &exc)
            emit(new byte[] { 0x4C, 0x89, 0xE1 }); // mov rcx, r12
            emit(new byte[] { 0x31, 0xD2 }); // xor edx, edx
            emit(new byte[] { 0x45, 0x31, 0xC0 }); // xor r8d, r8d
            emit(new byte[] { 0x4C, 0x8D, 0x4B, 0x78 }); // lea r9, [rbx+0x78]
            emit(new byte[] { 0xFF, 0x53, 0x38 }); // call [rbx+0x38]
            emitStep(8);

            // return 1
            emit(new byte[] { 0xB8, 0x01, 0x00, 0x00, 0x00 });
            emit(new byte[] { 0xE9 });
            doneFixups.Add(c.Count);
            emit(new byte[] { 0, 0, 0, 0 });

            int failPos = c.Count;
            emit(new byte[] { 0x31, 0xC0 }); // xor eax, eax

            int donePos = c.Count;
            emit(new byte[] { 0x48, 0x83, 0xC4, 0x28, 0x41, 0x5C, 0x5B, 0xC3 }); // add rsp,0x28; pop r12; pop rbx; ret

            foreach (int pos in failFixups)
            {
                int rel = failPos - (pos + 4);
                byte[] rb = BitConverter.GetBytes(rel);
                for (int i = 0; i < 4; i++) c[pos + i] = rb[i];
            }
            foreach (int pos in doneFixups)
            {
                int rel = donePos - (pos + 4);
                byte[] rb = BitConverter.GetBytes(rel);
                for (int i = 0; i < 4; i++) c[pos + i] = rb[i];
            }

            return c.ToArray();
        }

        private static Dictionary<string, uint> ReadPeExports(string dllPath)
        {
            var result = new Dictionary<string, uint>(StringComparer.Ordinal);
            byte[] pe = File.ReadAllBytes(dllPath);
            int lfanew = BitConverter.ToInt32(pe, 0x3C);
            ushort magic = BitConverter.ToUInt16(pe, lfanew + 0x18);
            int numSections = BitConverter.ToUInt16(pe, lfanew + 0x06);
            int optSize = BitConverter.ToUInt16(pe, lfanew + 0x14);
            int exportDirOffset = lfanew + 0x18 + (magic == 0x20B ? 0x70 : 0x60);
            uint exportRva = BitConverter.ToUInt32(pe, exportDirOffset);
            int secTable = lfanew + 0x18 + optSize;

            Func<uint, int> rvaToOff = rva =>
            {
                for (int i = 0; i < numSections; i++)
                {
                    int s = secTable + i * 40;
                    uint vSize = BitConverter.ToUInt32(pe, s + 8);
                    uint vAddr = BitConverter.ToUInt32(pe, s + 12);
                    uint rawSize = BitConverter.ToUInt32(pe, s + 16);
                    uint rawPtr = BitConverter.ToUInt32(pe, s + 20);
                    uint span = Math.Max(vSize, rawSize);
                    if (rva >= vAddr && rva < vAddr + span)
                        return (int)(rawPtr + (rva - vAddr));
                }
                return -1;
            };

            Func<int, string> readZ = off =>
            {
                int end = off;
                while (end < pe.Length && pe[end] != 0) end++;
                return Encoding.ASCII.GetString(pe, off, end - off);
            };

            int expOff = rvaToOff(exportRva);
            if (expOff < 0) return result;
            uint numNames = BitConverter.ToUInt32(pe, expOff + 0x18);
            uint addrFuncsRva = BitConverter.ToUInt32(pe, expOff + 0x1C);
            uint addrNamesRva = BitConverter.ToUInt32(pe, expOff + 0x20);
            uint addrOrdsRva = BitConverter.ToUInt32(pe, expOff + 0x24);

            int funcsOff = rvaToOff(addrFuncsRva);
            int namesOff = rvaToOff(addrNamesRva);
            int ordsOff = rvaToOff(addrOrdsRva);

            for (uint i = 0; i < numNames; i++)
            {
                uint nameRva = BitConverter.ToUInt32(pe, namesOff + (int)(i * 4));
                int nameOff = rvaToOff(nameRva);
                if (nameOff < 0) continue;
                string name = readZ(nameOff);
                ushort ord = BitConverter.ToUInt16(pe, ordsOff + (int)(i * 2));
                uint funcRva = BitConverter.ToUInt32(pe, funcsOff + ord * 4);
                result[name] = funcRva;
            }
            return result;
        }
    }
}
