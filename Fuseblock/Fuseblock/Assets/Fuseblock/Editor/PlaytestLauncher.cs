using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fuseblock.EditorTools
{
    /// <summary>Starts the self-playing test. Results go to Logs/FuseblockPlaytest.txt.</summary>
    [InitializeOnLoad]
    public static class PlaytestLauncher
    {
        const string Wanted = "Fuseblock.Playtest", OldBackground = "Fuseblock.OldBackground", OldFocus = "Fuseblock.OldFocus", OldEditor = "Fuseblock.OldEditor";

        static PlaytestLauncher() { EditorApplication.playModeStateChanged += OnChange; }

        [MenuItem("Tools/Fuseblock/Run automatic playtest (workshop)")]
        public static void RunWorkshop() => Run(Builder.MainScene, "route");

        [MenuItem("Tools/Fuseblock/Run automatic playtest (fusion only)")]
        public static void RunFusion() => Run(Builder.TestScene, "fusion");

        static void Run(string scene, string mode)
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(scene);
            SessionState.SetString(Wanted, mode);
            SessionState.SetBool(OldBackground, PlayerSettings.runInBackground);
            SessionState.SetInt(OldFocus, (int)InputSystem.settings.backgroundBehavior);
            SessionState.SetInt(OldEditor, (int)InputSystem.settings.editorInputBehaviorInPlayMode);
            EditorApplication.EnterPlaymode();
        }

        static void OnChange(PlayModeStateChange change)
        {
            string mode = SessionState.GetString(Wanted, "");
            if (mode == "") return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                // Let the test run while another window is in front.
                Application.runInBackground = true;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                var bot = new GameObject("Playtest bot").AddComponent<PlaytestBot>();
                bot.fusionOnly = mode == "fusion";
                bot.trail = new Vector3[85];
                for (int i = 0; i < bot.trail.Length; i++) bot.trail[i] = new Vector3(Builder.TrailX(i), Builder.TrailY(i), i);
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseString(Wanted);
                PlayerSettings.runInBackground = SessionState.GetBool(OldBackground, false);
                InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)SessionState.GetInt(OldFocus, 0);
                InputSystem.settings.editorInputBehaviorInPlayMode = (InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(OldEditor, 0);
            }
        }
    }
}
