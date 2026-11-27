using UnityEngine;
#if SWORDSMAN_FIREBASE_ANALYTICS && UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

internal static class SwordsmanAnalytics
{
    internal const string GameLaunch = "game_launch";
    internal const string TitleNewGameClick = "title_new_game_click";
    internal const string TitleContinueGameClick = "title_continue_game_click";
    internal const string TitleBattleReplayClick = "title_battle_replay_click";
    internal const string TitleSettingsHelpClick = "title_settings_help_click";
    internal const string SettingsStudioWebsiteClick = "settings_studio_website_click";

#if SWORDSMAN_FIREBASE_ANALYTICS && UNITY_STANDALONE_OSX && !UNITY_EDITOR
    [DllImport("SwordsmanFirebaseAnalytics")]
    private static extern void SwordsmanAnalyticsInitialize();
    [DllImport("SwordsmanFirebaseAnalytics")]
    private static extern void SwordsmanAnalyticsLogEvent(string name);
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
#if SWORDSMAN_FIREBASE_ANALYTICS && UNITY_STANDALONE_OSX && !UNITY_EDITOR
        SwordsmanAnalyticsInitialize();
        Log(GameLaunch);
#endif
    }

    internal static void Log(string eventName)
    {
#if SWORDSMAN_FIREBASE_ANALYTICS && UNITY_STANDALONE_OSX && !UNITY_EDITOR
        SwordsmanAnalyticsLogEvent(eventName);
#endif
    }
}
