using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using FarmingExperience;
using UnityEngine;

namespace SfbTrainer
{
    public static class Loader
    {
        private static GameObject _hostObj;

        public static void Init()
        {
            if (_hostObj != null) return;
            var existing = GameObject.Find("__SfbMegaTrainerBridge");
            if (existing != null)
            {
                _hostObj = existing;
                return;
            }
            _hostObj = new GameObject("__SfbMegaTrainerBridge");
            UnityEngine.Object.DontDestroyOnLoad(_hostObj);
            _hostObj.hideFlags = HideFlags.HideAndDontSave;
            _hostObj.AddComponent<TrainerBehaviour>();
        }
    }

    [Serializable]
    public class BridgeCommand
    {
        public string cmd = "";
        public string key = "";
        public bool boolVal = false;
        public float floatVal = 0f;
        public int intVal = 0;
        public string strVal = "";
    }

    [Serializable]
    public class BridgeStatus
    {
        public bool ok = true;
        public string version = "1.1.0";
        public bool inGame = false;
        public int stamina = 0;
        public int maxStamina = 0;
        public int oxygen = 0;
        public int maxOxygen = 0;
        public int coins = 0;
        public int wood = 0;
        public int day = 0;
        public int year = 1;
        public string season = "—";
        public int seasonIndex = 0;
        public string timeStage = "—";
        public string weather = "—";
        public bool feverActive = false;
        public int feverPoints = 0;

        // Toggles
        public bool infiniteStamina = false;
        public bool infiniteOxygen = false;
        public bool infiniteFever = false;
        public bool neverTired = false;
        public bool freezeTime = false;
        public bool autoGrowCrops = false;
        public bool noCropEaters = false;
        public bool inGameToast = true;

        // Multipliers
        public float speedMultiplier = 1.0f;
        public float gameSpeed = 1.0f;
        public float coinMultiplier = 1.0f;

        // Powerups
        public bool superWater = false;
        public bool superPlow = false;
        public bool linePlow = false;
        public bool superAxe = false;
        public bool megaHammer = false;
        public bool crossHarvest = false;
        public bool laserHarvest = false;
        public bool sickleBoomerang = false;
        public bool cropKick = false;
        public bool ghoulPoofer = false;
        public bool bugMask = false;

        public string lastAction = "";
        public string lastError = "";
    }

    public class TrainerBehaviour : MonoBehaviour
    {
        private TcpListener _listener;
        private Thread _serverThread;
        private volatile bool _running = true;

        private readonly ConcurrentQueue<Action> _mainQueue = new ConcurrentQueue<Action>();
        private readonly object _stateLock = new object();
        private readonly BridgeStatus _status = new BridgeStatus();
        private string _cachedJson = "{\"ok\":true,\"inGame\":false}";

        private float _telemetryTimer = 0f;
        private float _cropEaterTimer = 0f;
        private float _autoGrowTimer = 0f;
        private bool _appliedGameSpeed = false;
        private bool _appliedTimeFreeze = false;
        private int _lastTrackedCoins = -1;

        // In-game Mega HUD toast
        private string _toastText = "";
        private float _toastTimer = 0f;
        private Texture2D _bgTex;
        private Texture2D _accentTex;
        private GUIStyle _toastStyle;

        private static readonly BindingFlags StaticAny = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly BindingFlags InstanceAny = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private void Start()
        {
            try
            {
                _listener = new TcpListener(IPAddress.Loopback, 28590);
                _listener.Start();
                _serverThread = new Thread(ServerLoop) { IsBackground = true };
                _serverThread.Start();
                ShowToast("Mega Trainer Conectado");
            }
            catch (Exception ex)
            {
                _status.lastError = "TCP init: " + ex.Message;
            }
        }

        private void OnDestroy()
        {
            _running = false;
            try { if (_listener != null) _listener.Stop(); } catch { }
            if (_bgTex != null) Destroy(_bgTex);
            if (_accentTex != null) Destroy(_accentTex);
        }

