using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

internal static class ModManager
{
    const string Library = "SchoolDaysMods.dll";
    static readonly string Here = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Root = Path.GetFullPath(Path.Combine(Here, ".."));
    static readonly string Data = Path.Combine(Root, "School Days_Data");
    static readonly string Managed = Path.Combine(Data, "Managed");
    static readonly string Backup = Path.Combine(Here, "Original");
    static readonly string[] Lists = { "ScriptingAssemblies.json", "RuntimeInitializeOnLoads.json" };
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

    static int Main(string[] args)
    {
        bool interactive = args.Length == 0;
        try
        {
            Console.WriteLine("School Days Remastered Mods 1.0.1\n" + Root);
            if (interactive) Console.WriteLine("[I] Install    [U] Uninstall    [Q] Quit");
            string action = interactive ? Console.ReadKey(true).KeyChar.ToString() : args[0];
            switch (action.ToLowerInvariant())
            {
                case "i": case "install": Change(true); break;
                case "u": case "uninstall": Change(false); break;
                default: return 0;
            }
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("Stopped. " + e.Message);
            return 1;
        }
        finally
        {
            if (interactive) { Console.WriteLine("Press any key to close."); Console.ReadKey(true); }
        }
    }

    static string Registered(string original, int index)
    {
        var doc = (Dictionary<string, object>)Json.DeserializeObject(original);
        if (index == 0)
        {
            var names = (object[])doc["names"];
            var types = (object[])doc["types"];
            if (names.Length == 0 || names.Length != types.Length || names.Contains(Library))
                throw new InvalidDataException("Unexpected assembly list or loader already registered.");
            doc["names"] = names.Concat(new object[] { Library }).ToArray();
            doc["types"] = types.Concat(new object[] { 16 }).ToArray();
        }
        else
        {
            var callbacks = (object[])doc["root"];
            if (callbacks.Length == 0 || callbacks.Cast<Dictionary<string, object>>()
                .Any(c => (string)c["assemblyName"] == "SchoolDaysMods"))
                throw new InvalidDataException("Unexpected startup list or loader already registered.");
            var start = new { assemblyName = "SchoolDaysMods", nameSpace = "SchoolDaysMods",
                className = "Loader", methodName = "Start", loadTypes = 1, isUnityClass = false };
            doc["root"] = callbacks.Concat(new object[] { start }).ToArray();
        }
        return Json.Serialize(doc);
    }

    static void Change(bool install)
    {
        if (Process.GetProcessesByName("School Days").Length != 0)
            throw new IOException("Close School Days first.");
        if (!File.Exists(Path.Combine(Root, "School Days.exe")) ||
            !File.Exists(Path.Combine(Managed, "Assembly-CSharp.dll")))
            throw new IOException("Extract ModLoader and Mods beside School Days.exe first.");
        string source = Path.Combine(Here, Library);
        string dll = Path.Combine(Managed, Library);
        if (install && File.Exists(dll)) throw new IOException("The loader is already present.");
        if (!install && File.Exists(dll) && !File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(dll)))
            throw new IOException("Installed DLL differs. Use the matching loader version.");

        var paths = Lists.Select(n => Path.Combine(Data, n)).ToArray();
        var originals = Lists.Select(n => Path.Combine(Backup, n)).ToArray();
        var before = paths.Select(File.ReadAllBytes).ToArray();
        var after = new byte[Lists.Length][];
        for (int i = 0; i < Lists.Length; ++i)
        {
            byte[] clean = install ? before[i] : File.ReadAllBytes(originals[i]);
            if (install && File.Exists(originals[i]) && !File.ReadAllBytes(originals[i]).SequenceEqual(clean))
                throw new IOException("Existing backup differs from " + Lists[i] + ". Check the game version.");
            string registered = Registered(Encoding.UTF8.GetString(clean).TrimStart('\uFEFF'), i);
            if (!install && File.ReadAllText(paths[i]) != registered)
                throw new IOException(Lists[i] + " changed. Keeping your files intact.");
            after[i] = install ? Encoding.UTF8.GetBytes(registered) : clean;
        }
        if (install)
        {
            Directory.CreateDirectory(Backup);
            Directory.CreateDirectory(Path.Combine(Root, "Mods"));
            for (int i = 0; i < Lists.Length; ++i)
                if (!File.Exists(originals[i])) File.Copy(paths[i], originals[i]);
            File.Copy(source, dll);
        }
        int written = 0;
        try
        {
            for (; written < paths.Length; ++written) Replace(paths[written], after[written]);
            if (!install) File.Delete(dll);
        }
        catch
        {
            while (written > 0) { --written; Replace(paths[written], before[written]); }
            if (install) File.Delete(dll);
            throw;
        }
        Console.WriteLine(install ? "Installed. Launch School Days normally." :
            "Uninstalled. Original startup files restored. Your Mods folder was kept.");
    }

    static void Replace(string path, byte[] data)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllBytes(temp, data); File.Replace(temp, path, null); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
