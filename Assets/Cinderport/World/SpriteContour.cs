using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Cinderport
{
    // Solid props follow the outside of their opaque pixels (alpha >= 50%).
    // Outlines are traced from source pixels once per sprite. Only the outside
    // matters: a transparent window is never a walkable pocket inside a house.
    internal static class SpriteContour
    {
        sealed class Opacity
        {
            readonly int width;
            readonly ulong[] bits;
            internal Opacity(Color32[] pixels, int w, int h)
            {
                width = w;
                bits = new ulong[(w * h + 63) / 64];
                int n = Mathf.Min(pixels.Length, w * h);
                for (int i = 0; i < n; i++)
                    if (pixels[i].a >= 128) bits[i >> 6] |= 1UL << (i & 63);
            }
            internal bool this[int x, int y]
            {
                get { int i = y * width + x; return (bits[i >> 6] >> (i & 63) & 1UL) != 0; }
            }
        }

        // Keyed by instance id so the cache never keeps an unloaded scene's art alive.
        static readonly Dictionary<int, Opacity> opacity = new Dictionary<int, Opacity>();
        static readonly Dictionary<int, Vector2[][]> shapes = new Dictionary<int, Vector2[][]>();

        // Decoded sheets keep a one-bit copy after their pixels leave CPU memory.
        internal static void Remember(Texture2D texture, Color32[] pixels)
        {
            if (texture) opacity[texture.GetInstanceID()] = new Opacity(pixels, texture.width, texture.height);
        }

        static Opacity Read(Texture2D texture)
        {
            int id = texture.GetInstanceID();
            if (opacity.TryGetValue(id, out var known)) return known;
            Color32[] pixels = null;
#if UNITY_EDITOR
            string path = UnityEditor.AssetDatabase.GetAssetPath(texture);
            if (!string.IsNullOrEmpty(path) && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && File.Exists(path))
            {
                var file = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (file.LoadImage(File.ReadAllBytes(path)) && file.width == texture.width && file.height == texture.height)
                    pixels = file.GetPixels32();
                Discard(file);
            }
#endif
            if (pixels == null && texture.isReadable)
                try { pixels = texture.GetPixels32(); } catch (UnityException) { pixels = null; }
            if (pixels == null)
            {
                // Imported and compressed art: copy it back from the GPU once.
                var target = RenderTexture.GetTemporary(texture.width, texture.height, 0,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                var previous = RenderTexture.active;
                var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false, true);
                try
                {
                    Graphics.Blit(texture, target);
                    RenderTexture.active = target;
                    copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0, false);
                    pixels = copy.GetPixels32();
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(target);
                    Discard(copy);
                }
            }
            return opacity[id] = new Opacity(pixels, texture.width, texture.height);
        }

        static void Discard(UnityEngine.Object obj)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        // Closed outer loops in sprite space, normalized to the sprite rect (0..1).
        internal static Vector2[][] Shape(Sprite sprite)
        {
            int id = sprite.GetInstanceID();
            if (shapes.TryGetValue(id, out var known)) return known;
            Vector2[][] loops = null;
            Rect area = sprite.rect;
            Vector2 offset = Vector2.zero;
            bool usable = sprite.texture;
            if (usable && sprite.packed)
            {
                try
                {
                    usable = sprite.packingRotation == SpritePackingRotation.None;
                    area = sprite.textureRect;
                    offset = sprite.textureRectOffset;
                }
                catch (UnityException) { usable = false; }
            }
            if (usable)
            {
                var mask = Read(sprite.texture);
                int x0 = Mathf.RoundToInt(area.x), y0 = Mathf.RoundToInt(area.y);
                int w = Mathf.RoundToInt(area.width), h = Mathf.RoundToInt(area.height);
                var traced = Trace((x, y) => mask[x0 + x, y0 + y], w, h);
                if (traced.Count > 0)
                {
                    loops = traced.ConvertAll(loop => Array.ConvertAll(loop, p =>
                        new Vector2((p.x + offset.x) / sprite.rect.width, (p.y + offset.y) / sprite.rect.height))).ToArray();
                }
            }
            if (loops == null) loops = PhysicsShape(sprite);
            return shapes[id] = loops;
        }

        static Vector2[][] PhysicsShape(Sprite sprite)
        {
            var result = new List<Vector2[]>();
            var points = new List<Vector2>();
            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                points.Clear();
                sprite.GetPhysicsShape(i, points);
                if (points.Count < 3) continue;
                result.Add(points.ConvertAll(p => new Vector2(
                    (p.x * sprite.pixelsPerUnit + sprite.pivot.x) / sprite.rect.width,
                    (p.y * sprite.pixelsPerUnit + sprite.pivot.y) / sprite.rect.height)).ToArray());
            }
            if (result.Count == 0)
                result.Add(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            return result.ToArray();
        }

        // Directed marching squares on a doubled grid. Diagonal contacts are split
        // so a loop never crosses itself. Every outer loop is kept unless it is a
        // speck: a detached barrel, fence post or second crate stays solid.
        internal static List<Vector2[]> Trace(Func<int, int, bool> opaque, int w, int h)
        {
            bool Solid(int x, int y) => (uint)x < (uint)w && (uint)y < (uint)h && opaque(x, y);
            int pitch = 2 * w + 1;
            var edges = new Dictionary<int, int>();
            for (int y = 0; y <= h; y++)
            {
                int code = 0;
                for (int x = 0; x <= w; x++)
                {
                    code = ((code & 2) >> 1) | ((code & 4) << 1) |
                        (Solid(x, y - 1) ? 2 : 0) | (Solid(x, y) ? 4 : 0);
                    if (code == 0 || code == 15) continue;
                    int center = 2 * y * pitch + 2 * x;
                    int l = center - 1, r = center + 1, b = center - pitch, t = center + pitch;
                    switch (code)
                    {
                        case 1: edges[b] = l; break;
                        case 2: edges[r] = b; break;
                        case 3: edges[r] = l; break;
                        case 4: edges[t] = r; break;
                        case 5: edges[b] = l; edges[t] = r; break;
                        case 6: edges[t] = b; break;
                        case 7: edges[t] = l; break;
                        case 8: edges[l] = t; break;
                        case 9: edges[b] = t; break;
                        case 10: edges[r] = b; edges[l] = t; break;
                        case 11: edges[r] = t; break;
                        case 12: edges[l] = r; break;
                        case 13: edges[b] = r; break;
                        case 14: edges[l] = b; break;
                    }
                }
            }

            var visited = new HashSet<int>();
            var found = new List<(float area, List<Vector2> loop)>();
            float largest = 0;
            foreach (int start in edges.Keys)
            {
                if (visited.Contains(start)) continue;
                int at = start;
                float area = 0;
                var loop = new List<Vector2>();
                do
                {
                    visited.Add(at);
                    int next = edges[at];
                    var a = new Vector2(at % pitch, at / pitch) * .5f;
                    var b = new Vector2(next % pitch, next / pitch) * .5f;
                    area += a.x * b.y - a.y * b.x;
                    loop.Add(a);
                    at = next;
                } while (at != start);
                if (area <= 0) continue; // holes run the other way
                found.Add((area, loop));
                largest = Mathf.Max(largest, area);
            }
            var result = new List<Vector2[]>();
            // About one percent of the picture: invisible at any zoom, and it
            // keeps leafy or furry edges from turning into hundreds of corners.
            float tolerance = Mathf.Clamp(Mathf.Max(w, h) * .008f, .5f, 4f);
            var simple = new List<Vector2>();
            foreach (var (area, loop) in found)
            {
                // Areas are doubled; ignore flecks under ~12 pixels or 4% of the main body.
                if (area < Mathf.Max(24, largest * .04f)) continue;
                loop.Add(loop[0]);
                simple.Clear();
                LineUtility.Simplify(loop, tolerance, simple);
                if (simple.Count < 4) continue;
                simple.RemoveAt(simple.Count - 1);
                result.Add(simple.ToArray());
            }
            return result;
        }

        // The collision lives on a child of the picture, so moving, scaling or
        // flipping the picture in Scene view carries the solid with it. Keeping it
        // off the renderer stops Unity from trying to outline runtime textures.
        internal static PolygonCollider2D Solid(SpriteRenderer renderer)
        {
            var sprite = renderer.sprite;
            var loops = Shape(sprite);
            var holder = renderer.transform.Find(SolidName);
            if (!holder)
            {
                holder = new GameObject(SolidName) { layer = renderer.gameObject.layer }.transform;
                holder.SetParent(renderer.transform, false);
            }
            if (!holder.TryGetComponent(out PolygonCollider2D shape)) shape = holder.gameObject.AddComponent<PolygonCollider2D>();
            var pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            Vector2 size = renderer.drawMode == SpriteDrawMode.Simple
                ? sprite.rect.size / sprite.pixelsPerUnit : renderer.size;
            shape.offset = Vector2.zero;
            shape.pathCount = loops.Length;
            for (int k = 0; k < loops.Length; k++)
            {
                var points = new Vector2[loops[k].Length];
                for (int i = 0; i < points.Length; i++)
                {
                    var v = Vector2.Scale(loops[k][i] - pivot, size);
                    points[i] = new Vector2(renderer.flipX ? -v.x : v.x, renderer.flipY ? -v.y : v.y);
                }
                shape.SetPath(k, points);
            }
            FitPhysics(shape);
            return shape;
        }

        // Box2D may reject sliver triangles after the sprite is scaled and
        // moved into its playing position. Retriangulate just the affected
        // props, then simplify their shortest edges if necessary.
        internal static void FitStage(GameObject stage)
        {
            foreach (var shape in stage.GetComponentsInChildren<PolygonCollider2D>())
                if (shape.name == SolidName) FitPhysics(shape);
        }

        static void FitPhysics(PolygonCollider2D shape)
        {
            if (shape.errorState == ColliderErrorState2D.None) return;
            shape.useDelaunayMesh = true;
            if (shape.errorState == ColliderErrorState2D.None) return;
            var original = new List<Vector2>[shape.pathCount];
            for (int k = 0; k < original.Length; k++)
            {
                var path = original[k] = new List<Vector2>(shape.GetPath(k));
                path.Add(path[0]);
            }
            var simple = new List<Vector2>();
            var scale = shape.transform.lossyScale;
            float size = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), .001f);
            for (float step = .005f; step <= .08f && shape.errorState != ColliderErrorState2D.None; step *= 1.5f)
            {
                for (int k = 0; k < original.Length; k++)
                {
                    simple.Clear();
                    LineUtility.Simplify(original[k], step / size, simple);
                    if (simple.Count < 4) continue;
                    simple.RemoveAt(simple.Count - 1);
                    shape.SetPath(k, simple);
                }
            }
        }

        internal const string SolidName = "Solid";

        // The port's walking directions use rectangles. Scan the same outline
        // into strips and join strips that line up, for the grid only. Physical
        // contact always uses the polygon itself.
        internal static void RegisterPath(PolygonCollider2D shape)
        {
            if (!shape) return;
            var paths = new List<Vector2[]>();
            float min = float.PositiveInfinity, max = float.NegativeInfinity;
            for (int k = 0; k < shape.pathCount; k++)
            {
                var path = shape.GetPath(k);
                for (int i = 0; i < path.Length; i++)
                {
                    var world = path[i] = (Vector2)shape.transform.TransformPoint(path[i] + shape.offset);
                    min = Mathf.Min(min, world.y);
                    max = Mathf.Max(max, world.y);
                }
                paths.Add(path);
            }
            if (paths.Count == 0) return;
            const float step = .2f, slack = .3f;
            int rows = Mathf.Max(1, Mathf.CeilToInt((max - min) / step));
            float height = (max - min) / rows;
            var crossings = new List<float>();
            var open = new List<Rect>();
            var next = new List<Rect>();
            for (int j = 0; j < rows; j++)
            {
                float y0 = min + j * height;
                crossings.Clear();
                // Three scan lines per row: a strip covers the widest part of its row.
                var spans = new List<Vector2>();
                for (int s = 0; s < 3; s++)
                {
                    float y = y0 + height * (.08f + .42f * s);
                    crossings.Clear();
                    foreach (var path in paths)
                    {
                        var a = path[path.Length - 1];
                        foreach (var b in path)
                        {
                            if ((a.y < y) != (b.y < y)) crossings.Add(a.x + (b.x - a.x) * (y - a.y) / (b.y - a.y));
                            a = b;
                        }
                    }
                    crossings.Sort();
                    for (int i = 1; i < crossings.Count; i += 2) spans.Add(new Vector2(crossings[i - 1], crossings[i]));
                }
                spans.Sort((u, v) => u.x.CompareTo(v.x));
                var merged = new List<Vector2>();
                foreach (var span in spans)
                {
                    if (merged.Count > 0 && span.x <= merged[merged.Count - 1].y)
                        merged[merged.Count - 1] = new Vector2(merged[merged.Count - 1].x, Mathf.Max(merged[merged.Count - 1].y, span.y));
                    else merged.Add(span);
                }
                next.Clear();
                foreach (var span in merged)
                {
                    int match = open.FindIndex(r => Mathf.Abs(r.xMin - span.x) < slack && Mathf.Abs(r.xMax - span.y) < slack);
                    if (match >= 0)
                    {
                        var r = open[match];
                        open.RemoveAt(match);
                        next.Add(Rect.MinMaxRect(Mathf.Min(r.xMin, span.x), r.yMin, Mathf.Max(r.xMax, span.y), y0 + height));
                    }
                    else next.Add(Rect.MinMaxRect(span.x, y0, span.y, y0 + height));
                }
                foreach (var r in open) PortPlan.Obstacle(r);
                open.Clear();
                open.AddRange(next);
            }
            foreach (var r in open) PortPlan.Obstacle(r);
        }
    }
}
