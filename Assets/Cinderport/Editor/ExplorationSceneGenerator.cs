using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Cinderport
{
    // The builder is a one-time authoring tool. Existing scenes are never overwritten.
    public static class ExplorationSceneGenerator
    {
        const string Art="Assets/Cinderport/Art/Exploration";
        public static void Generate()
        {
            if(!Application.isBatchMode) throw new System.InvalidOperationException("Use a dedicated batch editor.");
            if(!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder("Assets/Cinderport/Art","Exploration");
            var list=EditorBuildSettings.scenes.ToList();
            var material=AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            for(int i=0;i<ExplorationStage.Count;i++)
            {
                string path="Assets/Scenes/"+ExplorationStage.Title(i)+".unity";
                if(!File.Exists(path))
                {
                    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                    ExplorationStage map;
                    if(i<ExplorationStage.Camp || i>=ExplorationStage.CoastStart && i<ExplorationStage.TrailStart || i>=ExplorationStage.HiddenStart)
                    {
                        var builder=new GameObject("Builder").AddComponent<HarborWorld>();
                        map=i==ExplorationStage.Atoll ? builder.AuthorAtoll() :
                            i==ExplorationStage.Knight ? builder.AuthorLastFerry() :
                            i>=ExplorationStage.HiddenStart ? builder.AuthorHiddenRoom(i-ExplorationStage.HiddenStart) :
                            i>=ExplorationStage.CoastStart ? builder.AuthorCoast(i-ExplorationStage.CoastStart) : i<ExplorationStage.FrontierStart ? builder.AuthorRoom(i) : builder.AuthorFrontier(i-ExplorationStage.FrontierStart);
                        Object.DestroyImmediate(builder);
                    }
                    else map=HarborUI.AuthorActivity(i);
                    foreach(var sr in map.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        sr.sharedMaterial=material;
                        sr.sprite=TrialSceneGenerator.Persist(sr.sprite,sr==map.terrain?"Ground":"Prop",Art);
                    }
                    if(map.surface) map.surface=TrialSceneGenerator.Persist(map.surface,"Surface",Art);
                    foreach(var image in map.GetComponentsInChildren<Image>(true))
                        if(image.sprite) image.sprite=TrialSceneGenerator.Persist(image.sprite,"Prop",Art);
                    if(!EditorSceneManager.SaveScene(scene,path)) throw new IOException(path);
                }
                if(!list.Any(s=>s.path==path)) list.Add(new EditorBuildSettingsScene(path,true));
                Debug.Log("Exploration scene ready "+path);
            }
            EditorBuildSettings.scenes=list.ToArray();
            AssetDatabase.SaveAssets();
        }
    }
}
