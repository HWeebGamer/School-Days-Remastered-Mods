using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SchoolDaysMods;
using UnityEngine;

namespace BetterBack
{
    public sealed class Entry : IMod
    {
        public void Load(GameObject host, string directory)
        {
            Assembly.LoadFrom(Path.Combine(directory, "0Harmony.dll"));
            Rewind.Install();
        }
    }

    public static class Rewind
    {
        private sealed class Snapshot
        {
            public GameState State;
            public string RoutePoint;
            public GameState[] SavePoints;
        }

        // The last entry is the start of the scene currently playing.
        private static readonly List<Snapshot> history = new List<Snapshot>();
        private static string backLanding;
        private static readonly MethodInfo startScript = typeof(Main).GetMethod("StartScript",
            BindingFlags.Instance | BindingFlags.NonPublic, null,
            new Type[] { typeof(GameState), typeof(float), typeof(bool) }, null);

        private static bool NormalPlay
        {
            get { return !AppState.IsReplaying && !AppState.IsGuiding && !AppState.IsGuidedSave; }
        }

        public static void Install()
        {
            if (startScript == null) throw new MissingMethodException("Main.StartScript");
            Harmony harmony = new Harmony("schooldaysmods.betterback");
            harmony.Patch(AccessTools.Method(typeof(Main), "BackOneStageOrReset"),
                transpiler: new HarmonyMethod(typeof(Rewind), "InsertRewind"));
            GameEvents.OnGameStarted += Reset;
            GameEvents.OnSceneChanged += Remember;
        }

        // Keep the original button, input checks, fade, media cleanup and backlog work.
        // Intervene at the point where the game decides which scene to play.
        public static IEnumerable<CodeInstruction> InsertRewind(IEnumerable<CodeInstruction> instructions, ILGenerator il)
        {
            List<CodeInstruction> body = new List<CodeInstruction>(instructions);
            MethodInfo rewind = AccessTools.Method(typeof(History), "RewindTo");
            int index = body.FindIndex(delegate(CodeInstruction i) { return i.Calls(rewind); });
            if (index < 0 || index + 1 >= body.Count) throw new MissingMethodException("Unsupported Back routine");
            Label original = il.DefineLabel();
            body[index + 1].labels.Add(original);
            body.InsertRange(index + 1, new CodeInstruction[] {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Rewind), "TryRewind")),
                new CodeInstruction(OpCodes.Brfalse, original),
                new CodeInstruction(OpCodes.Ret)
            });
            return body;
        }

        private static void Reset()
        {
            history.Clear();
            Remember(false);
        }

        private static void Remember(bool seen)
        {
            // A normal scene start or load begins a new sequence of Back presses.
            backLanding = null;
            try
            {
                GameState active = AppState.ActiveGameState;
                if (!NormalPlay || active == null || String.IsNullOrEmpty(active.file)) { history.Clear(); return; }
                if (history.Count > 0 && history[history.Count - 1].State.file == active.file) return;
                SaveData save = AppState.CurrentSave;
                history.Add(new Snapshot {
                    State = StoryRuntime.CopyAtSceneStart(active),
                    RoutePoint = RouteMapDataHandler.CurrentRoutePoint,
                    SavePoints = save == null || save.GameStatesAtSavePoints == null ? null :
                        (GameState[])save.GameStatesAtSavePoints.Clone()
                });
                if (history.Count > 129) history.RemoveAt(0);
            }
            catch (Exception e) { history.Clear(); Loader.Log("BetterBack capture failed: " + e); }
        }

        public static bool TryRewind(Main player)
        {
            GameState active = AppState.ActiveGameState;
            if (!NormalPlay || active == null || AppState.IsLoading || AppState.IsInCredits || AppState.IsInPostCredits)
                return false;
            string oldPoint = RouteMapDataHandler.CurrentRoutePoint;
            SaveData oldSave = AppState.CurrentSave;
            try
            {
                bool restart = backLanding != active.file;
                int index = history.Count - (restart ? 1 : 2);
                Snapshot previous = index >= 0 && history[history.Count - 1].State.file == active.file
                    ? history[index] : null;
                GameState target;
                if (previous != null)
                {
                    target = previous.State.Copy();
                }
                else
                {
                    // After loading a save, let the game resolve the route on a preview copy.
                    target = StoryRuntime.CopyAtSceneStart(active);
                    if (!restart)
                    {
                        if (!StoryRuntime.Back(target) || target.file == active.file) return false;
                        target = StoryRuntime.CopyAtSceneStart(target);
                    }
                }
                if (String.IsNullOrEmpty(target.file) || target.GameOver()) return false;
                ScriptEvent script = new ScriptEvent();
                script.ScriptLoad(target.file, GlobalSettingsHandler.SubtitleLocale.ToString(), 0f);
                if (script.size == 0) return false;
                target.backlog.RewindTo(target.file);
                target.timer = 0f;
                target.skip = 0f;
                if (previous != null)
                {
                    RouteMapDataHandler.CurrentRoutePoint = previous.RoutePoint;
                    if (oldSave != null && oldSave.GameStatesAtSavePoints != null && previous.SavePoints != null)
                    {
                        SaveData restored = SaveData.Copy(oldSave);
                        restored.GameStatesAtSavePoints = (GameState[])previous.SavePoints.Clone();
                        AppState.CurrentSave = restored;
                    }
                    history.RemoveRange(index + 1, history.Count - index - 1);
                }
                else
                {
                    history.Clear();
                    int point;
                    if (target.TryFindMostRecentSavePoint(out point)) RouteMapDataHandler.CurrentRoutePoint = "SP" + point;
                }
                AppState.ActiveGameState = target;
                startScript.Invoke(player, new object[] { target, 0f, false });
                // StartScript raises OnSceneChanged synchronously. Mark the landing
                // afterwards so the next press steps back, even in a choice scene.
                backLanding = target.file;
                player.FeelingsUpdate(false);
                Loader.Log("BetterBack: " + active.file + " -> " + target.file +
                    (restart ? " (restart)" : " (previous scene)") + (previous == null ? " [route]" : " [snapshot]"));
                return true;
            }
            catch (Exception e)
            {
                AppState.ActiveGameState = active;
                AppState.CurrentSave = oldSave;
                RouteMapDataHandler.CurrentRoutePoint = oldPoint;
                history.Clear();
                backLanding = null;
                Loader.Log("BetterBack reverted to the game's Back behavior: " + e);
                return false;
            }
        }
    }
}
