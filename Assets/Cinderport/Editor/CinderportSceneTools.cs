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

        [MenuItem("Cinderport/Open Scene/The Beginning", priority = 20)]
        public static void OpenBeginning() => Open(HarborPlaces.Beginning);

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

        [MenuItem("Cinderport/Open Scene/Interiors/The Brass Mug")]
        static void OpenTheBrassMug() => Open("The Brass Mug");

        [MenuItem("Cinderport/Open Scene/Interiors/Chart Library")]
        static void OpenChartLibrary() => Open("Chart Library");

        [MenuItem("Cinderport/Open Scene/Interiors/Star House")]
        static void OpenStarHouse() => Open("Star House");

        [MenuItem("Cinderport/Open Scene/Interiors/Glass Garden")]
        static void OpenGlassGarden() => Open("Glass Garden");

        [MenuItem("Cinderport/Open Scene/Interiors/The Lost Archive")]
        static void OpenTheLostArchive() => Open("The Lost Archive");

        [MenuItem("Cinderport/Open Scene/Interiors/Prism Mine")]
        static void OpenPrismMine() => Open("Prism Mine");

        [MenuItem("Cinderport/Open Scene/Interiors/Driftglass Isle")]
        static void OpenDriftglassIsle() => Open("Driftglass Isle");

        [MenuItem("Cinderport/Open Scene/Interiors/Moonvault")]
        static void OpenMoonvault() => Open("Moonvault");

        [MenuItem("Cinderport/Open Scene/Interiors/Bronze Works")]
        static void OpenBronzeWorks() => Open("Bronze Works");

        [MenuItem("Cinderport/Open Scene/Interiors/Glassworks")]
        static void OpenGlassworks() => Open("Glassworks");

        [MenuItem("Cinderport/Open Scene/Reedwater/Reedwater Coast")]
        static void OpenReedwaterCoast() => Open("Reedwater Coast");

        [MenuItem("Cinderport/Open Scene/Reedwater/Copperpine Ridge")]
        static void OpenCopperpineRidge() => Open("Copperpine Ridge");

        [MenuItem("Cinderport/Open Scene/Reedwater/Hushwick")]
        static void OpenHushwick() => Open("Hushwick");

        [MenuItem("Cinderport/Open Scene/Reedwater/The Drowned Choir")]
        static void OpenTheDrownedChoir() => Open("The Drowned Choir");

        [MenuItem("Cinderport/Open Scene/Reedwater/Cinder Aqueduct")]
        static void OpenCinderAqueduct() => Open("Cinder Aqueduct");

        [MenuItem("Cinderport/Open Scene/Activities/Trail Camp")]
        static void OpenTrailCamp() => Open("Trail Camp");

        [MenuItem("Cinderport/Open Scene/Activities/The Sounding Sea")]
        static void OpenTheSoundingSea() => Open("The Sounding Sea");

        [MenuItem("Cinderport/Open Scene/Activities/The Fourth Place")]
        static void OpenTheFourthPlace() => Open("The Fourth Place");

        [MenuItem("Cinderport/Open Scene/Activities/The Bell at Low Tide")]
        static void OpenTheBellatLowTide() => Open("The Bell at Low Tide");

        [MenuItem("Cinderport/Open Scene/Activities/Where the Lantern Fell")]
        static void OpenWheretheLanternFell() => Open("Where the Lantern Fell");

        [MenuItem("Cinderport/Open Scene/Activities/Lowglass")]
        static void OpenLowglass() => Open("Lowglass");

        [MenuItem("Cinderport/Open Scene/Activities/Lantern Revel")]
        static void OpenLanternRevel() => Open("Lantern Revel");

        [MenuItem("Cinderport/Open Scene/Activities/Saltglass Cay")]
        static void OpenSaltglassCay() => Open("Saltglass Cay");

        [MenuItem("Cinderport/Open Scene/Activities/The Riven Gull")]
        static void OpenTheRivenGull() => Open("The Riven Gull");

        [MenuItem("Cinderport/Open Scene/Activities/Beacon Reef")]
        static void OpenBeaconReef() => Open("Beacon Reef");

        [MenuItem("Cinderport/Open Scene/Activities/Last Watch Atoll")]
        static void OpenLastWatchAtoll() => Open(ExplorationStage.Title(ExplorationStage.Atoll));

        [MenuItem("Cinderport/Open Scene/Activities/Amber Shoals")]
        static void OpenAmberShoals() => Open("Amber Shoals");

        [MenuItem("Cinderport/Open Scene/Activities/The Sunken Hold")]
        static void OpenTheSunkenHold() => Open("The Sunken Hold");

        [MenuItem("Cinderport/Open Scene/Activities/Starlit Breakwater")]
        static void OpenStarlitBreakwater() => Open("Starlit Breakwater");

        [MenuItem("Cinderport/Open Scene/Activities/Lantern Ford")]
        static void OpenLanternFord() => Open("Lantern Ford");

        [MenuItem("Cinderport/Open Scene/Activities/Echo Pines")]
        static void OpenEchoPines() => Open("Echo Pines");

        [MenuItem("Cinderport/Open Scene/Reedwater/The Keel Archive")]
        static void OpenKeelArchive() => Open("The Keel Archive");

        [MenuItem("Cinderport/Open Scene/Reedwater/The Star Forge")]
        static void OpenStarForge() => Open("The Star Forge");

        [MenuItem("Cinderport/Open Scene/Inland/The Last Ferry")]
        static void OpenLastFerry() => Open(ExplorationStage.Title(ExplorationStage.Knight));

        [MenuItem("Cinderport/Open Scene/Reedwater/The Seed Vault")]
        static void OpenSeedVault() => Open("The Seed Vault");

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        static void DrawMapBounds(ExplorationStage map,GizmoType type)
        {
            if(Application.isPlaying || !map || map.walkArea.width<=0) return;
            var old=Gizmos.color;
            Gizmos.color=new Color(.3f,1,.8f,.7f);
            Gizmos.DrawWireCube(map.transform.TransformPoint(map.walkArea.center),map.walkArea.size);
            Gizmos.color=old;
        }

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
