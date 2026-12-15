using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        sealed class TownActor
        {
            internal SpriteRenderer body, shade, prop, speech;
            internal HarborNpcAnimator animator;
            internal Sprite[] frames;
            internal Vector2 at;
            internal Vector2[] path;
            internal int room, leg;
            internal float pace, pause;
            internal bool child, left, outsideDuringStorm;
        }

        readonly List<TownActor> townActors = new List<TownActor>();
        static readonly Collider2D[] TownLifeHits = new Collider2D[24];

        void BuildTownLife()
        {
            Physics2D.SyncTransforms();
            var square = FindStreetLoop(new Vector2(6.5f,-.8f),new Vector2(1.65f,.72f));
            if (square != null)
            {
                var leader = AddTownActor("Child in teal", 46, square[0], .78f);
                var follower = AddTownActor("Child in amber", 17, square[3], .74f);
                AddWalk(leader, square, 1.75f, true);
                AddWalk(follower, square, 1.75f, true, 3);
            }

            var quay = FindStreetLoop(new Vector2(-32f,-25.6f),new Vector2(2.05f,.63f));
            if (quay != null)
            {
                var porter = AddTownActor("Porter with a crate", 25, quay[0], 1.12f);
                AddWalk(porter, quay, .88f);
                porter.prop = HarborArt.Place(transform,"Carried produce crate",TownLifeArt.Crate,quay[0],1,-3);
                porter.outsideDuringStorm = true;
            }

            var catWalk = FindStreetLoop(new Vector2(-7.2f,-2.6f),new Vector2(.82f,.51f));
            if (catWalk != null) AddPet("Ginger cat", TownLifeArt.Cat, catWalk, .66f);
            var dogWalk = FindStreetLoop(new Vector2(3.8f,-23.7f),new Vector2(1.18f,.54f));
            if (dogWalk != null) AddPet("Harbor dog", TownLifeArt.Dog, dogWalk, 1.08f);

            AddTownConversation("Quay neighbors", 31, 38, new Vector2(-7.1f,.5f), -1);
            var room = RoomCentre(0);
            AddTownConversation("Brass Mug regulars", 21, 45, room+new Vector2(-4.7f,1.15f), 0);
            AddTownActor("Guest by the hearth", 29,room+new Vector2(-.85f,1.8f),1.08f,0);
        }

        void AddTownConversation(string label, int first, int second, Vector2 centre, int room)
        {
            if (room < 0)
            {
                var space = FindStreetLoop(centre,new Vector2(.72f,.18f));
                if (space == null) return;
                centre = Vector2.Lerp(space[0],space[2],.5f);
            }
            var a = AddTownActor(label+" A",first,centre+Vector2.left*.73f,1.12f,room);
            var b = AddTownActor(label+" B",second,centre+Vector2.right*.73f,1.10f,room);
            a.left = false;
            b.left = true;
            a.pause = 0;
            b.pause = 2.4f;
            a.speech = HarborArt.Place(transform,"Conversation",CueSprite(Cue.Talk),a.at,.75f,14);
            b.speech = HarborArt.Place(transform,"Conversation",CueSprite(Cue.Talk),b.at,.75f,14);
            if (room == 0)
            {
                var table = HarborArt.Place(transform,"Tea table",WorkshopArt.Tea,centre+Vector2.down*.34f,.9f,-3);
                float width = table.bounds.size.x*.92f;
                Block(centre.x,centre.y-.18f,width,.45f);
            }
        }

        TownActor AddTownActor(string label, int art, Vector2 at, float scale, int room = -1)
        {
            var body = HarborArt.Place(transform,label,HarborArt.Resident(art),at,scale,-5);
            ResidentFeet(body,true);
            var shade = Shadow(at,.7f*scale,.24f*scale);
            var pose = body.gameObject.AddComponent<HarborNpcAnimator>();
            pose.Bind(art,body,shade.transform,null);
            var actor = new TownActor { body=body, shade=shade, at=at, animator=pose, room=room };
            townActors.Add(actor);
            return actor;
        }

        void AddPet(string label, Sprite[] frames, Vector2[] path, float pace)
        {
            var body = HarborArt.Place(transform,label,frames[0],path[0],1f,-5);
            var shade = Shadow(path[0],.59f,.16f);
            var actor = new TownActor { body=body, shade=shade, frames=frames, room=-1, at=path[0] };
            AddWalk(actor,path,pace);
            townActors.Add(actor);
        }

        static void AddWalk(TownActor actor, Vector2[] path, float pace, bool child = false, int start = 0)
        {
            actor.path = path;
            actor.leg = (start+1)%path.Length;
            actor.pace = pace;
            actor.child = child;
        }

        Vector2[] FindStreetLoop(Vector2 desired, Vector2 half)
        {
            // Check the whole route, including the diagonal back to the start.
            // Search nearby so moving an authored facade keeps these walks on dry ground.
            for (int ring = 0; ring <= 3; ring++)
            for (int direction = 0; direction < (ring==0?1:8); direction++)
            {
                float angle = direction*Mathf.PI*.25f;
                var at = desired+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*ring*1.15f;
                var loop = new[] {
                    at+new Vector2(-half.x,-half.y), at+new Vector2(half.x,-half.y),
                    at+new Vector2(half.x,half.y), at+new Vector2(-half.x,half.y)
                };
                bool clear = true;
                for (int leg = 0; leg < loop.Length && clear; leg++)
                {
                    var start = loop[leg];
                    var end = loop[(leg+1)%loop.Length];
                    int samples = Mathf.CeilToInt(Vector2.Distance(start,end)/.3f);
                    for (int i = 0; i <= samples && clear; i++)
                        clear = ClearTownLifeStep(Vector2.Lerp(start,end,(float)i/samples));
                }
                if (clear) return loop;
            }
            return null;
        }

        bool ClearTownLifeStep(Vector2 at, Transform self=null)
        {
            if (!PortPlan.Land(at.x,at.y)) return false;
            int count = Physics2D.OverlapCircleNonAlloc(at+Vector2.up*.17f,.29f,TownLifeHits);
            for (int i = 0; i < count; i++)
            {
                var hit = TownLifeHits[i];
                if (hit && hit.transform!=self && !hit.isTrigger && hit.transform.root != player.root) return false;
            }
            return true;
        }

        readonly System.Collections.Generic.List<SpriteRenderer> houseLamps=new System.Collections.Generic.List<SpriteRenderer>();
        bool lit;
        void TickTownLife()
        {
            if (HarborGame.Blocked || !InlandCombat.PlayerAlive) return;
            var progress = HarborGame.Instance.Progress;
            if(lit!=progress.IsNight)
            {
                lit=progress.IsNight;
                foreach(var lamp in houseLamps) if(lamp) lamp.enabled=lit;
            }
            bool storm = progress.journey && progress.sawStorm && progress.stage <= HarborProgress.Kiln;
            Vector2 visitor = player.position;
            foreach (var actor in townActors)
            {
                bool active = RoomIndex==actor.room && (actor.room>=0 || !storm || actor.outsideDuringStorm) &&
                    (!actor.child || !progress.IsNight);
                actor.body.enabled = actor.shade.enabled = active;
                if (actor.prop) actor.prop.enabled = active;
                if (actor.speech) actor.speech.enabled = false;
                if (!active)
                {
                    // A moving resident may have animated children under its renderer.
                    if (actor.body.gameObject.activeSelf) actor.body.gameObject.SetActive(false);
                    continue;
                }
                if (!actor.body.gameObject.activeSelf) actor.body.gameObject.SetActive(true);
                if ((visitor-actor.at).sqrMagnitude>225f) continue;

                if (actor.path!=null) WalkTownActor(actor,visitor,progress.IsNight);
                int order = visitor.y < actor.at.y ? -5 : 1;
                actor.body.sortingOrder = order;
                if (actor.animator) actor.animator.Pose(actor.at,actor.left,false);
                if (actor.body.TryGetComponent(out UnityEngine.Rendering.SortingGroup group)) group.sortingOrder = order;
                if (actor.frames != null)
                {
                    actor.body.transform.position = actor.at;
                    actor.body.flipX = actor.left;
                    actor.body.sprite = actor.pause>0 ? actor.frames[0] : actor.frames[1+(int)(Time.time*8)%2];
                    actor.shade.transform.position = actor.at;
                }
                if (actor.prop)
                {
                    float rise = .027f*Mathf.Sin(Time.time*7);
                    actor.prop.transform.position = actor.at+new Vector2(actor.left?-.26f:.26f,.35f+rise);
                    actor.prop.sortingOrder = order+1;
                }
                if (actor.speech)
                {
                    float phase = Mathf.Repeat(Time.time-actor.pause,8.8f);
                    actor.speech.enabled = phase<1.8f && (visitor-actor.at).sqrMagnitude<42f;
                    actor.speech.transform.position = actor.at+Vector2.up*(1.29f+.045f*Mathf.Sin(phase*4f));
                }
            }
        }

        void WalkTownActor(TownActor actor, Vector2 visitor, bool night)
        {
            if(actor.frames!=null && (actor.at-visitor).sqrMagnitude<1.7f)
            {
                // Flee to an adjacent point on the pet's tested route.
                int previous=(actor.leg+actor.path.Length-1)%actor.path.Length;
                var away=actor.at-visitor;
                int goal=Vector2.Dot(actor.path[previous]-actor.path[actor.leg],away)>0 ? previous : actor.leg;
                var flee=Vector2.MoveTowards(actor.at,actor.path[goal],actor.pace*2.35f*Time.deltaTime);
                if((flee-visitor).sqrMagnitude>away.sqrMagnitude && ClearTownLifeStep(flee,actor.body.transform))
                {
                    actor.pause=0;
                    actor.left=flee.x<actor.at.x;
                    actor.at=flee;
                    return;
                }
            }
            if (actor.pause>0)
            {
                actor.pause = Mathf.Max(0,actor.pause-Time.deltaTime);
                return;
            }
            var next = actor.path[actor.leg];
            Vector2 step = Vector2.MoveTowards(actor.at,next,Time.deltaTime*actor.pace);
            // Yield to the traveler and real NPCs. The ambient bodies never block a quest.
            if ((step-visitor).sqrMagnitude<.76f && (step-visitor).sqrMagnitude<(actor.at-visitor).sqrMagnitude ||
                !ClearTownLifeStep(step,actor.body.transform))
            {
                actor.pause = .24f;
                return;
            }
            if (Mathf.Abs(step.x-actor.at.x)>.001f) actor.left = step.x<actor.at.x;
            actor.at = step;
            if ((next-step).sqrMagnitude>.001f) return;
            actor.leg = (actor.leg+1)%actor.path.Length;
            if (actor.leg==0 && !actor.child) actor.pause = night && actor.frames!=null ? 5f : 1.1f;
        }
    }

    internal static class TownLifeArt
    {
        static readonly Color32[] Palette = {
            new Color32(36,24,39,255), new Color32(127,65,50,255), new Color32(216,116,62,255),
            new Color32(247,169,92,255), new Color32(255,225,160,255), new Color32(107,48,57,255)
        };
        static readonly Color32[] DogPalette = {
            new Color32(34,27,44,255), new Color32(82,54,67,255), new Color32(160,110,77,255),
            new Color32(223,171,120,255), new Color32(251,225,176,255), new Color32(104,190,184,255)
        };

        static readonly string[] CatShape = {
            "...........0.0...", "...........030...", "00........03330..", "020......023430..",
            ".020...002233330.", "..0200022233340..", "...022223333000..", "....023333330....",
            "....02222230.....", ".....0022000....."
        };
        static readonly string[] DogShape = {
            "..........000....", "..........02200..", "00.......0123340.", "020......0123300.",
            ".020....00123310.", "..0200002222500..", "...0233333330....", "....023332220....",
            "....022232220....", ".....0022000....."
        };

        internal static readonly Sprite[] Cat = Pet("Ginger cat",CatShape,Palette);
        internal static readonly Sprite[] Dog = Pet("Quay dog",DogShape,DogPalette);
        internal static readonly Sprite Crate = Pixels("Produce crate",new[] {
            "00000000000","02323232320","01111111110","02332332320","02122122120","02332332320","01111111110","00000000000"
        },Palette);

        static Sprite[] Pet(string name, string[] shape, Color32[] colors)
        {
            var frames = new Sprite[3];
            string[] feet = { ".....01..010.....", "....01....010....", "......010.01....." };
            for (int i = 0; i < frames.Length; i++)
            {
                var rows = new string[shape.Length+1];
                shape.CopyTo(rows,0);
                rows[shape.Length] = feet[i];
                frames[i] = Pixels(name+" "+i,rows,colors);
            }
            return frames;
        }

        static Sprite Pixels(string name,string[] rows,Color32[] colors)
        {
            int width = rows[0].Length;
            var tex = new Texture2D(width,rows.Length,TextureFormat.RGBA32,false)
            {
                name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave
            };
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < width; x++)
            {
                int mark = rows[y][x]-'0';
                tex.SetPixel(x,rows.Length-y-1,(uint)mark<colors.Length ? (Color)colors[mark] : Color.clear);
            }
            tex.Apply(false,true);
            var sprite = Sprite.Create(tex,new Rect(0,0,width,rows.Length),new Vector2(.5f,0),24f,0,SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