        private void ServerLoop()
        {
            while (_running)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(_ => HandleClient(client));
                }
                catch
                {
                    if (!_running) break;
                    Thread.Sleep(50);
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            try
            {
                using (client)
                using (var stream = client.GetStream())
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true })
                {
                    string line;
                    while (_running && (line = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        BridgeCommand cmd = null;
                        try { cmd = JsonUtility.FromJson<BridgeCommand>(line); } catch { }
                        if (cmd == null)
                        {
                            writer.WriteLine("{\"ok\":false,\"lastError\":\"invalid json\"}");
                            continue;
                        }

                        if (cmd.cmd == "get_state")
                        {
                            lock (_stateLock)
                            {
                                writer.WriteLine(_cachedJson);
                            }
                            continue;
                        }

                        var done = new ManualResetEventSlim(false);
                        _mainQueue.Enqueue(() =>
                        {
                            try { ExecuteOnMainThread(cmd); }
                            catch (Exception ex) { _status.lastError = ex.Message; }
                            finally
                            {
                                // Unity game state must only be read on Unity's main thread.
                                RefreshTelemetrySnapshot();
                                done.Set();
                            }
                        });
                        done.Wait(1500);
                        lock (_stateLock)
                        {
                            writer.WriteLine(_cachedJson);
                        }
                    }
                }
            }
            catch { }
        }

        private void Update()
        {
            Action act;
            int guard = 0;
            while (guard++ < 32 && _mainQueue.TryDequeue(out act))
            {
                try { act(); }
                catch (Exception ex) { _status.lastError = ex.Message; }
            }

            if (_toastTimer > 0f)
                _toastTimer = Mathf.Max(0f, _toastTimer - Time.unscaledDeltaTime);

            ApplyContinuousMods();

            _telemetryTimer += Time.unscaledDeltaTime;
            if (_telemetryTimer >= 0.2f)
            {
                _telemetryTimer = 0f;
                RefreshTelemetrySnapshot();
            }
        }

        private void OnGUI()
        {
            if (!_status.inGameToast || _toastTimer <= 0f || string.IsNullOrEmpty(_toastText))
                return;

            if (_bgTex == null)
            {
                _bgTex = MakeColorTex(new Color(0.05f, 0.08f, 0.12f, 0.92f));
                _accentTex = MakeColorTex(new Color(0.18f, 0.83f, 0.75f, 1.0f));
                _toastStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(14, 14, 6, 6)
                };
                _toastStyle.normal.textColor = new Color(0.95f, 0.98f, 1f, 1f);
            }

            float alpha = _toastTimer < 0.35f ? (_toastTimer / 0.35f) : 1f;
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            float w = Mathf.Min(360f, Mathf.Max(220f, _toastText.Length * 9.2f + 38f));
            float h = 36f;
            float x = Screen.width - w - 20f;
            float y = 20f;

            GUI.DrawTexture(new Rect(x, y, w, h), _bgTex);
            GUI.DrawTexture(new Rect(x, y, 4f, h), _accentTex);
            GUI.Label(new Rect(x + 6f, y, w - 10f, h), _toastText, _toastStyle);

