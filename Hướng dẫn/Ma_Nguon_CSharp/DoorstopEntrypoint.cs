using System;
using System.IO;
using System.Reflection;

namespace Doorstop
{
    /// <summary>
    /// UnityDoorstop v4 x64 entrypoint (`Doorstop.Entrypoint:Start`).
    /// Keeps ZERO direct references to UnityEngine, Assembly-CSharp, or HarmonyLib
    /// so Mono finishes initializing Unity internal calls before patching begins.
    /// </summary>
    public static class Entrypoint
    {
        private static readonly object SyncRoot = new object();
        private static bool _started;
        private static bool _bootstrapped;
        private static string _modDir;
        private static string _logPath;

        public static void Start()
        {
            lock (SyncRoot)
            {
                if (_started) return;
                _started = true;
            }

            try
            {
                string dllPath = Environment.GetEnvironmentVariable("DOORSTOP_INVOKE_DLL_PATH");
                if (string.IsNullOrEmpty(dllPath))
                {
                    dllPath = Assembly.GetExecutingAssembly().Location;
                }
                _modDir = string.IsNullOrEmpty(dllPath)
                    ? Environment.CurrentDirectory
                    : Path.GetDirectoryName(Path.GetFullPath(dllPath));
                if (string.IsNullOrEmpty(_modDir))
                {
                    _modDir = Environment.CurrentDirectory;
                }

                _logPath = Path.Combine(_modDir, "tyranny_viethoa.log");
                TryInitLog();
                Log("Doorstop.Entrypoint.Start invoked. ModDir=" + _modDir);

                AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;

                Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < loaded.Length; i++)
                {
                    if (IsAssemblyCSharp(loaded[i]))
                    {
                        TriggerBootstrap();
                        return;
                    }
                }

                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
                Log("Waiting for Assembly-CSharp load event...");
            }
            catch (Exception ex)
            {
                Log("Fatal error in Doorstop.Entrypoint.Start: " + ex);
            }
        }

        private static bool IsAssemblyCSharp(Assembly asm)
        {
            if (asm == null) return false;
            try
            {
                AssemblyName name = asm.GetName();
                return name != null && string.Equals(name.Name, "Assembly-CSharp", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            if (args == null || args.LoadedAssembly == null) return;
            if (IsAssemblyCSharp(args.LoadedAssembly))
            {
                TriggerBootstrap();
            }
        }

        private static void TriggerBootstrap()
        {
            lock (SyncRoot)
            {
                if (_bootstrapped) return;
                _bootstrapped = true;
            }

            try
            {
                AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            }
            catch
            {
            }

            try
            {
                Log("Assembly-CSharp loaded; invoking ModBootstrap.Initialize...");
                TyrannyVietHoa.ModBootstrap.Initialize(_modDir);
            }
            catch (Exception ex)
            {
                Log("Fatal error during ModBootstrap.Initialize: " + ex);
            }
        }

        private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
        {
            if (args == null || string.IsNullOrEmpty(args.Name) || string.IsNullOrEmpty(_modDir))
            {
                return null;
            }

            try
            {
                AssemblyName requested = new AssemblyName(args.Name);
                if (string.IsNullOrEmpty(requested.Name)) return null;

                string candidate = Path.Combine(_modDir, requested.Name + ".dll");
                if (File.Exists(candidate))
                {
                    return Assembly.LoadFrom(candidate);
                }
            }
            catch (Exception ex)
            {
                Log("AssemblyResolve failed for '" + args.Name + "': " + ex.Message);
            }

            return null;
        }

        private static void TryInitLog()
        {
            try
            {
                if (string.IsNullOrEmpty(_logPath)) return;
                File.WriteAllText(_logPath,
                    "=== Tyranny Viet Hoa Log (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ") ===\r\n");
            }
            catch
            {
            }
        }

        internal static void Log(string message)
        {
            try
            {
                if (string.IsNullOrEmpty(_logPath)) return;
                string line = "[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] " + message + "\r\n";
                File.AppendAllText(_logPath, line);
            }
            catch
            {
            }
        }
    }
}
