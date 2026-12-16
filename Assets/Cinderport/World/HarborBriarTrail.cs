using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        internal const int BriarShelter = 960, BriarTunnelWest = 961;
        internal static readonly Vector2 BriarShelterPoint = new Vector2(15.1f, .52f);
        static readonly Vector2 WestTunnelPoint = new Vector2(-14.5f, -5.5f);
        static readonly Vector2[] BriarTurns =
        {
            new Vector2(-16.5f, -5.5f), new Vector2(-11.5f, -5.5f),
            new Vector2(-11.5f, 4.5f), new Vector2(-5.5f, 4.5f),
            new Vector2(-5.5f, -2.5f), new Vector2(-2.5f, -2.5f),
            new Vector2(-2.5f, 1.5f), new Vector2(6.5f, 1.5f),
            new Vector2(6.5f, -7.5f), new Vector2(12.5f, -7.5f),
            new Vector2(12.5f, .5f), BriarShelterPoint, new Vector2(17.7f, .55f)
        };
        SpriteRenderer briarWest;
        bool briarOpen;
        static Sprite trailChevron;
        static readonly Color BriarGold = new Color(1f, .77f, .34f);
        static readonly Color BriarMint = new Color(.49f, .99f, .82f);

        internal static bool IsBriarStop(int id) => id == BriarShelter || id == BriarTunnelWest;

        internal static string BriarStopLabel(int id) => id == BriarShelter ? "Briar Shelter" : "Take the root tunnel to the shelter";

        void BuildBriarTrail()
        {
            if (area >= 0 || field != HarborPlaces.BriarHollow) return;
            foreach (var light in FindObjectsOfType<Light2D>())
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                // Seasons still tint this base light, so the trail remains distinct after dark.
                light.color = new Color(.91f, .98f, .91f);
                light.intensity = .91f;
            }

            for (int i = 1; i < BriarTurns.Length; i++)
            {
                Vector2 start = BriarTurns[i - 1], end = BriarTurns[i];
                int markers = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end) / 3.2f));
                for (int j = 0; j < markers; j++)
                {
                    Vector2 at = Vector2.Lerp(start, end, (j + .32f) / markers);
                    var arrow = HarborArt.Place(transform, "Briar trail marker", BriarChevron, at, .32f, 2);
                    arrow.color = BriarGold;
                    float angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg;
                    arrow.transform.localRotation = Quaternion.Euler(0, 0, angle);
                    var halo = Glow(at, 1.42f, new Color(1f, .71f, .31f, .35f));
                    halo.sortingOrder = 0;
                }
            }

            BriarLantern("Briar Shelter lantern", BriarShelterPoint, BriarGold);
            briarWest = BriarLantern("West root tunnel", WestTunnelPoint, BriarMint);
            briarOpen = HarborGame.Instance.Progress.BriarShortcut;
            UpdateBriarTunnelSigns();
        }

        SpriteRenderer BriarLantern(string title, Vector2 at, Color tint)
        {
            var lamp = HarborArt.Place(transform, title, Lantern, at + Vector2.up * .54f, .83f, 3);
            lamp.color = tint;
            return lamp;
        }

        void UpdateBriarTunnelSigns()
        {
            if (briarWest) briarWest.enabled = briarOpen;
        }

        void CheckBriarTrail(ref float best, ref int nearest)
        {
            if (!briarWest) return;
            var progress = HarborGame.Instance.Progress;
            if (!briarOpen && progress.BriarShortcut)
            {
                briarOpen = true;
                UpdateBriarTunnelSigns();
            }
            IncludeBriarStop(BriarShelterPoint, BriarShelter, ref best, ref nearest);
            if (!briarOpen) return;
            IncludeBriarStop(WestTunnelPoint, BriarTunnelWest, ref best, ref nearest);
        }

        void IncludeBriarStop(Vector2 point, int action, ref float best, ref int nearest)
        {
            float distance = Vector2.Distance(player.position, point);
            if (distance >= best || distance > 1.3f || !InlandCombat.LineOfSight(player.position, point, transform)) return;
            best = distance;
            nearest = action;
        }

        internal void VisitBriarStop(int id)
        {
            if (!briarWest || Nearby != id) return;
            var game = HarborGame.Instance;
            if (id == BriarShelter)
            {
                bool first = !game.Progress.BriarShortcut;
                game.Progress.briarRouteOpen = true;
                HarborGame.RestoreStatus(false);
                game.Save();
                game.Interface.BriarShelterMenu(first, () => TravelBriarTunnel(WestTunnelPoint,"Briar Hollow entrance"));
                return;
            }
            if (!game.Progress.BriarShortcut) return;
            TravelBriarTunnel(BriarShelterPoint,"Briar Shelter");
        }

        static void TravelBriarTunnel(Vector2 destination,string label)
        {
            var game = HarborGame.Instance;
            game.Position(destination);
            game.Save();
            game.Notify("Root tunnel   /   "+label);
        }

        bool GuideBriarTrail(out Vector2 goal, out string label)
        {
            goal = default;
            label = "Briar Keep";
            if (!briarWest) return false;

            Vector2 at = player.position;
            if (briarOpen && Vector2.Distance(at, WestTunnelPoint) < 3.5f &&
                InlandCombat.LineOfSight(at, WestTunnelPoint, transform))
            {
                goal = WestTunnelPoint;
                label = "Root tunnel";
                return true;
            }

            float best = float.PositiveInfinity;
            for (int i = 1; i < BriarTurns.Length; i++)
            {
                Vector2 start = BriarTurns[i - 1], end = BriarTurns[i], line = end - start;
                float fraction = Mathf.Clamp01(Vector2.Dot(at - start, line) / line.sqrMagnitude);
                if (Vector2.Distance(at, end) < .58f && i < BriarTurns.Length - 1) continue;
                Vector2 projected = start + fraction * line;
                float distance = (at - projected).sqrMagnitude;
                if (distance >= best || !InlandCombat.LineOfSight(at, projected, transform)) continue;
                best = distance;
                goal = end;
            }
            return best < float.PositiveInfinity;
        }

        static Sprite BriarChevron
        {
            get
            {
                if (trailChevron) return trailChevron;
                // East-facing arrow. Keeping an outline makes it legible under bloom and rain.
                string[] rows = { "...##....", "...#o#...", "###ooo#..", "#oooooo#.", "###ooo#..", "...#o#...", "...##...." };
                var tex = new Texture2D(9, rows.Length, TextureFormat.RGBA32, false)
                    { name = "Briar trail arrow", filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
                var pixels = new Color32[9 * rows.Length];
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < 9; x++)
                        pixels[(rows.Length - y - 1) * 9 + x] = rows[y][x] == 'o' ? Color.white :
                            rows[y][x] == '#' ? new Color32(70, 37, 37, 255) : Color.clear;
                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                trailChevron = Sprite.Create(tex, new Rect(0, 0, 9, rows.Length), Vector2.one * .5f, rows.Length);
                trailChevron.hideFlags = HideFlags.DontSave;
                return trailChevron;
            }
        }
    }
}
