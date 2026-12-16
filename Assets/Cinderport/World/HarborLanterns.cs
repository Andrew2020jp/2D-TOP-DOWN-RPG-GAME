using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        // Fields with native trigger portals get a lamp on the approach. Walking
        // through the old trigger still works without opening the lamp menu.
        internal sealed class Waylight
        {
            internal Vector2 point;
            internal int action, district;
            internal float radius;
            internal string title;
            internal AreaExit portal;
            internal SpriteRenderer lamp, halo, ring;
            internal bool Lit => !HarborGame.Instance.Progress.NeedsChart &&
                (district < 0 || HarborGame.Instance.Progress.Visited(district));
        }

        const int PortalBase = 70;
        internal static readonly Vector2 ForestPortal = new Vector2(-8.78f,-2.85f);
        readonly List<Waylight> waylights = new List<Waylight>();
        internal IReadOnlyList<Waylight> Waylights => waylights;
        static Sprite lantern;

        // A hanging brass lamp with a sea-glass pane. Same glyph on the street,
        // on the map, and at the top of the travel / leveling menu.
        internal static Sprite Lantern
        {
            get
            {
                if(lantern) return lantern;
                string[] rows = {
                    ".....bbb.....",
                    "....bgrrb....",
                    "....bg.rb....",
                    ".....bgb.....",
                    "....bbgbb....",
                    "...bgwyyrb...",
                    "..bgyyyrrrb..",
                    ".bbrrrrrrrbb.",
                    "bgyyyyyyyyrrb",
                    ".bbtbbbttbbb.",
                    "..btccccctb..",
                    "..bgcwwwcgb..",
                    "..bgcwwwcgb..",
                    "..bgccwccgb..",
                    "..bgyccccgb..",
                    ".bbtrrrrtrbb.",
                    ".bgyyyyyyyrb.",
                    "..brrrrrrrb..",
                    "...bbgyybb...",
                    ".....brb.....",
                    "......b......"
                };
                var tex=new Texture2D(13,rows.Length,TextureFormat.RGBA32,false)
                    { name="Waylight",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave };
                var pixels=new Color32[13*rows.Length];
                const string palette=".brgytwc";
                Color32[] colors={new Color32(0,0,0,0),new Color32(45,27,52,255),new Color32(141,65,49,255),
                    new Color32(243,146,50,255),new Color32(255,209,83,255),new Color32(16,131,147,255),
                    new Color32(255,255,209,255),new Color32(91,245,220,255)};
                for(int y=0;y<rows.Length;y++)
                for(int x=0;x<13;x++) pixels[(rows.Length-y-1)*13+x]=colors[palette.IndexOf(rows[y][x])];
                tex.SetPixels32(pixels);
                tex.Apply(false,true);
                lantern=Sprite.Create(tex,new Rect(0,0,13,rows.Length),new Vector2(.5f,.5f),rows.Length,0,SpriteMeshType.FullRect);
                lantern.name="Waylight";
                lantern.hideFlags=HideFlags.DontSave;
                return lantern;
            }
        }

        void PutLight(int action,Vector2 point,string title,Vector2 offset,int district=-1,AreaExit portal=null)
        {
            var lamp=new Waylight { action=action,point=point,title=title,district=district,portal=portal,
                radius=district>=0 ? 1.48f : 1.92f };
            string marker=district>=0 ? "Post "+district : action==Ferry ? "Ferry" :
                portal && field==HarborGame.Home ? "Forest Portal" :
                area>=3 ? (action==0 ? "Return" : "Sanctum") : title;
            lamp.lamp=SceneArt("Waylight "+marker) ??
                HarborArt.Place(transform,"Waylight "+title,Lantern,point+offset,.91f,area<0 ? 1 : -3);
            Vector2 at=lamp.lamp.transform.position;
            if (portal) lamp.point=point=at-offset;
            lamp.halo=Glow(at,2.1f,Color.clear);
            lamp.halo.sortingOrder=area<0 ? 0 : -4;
            lamp.ring=HarborArt.Place(transform,"Landing ring",BossArt.Ring,point,1,area<0 ? 0 : -21);
            lamp.ring.transform.localScale=new Vector3(1.66f,.74f,1);
            if (area<0) lamp.ring.transform.localPosition+=Vector3.forward*.5f;
            waylights.Add(lamp);
        }

        void BuildLights()
        {
            if (area==0)
            {
                for(int i=0;i<Posts.Length;i++)
                    PutLight(Signpost,PostPoint(i),PortPlan.Titles[i],new Vector2(.38f,1.51f),i);
                PutLight(4,Spots[4],"West Gate",new Vector2(1.33f,1.45f));
                PutLight(5,Spots[5],"East Gate",new Vector2(-1.33f,1.45f));
            }
            if(HasFerry) PutLight(Ferry,Spots[Ferry],area==0 ? "South Pier" : HarborPlaces.Name(field),new Vector2(.41f,.81f));
            if(area>=3)
            {
                int side=area==3 ? 1 : -1;
                PutLight(0,Spots[0],HarborWorld.Names[area],new Vector2(-side*.55f,.98f));
                PutLight(3,Spots[3],HarborWorld.Names[area-2]+" Gate",new Vector2(side*1.28f,1.31f));
            }
            if(area<0)
            {
                bool direct=!HarborPlaces.CanLoad(HarborPlaces.WaystoneHall);
                foreach(var exit in FindObjectsOfType<AreaExit>())
                {
                    if(!exit.isActiveAndEnabled || !exit.TryGetComponent(out Collider2D bounds) || !bounds.enabled) continue;
                    string dest=exit.Destination;
                    if(string.IsNullOrEmpty(dest) || !HarborPlaces.CanLoad(dest)) continue;
                    bool oldWaystone=direct && ((field==HarborGame.Home && dest==HarborPeople.Ruins) ||
                                          (field==HarborPeople.Ruins && dest==HarborGame.Home));
                    if(field!=HarborPlaces.WaystoneHall && dest!=HarborPlaces.WaystoneHall && !oldWaystone) continue;
                    if(TryLanding(bounds,out Vector2 at))
                        PutLight(PortalBase+waylights.Count,at,HarborPlaces.Name(dest)+" Portal",Vector2.up*.97f,-1,exit);
                }
            }
            UpdateLights();
        }

        // Leave space for the player's capsule between the lamp and the loading trigger.
        bool TryLanding(Collider2D gate,out Vector2 point)
        {
            var b=gate.bounds;
            // The original exit is hidden by a canopy. At night the clearing
            // between the pond and the crates stays visible from the road.
            if (field==HarborGame.Home && Vector2.Distance(b.center,new Vector2(-9.39f,-10.29f))<.5f)
            {
                point=ForestPortal;
                return true;
            }
            point=b.center;
            for (int ring=0;ring<3;ring++)
            for (int i=0;i<12;i++)
            {
                float angle=30*i*Mathf.Deg2Rad;
                Vector2 axis=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                Vector2 p=(Vector2)b.center+axis*(1.08f+ring*.62f+Mathf.Max(b.extents.x,b.extents.y));
                bool free=true;
                foreach(var c in Physics2D.OverlapBoxAll(p+Vector2.down*.11f,new Vector2(.95f,.79f),0))
                {
                    if(c==gate || c.GetComponent<AreaExit>() || c.GetComponent<ToRandomScene>()) { free=false; break; }
                    if(c.isTrigger || c.transform.root==player.root || c.GetComponentInParent<EnemyHealth>() ||
                        c.GetComponentInParent<HarborCompanionBody>() ||
                        c.name.Contains("Confiner") || c.GetComponentInParent<Camera>()) continue;
                    free=false;break;
                }
                if(!free) continue;
                point=p;
                return true;
            }
            return false;
        }

        internal Waylight NearestLight(bool inReach)
        {
            if(!player || Inside || !HarborGame.Instance || HarborGame.Instance.Progress.NeedsChart) return null;
            Waylight best=null;
            float range=float.PositiveInfinity;
            foreach(var light in waylights)
            {
                if(light.action>=PortalBase && (!light.portal || !light.portal.isActiveAndEnabled))continue;
                float d=((Vector2)player.position-light.point).sqrMagnitude;
                if(d<range && (!inReach || d<light.radius*light.radius)) { range=d; best=light; }
            }
            return best;
        }

        internal Waylight LightFor(int action)
        {
            var near=NearestLight(true);
            return near!=null && near.action==action ? near : null;
        }

        void UpdateLights()
        {
            var near=NearestLight(true);
            for(int i=0;i<waylights.Count;i++)
            {
                var l=waylights[i];
                bool active=l==near;
                bool overlap=area<0 && ((Vector2)l.lamp.transform.position-(Vector2)player.position).sqrMagnitude<.87f;
                if (area<0) l.lamp.sortingOrder=overlap ? -1 : 1;
                float phase=Mathf.Sin(Time.time*2.7f+i);
                l.lamp.color=l.Lit ? Color.white : new Color(.5f,.48f,.55f);
                l.lamp.transform.localRotation=Quaternion.Euler(0,0,4*phase);
                l.halo.color=new Color(.48f,1,.85f,l.Lit ? (active?.69f:.32f)+phase*.07f : 0);
                l.ring.enabled=active;
                if(active) l.ring.color=new Color(.51f,1,.82f,.63f+phase*.13f);
            }
        }
    }
}
