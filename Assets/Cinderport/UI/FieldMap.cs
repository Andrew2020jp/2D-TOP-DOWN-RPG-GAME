using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        const int FieldGridW = 112, FieldGridH = 64, PoiNpc = 0, PoiExit = 1, PoiFerry = 2, PoiGuide = 3, PoiWish = 4;
        const string WishPin = "wish-light";
        static readonly Color WishBlue = Hex(0x77caff);
        Color PinColor => fieldPinKey == WishPin ? WishBlue : Gold;
        const int MarkersPerPage = 10;
        const float FieldMiniW = 189f, FieldMiniH = 108f, FieldHudW = 216f, FieldHudH = 170f;

        struct FieldPoi
        {
            public int kind;
            public string key, title, role, tag, status;
            public Vector2 pos;
            public Sprite icon;
            public Color color;
            public FieldPoi(int k, string id, string name, string sub, string st, Vector2 p, Sprite ic, Color col, string t = null)
            { kind = k; key = id; title = name; role = sub; status = st; pos = p; icon = ic; color = col; tag = string.IsNullOrEmpty(t) ? FieldShort(name, 12) : t; }
        }

        // Single reusable terrain texture/sprite (zero leaks across scene switches and map toggles).
        static Texture2D fieldTex;
        static Sprite fieldSprite;
        static Color32[] fieldPixels;
        static byte[] fieldGrid;

        int fieldCacheHandle = int.MinValue, fieldCacheLocals = -1;
        HarborWorld fieldCacheWorld;
        HarborProgress fieldCacheProgress;
        float fieldMinX = -20f, fieldMaxX = 20f, fieldMinY = -11.5f, fieldMaxY = 11.5f;
        string fieldPlace = "Field", fieldPinKey, fieldPinLabel;
        readonly List<FieldPoi> fieldPois = new List<FieldPoi>(16);

        // HUD minimap/compass widgets (zero per-frame allocations in UpdateFieldCompass).
        GameObject fieldHudRoot;
        RectTransform fieldHudBox, fieldHudNeedle, fieldHudPlayer, fieldHudRing, fieldHudLine, fieldHudGuideStar;
        CanvasGroup fieldHudGroup;
        Image fieldHudNeedleImg, fieldHudRingImg, fieldHudLineImg;
        readonly List<Image> fieldHudMarks = new List<Image>(16);
        TMP_Text fieldHudKey, fieldHudTarget, fieldHudBearing;
        int shownFieldPad = -1, shownFieldDist = int.MinValue, shownFieldDir = int.MinValue;
        string shownFieldTarget, shownFieldPinKey;
        bool shownFieldPinned, shownFieldHasTarget;

        // Full-screen field map live widgets (destroyed automatically by Clear).
        readonly List<FieldPoi> fieldView = new List<FieldPoi>(16);
        readonly List<Image> fieldRowPips = new List<Image>(16), fieldChartIcons = new List<Image>(16);
        readonly List<TMP_Text> fieldRowBadges = new List<TMP_Text>(16);
        RectTransform fieldSelectRing, fieldPinRing, fieldGuideRing, fieldPlayerDot, fieldCourseLine;
        TMP_Text fieldInspTitle, fieldInspStatus, fieldInspMeta, fieldInspBody, fieldClearPinLbl;
        Image fieldInspStatusBg;
        int fieldSelected, fieldLastFocus = -1, fieldGuideIdx = -1, fieldRowStart;

        static string FieldPlace(string s) { string n = string.IsNullOrEmpty(s) ? null : HarborPlaces.Name(s); return string.IsNullOrEmpty(n) ? (string.IsNullOrEmpty(s) ? "Field" : s) : n; }
        static string FieldShort(string s, int max) => string.IsNullOrEmpty(s) ? "" : s.Length <= max ? s : s.Substring(0, max - 2) + "..";
        static void SetVis(Component c, bool on) { if (c && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
        static void PlaceVis(RectTransform r, bool on, Vector2 pos) { SetVis(r, on); if (on && r) r.anchoredPosition = pos; }

        TMP_Text TightLabel(Transform p, string s, float x, float y, float w, float h, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, float minSize = 10f)
        { var t = Label(p, s, x, y, w, h, size, c, align, bold); t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Ellipsis; t.fontSizeMin = Mathf.Min(size, minSize); return t; }

        bool ShouldShowFieldCompass() => game && game.Area < 0 && HarborSettings.ShowHints && PlayerHealth.Instance && !PlayerHealth.Instance.isDead && game.World && !game.World.Boss && !HarborPlaces.IsBoss(game.SceneName);
        Vector2 FieldToChart(Vector2 wp, float cw, float ch) => new Vector2((Mathf.Clamp01((wp.x - fieldMinX) / Mathf.Max(0.01f, fieldMaxX - fieldMinX)) - 0.5f) * cw, (Mathf.Clamp01((wp.y - fieldMinY) / Mathf.Max(0.01f, fieldMaxY - fieldMinY)) - 0.5f) * ch);

        void EnsureFieldCache()
        {
            EnsureMapSprites(); EnsureDistCache();
            var active = SceneManager.GetActiveScene(); var world = game ? game.World : null; var progress = game ? game.Progress : null;
            int locals = world && world.Locals != null ? world.Locals.Count : -1;
            if (fieldCacheHandle == active.handle && fieldCacheWorld == world && fieldCacheProgress == progress && fieldCacheLocals == locals && fieldSprite) return;
            if (fieldCacheHandle != active.handle || fieldCacheWorld != world || fieldCacheProgress != progress) fieldPinKey = fieldPinLabel = null;
            fieldCacheHandle = active.handle; fieldCacheWorld = world; fieldCacheProgress = progress; fieldCacheLocals = locals;
            fieldPlace = FieldPlace(game ? game.SceneName : active.name);
            CollectFieldPois(world);
            BakeFieldTerrain(world);
            trailStart=-1;
        }

        static string LightKey(HarborWorld.Waylight light) =>
            light.action == HarborWorld.Ferry ? "ferry" : "waylight:" + light.action;

        void CollectFieldPois(HarborWorld world)
        {
            fieldPois.Clear();
            if (world && game.SceneName == HarborPlaces.BriarHollow)
            {
                fieldPois.Add(new FieldPoi(PoiFerry, "briar:shelter", "Briar Shelter",
                    "Rest and open the root tunnel", "REST", HarborWorld.BriarShelterPoint,
                    HarborWorld.Lantern, Gold, "Shelter"));
            }
            if(world && world.CampfirePoint.HasValue)
                fieldPois.Add(new FieldPoi(PoiFerry,"campfire","Campfire","Rest, cook and meet companions","CAMP",world.CampfirePoint.Value,CampArt.Fire,Color.white));
            if (world && world.HasFerry && world.Spots != null && world.Spots.Length > HarborWorld.Ferry)
                fieldPois.Add(new FieldPoi(PoiFerry, "ferry", "Cinderport Ferry", "Harbor Crossing", "FERRY", world.Spots[HarborWorld.Ferry], icoBoat, Hex(0x8cd7ff), "Ferry"));
            if (world)
                foreach (var light in world.Waylights)
                {
                    bool outpost = light.action == HarborWorld.Outpost;
                    if (!light.Available || (!light.portal && !outpost && light.action != HarborWorld.CrossingPortal)) continue;
                    bool boss = light.portal && HarborPlaces.IsBoss(light.portal.Destination);
                    fieldPois.Add(new FieldPoi(PoiFerry, LightKey(light), light.title,
                        outpost ? "Watch Outpost & Shop" : boss ? "Boss waylight" : "Portal waylight",
                        outpost ? "OUTPOST" : boss ? "BOSS" : "PORTAL",
                        light.point, boss ? icoBoss : HarborWorld.Lantern, boss ? Hex(0xfd854a) : Color.white,
                        outpost ? "Outpost" : boss ? "Boss" : "Waylight"));
                }
            for(int i=0;i<HarborCompanions.Count;i++)
                if(HarborCamp.HasWorldStep(game.Progress,i,out var step) && step.scene==game.SceneName)
                    fieldPois.Add(new FieldPoi(PoiNpc,"story:"+i,step.markerName,step.promptLabel,"STORY",
                        new Vector2(step.x,step.y),icoStar,Gold));
            if (world && world.Locals != null)
            {
                for (int i = 0; i < world.Locals.Count; i++)
                {
                    int id = world.Locals[i]; string name = HarborPeople.Name(id), role = HarborPeople.Role(id);
                    fieldPois.Add(new FieldPoi(PoiNpc, "npc:" + id, string.IsNullOrEmpty(name) ? "Local " + id : name,
                        string.IsNullOrEmpty(role) ? "Local Traveler" : role, "LOCAL", world.LocalPoint(id), icoNpc, Hex(0xffe096)));
                }
            }
            if (world && game.SceneName == HarborPlaces.ClockHouse)
                for (int i=0; i<HarborWorld.WorkshopGuests.Length; i++)
                {
                    var guest=HarborWorld.WorkshopGuests[i];
                    fieldPois.Add(new FieldPoi(PoiNpc, "visitor:"+guest.name, guest.name,
                        HarborPeople.Role(HarborWorld.GuestArt(i)), "VISITOR", guest.foot, icoNpc, Hex(0xffe096)));
                }
            int exitIdx = 0, randIdx = 0;
            foreach (var ex in FindObjectsOfType<AreaExit>())
            {
                if (!ex || ex.AtWaylight || !ex.Open || string.IsNullOrEmpty(ex.Destination) || !HarborPlaces.CanLoad(ex.Destination)) continue;
                Vector2 pos = HarborWorld.Approach(game.SceneName, ex.Destination, ex.GetComponent<Collider2D>().bounds.center);
                bool dup = false;
                for (int j = 0; j < fieldPois.Count; j++) if (fieldPois[j].kind == PoiExit && (fieldPois[j].pos - pos).sqrMagnitude < 0.25f) { dup = true; break; }
                if (dup) continue;
                bool boss = HarborPlaces.IsBoss(ex.Destination);
                fieldPois.Add(new FieldPoi(PoiExit, "exit:" + (exitIdx++), FieldPlace(ex.Destination),
                    boss ? "Boss Passage" : "Area Passage", boss ? "BOSS" : "EXIT", pos, boss ? icoBoss : icoGate, boss ? Hex(0xfd854a) : Mint));
            }
            foreach (var rx in FindObjectsOfType<ToRandomScene>())
            {
                if (!rx || !rx.enabled || !rx.gameObject.activeInHierarchy) continue;
                var col = rx.GetComponent<Collider2D>(); if (col && !col.enabled) continue;
                fieldPois.Add(new FieldPoi(PoiExit, "rand:" + (randIdx++), "Maze", "Shifting Passage", "EXIT",
                    col ? (Vector2)col.bounds.center : (Vector2)rx.transform.position, icoGate, Mint, "Maze"));
            }
        }

        static bool IsWaterTile(Tilemap tm, Vector3Int c)
        { var t = tm.GetTile(c); var s = tm.GetSprite(c); return (t && t.name.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0) || (s && s.name.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0); }

        static void FitTilemap(Tilemap tm, ref bool ok, ref Bounds b)
        {
            if (!tm || !tm.gameObject.activeInHierarchy) return;
            var cb = tm.cellBounds;
            for (int y = cb.yMin; y < cb.yMax; y++) for (int x = cb.xMin; x < cb.xMax; x++)
            {
                var c = new Vector3Int(x, y, 0); if (!tm.HasTile(c)) continue;
                Vector3 a = tm.CellToWorld(c), d = tm.CellToWorld(new Vector3Int(x + 1, y + 1, 0));
                if (!ok) { b = new Bounds(a, Vector3.zero); ok = true; }
                b.Encapsulate(a); b.Encapsulate(d);
            }
        }

        void BakeFieldTerrain(HarborWorld world)
        {
            Tilemap tmGrass = null, tmFore = null, tmTop = null, tmCosm = null;
            foreach (var tm in FindObjectsOfType<Tilemap>())
            {
                if (!tm || !tm.gameObject.activeInHierarchy) continue;
                if (string.Equals(tm.name, "Grass", StringComparison.OrdinalIgnoreCase)) tmGrass = tm;
                else if (string.Equals(tm.name, "ForeGround", StringComparison.OrdinalIgnoreCase)) tmFore = tm;
                else if (string.Equals(tm.name, "Top", StringComparison.OrdinalIgnoreCase)) tmTop = tm;
                else if (string.Equals(tm.name, "Cosmetic", StringComparison.OrdinalIgnoreCase)) tmCosm = tm;
                else if (!tmGrass) tmGrass = tm;
            }
            // Collect solid non-trigger colliders; strictly exclude Camera Confiner and dynamic actors.
            Collider2D foreCol = null;
            if (tmFore)
            {
                var tc = tmFore.GetComponent<TilemapCollider2D>(); var cc = tmFore.GetComponent<CompositeCollider2D>();
                if (tc && tc.enabled && !tc.isTrigger) foreCol = tc.usedByComposite && cc && cc.enabled ? (Collider2D)cc : tc;
                else if (cc && cc.enabled && !cc.isTrigger) foreCol = cc;
            }
            var props = new List<Collider2D>(16); var propBounds = new List<Bounds>(16);
            Transform camRoot = Camera.main ? Camera.main.transform.root : null;
            foreach (var c in FindObjectsOfType<Collider2D>())
            {
                if (!c || !c.enabled || !c.gameObject.activeInHierarchy || c.isTrigger) continue;
                if ((tmFore && c.gameObject == tmFore.gameObject) || (tmTop && c.gameObject == tmTop.gameObject) || (tmGrass && c.gameObject == tmGrass.gameObject)) continue;
                if (c.name.IndexOf("confiner", StringComparison.OrdinalIgnoreCase) >= 0 || (camRoot && c.transform.root == camRoot)) continue;
                Bounds cb = c.bounds;
                if ((c is PolygonCollider2D && cb.size.x > 22f && cb.size.y > 12f) || (c.attachedRigidbody && c.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)) continue;
                if (c.GetComponentInParent<PlayerController>() || c.GetComponentInParent<HarborWorld>() || c.GetComponentInParent<EnemyHealth>() ||
                    c.GetComponentInParent<EnemyAI>() || c.GetComponentInParent<Destructible>() || c.GetComponentInParent<AreaExit>() || c.GetComponentInParent<ToRandomScene>()) continue;
                props.Add(c); propBounds.Add(cb);
            }

            bool ok = false; var mapB = new Bounds(Vector3.zero, new Vector3(40f, 23f, 0f));
            FitTilemap(tmGrass, ref ok, ref mapB); FitTilemap(tmFore, ref ok, ref mapB);
            if (foreCol) { if (!ok) { mapB = foreCol.bounds; ok = true; } else mapB.Encapsulate(foreCol.bounds); }
            Vector2 hero = PlayerWorldPos(world);
            if (!ok) mapB = new Bounds(hero, Vector3.one * 3f); else mapB.Encapsulate(new Bounds(hero, Vector3.one * 3f));
            for (int i = 0; i < fieldPois.Count; i++) mapB.Encapsulate(new Bounds(fieldPois[i].pos, Vector3.one * 3f));
            float sw = Mathf.Max(mapB.size.x + 2.4f, 16f), sh = Mathf.Max(mapB.size.y + 2f, 10f);
            const float aspect = (float)MapTexW / MapTexH;
            if (sw / sh < aspect) sw = sh * aspect; else sh = sw / aspect;
            fieldMinX = mapB.center.x - sw * 0.5f; fieldMaxX = mapB.center.x + sw * 0.5f;
            fieldMinY = mapB.center.y - sh * 0.5f; fieldMaxY = mapB.center.y + sh * 0.5f;

            // Sample grid: 0=void, 1=ground, 2=path, 3=canopy-walkable, 4=water, 5=solid wall.
            if (fieldGrid == null || fieldGrid.Length != FieldGridW * FieldGridH) fieldGrid = new byte[FieldGridW * FieldGridH];
            for (int gy = 0; gy < FieldGridH; gy++) for (int gx = 0; gx < FieldGridW; gx++)
            {
                float wx = fieldMinX + (gx + 0.5f) / FieldGridW * (fieldMaxX - fieldMinX), wy = fieldMinY + (gy + 0.5f) / FieldGridH * (fieldMaxY - fieldMinY);
                var wp = new Vector2(wx, wy); var wp3 = new Vector3(wx, wy, 0f); byte cell = 0;
                if (tmFore && IsWaterTile(tmFore, tmFore.WorldToCell(wp3))) cell = 4;
                else
                {
                    bool blocked = foreCol ? foreCol.OverlapPoint(wp) : (tmFore && tmFore.HasTile(tmFore.WorldToCell(wp3)));
                    for (int p = 0; !blocked && p < props.Count; p++) if (propBounds[p].Contains(wp3) && props[p].OverlapPoint(wp)) blocked = true;
                    cell = blocked ? (byte)5 : (tmGrass && tmGrass.HasTile(tmGrass.WorldToCell(wp3))) ? (byte)(tmCosm && tmCosm.HasTile(tmCosm.WorldToCell(wp3)) ? 2 : tmTop && tmTop.HasTile(tmTop.WorldToCell(wp3)) ? 3 : 1) : !tmGrass ? (byte)1 : (byte)0;
                }
                fieldGrid[gy * FieldGridW + gx] = cell;
            }

            if (fieldPixels == null || fieldPixels.Length != MapTexW * MapTexH) fieldPixels = new Color32[MapTexW * MapTexH];
            string sn = game ? game.SceneName : "";
            int[] pal = sn.IndexOf("House", StringComparison.OrdinalIgnoreCase) >= 0 ? new[] { 0x625a70, 0x575066, 0x994a64, 0x534c61, 0x6f433b, 0x9e6352 }
                : string.Equals(sn, HarborPlaces.BellRuins, StringComparison.OrdinalIgnoreCase) ? new[] { 0x667855, 0x5a6d4d, 0x8f8a96, 0x4e6046, 0x49445c, 0x736c8a }
                : new[] { 0x528b67, 0x487f5d, 0xb2957a, 0x3e7157, 0x1f363c, 0x335552 };
            byte At(int x, int y) => (uint)x < FieldGridW && (uint)y < FieldGridH ? fieldGrid[y * FieldGridW + x] : (byte)0;
            bool Walk(int x, int y) { byte v = At(x, y); return v >= 1 && v <= 3; }
            for (int y = 0; y < MapTexH; y++) for (int x = 0; x < MapTexW; x++)
            {
                int gx = x >> 1, gy = y >> 1, sx = x & 1, sy = y & 1; byte c = fieldGrid[gy * FieldGridW + gx]; int hex = 0x0d152a;
                if (c == 4) hex = ((At(gx - 1, gy) != 4 && sx == 0) || (At(gx + 1, gy) != 4 && sx == 1) || (At(gx, gy - 1) != 4 && sy == 0) || (At(gx, gy + 1) != 4 && sy == 1)) ? 0x64c6c4 : (((x + y) & 3) == 0 ? 0x29688f : 0x1e4d73);
                else if (c == 5) hex = ((Walk(gx - 1, gy) && sx == 0) || (Walk(gx + 1, gy) && sx == 1) || (Walk(gx, gy - 1) && sy == 0) || (Walk(gx, gy + 1) && sy == 1)) ? 0x10152d : ((Walk(gx, gy - 1) && sy == 1) || (((gx + gy) & 3) == 0 && sx == 0 && sy == 1)) ? pal[5] : pal[4];
                else if (c == 2) hex = ((x + y) & 1) == 0 ? pal[2] : pal[0];
                else if (c == 3) hex = ((gx + gy) & 1) == 0 ? pal[3] : pal[1];
                else if (c == 1) hex = At(gx, gy + 1) == 5 && sy == 1 ? pal[3] : (((gx ^ gy) & 3) == 0 ? pal[1] : pal[0]);
                Color32 px = Rgb32(hex);
                if (c == 0 && (x % 28 == 0 || y % 28 == 0)) px = new Color32((byte)(px.r + 12), (byte)(px.g + 16), (byte)(px.b + 20), 255);
                fieldPixels[y * MapTexW + x] = px;
            }
            if (!fieldTex)
            {
                fieldTex = new Texture2D(MapTexW, MapTexH, TextureFormat.RGBA32, false) { name = "FieldMapTerrain", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                fieldSprite = Sprite.Create(fieldTex, new Rect(0, 0, MapTexW, MapTexH), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
                fieldSprite.name = fieldTex.name; fieldSprite.hideFlags = HideFlags.DontSave;
            }
            fieldTex.SetPixels32(fieldPixels); fieldTex.Apply(false, false);
        }

        bool ResolveFieldTarget(HarborWorld w, out Vector2 pos, out string label, out bool isPin, out bool hasGuide, out Vector2 guidePos)
        {
            pos = guidePos = Vector2.zero; label = "Explore"; isPin = false; string gLabel = null;
            hasGuide = w && w.GuideTarget(out guidePos, out gLabel);
            if (!string.IsNullOrEmpty(fieldPinKey))
            {
                if (fieldPinKey==WishPin && w && w.TryWishTarget(out _,out pos))
                {
                    label=fieldPinLabel;
                    isPin=true;
                    return true;
                }
                for (int i = 0; i < fieldPois.Count; i++) if (string.Equals(fieldPois[i].key, fieldPinKey, StringComparison.Ordinal)) { pos = fieldPois[i].pos; label = fieldPinLabel ?? fieldPois[i].tag; isPin = true; return true; }
                fieldPinKey = fieldPinLabel = null;
            }
            if (hasGuide) { pos = guidePos; label = string.IsNullOrEmpty(gLabel) ? "Objective" : gLabel; return true; }
            return false;
        }

        // Rebuild only when the traveler or destination changes map cells.
        const int GridSize=FieldGridW*FieldGridH;
        readonly int[] searchQueue=new int[GridSize], previousCell=new int[GridSize];
        readonly List<Vector2> trail=new List<Vector2>();
        readonly List<RectTransform> roadLines=new List<RectTransform>();
        int trailStart=-1, trailEnd=-1;

        static bool OpenCell(int i) => fieldGrid[i]>=1 && fieldGrid[i]<=3;
        Vector2 CellWorld(int cell) => new Vector2(
            fieldMinX+(cell%FieldGridW+.5f)*(fieldMaxX-fieldMinX)/FieldGridW,
            fieldMinY+(cell/FieldGridW+.5f)*(fieldMaxY-fieldMinY)/FieldGridH);

        int TrailCell(Vector2 p)
        {
            int x=Mathf.Clamp((int)((p.x-fieldMinX)*FieldGridW/(fieldMaxX-fieldMinX)),0,FieldGridW-1);
            int y=Mathf.Clamp((int)((p.y-fieldMinY)*FieldGridH/(fieldMaxY-fieldMinY)),0,FieldGridH-1);
            return y*FieldGridW+x;
        }

        bool ClearStretch(Vector2 a,Vector2 b)
        {
            int steps=Mathf.CeilToInt(Vector2.Distance(a,b)*FieldGridW*3/(fieldMaxX-fieldMinX));
            for(int i=1;i<steps;i++)
                if(!OpenCell(TrailCell(Vector2.Lerp(a,b,(float)i/steps)))) return false;
            return true;
        }

        void TraceFieldRoad(Vector2 hero,Vector2 goal)
        {
            int start=TrailCell(hero), end=TrailCell(goal);
            if(trailStart==start && trailEnd==end) return;
            trailStart=start; trailEnd=end;
            trail.Clear();
            if(ClearStretch(hero,goal)) return;
            Array.Clear(previousCell,0,GridSize);
            int tail=1, nearest=start;
            float best=(hero-goal).sqrMagnitude;
            searchQueue[0]=start;
            previousCell[start]=-1;
            for(int head=0;head<tail;head++)
            {
                int cell=searchQueue[head];
                float d=(CellWorld(cell)-goal).sqrMagnitude;
                if(d<best) { best=d; nearest=cell; }
                if(cell==end) break;
                void Visit(int next)
                {
                    if(previousCell[next]!=0 || !OpenCell(next)) return;
                    previousCell[next]=cell+1;
                    searchQueue[tail++]=next;
                }
                if(cell%FieldGridW>0) Visit(cell-1);
                if(cell%FieldGridW<FieldGridW-1) Visit(cell+1);
                if(cell>=FieldGridW) Visit(cell-FieldGridW);
                if(cell<GridSize-FieldGridW) Visit(cell+FieldGridW);
            }
            // Exits often sit just beyond the final walkable tile.
            if(best>4f || nearest==start) return;
            Vector2 anchor=CellWorld(nearest), last=anchor;
            for(int cell=nearest;cell!=start;cell=previousCell[cell]-1)
            {
                var point=CellWorld(previousCell[cell]-1);
                if(!ClearStretch(anchor,point))
                {
                    trail.Add(last);
                    anchor=last;
                }
                last=point;
            }
            trail.Reverse();
        }

        Vector2 DrawFieldRoad(RectTransform line,Vector2 hero,Vector2 goal,float width,float height)
        {
            TraceFieldRoad(hero,goal);
            if(roadLines.Count==0 || roadLines[0]!=line)
            {
                roadLines.Clear();
                roadLines.Add(line);
            }
            Vector2 a=FieldToChart(hero,width,height);
            Color color=line.GetComponent<Image>().color;
            for(int i=0;i<=trail.Count;i++)
            {
                if(i==roadLines.Count)
                {
                    var extra=Panel(line.parent,0,0,10,line.sizeDelta.y,color,icoDash).rectTransform;
                    extra.SetSiblingIndex(line.GetSiblingIndex()+1);
                    roadLines.Add(extra);
                }
                var segment=roadLines[i];
                segment.GetComponent<Image>().color=color;
                var b=FieldToChart(i<trail.Count?trail[i]:goal,width,height);
                PlaceSegment(segment,a,b,1f);
                a=b;
            }
            for(int i=trail.Count+1;i<roadLines.Count;i++) SetVis(roadLines[i],false);
            foreach(var point in trail) if((point-hero).sqrMagnitude>.36f) return point;
            return goal;
        }

        void HideFieldRoad(RectTransform line)
        {
            SetVis(line,false);
            foreach(var part in roadLines) if(part) SetVis(part,false);
        }

        void BuildFieldCompass()
        {
            fieldHudRoot = null; fieldHudBox = fieldHudNeedle = fieldHudPlayer = fieldHudRing = fieldHudLine = fieldHudGuideStar = null;
            fieldHudGroup = null; fieldHudNeedleImg = fieldHudRingImg = fieldHudLineImg = null; fieldHudKey = fieldHudTarget = fieldHudBearing = null;
            fieldHudMarks.Clear(); shownFieldPad = -1; shownFieldDist = shownFieldDir = int.MinValue;
            shownFieldTarget = shownFieldPinKey = null; shownFieldPinned = shownFieldHasTarget = false;
            if (!game || game.Area >= 0 || !game.World || game.World.Boss || HarborPlaces.IsBoss(game.SceneName)) return;

            EnsureFieldCache();
            var outer = Panel(root, 0f, 0f, FieldHudW + 4f, FieldHudH + 4f, Hex(0x090e20, 0.85f)).rectTransform;
            outer.name = "Field Compass"; outer.anchorMin = outer.anchorMax = new Vector2(1f, 1f); outer.anchoredPosition = new Vector2(-122f, -99f);
            fieldHudRoot = outer.gameObject; fieldHudBox = outer;
            fieldHudGroup = outer.gameObject.AddComponent<CanvasGroup>(); fieldHudGroup.blocksRaycasts = fieldHudGroup.interactable = false;

            Panel(outer, 0f, 0f, FieldHudW, FieldHudH, Hex(0x977654));
            var body = Panel(outer, 0f, 0f, FieldHudW - 4f, FieldHudH - 4f, Hex(0x0b1126, 0.92f)).rectTransform;
            Panel(body, FieldHudW * 0.5f - 4f, 0f, 4f, FieldHudH - 4f, Gold);
            TightLabel(body, fieldPlace, -34f, 69f, 128f, 19f, 13, Gold, TextAnchor.MiddleLeft, true);
            var keyBg = Panel(body, 64f, 69f, 62f, 17f, Ink); Panel(keyBg.transform, 0f, -8f, 62f, 1f, Edge);
            fieldHudKey = TightLabel(keyBg.transform, "", 0f, 0f, 58f, 16f, 11, Cream, TextAnchor.MiddleCenter, true, 9f);
            Panel(body, -2f, 56f, FieldHudW - 18f, 1f, Edge);

            var frame = Panel(body, -2f, 1f, FieldMiniW + 4f, FieldMiniH + 4f, Hex(0x6e5942)).rectTransform;
            Panel(frame, 0f, 0f, FieldMiniW + 2f, FieldMiniH + 2f, Ink);
            var chart = Panel(frame, 0f, 0f, FieldMiniW, FieldMiniH, Color.white, fieldSprite).rectTransform;
            TightLabel(chart, "N", 0f, FieldMiniH * 0.5f - 7f, 16f, 13f, 10, Gold, TextAnchor.MiddleCenter, true);
            fieldHudLineImg = Panel(chart, 0f, 0f, 10f, 2f, Hex(0xffce72, 0.72f), icoDash); fieldHudLine = fieldHudLineImg.rectTransform; SetVis(fieldHudLine, false);
            for (int i = 0; i < fieldPois.Count; i++) { var p = fieldPois[i]; Vector2 cp = FieldToChart(p.pos, FieldMiniW, FieldMiniH); float sz = p.kind == PoiNpc ? 7f : 9f; fieldHudMarks.Add(Panel(chart, cp.x, cp.y, sz, sz, p.color, p.icon)); }
            fieldHudGuideStar = Panel(chart, 0f, 0f, 10f, 10f, Gold, icoStar).rectTransform; SetVis(fieldHudGuideStar, false);
            fieldHudRingImg = Panel(chart, 0f, 0f, 15f, 15f, Gold, icoRing); fieldHudRing = fieldHudRingImg.rectTransform; SetVis(fieldHudRing, false);
            fieldHudPlayer = Panel(chart, 0f, 0f, 11f, 11f, Color.white, icoPlayer).rectTransform;
            Panel(body, -2f, -55f, FieldHudW - 18f, 1f, Edge);
            fieldHudNeedleImg = Panel(Panel(body, -88f, -68f, 20f, 20f, Edge, icoRing).transform, 0f, 0f, 15f, 15f, Gold, icoArrow);
            fieldHudNeedle = fieldHudNeedleImg.rectTransform;
            fieldHudTarget = TightLabel(body, "", -20f, -68f, 108f, 20f, 12, Cream, TextAnchor.MiddleLeft, true);
            fieldHudBearing = TightLabel(body, "", 64f, -68f, 64f, 20f, 12, Mint, TextAnchor.MiddleRight, true);
            fieldHudRoot.SetActive(ShouldShowFieldCompass());
        }

        void UpdateFieldCompass()
        {
            if (!fieldHudRoot) return;
            bool show = !PracticingCombat && ShouldShowFieldCompass();
            if (fieldHudRoot.activeSelf != show) fieldHudRoot.SetActive(show);
            if (!show) return;
            int pad = HarborSettings.UsingPad ? 1 : 0;
            if (shownFieldPad != pad) { shownFieldPad = pad; fieldHudKey.text = "[ " + HarborSettings.MapHint + " ]"; }

            var world = game.World;
            Vector2 heroPos = PlayerWorldPos(world), heroChart = FieldToChart(heroPos, FieldMiniW, FieldMiniH);
            fieldHudPlayer.anchoredPosition = heroChart;
            bool hasTarget = ResolveFieldTarget(world, out Vector2 tPos, out string tLabel, out bool isPin, out bool hasGuide, out Vector2 gPos);
            if (!string.Equals(shownFieldPinKey, fieldPinKey, StringComparison.Ordinal))
            {
                shownFieldPinKey = fieldPinKey;
                for (int i = 0; i < fieldHudMarks.Count && i < fieldPois.Count; i++)
                {
                    var p = fieldPois[i]; bool pinned = string.Equals(p.key, fieldPinKey, StringComparison.Ordinal);
                    fieldHudMarks[i].sprite = pinned ? icoPin : p.icon; fieldHudMarks[i].color = pinned ? Gold : p.color;
                    float sz = pinned ? 11f : p.kind == PoiNpc ? 7f : 9f; fieldHudMarks[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                }
            }
            PlaceVis(fieldHudGuideStar, hasGuide, FieldToChart(gPos, FieldMiniW, FieldMiniH));
            if (shownFieldHasTarget != hasTarget || shownFieldPinned != isPin || !string.Equals(shownFieldTarget, tLabel, StringComparison.Ordinal))
            {
                shownFieldHasTarget = hasTarget; shownFieldPinned = isPin; shownFieldTarget = tLabel;
                fieldHudTarget.text = tLabel; fieldHudTarget.color = isPin ? PinColor : hasTarget ? Cream : Grey;
            }
            if (hasTarget)
            {
                Vector2 tChart = FieldToChart(tPos, FieldMiniW, FieldMiniH);
                PlaceVis(fieldHudRing, true, tChart);
                float pulse = 1f + 0.14f * Mathf.Sin(Time.unscaledTime * 4.5f); fieldHudRing.localScale = new Vector3(pulse, pulse, 1f);
                fieldHudRingImg.color = isPin ? PinColor : Mint;
                fieldHudLineImg.color = isPin ? PinColor : Hex(0x79e5cf, 0.6f);
                var turn=DrawFieldRoad(fieldHudLine,heroPos,tPos,FieldMiniW,FieldMiniH);
                Vector2 d = turn - heroPos;
                float dist = Vector2.Distance(heroPos,tPos);
                bool here = fieldPinKey==WishPin ? HarborWorld.IsWishLight(world.Nearby) : dist < 1.8f;
                int distKey = here ? 0 : Mathf.Clamp(Mathf.RoundToInt(dist), 1, 100), dirKey = here ? -1 : BearingIndex(d);
                fieldHudNeedle.localEulerAngles = here ? Vector3.zero : new Vector3(0f, 0f, NeedleAngle(d));
                fieldHudNeedleImg.color = fieldHudBearing.color = isPin && !here ? PinColor : Mint;
                if (shownFieldDist != distKey || shownFieldDir != dirKey)
                {
                    shownFieldDist = distKey; shownFieldDir = dirKey;
                    fieldHudBearing.text = here ? CachedDistance(0f) : CachedBearingDist(dirKey, distKey);
                }
            }
            else
            {
                SetVis(fieldHudRing, false); HideFieldRoad(fieldHudLine);
                fieldHudNeedle.localEulerAngles = Vector3.zero; fieldHudNeedleImg.color = Grey;
                if (shownFieldDist != -2) { shownFieldDist = shownFieldDir = -2; fieldHudBearing.text = "Open"; fieldHudBearing.color = Grey; }
            }
            if (fieldHudGroup && fieldHudBox)
            { var cam = Camera.main; bool under = cam && RectTransformUtility.RectangleContainsScreenPoint(fieldHudBox, cam.WorldToScreenPoint(heroPos)); fieldHudGroup.alpha = Mathf.MoveTowards(fieldHudGroup.alpha, under ? 0.34f : 1f, Time.deltaTime * 5f); }
        }

        void MapWish(int note)
        {
            EnsureFieldCache();
            fieldPinKey=WishPin;
            fieldPinLabel=(note&1)==0 ? "Pin: Wish" : "Pin: Reply";
            FieldMap(Play);
        }

        void FieldMap(Action close, int markerPage = -1)
        {
            Begin(Page.Map, close); EnsureFieldCache();
            fieldView.Clear(); fieldRowPips.Clear(); fieldRowBadges.Clear(); fieldChartIcons.Clear();
            fieldSelectRing = fieldPinRing = fieldGuideRing = fieldPlayerDot = fieldCourseLine = null;
            fieldInspTitle = fieldInspStatus = fieldInspMeta = fieldInspBody = fieldClearPinLbl = null; fieldInspStatusBg = null; fieldGuideIdx = -1;
            var world = game ? game.World : null; Vector2 gPos = Vector2.zero; string gLabel = null;
            bool hasGuide = world && world.GuideTarget(out gPos, out gLabel);
            // The paired note can change without reloading the terrain or the map's static markers.
            if (world && world.TryWishTarget(out int note, out Vector2 lightAt))
            {
                bool reply=(note&1)!=0;
                fieldView.Add(new FieldPoi(PoiWish,WishPin,reply ? "Unread reply" : "Unread wish",
                    HarborWorld.WishPairs[note/2].Hint(note&1),"WISH LIGHT",lightAt,
                    HarborWorld.Lantern,Color.white,reply ? "Reply" : "Wish"));
            }
            for (int i = 0; i < fieldPois.Count; i++) { if (hasGuide && fieldGuideIdx < 0 && (fieldPois[i].pos - gPos).sqrMagnitude < .09f) fieldGuideIdx = fieldView.Count; fieldView.Add(fieldPois[i]); }
            if (hasGuide && fieldGuideIdx < 0) { fieldGuideIdx = fieldView.Count; fieldView.Add(new FieldPoi(PoiGuide, "guide", string.IsNullOrEmpty(gLabel) ? "Current Goal" : gLabel, "Active Objective", "GOAL", gPos, icoStar, Gold)); }
            var frame = Frame(root, 0f, 0f, 1140f, 646f);
            TightLabel(frame, fieldPlace, -356f, 278f, 380f, 40f, 28, Gold, TextAnchor.MiddleLeft, true, 16f);
            TightLabel(frame, "FIELD MAP   /   LIVE TERRAIN", 44f, 278f, 360f, 26f, 14, Mint, TextAnchor.MiddleCenter, true);
            TightLabel(frame, "[ " + HarborSettings.MapHint + (HarborSettings.UsingPad ? " / "+HarborSettings.CancelPad+" ] Close" : " / Esc ] Close"), 444f, 278f, 196f, 28f, 14, Grey, TextAnchor.MiddleRight, true);
            Panel(frame, 0f, 248f, 1086f, 2f, Edge);
            var chartOuter = Panel(frame, -188f, 16f, FullChartW + 12f, FullChartH + 12f, Hex(0x977654)).rectTransform;
            Panel(chartOuter, 0f, 0f, FullChartW + 6f, FullChartH + 6f, Ink);
            var chartRt = Panel(chartOuter, 0f, 0f, FullChartW, FullChartH, Color.white, fieldSprite).rectTransform;
            Panel(chartRt, -296f, 152f, 44f, 44f, Hex(0xffefd0, 0.85f), icoRose);
            fieldCourseLine = Panel(chartRt, 0f, 0f, 10f, 2.5f, Hex(0xffce72, 0.8f), icoDash).rectTransform; SetVis(fieldCourseLine, false);
            fieldGuideRing = Panel(chartRt, 0f, 0f, 30f, 30f, Hex(0xffce72, 0.9f), icoRing).rectTransform; SetVis(fieldGuideRing, false);
            fieldPinRing = Panel(chartRt, 0f, 0f, 32f, 32f, Hex(0x79e5cf, 0.95f), icoRing).rectTransform; SetVis(fieldPinRing, false);
            fieldSelectRing = Panel(chartRt, 0f, 0f, 36f, 36f, Cream, icoRing).rectTransform; SetVis(fieldSelectRing, false);
            Vector2 heroChart = FieldToChart(PlayerWorldPos(world), FullChartW, FullChartH);
            float youOffset = heroChart.y > 152f ? -18f : 18f;
            var occupied = new List<Rect>(fieldView.Count*2+3) {
                new Rect(-318,130,44,44), new Rect(heroChart.x-12,heroChart.y-12,24,24),
                new Rect(heroChart.x-18,heroChart.y+youOffset-8,36,16)
            };
            foreach (var entry in fieldView)
            {
                Vector2 pos = FieldToChart(entry.pos,FullChartW,FullChartH);
                occupied.Add(new Rect(pos.x-10,pos.y-10,20,20));
            }
            for (int i = 0; i < fieldView.Count; i++)
            {
                int idx = i; var e = fieldView[i]; Vector2 cp = FieldToChart(e.pos, FullChartW, FullChartH);
                var hit = Box(chartRt, "FieldPin " + i, cp.x, cp.y, 34f, 34f);
                var hitImg = hit.gameObject.AddComponent<Image>(); hitImg.color = Color.clear; hitImg.raycastTarget = true;
                var btn = hit.gameObject.AddComponent<Button>(); btn.navigation = new Navigation { mode = Navigation.Mode.None }; btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnFieldClick(idx, true)); hit.gameObject.AddComponent<MapHoverRelay>().onEnter = () => ShowFieldInspector(idx);
                fieldChartIcons.Add(Panel(hit, 0f, 0f, 20f, 20f, e.color, e.icon));
                float tw = Mathf.Clamp(e.tag.Length * 7.2f + 12f, 42f, 112f);
                Vector2 label = FieldTagOffset(cp,tw,occupied);
                TightLabel(Panel(hit, label.x, label.y, tw, 17f, Hex(0x0b1126, 0.86f)).transform, e.tag, 0f, 0f, tw - 6f, 16f, 11, Cream, TextAnchor.MiddleCenter, true, 9f);
            }
            fieldPlayerDot = Box(chartRt, "Field Player", heroChart.x, heroChart.y, 26f, 26f);
            Panel(fieldPlayerDot, 0f, 0f, 24f, 24f, Hex(0x79e5cf, 0.45f), icoRing); Panel(fieldPlayerDot, 0f, 0f, 18f, 18f, Color.white, icoPlayer);
            TightLabel(Panel(fieldPlayerDot, 0f, youOffset, 36f, 15f, Gold).transform, "YOU", 0f, 0f, 34f, 14f, 10, Ink, TextAnchor.MiddleCenter, true, 9f);
            var legend = Panel(frame, -188f, -206f, FullChartW + 12f, 32f, Hex(0x0c1328, 0.94f)).rectTransform; Panel(legend, 0f, 15.5f, FullChartW + 12f, 1f, Edge);
            LegendItem(legend, -280f, icoPlayer, Color.white, "You"); LegendItem(legend, -172f, icoStar, Gold, "Goal"); LegendItem(legend, -62f, icoPin, Mint, "HUD Pin");
            LegendItem(legend, 60f, icoNpc, Hex(0xffe096), "Local"); LegendItem(legend, 170f, icoGate, Mint, "Exit"); LegendItem(legend, 272f, icoBoat, Hex(0x8cd7ff), "Ferry");
            var foot = Panel(frame, -188f, -258f, FullChartW + 12f, 44f, Hex(0x0c122a, 0.95f)).rectTransform;
            Panel(foot, -(FullChartW + 12f) * 0.5f + 2f, 0f, 4f, 44f, Gold);
            TightLabel(foot, game && !string.IsNullOrEmpty(game.Objective) ? game.Objective : "Explore " + fieldPlace + ".", 8f, 0f, FullChartW - 18f, 36f, 16, Cream, TextAnchor.MiddleLeft, true, 10f);
            var insp = Panel(Panel(frame, 368f, 160f, 368f, 142f, Hex(0x977654)).transform, 0f, 0f, 364f, 138f, Hex(0x101933)).rectTransform;
            fieldInspTitle = TightLabel(insp, "", -54f, 46f, 232f, 26f, 19, Gold, TextAnchor.MiddleLeft, true);
            fieldInspStatusBg = Panel(insp, 118f, 46f, 102f, 22f, Blue);
            fieldInspStatus = TightLabel(fieldInspStatusBg.transform, "", 0f, 0f, 96f, 20f, 12, Cream, TextAnchor.MiddleCenter, true);
            fieldInspMeta = TightLabel(insp, "", 0f, 20f, 336f, 20f, 13, Mint, TextAnchor.MiddleLeft);
            Panel(insp, 0f, 6f, 336f, 1f, Edge);
            fieldInspBody = Label(insp, "", 0f, -28f, 336f, 62f, 14, Cream, TextAnchor.MiddleLeft);
            TightLabel(frame, "LOCAL MARKERS", 282f, 70f, 180f, 22f, 13, Grey, TextAnchor.MiddleLeft, true);
            TightLabel(frame, HarborSettings.UsingPad ? HarborSettings.ConfirmPad+"   Pin / Unpin" : "Click / Enter: Pin", 464f, 70f, 172f, 22f, 12, Mint, TextAnchor.MiddleRight, true);
            int initial=string.IsNullOrEmpty(fieldPinKey) ? fieldGuideIdx : fieldView.FindIndex(e=>e.key==fieldPinKey);
            initial=Mathf.Max(0,initial);
            int pages=Mathf.Max(1,(fieldView.Count+MarkersPerPage-1)/MarkersPerPage);
            int sheet=markerPage<0 ? initial/MarkersPerPage : markerPage%pages;
            fieldRowStart=sheet*MarkersPerPage;
            int rows = Mathf.Min(fieldView.Count-fieldRowStart, MarkersPerPage);
            float step = rows <= 7 ? 38f : 276f / rows, rowH = Mathf.Clamp(step - 4f, 23f, 34f), startY = 52f - rowH * 0.5f;
            for (int i = 0; i < rows; i++) AddFieldRow(frame, 368f, startY - i * step, 364f, rowH, fieldView[fieldRowStart+i], fieldRowStart+i);
            if (rows == 0) Label(frame, "No markers detected in this area.", 368f, -40f, 340f, 32f, 15, Grey);
            if (pages>1)
                ActionButton(frame,"More "+(sheet+1)+"/"+pages,244,-264,116,()=>FieldMap(close,sheet+1),false,40);
            fieldClearPinLbl = ActionButton(frame, "Clear pin", pages>1 ? 368 : 274, -264, pages>1 ? 116 : 176, () => { fieldPinKey = fieldPinLabel = null; RefreshFieldMap(); }, false, 40f).GetComponentInChildren<TMP_Text>();
            ActionButton(frame, "Back", pages>1 ? 492 : 462, -264, pages>1 ? 116 : 176, close, true, 40f);
            fieldSelected = markerPage<0 ? initial : fieldRowStart;
            Select(rows > 0 ? fieldSelected-fieldRowStart : buttons.Count - 1);
            fieldLastFocus = focus;
            RefreshFieldMap(); frame.gameObject.AddComponent<FieldMapWatcher>().owner = this;
        }

        // Prefer a caption below the marker. Check nearby icons and previously placed labels first.
        static Vector2 FieldTagOffset(Vector2 point, float width, List<Rect> occupied)
        {
            float half=width*.5f, limit=(FullChartW-width)*.5f-3;
            Vector2 best=default;
            float lowest=float.MaxValue;
            for(int i=0;i<4;i++)
            {
                float x=i<2 ? point.x : point.x+(i==2 ? 1 : -1)*(half+14);
                float y=point.y+(i==0 ? -21 : i==1 ? 21 : 0);
                Vector2 pos=new Vector2(Mathf.Clamp(x,-limit,limit),Mathf.Clamp(y,12-FullChartH*.5f,FullChartH*.5f-12));
                var rect=new Rect(pos.x-half-1,pos.y-10,width+2,20);
                float overlap=0;
                foreach(var r in occupied)
                    if(rect.Overlaps(r))
                        overlap+=(Mathf.Min(rect.xMax,r.xMax)-Mathf.Max(rect.xMin,r.xMin))*
                            (Mathf.Min(rect.yMax,r.yMax)-Mathf.Max(rect.yMin,r.yMin));
                if(overlap<lowest) { best=pos; lowest=overlap; }
                if(lowest==0) break;
            }
            occupied.Add(new Rect(best.x-half,best.y-9,width,18));
            return best-point;
        }

        void AddFieldRow(Transform parent, float x, float y, float w, float h, FieldPoi e, int idx)
        {
            var border = Panel(parent, x, y, w, h, Hex(0x546b8b));
            var fill = Panel(border.transform, 0f, 0f, w - 4f, h - 4f, Color.white); fill.raycastTarget = true;
            var b = border.gameObject.AddComponent<Button>(); b.targetGraphic = fill;
            var c = b.colors; c.normalColor = Hex(0x1b2b49); c.highlightedColor = c.selectedColor = Hex(0x2e5879); c.pressedColor = Hex(0x14223c); c.fadeDuration = 0.05f;
            b.colors = c; b.navigation = new Navigation { mode = Navigation.Mode.None };
            fieldRowPips.Add(Panel(border.transform, -w * 0.5f + 10f, 0f, 6f, h - 10f, e.color));
            TightLabel(border.transform, e.title, -32f, 0f, 212f, h - 4f, h < 28f ? 13 : 15, Cream, TextAnchor.MiddleLeft, true);
            fieldRowBadges.Add(TightLabel(border.transform, e.status, 118f, 0f, 108f, h - 4f, h < 28f ? 11 : 12, e.color, TextAnchor.MiddleRight, true));
            buttons.Add(b);
            b.onClick.AddListener(() => { if (!b.isActiveAndEnabled || game.Busy) return; if (tap) sound.PlayOneShot(tap, 0.22f); OnFieldClick(idx, false); });
            border.gameObject.AddComponent<MapHoverRelay>().onEnter = () => ShowFieldInspector(idx);
        }

        void OnFieldClick(int idx, bool fromChart)
        {
            if (idx < 0 || idx >= fieldView.Count) return;
            if (fromChart && tap) sound.PlayOneShot(tap, 0.22f);
            fieldSelected = idx;
            int row=idx-fieldRowStart;
            if (fromChart && (uint)row < fieldRowBadges.Count) { Select(row); fieldLastFocus = focus; }
            var e = fieldView[idx];
            if (e.kind == PoiGuide || string.Equals(fieldPinKey, e.key, StringComparison.Ordinal)) fieldPinKey = fieldPinLabel = null;
            else { fieldPinKey = e.key; fieldPinLabel = "Pin: " + e.tag; }
            RefreshFieldMap();
        }

        void RefreshFieldMap()
        {
            int pinnedIdx = -1;
            for (int i = 0; i < fieldView.Count; i++)
            {
                var e = fieldView[i]; bool pinned = !string.IsNullOrEmpty(fieldPinKey) && string.Equals(e.key, fieldPinKey, StringComparison.Ordinal), guided = i == fieldGuideIdx;
                if (pinned) pinnedIdx = i;
                int row=i-fieldRowStart;
                if ((uint)row < fieldRowBadges.Count)
                {
                    fieldRowBadges[row].text=pinned ? "PINNED" : guided ? "GOAL" : e.status;
                    fieldRowPips[row].color=fieldRowBadges[row].color=e.kind == PoiWish ? WishBlue : pinned || guided ? Gold : e.color;
                }
                if (i < fieldChartIcons.Count && fieldChartIcons[i]) { fieldChartIcons[i].sprite = pinned ? icoPin : guided ? icoStar : e.icon; fieldChartIcons[i].color = pinned ? PinColor : guided ? Gold : e.color; }
            }
            bool hasG = fieldGuideIdx >= 0 && fieldGuideIdx < fieldView.Count;
            PlaceVis(fieldGuideRing, hasG, hasG ? FieldToChart(fieldView[fieldGuideIdx].pos, FullChartW, FullChartH) : Vector2.zero);
            PlaceVis(fieldPinRing, pinnedIdx >= 0, pinnedIdx >= 0 ? FieldToChart(fieldView[pinnedIdx].pos, FullChartW, FullChartH) : Vector2.zero);
            if (fieldCourseLine && fieldPlayerDot)
            {
                int track = pinnedIdx >= 0 ? pinnedIdx : fieldGuideIdx;
                fieldCourseLine.GetComponent<Image>().color=fieldPinKey==WishPin ? WishBlue : Hex(0xffce72,.8f);
                if (track >= 0 && track < fieldView.Count) DrawFieldRoad(fieldCourseLine,PlayerWorldPos(game.World),fieldView[track].pos,FullChartW,FullChartH);
                else HideFieldRoad(fieldCourseLine);
            }
            if (fieldClearPinLbl) { bool has = !string.IsNullOrEmpty(fieldPinKey); fieldClearPinLbl.text = has ? "Clear pin" : "No pin"; fieldClearPinLbl.color = has ? Cream : Grey; }
            if (fieldView.Count > 0) ShowFieldInspector(Mathf.Clamp(fieldSelected, 0, fieldView.Count - 1));
            else if (fieldInspTitle) { fieldInspTitle.text = fieldPlace; fieldInspStatus.text = "LIVE"; fieldInspMeta.text = "Open Field"; fieldInspBody.text = "No local NPCs or exits detected. No fast travel."; }
        }

        void ShowFieldInspector(int idx)
        {
            if (idx < 0 || idx >= fieldView.Count) return;
            fieldSelected = idx; var e = fieldView[idx];
            bool pinned = !string.IsNullOrEmpty(fieldPinKey) && string.Equals(e.key, fieldPinKey, StringComparison.Ordinal), guided = idx == fieldGuideIdx;
            PlaceVis(fieldSelectRing, true, FieldToChart(e.pos, FullChartW, FullChartH));
            if (fieldInspTitle) { fieldInspTitle.text = e.title; fieldInspTitle.color=e.kind==PoiWish ? WishBlue : Gold; }
            if (fieldInspStatus) { fieldInspStatus.text = pinned ? "PINNED" : guided ? "GOAL" : e.status; fieldInspStatus.color = pinned ? Ink : guided ? Gold : e.color; }
            if (fieldInspStatusBg) fieldInspStatusBg.color = pinned ? PinColor : Blue;
            Vector2 d = e.pos - PlayerWorldPos(game ? game.World : null);
            bool here=e.kind==PoiWish ? HarborWorld.IsWishLight(game.World.Nearby) : d.magnitude<1.8f;
            if (fieldInspMeta) fieldInspMeta.text = e.role + "   /   " + (here ? "Here" : Bearings[BearingIndex(d)] + " " + CachedDistance(d.magnitude));
            if (fieldInspBody)
            {
                string desc;
                if (e.key == WishPin)
                    desc = "Read the other light for +"+HarborProgress.WishGold+" gold and +"+HarborProgress.WishDust+" skill dust.";
                else if (e.key == "briar:shelter")
                    desc = game.Progress.BriarShortcut ? "Rest here or take the root tunnel back to the entrance."
                        : "Reach the shelter and rest to open a shortcut through the maze.";
                else if (e.kind == PoiFerry)
                {
                    string option = game.AtLevelCap ? "Rest" : "Level up";
                    desc = game.Progress.NeedsChart && (e.status == "PORTAL" || e.status == "BOSS")
                        ? "Choose Travel at the light. Repair the compass to rest here." :
                        game.Progress.NeedsChart ? "Finish the forest tasks for a working compass." :
                        e.key == "waylight:" + HarborWorld.Outpost ? option + " or shop at this outpost." :
                        e.key != "ferry" ? option + " or take this portal." :
                        game.Progress.NeedsLens && game.SceneName != HarborPeople.Ruins ?
                            option + " or sail to Bell Ruins to find Fen." : option + " or sail to Cinderport.";
                }
                else desc = e.kind == PoiNpc ? e.role + " stationed in " + fieldPlace + "." :
                    e.kind == PoiGuide ? "Current guided target in " + fieldPlace + "." : "Passage leading to " + e.title + ".";
                string act = HarborSettings.UsingPad ? "Press "+HarborSettings.ConfirmPad : "Click / Enter";
                string tip = e.kind == PoiGuide ? (string.IsNullOrEmpty(fieldPinKey) ? "Tracked on HUD. No fast travel." : act + " to track goal. No fast travel.")
                    : (pinned ? act + " to clear HUD pin." : act + " to pin on HUD. No fast travel.");
                fieldInspBody.text = desc + "\n" + tip;
            }
        }

        void TickFieldMap()
        {
            if (page != Page.Map) return;
            if (Time.frameCount > changedAt && buttons.Count > 0) { bool up = Input.GetKeyDown(KeyCode.W), down = Input.GetKeyDown(KeyCode.S); if (up != down) Select(focus + (down ? 1 : -1)); }
            if (focus != fieldLastFocus) { fieldLastFocus = focus; if ((uint)focus < fieldRowBadges.Count) ShowFieldInspector(fieldRowStart+focus); }
            float t = Time.unscaledTime, s1 = 1f + 0.1f * Mathf.Sin(t * 4.5f), s2 = 1f + 0.12f * Mathf.Sin(t * 5.2f + 1.2f);
            if (fieldSelectRing && fieldSelectRing.gameObject.activeSelf) fieldSelectRing.localScale = new Vector3(s1, s1, 1f);
            if (fieldGuideRing && fieldGuideRing.gameObject.activeSelf) fieldGuideRing.localScale = new Vector3(s2, s2, 1f);
            if (fieldPinRing && fieldPinRing.gameObject.activeSelf) fieldPinRing.localScale = new Vector3(s2, s2, 1f);
        }

        sealed class FieldMapWatcher : MonoBehaviour { internal HarborUI owner; void Update() { if (owner) owner.TickFieldMap(); } }
    }
}
