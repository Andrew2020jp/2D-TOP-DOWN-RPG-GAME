using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Cinderport
{
    // A single transparent layer per ground renderer. No tile edits, additional
    // lights, physics objects or texture uploads during play.
    internal sealed class HarborCurrent : MonoBehaviour
    {
        internal enum Surface { Pond, Strait, Port, River, Canal, Pier, Shrine, Reach, Kiln, Causeway, Ocean, Fountain, Quay, Island, Vault, Atoll }
        // Drift in logical pixels per second, pixels per unit (zero for UI), shader mask.
        static readonly Vector4[] Flow = {
            new Vector4(1.8f,-.65f,16,0), new Vector4(3,-5,16,0),
            new Vector4(4,1.6f,16,1), new Vector4(1.6f,-9,12,2), new Vector4(2,-2.5f,12,2),
            new Vector4(2,-.6f,0,3), new Vector4(5,1.4f,22,4), new Vector4(6,1.5f,20,5),
            new Vector4(2.4f,-1,22,6), new Vector4(1,-4,20,7), new Vector4(5,-2,0,8),
            new Vector4(1,0,44,9), new Vector4(3,1,0,10), new Vector4(-5,2,21,11), new Vector4(2,1,21,12),
            new Vector4(2.2f,-5.5f,16,13)
        };
        static readonly Material[] Materials = new Material[Flow.Length];
        Mesh tiles;

        internal static Material For(Surface surface)
        {
            int id=(int)surface;
            if(Materials[id]) return Materials[id];
            var shader=Resources.Load<Shader>("HarborCurrent");
            if(!shader || !shader.isSupported) return null;
            var material=new Material(shader){name="Current "+surface, hideFlags=HideFlags.HideAndDontSave};
            material.SetVector("_Flow",Flow[id]);
            return Materials[id]=material;
        }

        internal static SpriteRenderer Over(SpriteRenderer ground, Surface surface)
        {
            var material=For(surface);
            if(!ground || !material) return null;
            var child=new GameObject("Current "+surface);
            child.transform.SetParent(ground.transform,false);
            var layer=child.AddComponent<SpriteRenderer>();
            layer.sprite=ground.sprite;
            layer.sharedMaterial=material;
            layer.sortingLayerID=ground.sortingLayerID;
            layer.sortingOrder=ground.sortingOrder+1;
            return layer;
        }

        internal static void IslandRoom(SpriteRenderer ground, bool moon)
        {
            if(ground) Over(ground,moon ? Surface.Vault : Surface.Island);
        }

        internal static void Inland(string scene)
        {
            var kind=scene==HarborPlaces.LanternBridge || scene==HarborPlaces.CrystalKeep ?
                Surface.Strait : Surface.Pond;
            var water=new Dictionary<TileBase,bool>();
            var shapes=new Dictionary<Sprite,(Vector2[] points,Vector2[] uv,ushort[] indices)>();
            foreach(var map in FindObjectsOfType<Tilemap>())
            {
                if(!map.TryGetComponent<TilemapRenderer>(out var source) || !source.enabled) continue;
                var vertices=new List<Vector3>();
                var uv=new List<Vector2>();
                var triangles=new List<int>();
                Texture atlas=null;
                // Both RuleTile and the hand-placed water tiles use this sheet.
                // Reuse each sprite's actual UVs so corners follow the existing shore.
                var bounds=map.cellBounds;
                foreach(var cell in bounds.allPositionsWithin)
                {
                    var tile=map.GetTile(cell);
                    if(!tile) continue;
                    if(!water.TryGetValue(tile,out bool wet))
                    {
                        string name=tile.name;
                        water[tile]=wet=name=="Water" || name.StartsWith("Water Tiles_",System.StringComparison.Ordinal);
                    }
                    if(!wet) continue;
                    var sprite=map.GetSprite(cell);
                    if(!sprite) continue;
                    if(!shapes.TryGetValue(sprite,out var shape))
                        shapes[sprite]=shape=(sprite.vertices,sprite.uv,sprite.triangles);
                    if(!atlas) atlas=sprite.texture;
                    var matrix=map.GetTransformMatrix(cell);
                    var center=map.GetCellCenterLocal(cell);
                    int offset=vertices.Count;
                    foreach(var pt in shape.points) vertices.Add(center+matrix.MultiplyPoint3x4(pt));
                    uv.AddRange(shape.uv);
                    foreach(var index in shape.indices) triangles.Add(offset+index);
                }
                if(!atlas || vertices.Count==0) continue;
                var material=For(kind);
                if(!material) return;
                var child=new GameObject("Current "+kind);
                child.transform.SetParent(map.transform,false);
                child.transform.localPosition=Vector3.back*.02f;
                var mesh=new Mesh { name="Water surface" };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(triangles,0);
                mesh.UploadMeshData(true);
                child.AddComponent<HarborCurrent>().tiles=mesh;
                child.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                renderer.sortingLayerID=source.sortingLayerID;
                renderer.sortingOrder=source.sortingOrder;
                var props=new MaterialPropertyBlock();
                props.SetTexture("_MainTex",atlas);
                renderer.SetPropertyBlock(props);
            }
        }

        void OnDestroy() { if(tiles) Destroy(tiles); }
    }
}
