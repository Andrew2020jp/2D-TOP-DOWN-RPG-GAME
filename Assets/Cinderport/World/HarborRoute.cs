using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        public const int Treasure = 7, Practice = 8;
        public int RouteMask => area >= 3 ? HarborGame.Instance.Progress.SignalMask(area-3) : 0;
        readonly SpriteRenderer[] seals = new SpriteRenderer[2];
        readonly SpriteRenderer[] halos = new SpriteRenderer[2];
        readonly SpriteRenderer[] litRings = new SpriteRenderer[2];
        SpriteRenderer exitArch, treasure, dummy;
        internal Transform PracticePost => dummy ? dummy.transform : null;
        AudioSource bell;
        int chestIndex = -1;
        Color tint;

        void BuildRoute()
        {
            bool west = area == 3;
            int s = west ? -1 : 1;
            Spawn = Mark("Arrival",-12.44f*s,0);
            Spots[0] = Mark("Return",-15*s,0);
            Spots[1] = Mark("First Seal",-6*s,3.4f);
            Spots[2] = Mark("Second Seal",6*s,-3.4f);
            Spots[3] = Mark("Sanctum",15*s,0);
            tint = west ? new Color(1,.48f,.14f) : new Color(.15f,.94f,1);
            var road = HarborArt.Full(west ? "Causeway" : "Reach");
            var floor = HarborArt.Place(transform,"Causeway",road,Vector2.zero,1,-50);
            floor.transform.localScale = new Vector3(47f/road.bounds.size.x,26.7f,1);
            Block(-17.5f,0,1,16); Block(17.5f,0,1,16);
            Block(0,-7,36,1); Block(0,7,36,1);
            var sign = HarborArt.Place(transform,"Return sign",HarborArt.Trail(10),Spots[0] - Vector2.up*.44f,1.34f,-11);
            sign.flipX = west;
            exitArch = Prop(area-3,Spots[3] - Vector2.up*.48f,3.04f);
            Shadow(Spots[3],2.87f,.77f);
            Block(15*s,1.64f,2.22f,1.15f);
            bell = gameObject.AddComponent<AudioSource>();
            bell.playOnAwake=false;
            for (int i=0;i<2;i++)
            {
                Vector2 p=Spots[i+1];
                Shadow(p,1.43f,.44f);
                seals[i]=HarborArt.Place(transform,"Seal "+(i+1),HarborArt.Trail(area+1),p,1.53f,-12);
                halos[i]=Glow(p+Vector2.up*.9f,3.68f,tint);
                litRings[i]=HarborArt.Place(transform,"Lit seal",BossArt.Ring,p,1.92f,-16);
                litRings[i].color=Color.Lerp(tint,Color.white,.55f);
                Block(p.x,p.y+.69f,.84f,.69f);
                for(int k=0;k<12;k++)
                {
                    Vector2 v = new Vector2(Mathf.Cos(k*Mathf.PI/6),Mathf.Sin(k*Mathf.PI/6));
                    var gem=HarborArt.Place(transform,"Inlay",BossArt.Square,p+v*1.35f,.116f,-31);
                    gem.color=Color.Lerp(tint,Color.white,.35f);
                    gem.transform.localRotation=Quaternion.Euler(0,0,45f);
                }
                int id = (area-3)*2+i;
                var progress = HarborGame.Instance.Progress;
                if ((RouteMask & (1<<i))==0 && !progress.HeraldCleared(id) && progress.CanEnter(area-3))
                {
                    var spirit = new GameObject("Keeper of seal "+(i+1));
                    spirit.transform.SetParent(transform,false);
                    spirit.AddComponent<WayfarerEnemy>().Begin(id,p,player);
                }
            }
            for (int i=-1;i<=1;i+=2)
            {
                for (int k=0;k<3;k++)
                {
                    float x = (k==0 ? 15.4f : k==1 ? 9.2f : .8f)*i;
                    float y = (k==0 ? -5.97f : (k==1 ? 4.98f : 2.8f))*i;
                    var p = new Vector2(x,y);
                    Shadow(p,1.98f,.6f);
                    HarborArt.Place(transform,"Pillar",HarborArt.Trail(area+3),p,2.2f,-12);
                    Block(x,y+.36f,1.29f,.91f);
                }
                Prop(7,new Vector2(i*13.2f,-4.84f),1.16f);
                Prop(7,new Vector2(i*13.88f,-4.94f),.82f);
                Block(i*13.43f,-4.54f,1.37f,.82f);
            }
            gameObject.AddComponent<HarborWeather>().Begin(area-2,new Rect(-18,-7,36,14));
            UpdateRoute();
        }

        void UpdateRoute()
        {
            int mask=RouteMask;
            exitArch.color = mask==3 ? Color.white : new Color(.38f,.34f,.49f);
            for (int i=0;i<2;i++)
            {
                bool lit=(mask & (1<<i))!=0;
                bool next=!lit && (i==0 || mask==1);
                float pulse=.5f+.5f*Mathf.Sin(Time.time*3f);
                seals[i].color=lit ? Color.white : next ? new Color(.8f,.77f,.77f) : new Color(.35f,.35f,.45f);
                litRings[i].enabled=lit;
                if(lit) litRings[i].transform.localScale=new Vector3(2.3f+.13f*pulse,.87f+.06f*pulse,1);
                Color c=tint;
                c.a=lit ? .74f : next ? .13f+.25f*pulse : 0;
                halos[i].color=c;
            }
        }

        public void Ignite(int spot)
        {
            bell.PlayOneShot(BossArt.Synth("chime"),.62f);
            BossArt.Burst(transform,Spots[spot]+Vector2.up*.89f,tint,Color.white,12,1,3,.06f,.13f,.64f);
        }

        internal void AddDiscoveries()
        {
            Vector2 at;
            if (area == 0 || field == HarborPeople.Crossing)
            {
                var pt = area == 0 ? new Vector2(-24.4f,-4.72f) : new Vector2(-.5f,-1.45f);
                dummy = HarborArt.Place(transform,"Practice post",HarborArt.Trail(11),pt,1.42f,area==0?-6:2);
                Shadow(pt,1.09f,.36f);
                if (area == 0) return;
            }
            if (area >= 3)
            {
                chestIndex = area-3;
                at = new Vector2(area == 3 ? -2.28f : 2.28f, 5.19f);
            }
            else switch (field)
            {
                case HarborGame.Home: chestIndex=2; at=new Vector2(-9.4f,5.9f); break;
                case HarborPeople.Crossing: chestIndex=3; at=new Vector2(-14.92f,-6.93f); break;
                case HarborPeople.Ruins: chestIndex=4; at=new Vector2(11.22f,5f); break;
                case HarborPeople.Yard: chestIndex=5; at=new Vector2(-7.25f,4.95f); break;
                default: return;
            }
            treasure=HarborArt.Place(transform,"Salvage",HarborArt.Trail(Opened?9:8),at,Opened?1.12f:.94f,area<0?2:-5);
            Shadow(at,1.26f,.35f);
        }
        bool Opened => (HarborGame.Instance.Progress.chests & (1 << chestIndex)) != 0;
        internal void Claim()
        {
            if(!treasure || Opened) return;
            var g=HarborGame.Instance;
            g.Progress.chests |= 1 << chestIndex;
            treasure.sprite=HarborArt.Trail(9);
            treasure.transform.localScale=Vector3.one*1.12f;
            BossArt.Burst(transform,treasure.transform.position+Vector3.up*.7f,Color.yellow,Color.white,10,.7f,2,.035f,.08f,.54f);
            EconomyManager.Instance.AddGold(5);
            int xp=g.Growth.Earn(15);
            g.Save();
            g.Notify("Salvage   /   +5 gold"+(xp>0 ? "   /   +"+xp+" XP":""));
        }
    }
}
