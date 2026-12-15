using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        internal static readonly string[] SecretArt={"PrismMine","Driftglass","Moonvault","BronzeWorks","Glassworks"};
        internal static readonly string[] Guardians={"The Copper Heart","Moon-Eater","Shardling","Saltwing"};
        internal static readonly Vector2[] Thresholds={
            new Vector2(-29,23), new Vector2(4.6f,-26), new Vector2(4,22),
            PortPlan.Homes[11].foot+Vector2.down*1.15f, PortPlan.Homes[14].foot+Vector2.down*1.15f
        };
        static readonly Vector2[] Vaults={
            RoomCentre(0)+new Vector2(5.9f,-2), RoomCentre(1)+new Vector2(-6,1),
            RoomCentre(2)+new Vector2(6,1), RoomCentre(3)+new Vector2(-6,-2),
            RoomCentre(5)+new Vector2(-6,-2), RoomCentre(5)+new Vector2(6,1),
            RoomCentre(6)+new Vector2(-6,1), RoomCentre(6)+new Vector2(6,-2),
            RoomCentre(7)+new Vector2(-6,-2), RoomCentre(7)+new Vector2(6,1)
        };
        const int Threshold=600, Cache=610, Encounter=620, Counter=630, Evidence=640, Letter=641;
        static Vector2 Shrine(int i) => RoomCentre(i==0 ? 5 : 7)+Vector2.up;
        static Vector2 Dealer(int i) => RoomCentre(i+8)+Vector2.up;
        static Vector2 LastLetter => RoomCentre(7)+new Vector2(0,-2);
        readonly SpriteRenderer[] caches=new SpriteRenderer[HarborProgress.CacheCount];
        readonly SpriteRenderer[] guardianSeals=new SpriteRenderer[2];
        SpriteRenderer evidence, miner, finalPage;
        HarborTales.Beat shownBeat;
        WayfarerEnemy sentinel;
        internal WayfarerEnemy RoomBoss => FightingGuardian && sentinel.ChapterBoss ? sentinel : null;
        internal bool FightingGuardian => sentinel && sentinel.isActiveAndEnabled;
        internal static bool IsExpedition(int id) => id>=Threshold && id<=Letter;

        void BuildExpeditions()
        {
            for(int i=0;i<Thresholds.Length;i++)
            {
                var at=Thresholds[i];
                HarborArt.Place(transform,RoomNames[i+5],i==0 ? HarborArt.Supply(2) :
                    i==1 ? WharfDetails.Launch : i==2 ? HarborArt.Trail(10) : HarborArt.Market(9),at,1.28f,-6);
                if(i==1) TownBlock(at.x,at.y+.52f,.85f,.59f);
                Glow(at,1.65f,new Color(.4f,.9f,1,.5f));
            }
            // Salvage left by the mail boat. Keep a clear path from the landing
            // to both caches, the compass in the west and the torn sail in the east.
            Vector2 island=RoomCentre(6);
            void Flotsam(string label,Sprite sprite,float x,float y,float height,float width)
            {
                Vector2 at=island+new Vector2(x,y);
                HarborArt.Place(transform,label,sprite,at,height,-7);
                Block(at.x,at.y+.23f,width,.46f);
            }
            Flotsam("Beached skiff",HarborArt.Prop(2),-1.7f,1.35f,2.1f,1.45f);
            Flotsam("Mail sacks",HarborArt.Market(5),.1f,1.17f,1.27f,1.1f);
            Flotsam("Salvage",HarborArt.Prop(7),5.9f,.8f,1.6f,1.22f);
            Flotsam("Signal lamp",HarborArt.Prop(6),-5.5f,-2.75f,1.85f,.42f);
            Glow(island+new Vector2(-5.5f,-1.34f),2.1f,new Color(1,.65f,.3f,.5f));
            for(int i=0;i<Vaults.Length;i++)
            {
                var at=Vaults[i];
                caches[i]=HarborArt.Place(transform,"Smuggler cache",HarborArt.Trail(8),at,.94f,-5);
                Block(at.x,at.y+.31f,.9f,.58f);
                SetCache(i);
            }
            for(int i=0;i<2;i++)
            {
                guardianSeals[i]=i==0
                    ? HarborArt.Place(transform,Guardians[i],HarborArt.Full("CopperHeart"),Shrine(i),WayfarerEnemy.CopperSize,-6)
                    : HarborArt.Place(transform,Guardians[i],HarborArt.Trail(2),Shrine(i),1.46f,-6);
                guardianSeals[i].enabled=!HarborGame.Instance.Progress.Fallen(i);
                var shop=Dealer(i);
                HarborArt.Place(transform,i==0?"Bronzesmith":"Glassmaker",HarborArt.Resident(10+i),shop,1,-6);
                HarborArt.Place(transform,"Display counter",HarborArt.Market(5),shop+Vector2.down*.82f,1.14f,-4);
                Block(shop.x,shop.y-.36f,1.38f,.96f);
            }
            evidence=HarborArt.Place(transform,"Tale",HarborArt.Trail(10),Vector2.zero,1,-5);
            miner=HarborArt.Place(transform,"Finn",HarborArt.Resident(20),Vector2.zero,1,-5);
            finalPage=HarborArt.Place(transform,"Northern letter",HarborArt.Trail(10),LastLetter,.95f,-5);
            evidence.enabled=miner.enabled=finalPage.enabled=false;
        }

        void SetCache(int i)
        {
            bool open=(HarborGame.Instance.Progress.hiddenCaches & (1<<i))!=0;
            caches[i].sprite=HarborArt.Trail(open?9:8);
            caches[i].transform.localScale=Vector3.one*(open?1.12f:.94f);
        }

        void UpdateExpeditions(ref float best,ref int nearest)
        {
            var p=HarborGame.Instance.Progress;
            var beat=HarborTales.Current(p);
            Vector2 here=player.position;
            float distance=best;
            int choice=nearest;
            void Check(int id,Vector2 at)
            {
                float d=Vector2.Distance(here,at);
                if(d<distance) { distance=d; choice=id; }
            }
            if(!Inside)
                for(int i=0;i<Thresholds.Length;i++) Check(Threshold+i,Thresholds[i]);
            else if(!FightingGuardian)
            {
                for(int i=0;i<Vaults.Length;i++)
                    if((p.hiddenCaches & 1<<i)==0) Check(Cache+i,Vaults[i]+Vector2.up*.3f);
                for(int i=0;i<2;i++)
                {
                    if(!p.Fallen(i)) Check(Encounter+i,Shrine(i));
                    Check(Counter+i,Dealer(i)+Vector2.down*.65f);
                }
            }
            if(beat!=shownBeat)
            {
                shownBeat=beat;
                if(beat!=null)
                {
                    evidence.sprite=beat.person>=0 ? HarborArt.Resident(beat.person) : HarborArt.Trail(10);
                    evidence.transform.position=beat.point;
                    evidence.name=beat.label;
                }
            }
            evidence.enabled=beat!=null && !FightingGuardian;
            if(evidence.enabled) Check(Evidence,beat.point);
            finalPage.enabled=p.CanReadNorth && !FightingGuardian;
            if(finalPage.enabled) Check(Letter,LastLetter);
            bool escort=p.trackedTale==2 && p.TaleStep(1)>0;
            if(escort)
            {
                Vector2 from=miner.transform.position;
                float gap=Vector2.Distance(from,here);
                if(!miner.enabled || gap>6) miner.transform.position=here+Vector2.left*1.15f;
                else if(gap>1.25f) miner.transform.position=Vector2.MoveTowards(from,here,Mathf.Min(gap-1.25f,Time.deltaTime*4.5f));
                miner.flipX=from.x>here.x;
            }
            miner.enabled=escort;
            best=distance;
            nearest=choice;
        }

        internal Vector2 TaleDestination(HarborTales.Beat beat) => beat.room<0 ? beat.point : DoorPoint(beat.room);

        bool TaleTarget(HarborTales.Beat beat,out Vector2 at,out string label)
        {
            if(beat.room==RoomIndex) { at=beat.point; label=beat.label; }
            else if(RoomIndex==1 && beat.room==ArchiveRoom) { at=HiddenShelf; label="Loose page"; }
            else if(Inside) { at=RoomExit; label="Door"; }
            else { at=DoorPoint(beat.room); label=RoomNames[beat.room]; }
            if(!Inside) at=PortPlan.Waypoint(TownPosition,at);
            return true;
        }

        internal string ExpeditionLabel(int id)
        {
            if(id==Letter) return "Read the last page";
            if(id==Evidence)
            {
                if(miner.enabled && Vector2.Distance(miner.transform.position,player.position)>2) return "Wait for Finn to catch up";
                return HarborTales.Current(HarborGame.Instance.Progress)?.label ?? "Investigate";
            }
            if(id>=Counter) return "Browse keepsakes";
            if(id>=Encounter) return "Challenge "+Guardians[id-Encounter];
            if(id>=Cache) return "Open hidden cache";
            return "Visit "+RoomNames[id-Threshold+5];
        }

        internal void ExpeditionAction(int id)
        {
            if(area!=0 || Nearby!=id || FightingGuardian) return;
            var g=HarborGame.Instance;
            var p=g.Progress;
            if(id==Letter && p.CanReadNorth)
            {
                p.northernLetter=true;
                g.Save();
                g.Interface.NorthPage(g.Interface.Play);
            }
            else if(id==Evidence)
            {
                var beat=HarborTales.Current(p);
                if(beat==null || beat!=shownBeat) return;
                if(beat.foe>=0 && !p.Fallen(beat.foe)) Challenge(beat.foe);
                else if(miner.enabled && Vector2.Distance(miner.transform.position,player.position)>2)
                    g.Interface.Notify("Wait for Finn to catch up.");
                else g.Interface.ReadEvidence(beat);
            }
            else if(id>=Counter && id<Counter+2) g.Interface.KeepsakeShop(id-Counter);
            else if(id>=Encounter && id<Encounter+2) Challenge(id-Encounter);
            else if(id>=Cache && id<Cache+Vaults.Length && p.OpenCache(id-Cache))
            {
                SetCache(id-Cache);
                EconomyManager.Instance.AddGold(12);
                p.AddDust(2);
                g.Bag.AddMaterial(HarborArmory.Shard,1);
                g.Save();
                g.Interface.Notify("Cache "+p.CacheCountFound+"/10   +12 gold   +2 skill dust   +1 cinder shard");
            }
            else if(id>=Threshold && id<Threshold+Thresholds.Length)
            {
                int room=5+id-Threshold;
                if(room==7 && !p.FullMoon) { g.Interface.WaitForMoon(); return; }
                RoomIndex=room;
                g.Position(RoomExit+Vector2.up*1.3f);
                Nearby=-1;
                SetCamera(player.position);
                g.Save();
                g.Interface.Arrived();
                g.SuppressInput();
            }
        }

        void Challenge(int foe)
        {
            var g=HarborGame.Instance;
            if(g.Progress.Fallen(foe)) return;
            var obj=new GameObject(Guardians[foe]);
            obj.transform.SetParent(transform,false);
            sentinel=obj.AddComponent<WayfarerEnemy>();
            if(foe<2) guardianSeals[foe].enabled=false;
            sentinel.BeginGuardian(foe,RoomCentre(RoomIndex),player,DefeatGuardian);
            g.Interface.Notify(Guardians[foe]+"   /   Dodge the rings or retreat south.");
        }

        void DefeatGuardian(int foe)
        {
            var g=HarborGame.Instance;
            if(!g.Progress.Fell(foe)) return;
            if(foe<2) g.Interface.RememberVictory(HarborAftermath.SecretOffset+foe);
            HarborGame.AwardExperience(foe<2?100:35);
            g.CollectForgeLoot(foe%2==0?HarborArmory.Spark:HarborArmory.Spirit,foe<2);
            g.Save();
            if(foe<2) g.Interface.ShowAftermath(HarborAftermath.SecretOffset+foe,()=>{
                g.Interface.Play();
                g.Interface.Notify(HarborUI.Keepsakes[foe]+" earned   /   Stories > Gear");
            });
            else g.Interface.Notify(Guardians[foe]+" defeated. Inspect the clue.");
        }

        void LeaveEncounter()
        {
            ClearFrontier();
            ClearDepth();
            if(!sentinel) return;
            sentinel.gameObject.SetActive(false);
            Destroy(sentinel.gameObject);
            sentinel=null;
            for(int i=0;i<2;i++) guardianSeals[i].enabled=!HarborGame.Instance.Progress.Fallen(i);
        }
    }
}
