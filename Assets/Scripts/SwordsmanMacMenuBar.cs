#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class SwordsmanMacMenuBar : MonoBehaviour
{
    [DllImport("SwordsmanMenuBar")]
    private static extern void SwordsmanMenuStart();
    [DllImport("SwordsmanMenuBar")]
    private static extern void SwordsmanMenuUpdate(string chapter, int level, int scene, int loading, string version);
    [DllImport("SwordsmanMenuBar")]
    private static extern void SwordsmanMenuSetVisibilityCallback(MenuVisibilityCallback callback);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void MenuVisibilityCallback(int hidden);
    private static readonly MenuVisibilityCallback visibilityCallback = OnNativeVisibilityChanged;
    private static SynchronizationContext unityContext;
    private static SwordsmanMacMenuBar activeMenu;

    private bool wasHidden;
    private bool backgroundStatusSent;
    private bool ready;
    private float previousTimeScale;
    private bool previousAudioPause;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-swordsman-disable-menu-bar") >= 0) return;
        var host = new GameObject("SwordsmanMacMenuBar");
        DontDestroyOnLoad(host);
        host.AddComponent<SwordsmanMacMenuBar>();
    }

    private void Start()
    {
        Application.runInBackground = true;
        unityContext = SynchronizationContext.Current;
        activeMenu = this;
        SwordsmanMenuSetVisibilityCallback(visibilityCallback);
        SwordsmanMenuStart();
        ready = true;
        if (!Application.isFocused) SendBackgroundStatusOnce();
    }

    [AOT.MonoPInvokeCallback(typeof(MenuVisibilityCallback))]
    private static void OnNativeVisibilityChanged(int hidden)
    {
        SynchronizationContext context = unityContext;
        if (context == null) return;
        context.Post(state =>
        {
            if (activeMenu != null) activeMenu.SetHidden((int)state != 0);
        }, hidden);
    }

    private void SetHidden(bool hidden)
    {
        if (hidden == wasHidden) return;
        if (hidden)
        {
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            SendBackgroundStatusOnce();
        }
        else
        {
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            backgroundStatusSent = false;
        }
        wasHidden = hidden;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!ready) return;
        if (focused) backgroundStatusSent = false;
        else SendBackgroundStatusOnce();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!ready) return;
        if (paused) SendBackgroundStatusOnce();
        else backgroundStatusSent = false;
    }

    private void OnDestroy()
    {
        if (activeMenu != this) return;
        SwordsmanMenuSetVisibilityCallback(null);
        activeMenu = null;
        unityContext = null;
    }

    private void SendBackgroundStatusOnce()
    {
        if (backgroundStatusSent) return;
        backgroundStatusSent = true;

        int scene = SceneManager.GetActiveScene().buildIndex;
        int loading = 0;
        int level = 0;
        string chapter = "尚未开始冒险";
        try
        {
            if (GameSceneManager.instance != null && GameSceneManager.instance.IsLoading) loading = 1;
            if (scene != (int)GameSceneType.Title && GameUserData.instance != null)
            {
                int stage = GameUserData.instance.Stage;
                if (stage >= 0 && stage < GameDefine.MAX_STAGE)
                {
                    chapter = "第" + (stage + 1) + "幕";
                    if (GameBattleData.instance != null)
                    {
                        var data = GameBattleData.instance.getStage(stage);
                        if (data != null && data.SDES != null && !string.IsNullOrEmpty(data.SDES.TitleS))
                            chapter = data.SDES.TitleS.Trim();
                    }
                }
                var hero = GameUserData.instance.getUnitBase(0);
                if (hero != null) level = hero.LV;
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Menu bar status unavailable: " + exception.GetType().Name);
        }
        SwordsmanMenuUpdate(chapter, level, scene, loading, Application.version);
    }
}
#endif
