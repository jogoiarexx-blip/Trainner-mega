using System;
using System.IO;
using System.Runtime.InteropServices;

internal static class RanchSteamAchievements
{
    static readonly string[] RanchNames = new string[]
    {
        "TROPHY_SPRING_UNLOCKED",
        "TROPHY_SUMMER_UNLOCKED",
        "TROPHY_FALL_UNLOCKED",
        "TROPHY_WINTER_UNLOCKED",
        "TROPHY_UNPREDICT_UNLOCKED",
        "TROPHY_GARDEN_UNLOCKED",
        "TROPHY_FRUITS_UNLOCKED",
        "TROPHY_1MILLION_UNLOCKED",
        "TROPHY_EXTRA_UNLOCKED",
        "TROPHY_SPECIAL_UNLOCKED",
        "TROPHY_HARVEST_UNLOCKED",
        "TROPHY_DEFENSE_UNLOCKED",
        "TROPHY_NIGHTMARE_UNLOCKED",
        "TROPHY_CATAPULT_UNLOCKED",
        "TROPHY_BOARMANIA_UNLOCKED",
        "TROPHY_UNLIMITED_UNLOCKED"
    };

    static readonly string[] FnrNames = new string[]
    {
        "DIRECT_CLEAR_EASY",
        "DIRECT_CLEAR_NORMAL",
        "DIRECT_CLEAR_HARD",
        "DIRECT_CLEAR_HARDEST",
        "GAL_BLACK_BELT",
        "MINOTAUR_BLACK_BELT",
        "MASTER_BLACK_BELT",
        "ALL_COSTUMES_GAL",
        "ALL_COSTUMES_MINOTAUR",
        "ALL_COSTUMES_MASTER",
        "ALL_COMPLEMENTS_SOLD",
        "ALL_CHARACTERS_SOLD",
        "ANY_CLEAR_EXTRA_SPEED",
        "ANY_1CC",
        "SCORE_RANK_S_ALL",
        "VIEW_QUARTER_ENDINGS",
        "VIEW_HALF_ENDINGS",
        "VIEW_ALL_ENDINGS",
        "TIME_ATTACK_RANK_S_ALL_FIX_2",
        "SURVIVAL_RANK_S_ALL"
    };

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetDllDirectory(string path);
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern bool SteamAPI_Init();
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void SteamAPI_Shutdown();
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SteamInternal_CreateInterface")]
    static extern IntPtr CreateInterface(string version);
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int SteamAPI_GetHSteamUser();
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int SteamAPI_GetHSteamPipe();
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SteamAPI_ISteamClient_GetISteamUserStats")]
    static extern IntPtr GetUserStats(IntPtr client, int user, int pipe, string version);
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SteamAPI_ISteamUserStats_RequestCurrentStats")]
    static extern bool RequestCurrentStats(IntPtr stats);
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SteamAPI_ISteamUserStats_SetAchievement")]
    static extern bool SetAchievement(IntPtr stats, string name);
    [DllImport("steam_api.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SteamAPI_ISteamUserStats_StoreStats")]
    static extern bool StoreStats(IntPtr stats);

    static void Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "ranch";
        string[] names = mode == "fnr" ? FnrNames : RanchNames;
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string dir = Path.Combine(baseDir, "achievements", mode);
        if (!File.Exists(Path.Combine(dir, "steam_api.dll")) || !File.Exists(Path.Combine(dir, "steam_appid.txt")))
            dir = baseDir;
        Environment.CurrentDirectory = dir;
        SetDllDirectory(dir);
        try
        {
            if (!SteamAPI_Init())
            {
                Console.Error.WriteLine("A Steam nao aceitou o jogo. Deixe a Steam aberta.");
                Environment.Exit(2);
            }
            IntPtr client = CreateInterface("SteamClient017");
            if (client == IntPtr.Zero) throw new Exception("A Steam nao entregou o cliente.");
            IntPtr stats = GetUserStats(client, SteamAPI_GetHSteamUser(), SteamAPI_GetHSteamPipe(), "STEAMUSERSTATS_INTERFACE_VERSION011");
            if (stats == IntPtr.Zero) throw new Exception("A Steam nao entregou a lista de conquistas.");
            if (!RequestCurrentStats(stats))
                throw new Exception("A Steam nao confirmou as conquistas desta conta.");
            int ok = 0;
            foreach (string name in names)
                if (SetAchievement(stats, name)) ok++;
            if (!StoreStats(stats))
                throw new Exception("A Steam nao gravou as conquistas.");
            SteamAPI_Shutdown();
            Console.WriteLine("ok " + ok);
        }
        catch (Exception ex)
        {
            try { SteamAPI_Shutdown(); } catch { }
            Console.Error.WriteLine(ex.Message);
            Environment.Exit(1);
        }
    }
}
