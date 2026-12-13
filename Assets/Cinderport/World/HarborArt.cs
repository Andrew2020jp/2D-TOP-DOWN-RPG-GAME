using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Cinderport
{
    // The desktop game reads the same sprite sheets in the Editor and the standalone player.
    // Cell coordinates are measured from the top left. Each sheet is decoded only once.
    internal static class HarborArt
    {
        static readonly Dictionary<string, Texture2D> Sheets = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static readonly RectInt[] Citizens = {
            new RectInt(183,129,321,418), new RectInt(760,224,321,328),
            new RectInt(198,754,299,379), new RectInt(749,750,296,378)
        };
        static readonly RectInt[] Guardians = {
            new RectInt(48,0,543,578), new RectInt(637,0,562,578),
            new RectInt(107,638,411,582), new RectInt(637,638,583,582)
        };
        static readonly RectInt[] Houses = {
            new RectInt(35,3,608,614), new RectInt(650,20,578,597),
            new RectInt(20,688,630,537), new RectInt(666,621,545,617)
        };
        static readonly RectInt[] Props = {
            new RectInt(45,16,352,382), new RectInt(462,20,350,380), new RectInt(876,19,333,404),
            new RectInt(23,404,391,386), new RectInt(441,409,390,383), new RectInt(849,447,406,334),
            new RectInt(134,793,174,428), new RectInt(422,832,393,373), new RectInt(835,809,416,410)
        };

        static Texture2D Sheet(string name)
        {
            if (Sheets.TryGetValue(name, out var cached) && cached) return cached;
            var path = Path.Combine(Application.streamingAssetsPath, "Cinderport", name + ".png");
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(path), true)) throw new InvalidDataException(path);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Point;
            return Sheets[name] = tex;
        }

        static Sprite Slice(string name, int id, RectInt rect, float height, float pivot = 0)
        {
            string key = name + id;
            if (Sprites.TryGetValue(key, out var cached) && cached) return cached;
            var tex = Sheet(name);
            var uv = new Rect(rect.x, tex.height - rect.yMax, rect.width, rect.height);
            var sprite = Sprite.Create(tex, uv, new Vector2(.5f, pivot), rect.height / height, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            return Sprites[key] = sprite;
        }

        public static Sprite Full(string name)
        {
            var tex = Sheet(name);
            return Slice(name, 0, new RectInt(0, 0, tex.width, tex.height), 1, .5f);
        }
        public static Sprite Citizen(int id, bool greet = false) =>
            Slice(greet ? "Greetings" : "Citizens", id, Citizens[id], id == 1 ? 1.02f : id == 0 ? 1.28f : 1.16f);
        public static Sprite House(int id) => Slice("Houses", id, Houses[id], 1);
        public static Sprite Prop(int id) => Slice("Wharf", id, Props[id], 1);
        public static Sprite[] Frames(int boss)
        {
            int i = boss * 2;
            return new[] { Slice("Guardians", i, Guardians[i], 2.3f, .5f),
                           Slice("Guardians", i + 1, Guardians[i + 1], 2.3f, .5f) };
        }

        public static SpriteRenderer Place(Transform parent, string label, Sprite sprite, Vector2 p, float scale, int order)
        {
            var sr = BossArt.NewSprite(parent, label, sprite, Color.white, order);
            sr.transform.localPosition = p;
            sr.transform.localScale = new Vector3(scale, scale, 1);
            return sr;
        }
    }
}
