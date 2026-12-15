#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Cinderport
{
    // Editor convenience tools for opening unified scenes, launching from Main Menu,
    // and visualizing spawn markers inside Scene View.
    public static class CinderportSceneTools
    {
        const string Root = "Assets/Scenes/";

        [MenuItem("Cinderport/Play From Main Menu", priority = 0)]
        public static void PlayFromMainMenu()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Root + "Main Menu.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Cinderport/Open Scene/Main Menu", priority = 20)]
        public static void OpenMainMenu() => Open("Main Menu");

        [MenuItem("Cinderport/Open Scene/Lantern Wood", priority = 21)]
        public static void OpenLanternWood() => Open(HarborPlaces.LanternWood);

        [MenuItem("Cinderport/Open Scene/Eastwatch", priority = 22)]
        public static void OpenEastwatch() => Open(HarborPlaces.Eastwatch);

        [MenuItem("Cinderport/Open Scene/Cinderport (Harbor Town)", priority = 23)]
        public static void OpenCinderport() => Open("Cinderport");

        [MenuItem("Cinderport/Open Scene/Ashen Causeway (West Route)", priority = 24)]
        public static void OpenCauseway() => Open("Ashen Causeway");

        [MenuItem("Cinderport/Open Scene/Saltwind Reach (East Route)", priority = 25)]
        public static void OpenReach() => Open("Saltwind Reach");

        [MenuItem("Cinderport/Open Scene/West Kiln (Boss 1)", priority = 26)]
        public static void OpenKiln() => Open("West Kiln");

        [MenuItem("Cinderport/Open Scene/Tide Shrine (Boss 2)", priority = 27)]
        public static void OpenShrine() => Open("Tide Shrine");

        [MenuItem("Cinderport/Open Scene/Keelgrave", priority = 28)]
        public static void OpenKeelgrave() => Open("Keelgrave");

        [MenuItem("Cinderport/Open Scene/Drowned Captain", priority = 29)]
        public static void OpenDrownedCaptain() => Open("Drowned Captain");

        [MenuItem("Cinderport/Open Scene/Starfall Vault", priority = 30)]
        public static void OpenStarfallVault() => Open("Starfall Vault");

        [MenuItem("Cinderport/Open Scene/Star Eater", priority = 31)]
        public static void OpenStarEater() => Open("Star Eater");

        [MenuItem("Cinderport/Open Scene/Thornheart", priority = 32)]
        public static void OpenThornheart() => Open("Thornheart");

        [MenuItem("Cinderport/Open Scene/Thorn Matron", priority = 33)]
        public static void OpenThornMatron() => Open("Thorn Matron");

        [MenuItem("Cinderport/Select Harbor World", priority = 50)]
        public static void SelectHarborWorld()
        {
            var world = Object.FindObjectOfType<HarborWorld>();
            if (!world)
            {
                Debug.Log("No Harbor World object in the current scene.");
                return;
            }
            Selection.activeGameObject = world.gameObject;
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
        }

        static void Open(string name)
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Cinderport", "Stop Play Mode before switching scenes in the Editor.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Root + name + ".unity", OpenSceneMode.Single);
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        static void DrawHarborGizmos(HarborWorld world, GizmoType gizmoType)
        {
            if (Application.isPlaying || !world) return;
            var arrival = world.transform.Find("Arrival");
            if (arrival)
            {
                Gizmos.color = new Color(0.32f, 0.96f, 0.85f, 0.9f);
                Gizmos.DrawWireSphere(arrival.position, 0.45f);
                Handles.Label(arrival.position + Vector3.up * 0.65f, "Arrival (Spawn)");
            }
        }
    }
}
#endif
