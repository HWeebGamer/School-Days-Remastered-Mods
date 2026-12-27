using System;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace SchoolDaysMods
{
    public interface IMod
    {
        // The host survives scene changes. Attach Unity components to it as needed.
        void Load(GameObject host, string directory);
    }

    public static class Loader
    {
        private static bool started;
        private static string logPath;
        private static readonly object logLock = new object();

        public static void Log(string message)
        {
            string line = "[SchoolDaysMods] " + message;
            Debug.Log(line);
            lock (logLock)
            {
                try { File.AppendAllText(logPath, line + Environment.NewLine); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        // Registered in RuntimeInitializeOnLoads.json before the first scene.
        public static void Start()
        {
            if (started) return;
            started = true;
            try
            {
                string root = Directory.GetParent(Application.dataPath).FullName;
                string mods = Path.Combine(root, "Mods");
                logPath = Path.Combine(root, "ModLoader", "Latest.log");
                try { File.WriteAllText(logPath, DateTime.Now.ToString("s") + Environment.NewLine); }
                catch (Exception e) { Debug.LogWarning(e.Message); }
                string[] folders = Directory.Exists(mods) ? Directory.GetDirectories(mods) : new string[0];
                Array.Sort(folders, StringComparer.OrdinalIgnoreCase);
                int count = 0;
                foreach (string folder in folders)
                {
                    GameObject host = null;
                    string name = Path.GetFileName(folder);
                    try
                    {
                        string manifest = Path.Combine(folder, "mod.json");
                        if (!File.Exists(manifest)) continue;
                        JObject settings = JObject.Parse(File.ReadAllText(manifest));
                        if (settings["enabled"] != null && settings["enabled"].Type != JTokenType.Boolean)
                            throw new InvalidDataException("enabled must be true or false");
                        if ((bool?)settings["enabled"] == false) { Log("Disabled: " + name); continue; }
                        if ((int?)settings["api"] != 1) throw new InvalidDataException("Expected api version 1");
                        string file = (string)settings["assembly"];
                        if (String.IsNullOrEmpty(file) || file != Path.GetFileName(file) ||
                            !file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("assembly must name a local DLL");
                        Assembly assembly = Assembly.Load(File.ReadAllBytes(Path.Combine(folder, file)));
                        Type type = assembly.GetType((string)settings["entry"], true);
                        if (!typeof(IMod).IsAssignableFrom(type)) throw new InvalidDataException("Expected an IMod entry point");
                        IMod mod = (IMod)Activator.CreateInstance(type);
                        host = new GameObject("Mod: " + name);
                        UnityEngine.Object.DontDestroyOnLoad(host);
                        mod.Load(host, folder);
                        count++;
                        Log("Loaded: " + name);
                    }
                    catch (Exception e)
                    {
                        if (host != null) UnityEngine.Object.Destroy(host);
                        Log("Failed: " + name + " - " + e);
                    }
                }
                Log("Active mods: " + count);
            }
            catch (Exception e) { Debug.LogError("[SchoolDaysMods] Startup failed: " + e); }
        }
    }
}