            GUI.color = prev;
        }

        private static Texture2D MakeColorTex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private void ShowToast(string msg)
        {
            if (!_status.inGameToast) return;
            _toastText = msg;
            _toastTimer = 2.2f;
        }

        private void ExecuteOnMainThread(BridgeCommand c)
        {
            _status.lastError = "";
            if (c.cmd == "set_toggle")
            {
                SetToggle(c.key, c.boolVal);
                _status.lastAction = c.key + "=" + (c.boolVal ? "ON" : "OFF");
                ShowToast(FormatLabel(c.key) + ": " + (c.boolVal ? "ON" : "OFF"));
            }
            else if (c.cmd == "set_number")
            {
                SetNumber(c.key, c.floatVal);
                _status.lastAction = c.key + "=" + c.floatVal.ToString("0.##");
                ShowToast(FormatLabel(c.key) + ": " + c.floatVal.ToString("0.##") + "x");
            }
            else if (c.cmd == "action")
            {
                ExecuteAction(c.key, c.intVal, c.strVal);
                _status.lastAction = c.key;
                ShowToast(FormatActionToast(c.key, c.intVal));
            }
            else if (c.cmd == "reset_all")
            {
                ResetAllToggles();
                _status.lastAction = "reset_all";
                ShowToast("Todos os mods desativados");
            }
        }

        private static string FormatLabel(string key)
        {
            switch (key)
            {
                case "infiniteStamina": return "Estamina Ilimitada";
                case "infiniteOxygen": return "Oxigenio Ilimitado";
                case "infiniteFever": return "Fever Time Infinito";
                case "neverTired": return "Nunca Cansar";
                case "freezeTime": return "Relogio Congelado";
                case "autoGrowCrops": return "Auto-Crescer Plantas";
                case "noCropEaters": return "Sem Pragas";
                case "speedMultiplier": return "Velocidade";
                case "gameSpeed": return "Ritmo do Jogo";
                case "coinMultiplier": return "Mult. Moedas";
                case "superWater": return "Super Agua";
                case "superPlow": return "Super Arado";
                case "linePlow": return "Arado em Linha";
                case "superAxe": return "Super Machado";
                case "megaHammer": return "Mega Martelo";
                case "crossHarvest": return "Colheita em Cruz";
                case "laserHarvest": return "Colheita a Laser";
                case "sickleBoomerang": return "Foice Bumerangue";
                case "cropKick": return "Chute de Colheita";
                case "ghoulPoofer": return "Espanta-Fantasmas";
                case "bugMask": return "Mascara Anti-Insetos";
                default: return key;
            }
        }

        private static string FormatActionToast(string key, int val)
        {
            switch (key)
            {
                case "addCoins": return "+" + (val == 0 ? 1000 : val) + " Moedas";
                case "setCoins": return "Moedas = " + val;
                case "addWood": return "+" + (val == 0 ? 100 : val) + " Madeira";
                case "setWood": return "Madeira = " + val;
                case "growAllCrops": return "Plantas crescidas!";
                case "skipDay": return "Dia avancado";
                case "skipSeason": return "Estacao avancada";
                case "setSeason": return "Estacao alterada";
                case "removeCropEaters": return "Pragas removidas";
                case "clearClutter": return "Entulho limpo";
                case "toggleAllPowers": return val != 0 ? "Superferramentas: ON" : "Superferramentas: OFF";
                default: return key;
            }
        }

        private void SetToggle(string key, bool val)
        {
            switch (key)
            {
                case "infiniteStamina":
                    _status.infiniteStamina = val;
                    var gs1 = FarmingGameState.GetInstance();
                    if (gs1 != null)
                    {
                        gs1.SetGameplayFlagValue(GameplayFlags.EnableStaminaDrain, !val);
                        if (val) gs1.ResetStamina();
                    }
                    break;
                case "infiniteOxygen":
                    _status.infiniteOxygen = val;
                    var gs2 = FarmingGameState.GetInstance();
                    if (gs2 != null)
                    {
                        gs2.SetGameplayFlagValue(GameplayFlags.EnableOxygenDrain, !val);
                        if (val) gs2.ResetOxygen();
                    }
                    break;
                case "infiniteFever":
                    _status.infiniteFever = val;
                    if (val) CallCheat("StartFeverMode");
                    break;
                case "neverTired":
                    _status.neverTired = val;
                    var gsT = FarmingGameState.GetInstance();
                    if (gsT != null) gsT.SetGameplayFlagValue(GameplayFlags.EnableForceTired, !val);
                    break;
                case "freezeTime":
                    _status.freezeTime = val;
                    var tod = FarmingTimeOfDay.GetInstance();
                    if (tod != null) tod.IsPaused = val;
                    var gs3 = FarmingGameState.GetInstance();
                    if (gs3 != null) gs3.SetGameplayFlagValue(GameplayFlags.EnableTimePassage, !val);
                    _appliedTimeFreeze = val;
                    break;
                case "autoGrowCrops":
                    _status.autoGrowCrops = val;
                    if (val) CallCheat("ForceGrowCrops");
                    break;
                case "noCropEaters":
                    _status.noCropEaters = val;
                    var gs4 = FarmingGameState.GetInstance();
                    if (gs4 != null) gs4.SetGameplayFlagValue(GameplayFlags.EnableCropEaterSpawner, !val);
                    if (val) CallCheat("RemoveCropEaters");
                    break;
                case "inGameToast":
                    _status.inGameToast = val;
                    if (!val) _toastTimer = 0f;
                    break;
                case "superWater": _status.superWater = val; break;
                case "superPlow": _status.superPlow = val; break;
                case "linePlow": _status.linePlow = val; break;
                case "superAxe": _status.superAxe = val; break;
                case "megaHammer": _status.megaHammer = val; break;
                case "crossHarvest": _status.crossHarvest = val; break;
                case "laserHarvest": _status.laserHarvest = val; break;
                case "sickleBoomerang": _status.sickleBoomerang = val; break;
                case "cropKick": _status.cropKick = val; break;
                case "ghoulPoofer": _status.ghoulPoofer = val; break;
                case "bugMask": _status.bugMask = val; break;
            }
            SyncPowerUpsToGame();
        }

        private void SetNumber(string key, float val)
        {
            if (key == "speedMultiplier")
            {
                _status.speedMultiplier = Mathf.Clamp(val, 1.0f, 5.0f);
                SyncPowerUpsToGame();
            }
            else if (key == "gameSpeed")
            {
                _status.gameSpeed = Mathf.Clamp(val, 0.25f, 5.0f);
                if (Mathf.Abs(_status.gameSpeed - 1.0f) < 0.01f)
                {
                    if (_appliedGameSpeed && Time.timeScale > 0.01f) Time.timeScale = 1.0f;
                    _appliedGameSpeed = false;
                }
            }
            else if (key == "coinMultiplier")
            {
                _status.coinMultiplier = Mathf.Clamp(val, 1.0f, 10.0f);
            }
        }

        private void ResetAllToggles()
        {
            _status.infiniteStamina = false;
            _status.infiniteOxygen = false;
            _status.infiniteFever = false;
            _status.neverTired = false;
            _status.freezeTime = false;
            _status.autoGrowCrops = false;
            _status.noCropEaters = false;
            _status.speedMultiplier = 1.0f;
            _status.gameSpeed = 1.0f;
            _status.coinMultiplier = 1.0f;
            SetAllPowers(false);

            var gs = FarmingGameState.GetInstance();
            if (gs != null)
            {
                gs.SetGameplayFlagValue(GameplayFlags.EnableStaminaDrain, true);
                gs.SetGameplayFlagValue(GameplayFlags.EnableOxygenDrain, true);
                gs.SetGameplayFlagValue(GameplayFlags.EnableTimePassage, true);
                gs.SetGameplayFlagValue(GameplayFlags.EnableCropEaterSpawner, true);
                gs.SetGameplayFlagValue(GameplayFlags.EnableForceTired, true);
            }
            var tod = FarmingTimeOfDay.GetInstance();
            if (tod != null && _appliedTimeFreeze) tod.IsPaused = false;
            _appliedTimeFreeze = false;

            if (_appliedGameSpeed && Time.timeScale > 0.01f) Time.timeScale = 1.0f;
            _appliedGameSpeed = false;

            SyncPowerUpsToGame();
        }

        private void SetAllPowers(bool on)
        {
            _status.superWater = on;
            _status.superPlow = on;
            _status.linePlow = on;
            _status.superAxe = on;
            _status.megaHammer = on;
            _status.crossHarvest = on;
            _status.laserHarvest = on;
            _status.sickleBoomerang = on;
            _status.cropKick = on;
            _status.ghoulPoofer = on;
            _status.bugMask = on;
        }

        private void ExecuteAction(string key, int intVal, string strVal)
        {
            var gs = FarmingGameState.GetInstance();
            switch (key)
            {
                case "addCoins":
                    if (gs != null)
                    {
                        int delta = intVal == 0 ? 1000 : intVal;
                        int next = Math.Max(0, gs.Currency + delta);
                        SetProp(gs, "Currency", next);
                        _lastTrackedCoins = next;
                    }
                    break;
                case "setCoins":
                    if (gs != null)
                    {
                        int next = Math.Max(0, intVal);
                        SetProp(gs, "Currency", next);
                        _lastTrackedCoins = next;
                    }
                    break;
                case "addWood":
                    if (gs != null)
                    {
                        int delta = intVal == 0 ? 100 : intVal;
                        SetProp(gs, "Wood", Math.Max(0, gs.Wood + delta));
                    }
                    break;
                case "setWood":
                    if (gs != null) SetProp(gs, "Wood", Math.Max(0, intVal));
                    break;
                case "restoreStamina":
                    if (gs != null) gs.ResetStamina();
                    break;
                case "restoreOxygen":
                    if (gs != null) gs.ResetOxygen();
                    break;
                case "growAllCrops": CallCheat("ForceGrowCrops"); break;
                case "clearClutter": CallCheat("ClearClutterCollectables"); break;
                case "skipDay": CallCheat("SkipDay"); break;
                case "skipSeason": CallCheat("SkipSeason"); break;
                case "setSeason":
                    var sm = FarmingSeasonManager.GetInstance();
                    if (sm != null && Enum.IsDefined(typeof(FarmingSeasonType), intVal))
                    {
                        var st = (FarmingSeasonType)intVal;
                        try { sm.UnlockSeason(st); } catch { }
                        sm.SkipToSeason(st);
                    }
                    break;
                case "forceNight": CallCheat("ForceNight"); break;
                case "forceDeadNight": CallCheat("ForceDeadNight"); break;
                case "weatherClear": CallCheat("ForceClearWeather"); break;
                case "weatherRain": CallCheat("ForceRainWeather"); break;
                case "weatherStorm": CallCheat("ForceStormWeather"); break;
                case "startFever": CallCheat("StartFeverMode"); break;
                case "buyAllHelpers": CallCheat("BuyAllHelpers"); break;
                case "maxTools": CallCheat("BuyToolsMaxLvl"); break;
                case "removeCropEaters": CallCheat("RemoveCropEaters"); break;
                case "spawnBoss": CallCheat("ForceBossFightNow"); break;
                case "damageBosses": CallCheat("DamageAllBosses"); break;
                case "killBoss": CallCheat("KillSquidBoss"); break;
                case "toggleAllPowers":
                    SetAllPowers(intVal != 0);
                    SyncPowerUpsToGame();
                    break;
            }
        }

        private void ApplyContinuousMods()
        {
            var gs = FarmingGameState.GetInstance();
            if (gs != null)
            {
                // Coin multiplier on natural coin gains
                int curCoins = gs.Currency;
                if (_lastTrackedCoins < 0)
                {
                    _lastTrackedCoins = curCoins;
                }
                else if (curCoins > _lastTrackedCoins && _status.coinMultiplier > 1.05f)
                {
                    int gained = curCoins - _lastTrackedCoins;
                    int bonus = Mathf.RoundToInt(gained * (_status.coinMultiplier - 1.0f));
                    if (bonus > 0)
                    {
                        int total = curCoins + bonus;
                        SetProp(gs, "Currency", total);
                        _lastTrackedCoins = total;
                    }
                    else
                    {
                        _lastTrackedCoins = curCoins;
                    }
                }
                else
                {
                    _lastTrackedCoins = curCoins;
                }

                if (_status.infiniteStamina)
                {
                    if (gs.GetGameplayFlagValue(GameplayFlags.EnableStaminaDrain))
                        gs.SetGameplayFlagValue(GameplayFlags.EnableStaminaDrain, false);
                    int maxS = FarmingGameState.GetMaxStamina();
                    if (gs.Stamina < maxS) gs.ResetStamina();
                }

                if (_status.infiniteOxygen)
                {
                    if (gs.GetGameplayFlagValue(GameplayFlags.EnableOxygenDrain))
                        gs.SetGameplayFlagValue(GameplayFlags.EnableOxygenDrain, false);
                    if (gs.Oxygen < gs.MaxOxygen) gs.ResetOxygen();
                }

                if (_status.neverTired)
                {
                    if (gs.GetGameplayFlagValue(GameplayFlags.EnableForceTired))
                        gs.SetGameplayFlagValue(GameplayFlags.EnableForceTired, false);
                }

                if (_status.noCropEaters)
                {
                    if (gs.GetGameplayFlagValue(GameplayFlags.EnableCropEaterSpawner))
                        gs.SetGameplayFlagValue(GameplayFlags.EnableCropEaterSpawner, false);
                    _cropEaterTimer += Time.unscaledDeltaTime;
                    if (_cropEaterTimer >= 2.0f)
                    {
                        _cropEaterTimer = 0f;
                        CallCheat("RemoveCropEaters");
                    }
                }
            }
            else
            {
                _lastTrackedCoins = -1;
            }

            if (_status.autoGrowCrops && gs != null)
            {
                _autoGrowTimer += Time.unscaledDeltaTime;
                if (_autoGrowTimer >= 1.5f)
                {
                    _autoGrowTimer = 0f;
                    CallCheat("ForceGrowCrops");
                }
            }

            if (_status.freezeTime)
            {
                var tod = FarmingTimeOfDay.GetInstance();
                if (tod != null && !tod.IsPaused) tod.IsPaused = true;
                if (gs != null && gs.GetGameplayFlagValue(GameplayFlags.EnableTimePassage))
                    gs.SetGameplayFlagValue(GameplayFlags.EnableTimePassage, false);
            }

            if (_status.infiniteFever)
            {
                var fm = FarmingFeverMode.GetInstance();
                if (fm != null)
                {
                    if (fm.IsOnCooldown)
                    {
                        try { fm.SkipCooldown(); } catch { }
                    }
                    if (!fm.IsInFeverMode)
                    {
                        CallCheat("StartFeverMode");
                    }
                    else
                    {
                        SetProp(fm, "CurrentFeverTime", Math.Max(fm.CurrentFeverTime, FarmingFeverMode.Duration > 1f ? FarmingFeverMode.Duration : 15f));
                    }
                }
            }

            SyncPowerUpsToGame();

            if (Mathf.Abs(_status.gameSpeed - 1.0f) >= 0.01f)
            {
                if (Time.timeScale > 0.01f)
                {
                    Time.timeScale = _status.gameSpeed;
                    _appliedGameSpeed = true;
                }
            }
        }

        private void SyncPowerUpsToGame()
        {
            try
            {
                var ps = FarmingPowerUpManager.PowerUpState;
                if (ps == null) return;
                ps.isSpeedBoostEnabled = _status.speedMultiplier > 1.01f;
                ps.speedBoostMultiplier = _status.speedMultiplier;
                ps.isSuperWaterEnabled = _status.superWater;
                ps.isSuperPlowEnabled = _status.superPlow;
                ps.isLinePlowEnabled = _status.linePlow;
                ps.isSuperAxeEnabled = _status.superAxe;
                ps.isMegaHammerEnabled = _status.megaHammer;
                ps.isCrossHarvestEnabled = _status.crossHarvest;
                ps.isLaserHarvestEnabled = _status.laserHarvest;
                ps.isSickleBoomerangEnabled = _status.sickleBoomerang;
                ps.isCropKickEnabled = _status.cropKick;
                ps.isGhoulPooferEnabled = _status.ghoulPoofer;
                ps.isBugMaskEnabled = _status.bugMask;
            }
            catch { }
        }

        private void RefreshTelemetrySnapshot()
        {
            try
            {
                var gs = FarmingGameState.GetInstance();
                _status.inGame = gs != null;
                if (gs != null)
                {
                    _status.stamina = gs.Stamina;
                    _status.maxStamina = FarmingGameState.GetMaxStamina();
                    _status.oxygen = gs.Oxygen;
                    _status.maxOxygen = gs.MaxOxygen;
                    _status.coins = gs.Currency;
                    _status.wood = gs.Wood;
                }

                var tod = FarmingTimeOfDay.GetInstance();
                if (tod != null)
                {
                    _status.day = tod.GlobalDaysElapsed;
                    _status.year = tod.CurrentYearNumber;
                    _status.timeStage = TranslateStage(tod.CurrentStageType);
                }

                var sm = FarmingSeasonManager.GetInstance();
                if (sm != null)
                {
                    _status.season = TranslateSeason(sm.CurrentSeasonType);
                    _status.seasonIndex = (int)sm.CurrentSeasonType;
                }

                var weather = FarmingBehaviour.Weather;
                if (weather != null)
                {
                    _status.weather = TranslateWeather(weather.CurrentWeatherCondition);
                }

                var fm = FarmingFeverMode.GetInstance();
                if (fm != null)
                {
                    _status.feverActive = fm.IsInFeverMode;
                    _status.feverPoints = fm.CurrentFeverPoints;
                }

                lock (_stateLock)
                {
                    _cachedJson = JsonUtility.ToJson(_status);
                }
            }
            catch (Exception ex)
            {
                _status.lastError = ex.Message;
            }
        }

        private static string TranslateStage(TimeOfDayStageType s)
        {
            switch (s)
            {
                case TimeOfDayStageType.Day: return "Dia";
                case TimeOfDayStageType.Night: return "Noite";
                case TimeOfDayStageType.DeadNight: return "Madrugada";
                default: return "—";
            }
        }

        private static string TranslateSeason(FarmingSeasonType s)
        {
            switch (s)
            {
                case FarmingSeasonType.Spring: return "Primavera";
                case FarmingSeasonType.Summer: return "Verão";
                case FarmingSeasonType.Fall: return "Outono";
                case FarmingSeasonType.Winteria: return "Inverno";
                case FarmingSeasonType.Volcanic: return "Vulcânica";
                case FarmingSeasonType.RadioactiveFall: return "Radioativa";
                case FarmingSeasonType.Underwater: return "Subaquática";
                case FarmingSeasonType.Timewarp: return "Temporal";
                default: return s.ToString();
            }
        }

        private static string TranslateWeather(WeatherCondition w)
        {
            switch (w)
            {
                case WeatherCondition.Clear: return "Limpo";
                case WeatherCondition.Rain: return "Chuva";
                case WeatherCondition.Storm: return "Tempestade";
                default: return w.ToString();
            }
        }

        private static void CallCheat(string methodName)
        {
            try
            {
                var m = typeof(FarmingCheatManager).GetMethod(methodName, StaticAny);
                if (m != null) m.Invoke(null, null);
            }
            catch { }
        }

        private static void SetProp(object target, string propName, object val)
        {
            if (target == null) return;
            var p = target.GetType().GetProperty(propName, InstanceAny);
            if (p != null)
            {
                var setter = p.GetSetMethod(true);
                if (setter != null) setter.Invoke(target, new object[] { val });
            }
        }
    }
}
