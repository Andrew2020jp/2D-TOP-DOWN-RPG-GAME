using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        const int DepthRoom=12, DepthDoor=800, DepthSite=803;
        internal bool InDepth => Inside && RoomIndex==DepthRoom;
        internal int Floor {get;private set;}
        internal HarborDepths Maze {get;private set;}
        internal static readonly int[] DepthRooms={0,2,3};
        static readonly string[] SiteLabels={"Return to town","Read the inscription","Play the echo","Challenge the sentry","Open the coffer","Take the stairs"};
        static readonly Color[] Lamps={new Color(1,.62f,.24f),new Color(.59f,.56f,1),new Color(.55f,1,.61f)};
        GameObject depthRoot;
        Scene trialScene;
        TrialStage stageLayout;
        bool changingFloor;
#if UNITY_EDITOR
        Sprite depthSurface;
#endif
        readonly SpriteRenderer[] markers=new SpriteRenderer[6];
        internal Vector2 DepthPoint(int site)
        {
            if(stageLayout && site<stageLayout.sites.Length) return stageLayout.sites[site].position;
            if(Maze==null) return RoomCentre(DepthRoom)+(site==0?Vector2.down*4.35f:Vector2.up);
            int index=Maze.sites[site];
            return Cell(index);
        }
        const float Pitch=2.75f;
        Vector2 Cell(int index)=>RoomCentre(DepthRoom)+new Vector2(index%Maze.width-Maze.width/2,index/Maze.width-Maze.height/2)*Pitch;
        internal Vector2 ChartSite(int i)=>(DepthPoint(i)-RoomCentre(DepthRoom))/Pitch;
        internal Vector2 ChartPosition=>((Vector2)player.position-RoomCentre(DepthRoom))/Pitch;

        internal void EnterDepth(int floor,bool arena=false,bool retry=false)
        {
            var game=HarborGame.Instance;
            var p=game.Progress;
            if(area!=0 || !p.DepthOpen(floor) || (arena && (floor%4!=3 || p.Seals(floor)!=7 || p.WonDepth(floor/4)))) return;
            if(changingFloor) return;
            string name=TrialStage.SceneName(floor,arena);
            if(trialScene.isLoaded && trialScene.name==name)
            {
                ActivateFloor(trialScene,floor,arena,retry);
                return;
            }
            if(!Application.CanStreamedLevelBeLoaded(name))
            {
                game.Interface.Play();
                game.Notify("Trial scene unavailable: "+name);
                return;
            }
            StartCoroutine(LoadTrial(name,floor,arena,retry));
        }

        System.Collections.IEnumerator LoadTrial(string name,int floor,bool arena,bool retry)
        {
            changingFloor=true;
            var game=HarborGame.Instance;
            game.Interface.Loading(name);
            Time.timeScale=0;
            var load=SceneManager.LoadSceneAsync(name,LoadSceneMode.Additive);
            if(load!=null) yield return load;
            changingFloor=false;
            ActivateFloor(SceneManager.GetSceneByName(name),floor,arena,retry);
        }

        void ActivateFloor(Scene scene,int floor,bool arena,bool retry)
        {
            var game=HarborGame.Instance;
            TrialStage layout=null;
            if(scene.isLoaded)
                foreach(var root in scene.GetRootGameObjects())
                    if(root.TryGetComponent(out TrialStage candidate) && candidate.floor==floor && candidate.arena==arena)
                        layout=candidate;
            if(!layout)
            {
                if(scene.isLoaded && scene!=trialScene) SceneManager.UnloadSceneAsync(scene);
                game.Interface.Play();
                game.Notify("Unable to open this floor.");
                return;
            }
            if(scene==trialScene) trialScene=default;
            LeaveEncounter();
            trialScene=scene;
            SceneManager.SetActiveScene(scene);
            RoomIndex=DepthRoom; Floor=floor;
            stageLayout=layout;
            depthRoot=layout.gameObject;
            var centre=RoomCentre(DepthRoom);
            layout.transform.position=centre;
            layout.arrival.gameObject.SetActive(false);
            depthRoot.SetActive(true);
            if(arena)
            {
                var sanctum=layout.transform.Find("Sanctum");
                if(SoloId<2 && sanctum) HarborCurrent.IslandRoom(sanctum.GetComponent<SpriteRenderer>(),SoloId==1);
                layout.guardian.enabled=false;
                var enemy=new GameObject(HarborDepths.Bosses[SoloId]);
                enemy.transform.SetParent(depthRoot.transform,false);
                sentinel=enemy.AddComponent<WayfarerEnemy>();
                sentinel.BeginTrial(SoloId,centre,player,TrialWon);
                sentinel.transform.position=layout.guardian.transform.position;
            }
            else
            {
                Maze=new HarborDepths(floor);
                BuildWisps();
                foreach(Transform spot in layout.patrols)
                {
                    if(!spot.gameObject.activeSelf) continue;
                    if(spot.TryGetComponent(out SpriteRenderer icon)) icon.enabled=false;
                    spot.gameObject.AddComponent<WayfarerEnemy>().BeginKeeper(floor,spot.position,player,()=>{},true);
                }
                for(int i=0;i<6;i++)
                    markers[i]=layout.sites[i].GetComponentInChildren<SpriteRenderer>();
                RefreshStairs();
            }
            if (arena || retry) game.Position(layout.arrival.position);
            else game.StepInside(layout.arrival.position,layout.arrival.position - layout.sites[0].position);
            BeginSolo();
            Nearby=-1;SetCamera(player.position);game.SuppressInput();
            if(!retry) game.Save();
            if(arena) game.Interface.TrialEntrance(SoloId,sentinel);
            else game.Interface.Play();
            if(!arena) game.Interface.Notify(HarborDepths.Floors[floor]+"    /    "+HarborSettings.MapHint+"   Chart");
        }
        void ClearDepth(bool unloading=false)
        {
            EndSolo();
            if(depthRoot) depthRoot.SetActive(false);
            depthRoot=null;
            stageLayout=null;
            Maze=null;
            if(!unloading && trialScene.isLoaded && gameObject.scene.isLoaded && Application.isPlaying)
            {
                SceneManager.SetActiveScene(gameObject.scene);
                SceneManager.UnloadSceneAsync(trialScene);
            }
            trialScene=default;
        }

        readonly SpriteRenderer[] wisps=new SpriteRenderer[22];
        void BuildWisps()
        {
            for(int i=0;i<wisps.Length;i++)
            {
                Sprite s=SoloId==0 ? BossArt.Ellipse : SoloId==1 ? BossArt.Square :
                    i%5==0 ? HarborRebirthArt.ButterflyOpen : BossArt.SoftDisc;
                wisps[i]=BossArt.NewSprite(depthRoot.transform,"Drift",s,Color.clear,-9);
            }
        }

        void Drift(Vector2 position)
        {
            float t=Time.time;
            for(int i=0;i<wisps.Length;i++)
            {
                var w=wisps[i];
                float f=Mathf.Repeat(t*.18f+i*.618f,1);
                float pulse=Mathf.Sin(f*Mathf.PI);
                float x=Mathf.Repeat(i*7.13f-position.x+11,22)-11+position.x;
                float y=Mathf.Repeat(i*4.37f-position.y+6,12)-6+position.y;
                var delta=(new Vector2(x,y)-RoomCentre(DepthRoom))/Pitch;
                int cx=Mathf.RoundToInt(delta.x)+Maze.width/2,cy=Mathf.RoundToInt(delta.y)+Maze.height/2;
                bool wall=cx>=0 && cy>=0 && cx<Maze.width && cy<Maze.height && !Maze.path[cy*Maze.width+cx];
                w.enabled=SoloId!=0 || wall;
                if(!w.enabled) continue;
                float size=.08f+.12f*pulse;
                if(SoloId==0)
                {
                    x+=f*.74f;
                    w.transform.localScale=new Vector3(.68f*pulse,.065f,1);
                    w.color=new Color(.45f,.88f,1,pulse*.58f);
                }
                else
                {
                    bool butterfly=SoloId==2 && i%5==0;
                    if(butterfly) w.sprite=Mathf.Sin(t*12+i)>0?HarborRebirthArt.ButterflyOpen:HarborRebirthArt.ButterflyClosed;
                    x+=Mathf.Sin(t+i)*.38f;
                    y+=f*1.22f;
                    w.transform.localScale=Vector3.one*(butterfly?.78f:size);
                    w.transform.localRotation=Quaternion.Euler(0,0,SoloId==1?45:0);
                    w.color=SoloId==1?new Color(.78f,.89f,1,pulse*.69f):new Color(1,.95f,.5f,pulse);
                }
                w.transform.position=new Vector3(x,y,0);
            }
        }

        internal bool DepthChecked(int site)
        {
            var p=HarborGame.Instance.Progress;
            return site==4 ? (p.depthCaches&1<<Floor)!=0 : site>=1 && site<=3 && (p.Seals(Floor)&1<<(site-1))!=0;
        }
        internal string DepthTitle => Rescuing ? (SoloId==0 ? "Protect the crew    /    Wave "+rescueWave+" of 2" :
            "Mending Chime by the patient    /    "+(rescueWave-1)+" of 2") : Maze==null ? HarborDepths.Bosses[Floor/4]+(sentinel ? "    /    Phase "+sentinel.TrialPhase+"    /    "+sentinel.TrialHealth+" HP" : "") :
            HarborDepths.Floors[Floor]+"    /    "+SealCount+" of 3 seals    /    "+HarborSettings.MapHint+"  Map";
        void CheckDepth(ref float best,ref int nearest)
        {
            if(!Inside) return;
            if(!InDepth)
            {
                for(int id=0;id<3;id++)
                    if(DepthRooms[id]==RoomIndex && Vector2.Distance(player.position,interior.sites[0].position)<best) nearest=DepthDoor+id;
                return;
            }
            // A north-facing approach meets the top of the return sign first.
            // Allow interaction there while keeping the arrival (1.8 away) clear.
            nearest=-1;best=1.42f;
            for(int i=0;i<(Maze==null ? 1:6);i++)
            {
                if(Maze!=null) markers[i].color=DepthChecked(i)?Color.gray:Color.white;
                if(DepthChecked(i) || (Rescuing && i!=0) || (FightingGuardian && i!=0)) continue;
                float d=Vector2.Distance(player.position,DepthPoint(i));
                if(d<(i==0?1.68f:Mathf.Min(best,1.42f))){best=d;nearest=DepthSite+i;}
            }
        }
        internal static bool IsDepth(int id)=>id>=DepthDoor && id<DepthSite+6;
        internal int SealCount => (DepthChecked(1)?1:0)+(DepthChecked(2)?1:0)+(DepthChecked(3)?1:0);
        internal bool StairsOpen => HarborGame.Instance.Progress.Seals(Floor)==7;
        internal string StairAction => !StairsOpen ? "Stairs sealed   /   "+SealCount+" of 3" :
            Floor%4!=3 ? "Next floor   /   "+HarborDepths.Floors[Floor+1] :
            HarborGame.Instance.Progress.WonDepth(SoloId) ? "Return to town" : "Enter the sanctum";
        void RefreshStairs()
        {
            markers[5].sprite=TrialStage.StairArt(SoloId,HarborGame.Instance.Progress.Seals(Floor));
        }
        internal string DepthLabel(int id)=>id<DepthSite ? HarborDepths.Names[id-DepthDoor] :
            id==DepthSite+2 ? SoloTask : id==DepthSite+5 ? StairAction : SiteLabels[id-DepthSite];
        internal void DepthAction(int id)
        {
            if(Nearby!=id) return;
            var g=HarborGame.Instance;
            if(id<DepthSite){g.Interface.DepthSelect(id-DepthDoor);return;}
            int site=id-DepthSite;
            if(!InDepth || RoomBoss || DepthChecked(site)) return;
            if(site==0){Outside();g.Interface.Play();return;}
            if(FightingGuardian || Rescuing || Maze==null) return;
            if(site==2 && SoloId!=1) AdvanceRescue();
            else if(site==1 || site==2) g.Interface.DepthTest(Floor,site);
            if(site==3)
            {
                var obj=new GameObject("Seal keeper");obj.transform.SetParent(depthRoot.transform,false);
                sentinel=obj.AddComponent<WayfarerEnemy>();
                sentinel.BeginKeeper(Floor,DepthPoint(3),player,()=>DepthSolved(3));
                g.Interface.Notify("Break the seal keeper's guard.");
            }
            if(site==4 && g.Progress.ClaimDepthCache(Floor))
            {
                g.Progress.AddDust(4);g.Bag.AddMaterial(HarborArmory.Shard,2);g.Save();
                g.Interface.Notify("Coffer   /   +4 skill dust   +2 cinder shards");
            }
            if(site==5)
            {
                if(!StairsOpen)
                {
                    string next=!DepthChecked(1) ? "1   Read the inscription" :
                        !DepthChecked(2) ? "2   "+SoloTask : "3   Challenge the sentry";
                    g.Interface.Notify(next+"    /    "+HarborSettings.MapHint+"   Map");
                    return;
                }
                if(Floor%4!=3) EnterDepth(Floor+1);
                else if(g.Progress.WonDepth(Floor/4)) { Outside();g.Interface.Play(); }
                else EnterDepth(Floor,true);
            }
        }
        internal void DepthSolved(int site)
        {
            var g=HarborGame.Instance;
            if(!InDepth || !g.Progress.ClaimSeal(Floor,site-1)) return;
            RefreshStairs();
            g.Interface.RefreshNearby();
            int xp=g.Progress.SealXp(SoloId);
            g.Progress.SoloXp(SoloId,xp);g.Save();
            g.Interface.Notify((g.Progress.Seals(Floor)==7?"Stairs open!":"Seal lit")+"    /    +"+xp+" XP");
        }
        void TrialWon(int id)
        {
            var g=HarborGame.Instance;
            if(!g.Progress.FinishDepth(id)) return;
            g.Interface.RememberVictory(HarborAftermath.TrialOffset+id);
            if(!g.Progress.Recruited(id)) { g.Progress.trackedFriend=id+1; g.Progress.unreadLetters|=1<<id; }
            g.Progress.SoloXp(id,150);g.Progress.AddDust(12);
            g.CollectForgeLoot(HarborArmory.Spark,true);g.Save();
            g.Interface.VictoryScene(HarborAftermath.TrialOffset+id,()=>{
                Outside();g.Interface.Play();
                g.Interface.Notify(g.Progress.ReadyToJoin(id)
                    ? "Return to "+HarborCompanions.All[id].name+" at "+HarborCompanions.All[id].location+"."
                    : HarborDepths.Gear[id]+" equipped    /    +20 bond    +12 skill dust");
            });
        }
    }
}
