#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

internal static class SwordsmanMacDockIcon
{
    private const string ObjectiveCLibrary = "/usr/lib/libobjc.A.dylib";

    [DllImport(ObjectiveCLibrary)]
    private static extern IntPtr objc_getClass(string name);

    [DllImport(ObjectiveCLibrary)]
    private static extern IntPtr sel_registerName(string name);

    [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendObject(IntPtr receiver, IntPtr selector);

    [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
    private static extern IntPtr SendObject(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
    private static extern void SendVoid(IntPtr receiver, IntPtr selector, IntPtr argument);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RefreshDockIcon()
    {
        try
        {
            IntPtr applicationClass = objc_getClass("NSApplication");
            IntPtr application = SendObject(applicationClass, sel_registerName("sharedApplication"));
            if (application == IntPtr.Zero)
                return;

            IntPtr bundle = SendObject(objc_getClass("NSBundle"), sel_registerName("mainBundle"));
            IntPtr path = SendObject(bundle, sel_registerName("bundlePath"));
            if (path == IntPtr.Zero)
            {
                Debug.LogWarning("Unable to find the macOS application bundle path.");
                return;
            }

            IntPtr workspace = SendObject(objc_getClass("NSWorkspace"), sel_registerName("sharedWorkspace"));
            IntPtr icon = SendObject(workspace, sel_registerName("iconForFile:"), path);
            if (icon == IntPtr.Zero)
            {
                Debug.LogWarning("Unable to load the macOS application icon from the system.");
                return;
            }

            SendVoid(application, sel_registerName("setApplicationIconImage:"), icon);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Unable to refresh the macOS Dock icon: " + exception.GetType().Name);
        }
    }
}
#endif
