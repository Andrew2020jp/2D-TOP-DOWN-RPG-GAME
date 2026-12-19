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
        static Vector2 LastLetter => RoomCentre(7)+new Vector2(0,-2);
        readonly SpriteRenderer[] caches=new SpriteRenderer[HarborProgress.CacheCount];
        PolygonCollider2D sleepingGuardian;

        // The very tips of the crown and crescent are narrower than a physics
        // step. Stop a head-on approach at the visible edge. Leave tangential
        // input to the normal solver so the player can walk around either flank.
        internal Vector2 ApproachSeal(Collider2D hero,Vector2 step)
        {
            if(!sleepingGuardian || !sleepingGuardian.isActiveAndEnabled || !hero || step==Vector2.zero)
                return step;
            Bounds bounds=sleepingGuardian.bounds;
            Vector2 centre=hero.bounds.center;
            if(bounds.SqrDistance(centre)>1 || Vector2.Dot(step.normalized,((Vector2)bounds.center-centre).normalized)<.83f)
                return step;
            var gap=hero.Distance(sleepingGuardian);
            return gap.isValid ? Vector2.ClampMagnitude(step,Mathf.Max(0,gap.distance-.01f)) : step;
        }
        BoxCollider2D evidenceFeet,minerFeet;
        SpriteRenderer evidence, miner, finalPage, moonStair;
        bool moonLit;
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
                var marker=HarborArt.Place(transform,RoomNames[i+5],i==0 ? HarborArt.Supply(2) :
                    i==1 ? WharfDetails.Launch : i==2 ? TrialStage.StairArt(1,0) : HarborArt.Market(9),at,1.28f,-6);
                if(i==2) moonStair=marker;
                else Solidify(marker);
                Glow(at,1.65f,new Color(.4f,.9f,1,.5f));
            }
            evidence=HarborArt.Place(transform,"Tale",HarborArt.Trail(10),Vector2.zero,1,-5);
            miner=HarborArt.Place(transform,"Finn",HarborArt.Resident(20),Vector2.zero,1,-5);
            finalPage=HarborArt.Place(transform,"Northern letter",HarborArt.Trail(10),LastLetter,.95f,-5);
            evidenceFeet=ResidentFeet(evidence);
            minerFeet=ResidentFeet(miner,true);
            evidenceFeet.enabled=minerFeet.enabled=false;
            evidence.enabled=miner.enabled=finalPage.enabled=false;
        }

        void SetCache(int i)
        {
            bool open=(HarborGame.Instance.Progress.hiddenCaches & (1<<i))!=0;
            caches[i].sprite=HarborArt.Trail(open?9:8);
            caches[i].transform.localScale=Vector3.one*(open?1.12f:.94f);
            // An opened cache blocks where its raised lid is drawn.
            SpriteContour.Solid(caches[i]);
        }

        void UpdateExpeditions(ref float best,ref int nearest)
        {
            var p=HarborGame.Instance.Progress;
            if(moonStair && moonLit!=p.FullMoon)
            {
                moonLit=p.FullMoon;
                moonStair.sprite=TrialStage.StairArt(1,moonLit?7:0);
                HarborGame.Instance.Interface.RefreshNearby();
            }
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
                    if(caches[i] && (p.hiddenCaches & 1<<i)==0) Check(Cache+i,(Vector2)caches[i].transform.position+Vector2.up*.3f);
                if(RoomIndex==5 || RoomIndex==7)
                {
                    int foe=RoomIndex==5 ? 0 : 1;
                    if(!p.Fallen(foe))
                    {
                        // A large shell can be wider than the interaction radius. Measure the
                        // exposed edge and give nearby letters and chests priority at their feet.
                        var shell=sleepingGuardian;
                        if(shell)
                        {
                            float edge=Vector2.Distance(here,shell.ClosestPoint(here));
                            if(edge<1.07f && edge+.5f<distance) { distance=edge+.5f; choice=Encounter+foe; }
                        }
                    }
                }
                if(RoomIndex==8 || RoomIndex==9)
                    Check(Counter+RoomIndex-8,(Vector2)interior.sites[0].position+Vector2.down*.65f);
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
            evidenceFeet.enabled=evidence.enabled && beat.person>=0;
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
            minerFeet.enabled=miner.enabled=escort;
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
            if(id==Threshold+2 && !HarborGame.Instance.Progress.FullMoon) return "Moonvault   /   Wait for full moon";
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
                if(room==7 && !p.FullMoon) { g.Interface.WaitForMoon(()=>EnterRoom(room)); return; }
                EnterRoom(room);
            }
        }

        void Challenge(int foe)
        {
            var g=HarborGame.Instance;
            if(g.Progress.Fallen(foe) || FightingGuardian) return;
            if(g.Progress.BeginGuest(foe)) g.RefreshCompanions();
            var obj=new GameObject(Guardians[foe]);
            obj.transform.SetParent(transform,false);
            sentinel=obj.AddComponent<WayfarerEnemy>();
            if(foe<2) interior.sites[0].gameObject.SetActive(false);
            // A story fight shares the mine with the sleeping Copper Heart. Spawn
            // it at its own evidence marker rather than inside the dormant shell.
            var point=foe<2 ? (Vector2)interior.sites[0].position : shownBeat.point;
            sentinel.BeginGuardian(foe,point,player,DefeatGuardian);
            if(foe<2) sentinel.WakeAtSeal();
            Nearby=-1;
            if(foe<2) g.Interface.ShowEntrance(HarborAftermath.SecretOffset+foe,
                HarborArt.Full(foe==0?"CopperHeart":"MoonEater"),g.Interface.Play);
            else g.Interface.Notify(Guardians[foe]+"   /   Dodge the rings.");
        }

        void DefeatGuardian(int foe)
        {
            var g=HarborGame.Instance;
            if(!g.Progress.Fell(foe)) return;
            // A companion can land the final blow inside the party movement loop.
            // Rebuild the follower list only once that loop has finished.
            if(g.Progress.EndGuest()) StartCoroutine(RefreshAfterGuest());
            if(foe<2) g.Interface.RememberVictory(HarborAftermath.SecretOffset+foe);
            HarborGame.AwardExperience(foe<2?100:35);
            g.CollectForgeLoot(foe%2==0?HarborArmory.Spark:HarborArmory.Spirit,foe<2);
            g.Save();
            if(foe<2) g.Interface.VictoryScene(HarborAftermath.SecretOffset+foe,()=>{
                g.Interface.Play();
                g.Interface.Notify(HarborUI.Keepsakes[foe]+" earned   /   Stories > Gear");
            });
            else g.Interface.Notify(Guardians[foe]+" defeated. Inspect the clue.");
        }

        System.Collections.IEnumerator RefreshAfterGuest()
        {
            yield return null;
            var game=HarborGame.Instance;
            if(game && game.World==this) game.RefreshCompanions();
        }

        void EndGuestFight()
        {
            var game=HarborGame.Instance;
            if(game && game.World==this && game.Progress.EndGuest()) game.RefreshCompanions();
        }

        void LeaveEncounter()
        {
            EndGuestFight();
            ReleaseStage(ref hiddenStage);
            ReleaseStage(ref interior);
            System.Array.Clear(caches,0,caches.Length);
            ClearFrontier();
            ClearDepth();
            if(!sentinel) return;
            sentinel.gameObject.SetActive(false);
            Destroy(sentinel.gameObject);
            sentinel=null;
        }
    }
}
