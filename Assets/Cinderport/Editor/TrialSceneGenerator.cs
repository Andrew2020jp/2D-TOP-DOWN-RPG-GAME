using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Cinderport
{
    // Explicit batch bootstrap for missing scenes only. Never replace hand-edited layouts.
    public static class TrialSceneGenerator
    {
        const string Art="Assets/Cinderport/Art/Trials";
        static readonly Dictionary<Sprite,Sprite> sprites=new Dictionary<Sprite,Sprite>();

        internal static Sprite Persist(Sprite source,string label,string folder=Art)
        {
            if(AssetDatabase.Contains(source)) return source;
            if(sprites.TryGetValue(source,out var cached) && cached) return cached;
            var tex=source.texture;
            var rect=source.rect;
            var rt=RenderTexture.GetTemporary(tex.width,tex.height,0,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            var copy=new Texture2D((int)rect.width,(int)rect.height,TextureFormat.RGBA32,false);
            try
            {
                Graphics.Blit(tex,rt);
                RenderTexture.active=rt;
                copy.ReadPixels(rect,0,0);
                copy.Apply();
            }
            finally { RenderTexture.active=previous; RenderTexture.ReleaseTemporary(rt); }
            var data=copy.EncodeToPNG();
            Object.DestroyImmediate(copy);
            string file=folder+"/"+label+"-"+Hash128.Compute(data).ToString().Substring(0,12)+".png";
            if(!File.Exists(file))
            {
                File.WriteAllBytes(file,data);
                AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(file);
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=source.pixelsPerUnit;
                importer.mipmapEnabled=false;
                importer.maxTextureSize=4096;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.filterMode=tex.filterMode;
                importer.wrapMode=TextureWrapMode.Clamp;
                var settings=new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment=(int)SpriteAlignment.Custom;
                settings.spritePivot=source.pivot/rect.size;
                settings.spriteMeshType=SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            var result=AssetDatabase.LoadAssetAtPath<Sprite>(file);
            if(!result) throw new IOException(file);
            return sprites[source]=result;
        }

        public static void Generate()
        {
            if(!Application.isBatchMode) throw new System.InvalidOperationException("Use a dedicated batch editor.");
            if(!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder("Assets/Cinderport/Art","Trials");
            var list=EditorBuildSettings.scenes.ToList();
            var material=AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            for(int id=0;id<3;id++) for(int mode=0;mode<2;mode++)
            {
                bool arena=mode==1;
                string path="Assets/Scenes/"+TrialStage.SceneName(id*4,arena)+".unity";
                if(!File.Exists(path))
                {
                    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                    var builder=new GameObject("Builder").AddComponent<HarborWorld>();
                    for(int i=0;i<(arena?1:4);i++)
                    {
                        int floor=id*4+(arena?3:i);
                        var layout=builder.CreateTrialLayout(floor,arena);
                        layout.transform.position=new Vector3(i*108,0,0);
                        foreach(var sr in layout.GetComponentsInChildren<SpriteRenderer>(true))
                        {
                            sr.sharedMaterial=material;
                            string label=sr.name=="Masonry" ? "Floor"+floor : sr.name=="Guardian" || sr.name=="Sanctum" ? sr.name+id : "Prop";
                            sr.sprite=Persist(sr.sprite,label);
                        }
                    }
                    Object.DestroyImmediate(builder.gameObject);
                    if(!EditorSceneManager.SaveScene(scene,path)) throw new IOException(path);
                }
                if(!list.Any(s=>s.path==path)) list.Add(new EditorBuildSettingsScene(path,true));
                Debug.Log("Trial scene ready "+path);
            }
            EditorBuildSettings.scenes=list.ToArray();
            AssetDatabase.SaveAssets();
        }
    }
}
