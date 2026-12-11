using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Doorstop
{
    public static class Entrypoint
    {
        private static bool _hookRegistered;

        public static void Start()
        {
            ModLog.Write("Doorstop Entrypoint.Start() invoked.");
            if (_hookRegistered)
            {
                return;
            }
            _hookRegistered = true;

            try
            {
                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;

                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (asm.GetName().Name == "Assembly-CSharp")
                    {
                        InstallUnityHook();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                ModLog.Write($"Entrypoint error: {ex}");
            }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            try
            {
                if (args.LoadedAssembly.GetName().Name == "Assembly-CSharp")
                {
                    AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
                    InstallUnityHook();
                }
            }
            catch (Exception ex)
            {
                ModLog.Write($"OnAssemblyLoad error: {ex}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void InstallUnityHook()
        {
            UnityHook.Install();
        }
    }

    internal static class UnityHook
    {
        private static bool _installed;
        private static bool _spawned;

        public static void Install()
        {
            if (_installed)
            {
                return;
            }
            _installed = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ModLog.Write("SceneManager.sceneLoaded hooked.");
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_spawned)
            {
                return;
            }

            try
            {
                _spawned = true;
                var host = new GameObject("VaultMenuMod");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<VaultMenu.VaultMenuBehaviour>();
                ModLog.Write($"VaultMenuBehaviour attached on scene '{scene.name}'.");
            }
            catch (Exception ex)
            {
                _spawned = false;
                ModLog.Write($"OnSceneLoaded error: {ex}");
            }
        }
    }

    internal static class ModLog
    {
        private static readonly object Sync = new object();
        private static readonly string LogPath = Path.Combine(
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".",
            "VaultMenu.log"
        );

        public static void Write(string message)
        {
            try
            {
                lock (Sync)
                {
                    File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
                }
            }
            catch
            {
            }
        }
    }
}
