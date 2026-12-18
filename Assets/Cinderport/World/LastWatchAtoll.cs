using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        public const string AtollName="Last Watch Atoll";
        internal const string WatchBoss="Bellmaw";
        const int West=0, East=1, PilotSite=2, North=3, Boarding=4, Mast=5, Flag=6;
        static readonly string[] FlagNames={"Crimson","Azure","Amber"};

        internal void EnterAtoll(bool retry=false)
        {
            var g=HarborGame.Instance;
            var p=g.Progress;
            if(!p.WatchRoute || retry && !p.CanFaceWatch || Inside) return;
            OpenStage(ExplorationStage.Atoll,map=>{
                RoomIndex=CoastRoom;
                map.transform.position=RoomCentre(CoastRoom);
                map.arrival.gameObject.SetActive(false);
                map.gameObject.SetActive(true);
                HarborCurrent.Over(map.terrain,HarborCurrent.Surface.Atoll);
                bool first=p.LandAtoll();
                for(int i=0;i<map.approaches.Length;i++)
                {
                    var post=map.approaches[i];
                    post.gameObject.SetActive(false);
                    shoreWatch[i]=null;
                    if(p.WinchFree(West)) continue;
                    var foe=new GameObject(CoastFoes[i]).AddComponent<WayfarerEnemy>();
                    foe.transform.SetParent(map.transform,false);
                    shoreWatch[i]=foe;
                    foe.BeginShorePatrol(i,post.position,player);
                }
                RefreshAtoll();
                Nearby=-1;
                if(retry)
                {
                    StartWatchFight();
                    return;
                }
                g.StepInside(map.arrival.position,Vector2.up);
                SetCamera(player.position);
                g.Save();
                if(first) g.Interface.AtollArrival();
                else { g.Interface.Play(); g.Notify(p.AtollGoal); }
            });
        }

        void RefreshAtoll()
        {
            var p=HarborGame.Instance.Progress;
            for(int i=0;i<interior.sites.Length;i++)
            {
                var mark=interior.markers[i];
                bool visible=i>=Flag ? p.pilotMet && !p.FlagFound(i-Flag) :
                    i==PilotSite ? !p.bellmawFreed : i!=North || !p.bellmawFreed;
                mark.gameObject.SetActive(visible);
                interior.halos[i].enabled=visible && (i<2 ? p.pilotMet && !p.WinchFree(i) :
                    i==North ? p.PoolOpen : i==Boarding ? p.bellmawFreed :
                    i==PilotSite ? !p.pilotMet : i!=Mast || p.FlagsFound==3 && !p.pennantRaised);
                if(i<2)
                {
                    mark.color=p.WinchFree(i) ? new Color(.56f,.77f,.85f) : Color.white;
                    interior.lamps[i].enabled=!p.WinchFree(i);
                }
            }
            interior.lamps[2].gameObject.SetActive(!p.bellmawFreed);
            for(int i=0;i<3;i++) interior.lamps[3+i].enabled=p.pennantRaised;
        }

        void CheckAtoll(ref float best,ref int nearest)
        {
            if(RoomBoss) return;
            var p=HarborGame.Instance.Progress;
            for(int i=0;i<interior.sites.Length;i++)
            {
                var art=interior.markers[i];
                if(!art.gameObject.activeSelf || p.WinchFree(i) || i==Mast && (!p.pilotMet || p.pennantRaised)) continue;
                // Large winch towers can be worked from either flank.
                var shape=art.GetComponentInChildren<PolygonCollider2D>();
                Vector2 at=shape ? shape.ClosestPoint(player.position) : CoastTarget(i);
                float d=Vector2.Distance(player.position,at)+(shape ? .59f : 0);
                if(d<best) { best=d; nearest=CoastAction+i; }
            }
        }

        internal string AtollLabel(int i)
        {
            var p=HarborGame.Instance.Progress;
            if(i>=Flag) return "Take the "+FlagNames[i-Flag].ToLowerInvariant()+" flag";
            if(i==Boarding) return "Board your boat";
            if(i==PilotSite) return "Speak to Nia";
            if(i==Mast) return p.FlagsFound==3 ? "Hoist the flags" : "The Three Colours    /    "+p.FlagsFound+" of 3";
            if(!p.pilotMet) return "Inspect the chain";
            if(i==West) return "Release the west brake";
            if(i==East) return "Answer the east bell";
            return !p.PoolOpen ? "Inspect the north quay" : p.watchAwake ? "Challenge "+WatchBoss : "Ring Pip's bell";
        }

        void UseAtoll(int i)
        {
            var g=HarborGame.Instance;
            var p=g.Progress;
            if(i==PilotSite && p.FindPilot())
            {
                RefreshAtoll();
                g.Save();
                g.Interface.AtollPilot();
            }
            else if(!p.pilotMet || i==PilotSite) g.Notify(p.AtollGoal);
            else if(i==West)
            {
                for(int j=0;j<interior.approaches.Length;j++)
                    if(shoreWatch[j]) { g.Notify("Defeat the guards around the west winch first."); return; }
                ReleaseWinch(West);
            }
            else if(i==East && !p.WinchFree(East)) g.Interface.AnswerEastBell();
            else if(i==North && p.PoolOpen)
            {
                Nearby=-1;
                if(p.RingWatch())
                {
                    g.Save();
                    g.Interface.AnswerWatch(StartWatchFight);
                }
                else StartWatchFight();
            }
            else if(i>=Flag && p.CollectFlag(i-Flag))
            {
                RefreshAtoll();
                g.Save();
                g.Interface.PlayChime();
                g.Notify(p.FlagsFound<3 ? "The Three Colours    /    "+p.FlagsFound+" of 3 flags" :
                    "Hoist the flags by the south jetty.");
            }
            else if(i==Mast)
            {
                int dust=p.skillDust;
                if(!p.RaisePennant()) { g.Notify("Look for the blue markers on your chart."); return; }
                RefreshAtoll();
                g.Save();
                g.Interface.RaiseFlags("The Three Colours    /    +"+(p.skillDust-dust)+" skill dust");
            }
            else g.Notify(p.AtollGoal);
        }

        internal void ReleaseWinch(int i)
        {
            var g=HarborGame.Instance;
            if(!AtAtoll || !g.Progress.FreeWinch(i)) return;
            RefreshAtoll();
            g.Save();
            g.Interface.PlayChime();
            BossArt.Burst(interior.transform,CoastTarget(i)+Vector2.up,new Color(.35f,.9f,1),Color.yellow,14,1,3,.05f,.12f,.5f);
            if(g.Progress.PoolOpen) g.Interface.WinchesOpen();
            else g.Notify(g.Progress.AtollGoal);
        }

        void StartWatchFight()
        {
            var g=HarborGame.Instance;
            if(!AtAtoll || RoomBoss || !g.Progress.CanFaceWatch) return;
            var bounds=interior.walkArea;
            bounds.position+=RoomCentre(CoastRoom);
            interior.markers[North].gameObject.SetActive(false);
            Nearby=-1;
            interior.halos[North].enabled=false;
            sentinel=new GameObject(WatchBoss).AddComponent<WayfarerEnemy>();
            sentinel.transform.SetParent(interior.transform,false);
            sentinel.BeginBellmaw(bounds,player,WatchVictory);
            // Slot selection sweeps out from the hero. Close the bridge first
            // so no follower is placed on the far side of the surge.
            Physics2D.SyncTransforms();
            g.Position(CoastTarget(North));
            SetCamera(player.position);
            g.LendWatchBow(sentinel);
            g.Interface.ShowEntrance(HarborAftermath.Bellmaw,HarborArt.Full("Bellmaw"),g.Interface.Play);
        }

        public static float WatchViewSize(Vector2 centre,Bounds reef,float aspect,float pullback)
        {
            float normal=Mathf.Max(8.25f,11f/aspect);
            if(pullback<=0) return normal;
            // Keep a margin for camera shake on all four sides of the atoll.
            float across=reef.extents.x-Mathf.Abs(centre.x-reef.center.x);
            float along=reef.extents.y-Mathf.Abs(centre.y-reef.center.y);
            float room=Mathf.Min(along,across/aspect)-.2f;
            return Mathf.Lerp(normal,Mathf.Clamp(room,normal,normal+1.15f),pullback);
        }

        // Both cutaways pause gameplay. Rebuild the normal framing before
        // interpolating, so skipping or retrying never leaves a zoom behind.
        internal void WatchCloseup(float amount,float impact)
        {
            if(!view || !AtAtoll || !sentinel || !sentinel.IsBellmaw) return;
            // The entrance and release freeze gameplay. Advance only this
            // patch of sea with the camera, keeping the offset when play resumes.
            var water=HarborCurrent.For(HarborCurrent.Surface.Atoll);
            if(water && Time.timeScale==0)
                water.SetFloat("_ActivityTime",water.GetFloat("_ActivityTime")+Mathf.Min(Time.unscaledDeltaTime,.08f));
            SetCamera(player.position);
            Vector3 focus=sentinel.transform.position+new Vector3(0,.06f,-10);
            if(HarborSettings.Shake) focus.y+=impact;
            view.orthographicSize=Mathf.Lerp(view.orthographicSize,Mathf.Max(3.85f,5.2f/view.aspect),amount);
            view.transform.position=Vector3.Lerp(view.transform.position,focus,amount);
        }

        void WatchVictory(int unused)
        {
            var g=HarborGame.Instance;
            if(!AtAtoll || !g.Progress.FreeBellmaw()) return;
            g.Interface.RememberVictory(HarborAftermath.Bellmaw);
            HarborGame.AwardExperience(180);
            g.Progress.AddDust(6);
            RefreshAtoll();
            g.Save();
            g.Interface.WatchDive(sentinel,()=>{
                g.Interface.Play();
                g.Notify("Take the boat south. Return to Cinderport.");
            });
        }
    }
}
