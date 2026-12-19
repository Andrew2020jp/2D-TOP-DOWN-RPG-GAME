using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Cinderport
{
    // Unity -batchmode -projectPath ... -executeMethod Cinderport.CinderportSceneCheck.Run -quit
    // Run in a dedicated batch process, one scene at a time.
    public static class CinderportSceneCheck
    {
        public static void Run()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run the scene check in a dedicated Unity batch process.");
            CheckStoryboard();
            CheckEncounterBodies();
            EnemyReference.CheckWatchMoves();
            var motions=Resources.Load<FieldAttacks>("FieldAttacks");
            if(!motions || motions.hop.Length!=15 || motions.grape.Length!=6 ||
                motions.hop.Concat(motions.grape).Any(frame=>!frame))
                throw new InvalidDataException("Missing L01 or L03 attack frames");
            for(int i=0;i<7;i++)
            {
                var frames=EnemyReference.CheckFieldMoves(i);
                if(frames.Length!=8 || frames.Distinct().Count()!=8 ||
                    frames.Any(f=>!f || f.texture.width!=1774 || f.texture.height!=887))
                    throw new InvalidDataException("Invalid combat sprites for field family "+i);
            }
            var tracks = new HashSet<string>();
            using var hash = System.Security.Cryptography.SHA256.Create();
            foreach (HarborSong song in Enum.GetValues(typeof(HarborSong)))
            {
                if (song < 0) continue;
                string file = Path.Combine(Application.streamingAssetsPath, "Cinderport", "Music", song + ".ogg");
                using var stream = File.OpenRead(file);
                using var reader = new BinaryReader(stream);
                if (stream.Length < 4 || new string(reader.ReadChars(4)) != "OggS")
                    throw new InvalidDataException("Invalid soundtrack file " + file);
                stream.Position = 0;
                if (!tracks.Add(Convert.ToBase64String(hash.ComputeHash(stream))))
                    throw new InvalidDataException("Duplicate recording " + file);
            }
            int count = 0;
            var roster = new HashSet<int>();
            var entries = EditorBuildSettings.scenes.Where(entry => entry.enabled).ToArray();
            var levels = new HashSet<string>(entries.Select(entry => Path.GetFileNameWithoutExtension(entry.path)));
            if (levels.Count != entries.Length) throw new InvalidOperationException("Duplicate scene name");
            var music = new HashSet<HarborSong>(HarborAftermath.All.Select(entry => entry.battle));
            foreach (string level in levels)
            {
                var song = HarborMusic.ForScene(level);
                if (song < 0 || !song.Loops() || !music.Add(song))
                    throw new InvalidOperationException("Missing or shared map music for " + level);
            }
            if (levels.Count != HarborMusic.LocationCount)
                throw new InvalidOperationException("Map music catalog is out of sync with Build Settings");
            if (!levels.Contains(HarborPlaces.Beginning)) throw new InvalidOperationException("Missing opening lesson");
            for(int id=0;id<3;id++)
                foreach(bool arena in new[]{false,true})
                    if(!levels.Contains(TrialStage.SceneName(id*4,arena)))
                        throw new InvalidOperationException("Missing companion trial scene");
            for(int i=0;i<ExplorationStage.Count;i++)
                if(!levels.Contains(ExplorationStage.Title(i)))
                    throw new InvalidOperationException("Missing map "+ExplorationStage.Title(i));
            var gateways = new HashSet<(string scene,string key)>();
            var roads = new List<(string source,string destination,string key)>();
            foreach (var entry in entries)
            {
                var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                Check(scene, roster, levels);
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var gate in root.GetComponentsInChildren<AreaEntrance>())
                    {
                        string key = new SerializedObject(gate).FindProperty("transitionName").stringValue;
                        if (!gate.enabled || string.IsNullOrWhiteSpace(key) || !gateways.Add((scene.name,key)))
                            throw new InvalidOperationException("Invalid or duplicate entrance " + scene.name + " / " + key);
                    }
                    foreach (var road in root.GetComponentsInChildren<AreaExit>())
                    {
                        var data = new SerializedObject(road);
                        roads.Add((scene.name,road.Destination,data.FindProperty("sceneTransitionName").stringValue));
                    }
                    foreach (var maze in root.GetComponentsInChildren<ToRandomScene>())
                    {
                        var data = new SerializedObject(maze);
                        var maps = data.FindProperty("scenesToLoad");
                        var keys = data.FindProperty("sceneTransitionNames");
                        if (maps.arraySize == 0 || keys.arraySize != maps.arraySize)
                            throw new InvalidOperationException("Invalid maze routes in " + scene.name);
                        for (int i=0; i<maps.arraySize; i++)
                            roads.Add((scene.name,maps.GetArrayElementAtIndex(i).stringValue,keys.GetArrayElementAtIndex(i).stringValue));
                    }
                }
                Debug.Log("Cinderport scene OK " + scene.name);
                count++;
            }
            foreach (var road in roads)
                if (!gateways.Contains((road.destination,road.key)))
                    throw new InvalidOperationException($"Missing entrance {road.source} -> {road.destination} / {road.key}");
            Debug.Log("Cinderport roads checked " + roads.Count);
            if (count == 0) throw new InvalidOperationException("No enabled scenes");
            if (roster.Count != HarborProgress.FolkCount)
                throw new InvalidOperationException("Missing residents in enabled scenes");
            Debug.Log("Cinderport scenes checked " + count);
        }

        static void CheckStoryboard()
        {
            var shots = new HashSet<string>();
            using var sha = System.Security.Cryptography.SHA256.Create();
            foreach (string name in HarborUI.ChapterIllustrations())
            {
                string path = Path.Combine(Application.streamingAssetsPath, "Cinderport", name + ".png");
                byte[] bytes = File.ReadAllBytes(path);
                var picture = new Texture2D(2, 2, TextureFormat.RGB24, false);
                try
                {
                    if (!picture.LoadImage(bytes, false) || Mathf.Abs(picture.width - picture.height * 16f / 9f) > 3)
                        throw new InvalidDataException("Invalid widescreen chapter illustration " + path);
                    // Re-exporting a PNG with different compression should not hide a duplicate.
                    if (!shots.Add(Convert.ToBase64String(sha.ComputeHash(picture.GetRawTextureData()))))
                        throw new InvalidDataException("Repeated chapter illustration " + name);
                }
                finally { UnityEngine.Object.DestroyImmediate(picture); }
            }
            Debug.Log("Cinderport unique chapter illustrations " + shots.Count);
        }

        static void CheckEncounterBodies()
        {
            // The guardians from the Copper Heart onward are built at runtime.
            // A trigger alone takes damage but lets the traveler walk through.
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Management/Player.prefab");
            var root = new GameObject("Guardian collision check", typeof(Rigidbody2D));
            try
            {
                var rb = root.GetComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                for (int i = HarborAftermath.SecretOffset; i < HarborAftermath.Count; i++)
                {
                    var body = BossBody.Attach(root.transform, i);
                    if (!body.isActiveAndEnabled || body.isTrigger || body.attachedRigidbody != rb ||
                        Physics2D.GetIgnoreLayerCollision(player.layer, body.gameObject.layer) ||
                        !body.OverlapPoint(root.transform.position))
                        throw new InvalidDataException("Missing solid body for " + HarborAftermath.All[i].place);
                    UnityEngine.Object.DestroyImmediate(body.gameObject);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // The original behaviours must stay wired in the scenes. A health
        // bar alone is not evidence that a guardian still has its moves.
        static void CheckGuardian(InlandBoss boss, int id, Action<bool,string> require)
        {
            T Active<T>() where T : Behaviour
            {
                var part = boss.GetComponent<T>();
                require(part && part.isActiveAndEnabled, "inactive " + typeof(T).Name);
                return part;
            }
            UnityEngine.Object Link(Component script, string key) =>
                new SerializedObject(script).FindProperty(key).objectReferenceValue;
            if (id != 3) Active<EnemyHealth>();
            if (id == 2 || id == 4)
            {
                var flag = Active<FlagRaiser>();
                string key = id == 2 ? "CrystalKnight" : "SpiderBoss";
                require(flag.isSpecialPathBlockerBoss == (id == 2) && flag.bossId == key &&
                    Active<BossCD>().bossId == key, "independent keep timers and crossing gate");
            }
            switch (id)
            {
                case 0:
                    var king = Active<SlimeKingAI>();
                    require(king.slimePrefab && king.numberOfSlimesToSpawn > 0 &&
                        king.teleportCooldown > 0 && king.spawnHealthThreshold > 0, "slime summons and teleport");
                    break;
                case 1:
                    var ghost = Active<BigGhostAi>();
                    require(Link(Active<EnemyAI>(), "enemyType") == ghost && Link(ghost,"minionPrefab") &&
                        Link(ghost,"burstShooter") == Active<Shooter>(), "ghost barrage and summons");
                    break;
                case 2:
                    var shooter = Active<Shooter>();
                    require(Link(Active<CrystalKnightAI>(), "enemyType") == shooter &&
                        Link(shooter,"bulletPrefab"), "knight sweep");
                    break;
                case 3:
                    var grape = Active<BossShrink>();
                    var projectile = Link(grape, "projectilePrefab") as GameObject;
                    require(!boss.GetComponent<EnemyHealth>() && projectile &&
                        Link(Active<GrapeBossAI>(), "enemyType") == grape, "volley survival fight");
                    require(!projectile.GetComponentsInChildren<AudioSource>(true).Any(s => s.clip && s.playOnAwake),
                        "sound plays on every grape spawn");
                    break;
                case 4:
                    var spider = Active<SpiderBossAI>();
                    require(!spider.phaseTwo && spider.poisonProjectilePrefab &&
                        !boss.GetComponent<PoisonProjectile>(), "spider phases and venom");
                    break;
            }
        }

        // Compare the authored collider directly with the imported PNG. Sample the
        // sprite cell, including transparent corners, using its real pivot and flip.
        static bool MatchesArt(SpriteRenderer art, PolygonCollider2D shape)
        {
            var sprite = art.sprite;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)))) return false;
                int mismatch = 0, occupied = 0;
                const int samples = 48;
                // Only outside air is walkable. Leave enclosed windows and the
                // hollow centre of the well inside the solid.
                var air = new bool[samples, samples];
                var outside = new bool[samples, samples];
                var queue = new Queue<Vector2Int>();
                void Visit(int x, int y)
                {
                    if ((uint)x >= samples || (uint)y >= samples || !air[x,y] || outside[x,y]) return;
                    outside[x,y] = true;
                    queue.Enqueue(new Vector2Int(x,y));
                }
                for (int y = 0; y < samples; y++)
                for (int x = 0; x < samples; x++)
                {
                    var px = Rect.NormalizedToPoint(sprite.rect, new Vector2((x+.5f)/samples,(y+.5f)/samples));
                    air[x,y] = texture.GetPixel((int)px.x, (int)px.y).a < .5f;
                    if (x == 0 || y == 0 || x == samples-1 || y == samples-1) Visit(x,y);
                }
                while (queue.Count > 0)
                {
                    var p = queue.Dequeue();
                    Visit(p.x-1,p.y); Visit(p.x+1,p.y);
                    Visit(p.x,p.y-1); Visit(p.x,p.y+1);
                }
                for (int y = 0; y < samples; y++)
                for (int x = 0; x < samples; x++)
                {
                    var uv = new Vector2((x + .5f) / samples, (y + .5f) / samples);
                    var px = Rect.NormalizedToPoint(sprite.rect, uv);
                    bool visible = !outside[x,y];
                    var point = (px - sprite.rect.min - sprite.pivot) / sprite.pixelsPerUnit;
                    if (art.flipX) point.x *= -1;
                    if (art.flipY) point.y *= -1;
                    bool blocked = shape.OverlapPoint(art.transform.TransformPoint(point));
                    if (visible || blocked) occupied++;
                    if (visible != blocked) mismatch++;
                }
                // Allow for edge simplification and sampling at pixel centres.
                return occupied > 0 && mismatch < occupied * .08f;
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        // Flood from an actual arrival using the player's feet. Leave crates and
        // chests intact. A connected graph of scene names can't detect a walled-in exit.
        static void CheckPaths(Tilemap field, CapsuleCollider2D traveler, Vector2 offset, Vector2 size,
            AreaEntrance[] entries, Collider2D[] exits, Action<bool, string> require)
        {
            const float step = .08f; // Fits the remaining clearance in a single-tile passage.
            var cells = field.cellBounds;
            Vector2 origin = field.CellToWorld(cells.min);
            Vector2 span = (Vector2)field.CellToWorld(cells.max) - origin;
            int width = Mathf.CeilToInt(span.x / step), height = Mathf.CeilToInt(span.y / step);
            var grid = new byte[width, height];
            var todo = new Queue<Vector2Int>();
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(traveler.gameObject.layer) & ~LayerMask.GetMask("Camera"));
            var hits = new Collider2D[24];
            var automatic = new HashSet<Collider2D>(exits.Where(c => !c.TryGetComponent<AreaExit>(out var gate) ||
                !HarborPlaces.IsWaylightRoute(field.gameObject.scene.name, gate.Destination)));
            var touched = new HashSet<Collider2D>();
            var actors = new HashSet<Collider2D>(UnityEngine.Object.FindObjectsOfType<Collider2D>().Where(c =>
                c.GetComponentInParent<PlayerController>() || c.GetComponentInParent<EnemyHealth>() ||
                c.GetComponentInParent<WayfarerEnemy>() || c.transform.root.name == "Enemies"));
            Vector2Int Cell(Vector2 point) => Vector2Int.RoundToInt((point - origin) / step);
            Vector2 Point(int x, int y) => origin + new Vector2(x * step, y * step);
            bool Inside(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;
            void Visit(int x, int y)
            {
                if (!Inside(x, y) || grid[x, y] != 0) return;
                grid[x, y] = 1;
                int n = Physics2D.OverlapCapsule(Point(x, y) + offset, size, traveler.direction, 0, filter, hits);
                for (int i = 0; i < n; i++) if (!hits[i].isTrigger && !actors.Contains(hits[i])) return;
                // Touching a road is success for that exit. Don't continue through
                // it and come back in from outside the map to reach another exit.
                for (int i = 0; i < n; i++)
                    if (automatic.Contains(hits[i])) { touched.Add(hits[i]); return; }
                grid[x, y] = 2;
                todo.Enqueue(new Vector2Int(x, y));
            }
            bool Reached(Vector2 point, float radius)
            {
                var cell = Cell(point);
                int r = Mathf.CeilToInt(radius / step);
                for (int x = cell.x - r; x <= cell.x + r; x++)
                    for (int y = cell.y - r; y <= cell.y + r; y++)
                        if (Inside(x, y) && grid[x, y] == 2 && (Point(x, y) - point).sqrMagnitude <= radius * radius)
                            return true;
                return false;
            }
            var seed = Cell(entries[0].transform.position);
            Visit(seed.x, seed.y);
            while (todo.Count > 0)
            {
                var p = todo.Dequeue();
                Visit(p.x - 1, p.y); Visit(p.x + 1, p.y);
                Visit(p.x, p.y - 1); Visit(p.x, p.y + 1);
            }
            foreach (var entry in entries)
                require(Reached(entry.transform.position, .14f), "cannot walk to arrival " + entry.name);
            foreach (var exit in exits)
                require(automatic.Contains(exit) ? touched.Contains(exit) : Reached(exit.bounds.center, .45f),
                    "cannot walk to exit " + exit.name);
            foreach(var resident in UnityEngine.Object.FindObjectsOfType<HarborResident>())
                require(Reached(resident.transform.position,1.55f), "cannot approach "+resident.name);
            var guest = GameObject.Find("Harbor World/Passing traveler");
            if (guest) require(Reached(guest.transform.position, 1.55f), "cannot approach passing traveler");
            if (field.gameObject.scene.name == HarborPlaces.WaystoneHall)
                foreach (var item in UnityEngine.Object.FindObjectsOfType<Destructible>())
                    if (new SerializedObject(item).FindProperty("treasureChest").boolValue)
                        require(Reached(item.transform.position, 1.25f), "cannot reach chest at " + item.transform.position);
        }

        static void Check(Scene scene, HashSet<int> roster, HashSet<string> levels)
        {
            var roots = scene.GetRootGameObjects();
            T[] Find<T>() where T : Component =>
                roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            void Require(bool ok, string why)
            {
                if (!ok) throw new InvalidOperationException(scene.name + " - " + why);
            }
            var traveler = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Management/Player.prefab")
                .GetComponent<CapsuleCollider2D>();
            Vector2 travelerScale = traveler.transform.localScale;
            var bodyOffset = Vector2.Scale(traveler.offset, travelerScale);
            var bodySize = Vector2.Scale(traveler.size, travelerScale);
            // A trial can contain several independent floors. Canvas activities clone
            // only their scenery, and rooms move their entire root on entry.
            if (scene.name != "Main Menu")
            {
                var layers = Find<Transform>().Where(t => t.name == "Local landmarks").ToArray();
                var floors = Find<TrialStage>();
                Require(layers.Length == Math.Max(1, floors.Length), "missing or duplicate scenery layer");
                foreach (var floor in floors)
                    Require(floor.transform.Find("Local landmarks"), "missing floor scenery " + floor.floor);
                var stage = Find<ExplorationStage>().SingleOrDefault();
                var entries = Find<AreaEntrance>().Where(e => e.isActiveAndEnabled).ToArray();
                var exits = Find<AreaExit>().Where(e => e.isActiveAndEnabled)
                    .Select(e => e.GetComponent<Collider2D>()).Where(c => c && c.enabled).ToArray();
                if (scene.name == HarborPlaces.LanternWood || scene.name == HarborPlaces.Eastwatch ||
                    scene.name == HarborPlaces.BellRuins || scene.name == HarborPlaces.ChapelYard ||
                    scene.name == HarborPlaces.SunkenGrove || scene.name == HarborPlaces.BriarHollow ||
                    scene.name == HarborPlaces.LanternBridge || scene.name == HarborPlaces.OldCrossing ||
                    scene.name == "Cinderport")
                {
                    var guest = GameObject.Find("Harbor World/Passing traveler");
                    Require(guest && guest.TryGetComponent<SpriteRenderer>(out var art) && art.sprite &&
                        guest.TryGetComponent<BoxCollider2D>(out var feet) && feet.enabled && !feet.isTrigger,
                        "missing roadside visitor or feet");
                }
                foreach (var pad in Find<TeleporterTp>().Where(p => p.isActiveAndEnabled))
                    Require(new SerializedObject(pad).FindProperty("teleportDestinations").arraySize == 0,
                        "automatic random pad " + pad.name);
                foreach (var tiles in Find<TilemapCollider2D>().Where(t => t.isActiveAndEnabled))
                    tiles.ProcessTilemapChanges();
                Physics2D.SyncTransforms();
                var field = Find<Tilemap>().FirstOrDefault(t => t.name == "ForeGround");
                if (field && entries.Length > 0 && !Find<InlandBoss>().Any())
                {
                    var mazes = Find<ToRandomScene>().Where(m => m.isActiveAndEnabled)
                        .Select(m => m.GetComponent<Collider2D>()).Where(c => c && c.enabled);
                    CheckPaths(field, traveler, bodyOffset, bodySize, entries, exits.Concat(mazes).ToArray(), Require);
                }
                foreach (var layer in layers)
                {
                    Require(layer.gameObject.activeInHierarchy && layer.childCount > 0, "empty or hidden scenery");
                    if (layer.Find("Canopy shade"))
                    {
                        // Parallax would move the trigger away from the covered path.
                        var canopy = Find<Tilemap>().Single(t => t.name == "Top");
                        var scroll = canopy.GetComponent<Parallax>();
                        var fade = canopy.GetComponent<TransparentDetection>();
                        Require(!scroll || !scroll.enabled ||
                            new SerializedObject(scroll).FindProperty("parallaxOffset").floatValue == 0,
                            "canopy moves away from its trail");
                        Require(fade && fade.enabled && canopy.color.a < 1 &&
                            new SerializedObject(fade).FindProperty("transparencyAmount").floatValue < canopy.color.a,
                            "canopy does not reveal the trail");
                    }
                    if (stage)
                        Require(layer.parent == (stage.scenery ? stage.scenery : stage.transform),
                            "scenery will be left behind on arrival");
                    if (scene.name == "Cinderport")
                        Require(layer.parent && layer.parent.GetComponent<HarborWorld>(),
                            "dock furniture must be under Harbor World for walking directions");
                    foreach (var entry in entries)
                    {
                        var center = (Vector2)entry.transform.position + bodyOffset;
                        var overlaps = Physics2D.OverlapCapsuleAll(center, bodySize, traveler.direction, 0);
                        Require(!overlaps.Any(c => !c.isTrigger && c.transform.IsChildOf(layer)),
                            "landmark blocks the player at " + entry.name);
                    }
                    foreach (Transform prop in layer)
                    {
                        Require(prop.gameObject.activeSelf, "hidden decoration " + prop.name);
                        if (stage && stage.scenery)
                            Require(prop.TryGetComponent<Image>(out var image) && image.enabled && image.sprite && !image.raycastTarget,
                                "missing or interactive decoration " + prop.name);
                        else
                        {
                            Require(prop.TryGetComponent<SpriteRenderer>(out var picture) && picture.sprite &&
                                picture.enabled && picture.sortingOrder < 0, "invalid decoration " + prop.name);
                            var solids = prop.GetComponentsInChildren<Collider2D>(true);
                            if (prop.name == "Bench" || prop.name == "Wayside bench" || prop.name == "Rest bench" ||
                                prop.name == "Repair bench" || prop.name == "Camp seat" ||
                                (scene.name == "Bronze Works" && prop.name == "Brazier"))
                                Require(solids.Length > 0, "missing collision on " + prop.name);
                            foreach (var hit in solids)
                            {
                                Require(prop.name != "Canopy shade", "a canopy shadow blocks the covered path");
                                Require(hit is PolygonCollider2D shape && shape.isActiveAndEnabled && !shape.isTrigger &&
                                    MatchesArt(picture, shape), "landmark collision does not follow " + prop.name);
                                Require(!exits.Any(e => hit.Distance(e).isOverlapped),
                                    "blocked exit at " + prop.name);
                            }
                        }
                    }
                }
            }
            for(int i=0;i<ExplorationStage.Count;i++)
            {
                if(scene.name!=ExplorationStage.Title(i)) continue;
                var map=Find<ExplorationStage>().Single();
                Require(map.id==i && map.HasLayout() && !Find<Camera>().Any(),"map layout, arrival or camera");
                if (map.scenery && i != ExplorationStage.EventStart && i != ExplorationStage.ShoreStart + 1)
                {
                    // The sailing chart and winch have no walking character.
                    var probe = new GameObject("Activity collision check");
                    try { probe.AddComponent<HarborUI>().CheckActivityScenery(map, Require); }
                    finally { UnityEngine.Object.DestroyImmediate(probe); }
                }
                if(i<ExplorationStage.Camp || i>=ExplorationStage.CoastStart && i<ExplorationStage.TrailStart || i>=ExplorationStage.HiddenStart)
                {
                    var walls=Find<BoxCollider2D>().Where(b=>b.enabled && !b.isTrigger).ToArray();
                    Require(walls.Length>=4,"missing map collisions");
                    Require(Find<SpriteRenderer>().All(r=>r.sprite && r.sharedMaterial),"missing scenery");
                    Physics2D.SyncTransforms();
                    foreach (var art in Find<SpriteRenderer>())
                    {
                        switch (art.name)
                        {
                            case "Cottage": case "Stall": case "Wharf shed": case "Pella's cottage":
                            case "Sail loft": case "Old watch light": case "Ivo's fish stall":
                            case "Canvas by the fire": case "Fresh catch": case "Sunshade":
                            case "Net shelter": case "Drying nets": case "Water well":
                                var solid = art.GetComponentInChildren<PolygonCollider2D>();
                                Require(solid && solid.enabled && !solid.isTrigger && MatchesArt(art, solid),
                                    "collision does not follow " + art.name);
                                break;
                        }
                    }
                    void CheckArrival(Transform spawn,Transform door,float reach)
                    {
                        Vector2 at=spawn.position;
                        Require(Vector2.Distance(at,door.position)>reach,"arrival triggers "+door.name);
                        var bounds=new Bounds(at+bodyOffset,bodySize);
                        foreach(var wall in walls)
                            Require(!wall.bounds.Intersects(bounds),"arrival at "+door.name+" blocked by "+wall.name);
                        foreach(var hit in Physics2D.OverlapCapsuleAll(bounds.center,bounds.size,traveler.direction,0))
                            if(hit is PolygonCollider2D && !hit.isTrigger && !hit.transform.IsChildOf(spawn))
                                Require(false,"arrival at "+door.name+" inside "+(hit.transform.parent ? hit.transform.parent.name : hit.name));
                    }
                    if(i==ExplorationStage.Knight)
                    {
                        var ferry=map.GetComponent<FerryStage>();
                        Require((Vector2)map.sites[0].localScale==Vector2.one*FerryStage.Scale,
                            "B16 preview scale differs from the live knight");
                        foreach(var idle in ferry.idle)
                            Require(idle.pixelsPerUnit==FerryStage.PixelsPerUnit && idle.rect.size==new Vector2(100,100),
                                "rescaled or resliced B16 idle pose "+idle.name);
                        // The motion rig reads two 180 x 100 cells at native resolution.
                        foreach(int index in new[]{6,8})
                        {
                            var pose=ferry.attack[index];
                            Require(pose.texture.isReadable && pose.rect.size==new Vector2(180,100)
                                && pose.pixelsPerUnit==FerryStage.PixelsPerUnit && pose.name=="hooded knight attack_"+index,
                                "unreadable or resliced B16 pose "+index);
                        }
                        CheckArrival(map.arrival,map.exit,1.7f);
                        CheckArrival(map.sites[0],map.exit,1.7f);
                        Require(Vector2.Distance(map.sites[0].position,map.arrival.position)>3f,"knight starts too close");
                    }
                    else if(i==ExplorationStage.Atoll)
                    {
                        CheckArrival(map.arrival,map.exit,1.92f);
                        var sea=map.offshore;
                        Require(map.Point(3)==new Vector2(0,WatchPattern.BellY) &&
                            Mathf.Approximately(sea.offset.y-sea.size.y*.5f,WatchPattern.Waterline) &&
                            sea.size.x*.5f-Mathf.Abs(sea.offset.x)>=WatchPattern.HalfWidth &&
                            sea.offset.y+sea.size.y*.5f>WatchPattern.Offshore+2,"broken watch quay");
                        Require(!map.GetComponents<BoxCollider2D>().Any(c=>c!=sea &&
                            c.offset.y+c.size.y*.5f>WatchPattern.Waterline),"extra wall across the watch sea");
                        var arches=map.transform.Find("Local landmarks");
                        Require(arches && arches.Cast<Transform>().Count(t=>t.name=="Drowned arcade" &&
                            t.GetComponent<SpriteRenderer>())==6,"missing supports for the atoll spray");
                        var current=Resources.Load<Shader>("HarborCurrent");
                        Require(current && current.FindPropertyIndex("_WatchStorm")>=0,"missing atoll storm tint");
                        var reef=map.terrain.bounds;
                        var centre=(Vector2)map.transform.position+map.walkArea.center;
                        foreach(float aspect in new[]{4f/3,16f/9,21f/9,8f/3})
                        {
                            float start=HarborWorld.WatchViewSize(centre,reef,aspect,0);
                            float end=HarborWorld.WatchViewSize(centre,reef,aspect,1);
                            var edge=new Vector2(end*aspect+.1f,end+.1f);
                            Require(start*aspect>WatchPattern.HalfWidth && start<end &&
                                reef.Contains(centre-edge) && reef.Contains(centre+edge),
                                "watch camera leaves the atoll at aspect "+aspect);
                            foreach(float side in new[]{-1f,1f})
                            foreach(float across in new[]{-1f,0f,1f})
                            foreach(float depth in new[]{-1f,1f})
                            {
                                var whale=(Vector2)map.transform.position+new Vector2(side*5.75f,WatchPattern.Offshore);
                                var hero=(Vector2)map.sites[3].position+
                                    new Vector2(across*WatchPattern.HalfWidth,depth*WatchPattern.HalfDepth);
                                var shot=HarborWorld.FarewellFocus(whale,hero,reef,aspect,out float zoom);
                                var half=new Vector2(zoom*aspect,zoom);
                                Require(reef.Contains(shot-half) && reef.Contains(shot+half) &&
                                    Mathf.Abs(hero.x-shot.x)+1<half.x && hero.y-shot.y+half.y>1 &&
                                    Mathf.Abs(whale.x-shot.x)+5.8f<half.x && whale.y-shot.y+3.3f<half.y,
                                    "watch farewell crops the hero, the chain or the bell at aspect "+aspect);
                            }
                        }
                        for(int k=0;k<map.sites.Length;k++)
                        {
                            var art=map.markers[k];
                            Require(art.transform==map.sites[k],"watch post mismatch "+k);
                            var solid=art.GetComponentInChildren<PolygonCollider2D>();
                            Require(solid && !solid.isTrigger && solid.enabled && MatchesArt(art,solid),
                                "atoll collision "+art.name);
                        }
                        foreach(var watch in map.approaches) CheckArrival(watch,map.exit,1.8f);
                        Require(!Find<WayfarerEnemy>().Any(),"boss appears before the bell rings");
                    }
                    else if(i>=ExplorationStage.HiddenStart)
                    {
                        CheckArrival(map.arrival,map.exit,1.7f);
                        for(int k=0;k<3;k++)
                        {
                            var art=map.markers[k];
                            var solid=art.GetComponentInChildren<PolygonCollider2D>();
                            Require(art.transform==map.sites[k] && solid && !solid.isTrigger && solid.enabled &&
                                MatchesArt(art,solid),"hidden room prop or collision "+k);
                        }
                    }
                    else if(i>=ExplorationStage.CoastStart)
                    {
                        CheckArrival(map.arrival,map.exit,1.92f);
                        foreach(var site in map.sites) CheckArrival(site,map.exit,1.8f);
                        foreach(var guard in map.approaches) CheckArrival(guard,map.exit,1.8f);
                    }
                    else if(i<ExplorationStage.FrontierStart)
                    {
                        CheckArrival(map.arrival,map.exit,1.92f);
                        if(i==5 || i==7)
                        {
                            var shell=map.sites[0].GetComponent<SpriteRenderer>();
                            var solid=shell.GetComponentInChildren<PolygonCollider2D>();
                            Require(shell.enabled && solid && solid.isActiveAndEnabled && !solid.isTrigger &&
                                MatchesArt(shell,solid),"dormant guardian must be solid");
                            Require(Mathf.Approximately(shell.bounds.size.y,i==5 ? WayfarerEnemy.CopperSize : WayfarerEnemy.MoonSize),
                                "guardian changes size on challenge");
                            // A correct outline can still pinch the player against a wall.
                            // Test the actual footprint just outside each side of the PNG.
                            foreach(var side in new[]{Vector2.up,Vector2.right,Vector2.down,Vector2.left})
                            {
                                var reach=(Vector2)solid.bounds.extents+bodySize*.5f+Vector2.one*.08f;
                                var centre=(Vector2)solid.bounds.center+Vector2.Scale(side,reach);
                                foreach(var hit in Physics2D.OverlapCapsuleAll(centre,bodySize,traveler.direction,0))
                                    Require(hit.isTrigger,"no standing room "+side+" of "+shell.name+" beside "+hit.name);
                            }
                        }
                    }
                    else
                    {
                        int zone=i-ExplorationStage.FrontierStart;
                        var grid=new Frontier(zone);
                        for(int j=0;j<map.sites.Length;j++)
                        {
                            if(map.approaches[j]) CheckArrival(map.approaches[j],map.sites[j],1.95f);
                            var site=Frontier.Sites[zone][j];
                            if(site.kind!=Frontier.Kind.Fish) continue;
                            var tile=Vector2Int.RoundToInt(map.Point(j)*.5f);
                            Require(grid.FishingBank(tile.x,tile.y,out _),site.name+" needs a bank beside water");
                        }
                    }
                }
                return;
            }
            // Additive trial scenes reuse the port camera, global light, player and HUD.
            var stages=Find<TrialStage>();
            if(stages.Length>0)
            {
                Require(!Find<Camera>().Any(c=>c.isActiveAndEnabled && c.CompareTag("MainCamera")),
                    "trial overrides the shared port camera");
                bool arena=stages[0].arena;
                Require(stages.Length==(arena?1:4) && stages.Select(t=>t.floor).Distinct().Count()==stages.Length,"trial floors");
                foreach(var stage in stages)
                {
                    Require(stage.arena==arena && stage.gameObject.activeSelf && !stage.transform.parent &&
                        TrialStage.SceneName(stage.floor,arena)==scene.name,"trial identity");
                    Require(stage.arrival && stage.sites.Length==(arena?1:6) && stage.sites.All(t=>t) &&
                        stage.GetComponents<BoxCollider2D>().Length>=4,"trial spawn, sites and walls");
                    Require(arena ? stage.guardian && stage.floor%4==3 : stage.patrols && stage.patrols.childCount>0,
                        "trial enemies");
                }
                Require(Find<SpriteRenderer>().All(r=>r.sprite && r.sharedMaterial),"trial sprite or material");
                return;
            }
            if (scene.name == HarborPlaces.ChapelYard)
            {
                Physics2D.SyncTransforms();
                var house = Find<SpriteRenderer>().Single(r => r.name == "house");
                var wall = house.GetComponent<PolygonCollider2D>();
                bool Blocked(float x, float y) => wall.OverlapPoint(house.transform.TransformPoint(new Vector2(x,y)));
                Require(wall && wall.enabled && !wall.isTrigger && !Blocked(0,-9) && Blocked(-5,-9) && !Blocked(-7,13),
                    "clock house doorway, wall or roof corner");
            }
            if (scene.name == HarborPlaces.ClockHouse)
                Require(!Find<EnemyHealth>().Any(e => e.gameObject.activeInHierarchy) &&
                        !Find<WayfarerEnemy>().Any(e => e.gameObject.activeInHierarchy), "Enemies in Fen's workshop");
            // Death and transition clips belong to gameplay events, including on inactive spawns.
            foreach (var source in Find<AudioSource>())
            {
                if (!source.clip || !source.playOnAwake) continue;
                Require(!source.GetComponent<EnemyAudioController>() && !source.GetComponent<AreaExit>() &&
                    !source.GetComponent<ToRandomScene>(), "autoplay on " + source.name + " / " + source.clip.name);
            }
            foreach (var exit in Find<AreaExit>())
            {
                var destination = new SerializedObject(exit).FindProperty("sceneToLoad").stringValue;
                Require(levels.Contains(destination), "missing exit destination on " + exit.name + " -> " + destination);
            }
            foreach (var maze in Find<ToRandomScene>())
            {
                var choices = new SerializedObject(maze).FindProperty("scenesToLoad");
                Require(choices.arraySize > 0, "empty random exit");
                for (int i = 0; i < choices.arraySize; i++)
                    Require(levels.Contains(choices.GetArrayElementAtIndex(i).stringValue), "missing maze destination");
            }
            var rows = Find<SkillCooldownUI>();
            if (scene.name == "Main Menu")
            {
                var title = Find<HarborTitle>().Single();
                Require(rows.Length == 0 && title.resume && title.story && title.roam &&
                    title.settings && title.quit && title.choices && title.status, "title references");
                return;
            }
            var cameras = Find<Camera>().Where(c=>c.isActiveAndEnabled && c.CompareTag("MainCamera")).ToArray();
            Require(cameras.Length==1, "expected one active main camera");
            var camera = cameras[0];
            Require(!camera.targetTexture && camera.targetDisplay==0 && camera.cullingMask!=0 &&
                camera.rect.width>0 && camera.rect.height>0 && camera.orthographic && camera.orthographicSize>0,
                "main camera cannot display the map");
            Require(Find<Light2D>().Any(light => light.isActiveAndEnabled &&
                light.lightType == Light2D.LightType.Global && light.intensity > 0f), "missing global light");
            if (scene.name == HarborPlaces.Beginning)
            {
                var yard = Find<TheBeginning>().Single();
                Require(yard.isActiveAndEnabled && yard.GetComponentInParent<HarborWorld>() && yard.teacher &&
                    yard.arrival && yard.exit && yard.gate && yard.firstBell && yard.secondBell &&
                    yard.firstBell != yard.secondBell && yard.postShape && yard.postShape.enabled &&
                    !yard.postShape.isTrigger && yard.postShape.transform.IsChildOf(yard.transform), "missing teaching prop");
                Require(yard.teacher.GetComponentInChildren<PolygonCollider2D>() &&
                    yard.gate.GetComponentInChildren<PolygonCollider2D>() &&
                    Vector2.Distance(yard.arrival.position,yard.exit.position) > 6 &&
                    !Find<AreaExit>().Any() && !Find<ToRandomScene>().Any() && !Find<EnemyHealth>().Any(),
                    "unsafe training ground or unguarded exit");
                var hop = Find<OpeningSlime>().Single();
                Require(hop.isActiveAndEnabled && hop.GetComponentInParent<HarborWorld>() &&
                    hop.prefab && hop.prefab.gameObject.activeSelf && hop.prefab.GetComponent<EnemyHealth>() &&
                    hop.prefab.GetComponent<EnemyPathfinding>() && hop.prefab.GetComponent<Rigidbody2D>() &&
                    hop.prefab.GetComponent<Animator>() && hop.prefab.GetComponent<SpriteRenderer>(),
                    "missing opening slime actor");
                Require(hop.hop.Length == 15 && hop.hop.Select((s,i) => s && s.rect.x == i*64 &&
                    s.rect.width == 64 && s.rect.height == 64 && s.pixelsPerUnit == 16 &&
                    s.texture.filterMode == FilterMode.Point).All(ok => ok), "opening slime jump frames");
            }
            if (scene.name == HarborPlaces.LanternWood)
            {
                var trail = Find<HarborWorld>().Single().transform;
                var north = trail.Find("North trail");
                var callBell = trail.Find("Call");
                var answerBell = trail.Find("Answer");
                Require(north && callBell && answerBell && callBell.position.x < north.position.x - 1 &&
                    north.position.x < answerBell.position.x - 1 && north.position.y > callBell.position.y &&
                    callBell.GetComponentInChildren<PolygonCollider2D>() && answerBell.GetComponentInChildren<PolygonCollider2D>(),
                    "north trail must enter between the two bells");
                Require(!Find<OpeningSlime>().Any() && !Find<EnemyHealth>().Any(e => e.gameObject.activeInHierarchy),
                    "Lantern Wood must remain peaceful");
            }
            int firstLight = HarborWorld.FirstWishLight(scene.name);
            if (firstLight >= 0)
            {
                var world = Find<HarborWorld>().Single().transform;
                for (int i = firstLight; i < firstLight + 2; i++)
                {
                    var lamp = world.Find("Wish light " + i);
                    Require(lamp && lamp.gameObject.activeInHierarchy && lamp.TryGetComponent<SpriteRenderer>(out var sr) && sr.enabled &&
                        sr.sprite && !lamp.GetComponent<Collider2D>(), "missing or blocked wish light " + i);
                }
            }
            if (scene.name == "Cinderport" || scene.name == HarborPlaces.Eastwatch)
            {
                var world = Find<HarborWorld>().Single().transform;
                for (int i = 0; i < HarborCompanions.Count; i++)
                {
                    if (!HarborCompanions.HomeInScene(i, scene.name)) continue;
                    var profile = HarborCompanions.All[i];
                    var marker = world.Find("Companion " + profile.key);
                    var sr = marker ? marker.GetComponent<SpriteRenderer>() : null;
                    Require(marker && marker.gameObject.activeSelf && sr && sr.sprite, "missing companion marker " + profile.key);
                    var sheet = Resources.LoadAll<Sprite>("Companions/" + profile.key);
                    Require(sheet != null && sheet.Length == 9, "missing 9-frame companion sheet " + profile.key);
                    var attack = Resources.LoadAll<Sprite>("Companions/" + profile.key + "Attack");
                    Require(attack != null && attack.Length == 3, "missing 3-frame companion attack sheet " + profile.key);
                    foreach (string group in new[] { "Motion", "Idle", "Technique" })
                    {
                        var motion = Resources.LoadAll<Sprite>("Companions/Companion"+group);
                        for (int pose = 0; pose < 4; pose++)
                        {
                            string key = profile.key + group + "_" + pose;
                            var drawing = motion.SingleOrDefault(sprite => sprite.name == key);
                            Require(drawing && drawing.texture.filterMode == FilterMode.Point &&
                                drawing.pivot.y < drawing.rect.height * .1f, "missing or misaligned companion pose " + key);
                        }
                    }
                }
            }
            if (scene.name == "Cinderport")
            {
                var lamps = new SerializedObject(Find<HarborWorld>().Single()).FindProperty("roadLamps");
                var seen = new HashSet<SpriteRenderer>();
                Require(lamps.arraySize == HarborProgress.InlandBossCount, "one post lamp per road");
                for (int i = 0; i < lamps.arraySize; i++)
                {
                    var lamp = lamps.GetArrayElementAtIndex(i).objectReferenceValue as SpriteRenderer;
                    Require(lamp && lamp.sprite && seen.Add(lamp), "missing or duplicate lamp " + i);
                }
            }
            if (scene.name == HarborPlaces.OldCrossing)
            {
                Require(Find<Transform>().Count(t => t.name == "Ferry Arrival") == 1, "ferry landing");
                var pair = new SerializedObject(Find<CrossingBells>().Single());
                var near = pair.FindProperty("nearBell").objectReferenceValue as SpriteRenderer;
                var far = pair.FindProperty("farBell").objectReferenceValue as SpriteRenderer;
                Require(near && far && near != far && near.sprite && far.sprite, "Linn's crossing bells");
            }

            int bossId = HarborMarket.InlandIdForScene(scene.name);
            if (bossId >= 0)
            {
                var bosses = Find<InlandBoss>();
                Require(bosses.Length == 1 && bosses[0].isActiveAndEnabled, "inland boss bridge");
                Require(Find<AreaExit>().Length > 0, "no return path from keep");
                Require(!Find<GameEnding>().Any(ending => ending.enabled), "old ending on an open road");
                var body = bosses[0].GetComponent<Collider2D>();
                Require(body && body.isActiveAndEnabled && !body.isTrigger &&
                    body.attachedRigidbody && body.attachedRigidbody.simulated &&
                    !Physics2D.GetIgnoreLayerCollision(traveler.gameObject.layer, body.gameObject.layer),
                    "inland boss needs a solid body that blocks the traveler");
                CheckGuardian(bosses[0], bossId, Require);
            }

            var inventory = Find<ActiveInventory>().Single();
            var canvas = Find<UIFade>().Single().transform;
            foreach (string name in new[] { "Heart Container", "Stamina Container", "Gold Coin Container" })
            {
                var panel = canvas.Find(name);
                Require(!panel || !panel.gameObject.activeSelf, "legacy HUD still active: " + name);
            }
            var residents = Find<HarborResident>();
            if (scene.name == HarborPlaces.LanternWood || scene.name == HarborPlaces.Eastwatch)
            {
                var expected = scene.name == HarborPlaces.LanternWood ? new[] { "Linn", "Orin", "Moss" } : new[] { "Nessa", "Ada", "Bryn" };
                Require(expected.All(name => residents.Any(n => n.Valid && n.Character == name)), "opening residents");
            }
            if (residents.Length > 0)
            {
                var world = Find<HarborWorld>().Single();
                var group = new SerializedObject(world).FindProperty("residents").objectReferenceValue as Transform;
                Require(group && group.name == "NPCs" && !group.parent, "missing NPCs root");
                Require(residents.Select(n => n.Id).Distinct().Count() == residents.Length, "duplicate NPC");
                foreach (var npc in residents)
                {
                    var sprite = npc.GetComponent<SpriteRenderer>();
                    Require(npc.Valid && npc.isActiveAndEnabled && npc.transform.IsChildOf(group) &&
                        sprite && sprite.enabled && sprite.sprite, "missing NPC link or sprite on " + npc.name);
                    var foot=(Vector2)npc.transform.position;
                    var blocked=Physics2D.OverlapBoxAll(foot+Vector2.up*.26f,new Vector2(.56f,.49f),0,
                        Physics2D.GetLayerCollisionMask(traveler.gameObject.layer) & ~LayerMask.GetMask("Camera"));
                    Require(!blocked.Any(c=>!c.isTrigger && !c.GetComponentInParent<EnemyHealth>() &&
                        !c.GetComponentInParent<PlayerController>() && !c.transform.IsChildOf(npc.transform)),
                        "resident starts inside scenery: "+npc.name);
                    foreach(var top in Find<Tilemap>().Where(t=>t.name=="Top" && t.isActiveAndEnabled))
                        for(int j=0;j<=4;j++)
                            Require(!top.HasTile(top.WorldToCell(foot+Vector2.up*(j*.3f))),
                                "canopy covers resident: "+npc.name);
                    roster.Add(npc.Id);
                }
            }
            Require(rows.Length == 1 && rows[0].isActiveAndEnabled && rows[0].gameObject == inventory.gameObject,
                "one bar per inventory");
            var row = inventory.transform.Find("Loadout");
            Require(row && row.gameObject.activeInHierarchy && row.childCount == 6, "visible equipment row");
            Require(Find<InventorySlot>().Length == HarborArmory.LegacyCount, "stale equipment slots");
            float right = float.NegativeInfinity;
            for (int i = 0; i < HarborArmory.LegacyCount; i++)
            {
                var source = i == 0 ? row.Find("Slot 1") : inventory.transform.Find("Reserve/Slot " + (i+1));
                Require(source && (i == 0 || !source.gameObject.activeInHierarchy) &&
                    source.GetComponent<InventorySlot>().GetWeaponInfo() && source.Find("Icon").GetComponent<Image>().sprite,
                    "missing weapon source " + i);
            }
            for (int i = 0; i < 6; i++)
            {
                var cell = (RectTransform)row.Find("Slot " + (i + 1));
                Require(cell && cell.anchoredPosition.y == 0 && cell.anchoredPosition.x + cell.rect.xMin >= right,
                    "misaligned cell " + (i + 1));
                right = cell.anchoredPosition.x + cell.rect.xMax;
                Require((i >= 4 || cell.Find("Icon").GetComponent<Image>().sprite) &&
                    cell.Find("Binding").GetComponentInChildren<TMPro.TMP_Text>(true), "icon or key missing");
            }
        }
    }
}
