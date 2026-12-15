using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cinderport
{
    // Keep the port (or the world outside camp) alive for NPCs, camera, saves and music.
    public sealed class ExplorationStage : MonoBehaviour
    {
        public const int FrontierStart=10, Camp=15, EventStart=16, ShoreStart=22, Count=25;
        public static string Title(int id) => id<FrontierStart ? HarborWorld.RoomNames[id] :
            id<Camp ? Frontier.Names[id-FrontierStart] : id==Camp ? "Trail Camp" :
            id<ShoreStart ? HarborWorld.EventNames[id-EventStart] : HarborUI.SeaNames[id-ShoreStart];

        public int id;
        public Transform arrival, exit;
        public Transform[] sites, approaches;
        public SpriteRenderer terrain;
        public SpriteRenderer[] markers, halos, lamps;
        public RectTransform scenery;
        public Sprite surface;
        public Rect walkArea;
        public Vector2 Point(int index) => sites[index].localPosition;
        public Vector2[] Positions() => Array.ConvertAll(sites,t=>(Vector2)t.localPosition);
        public bool HasLayout()
        {
            if(!arrival || transform.parent || !gameObject.scene.IsValid()) return false;
            if(id<FrontierStart)
            {
                if(!exit || !terrain || markers==null || markers.Length!=HarborProgress.CacheCount) return false;
                if(id==4 || id==6) return true;
                return sites!=null && sites.Length==(id==1?2:1) && Array.TrueForAll(sites,t=>t);
            }
            if(sites==null || !Array.TrueForAll(sites,t=>t)) return false;
            if(id<Camp)
            {
                var data=Frontier.Sites[id-FrontierStart];
                if(!exit || !terrain || sites.Length!=data.Length || markers==null || halos==null ||
                   approaches==null || approaches.Length!=data.Length || markers.Length!=data.Length ||
                   halos.Length!=data.Length) return false;
                for(int i=0;i<data.Length;i++)
                {
                    var kind=data[i].kind;
                    if(kind==Frontier.Kind.Elite || kind==Frontier.Kind.Patrol) continue;
                    if(!markers[i] || !halos[i]) return false;
                    if((i==0 || kind==Frontier.Kind.Route || kind==Frontier.Kind.Gate ||
                        kind==Frontier.Kind.Secret) && !approaches[i]) return false;
                }
                return true;
            }
            if(!surface || !scenery || scenery.childCount==0) return false;
            if(id==18 || id==19)
                if(!exit || approaches==null || approaches.Length!=3 || !Array.TrueForAll(approaches,t=>t)) return false;
            return sites.Length==SiteCounts[id-Camp] && (id==23 || walkArea.Contains(arrival.localPosition));
        }
        static readonly int[] SiteCounts={7,3,4,3,5,9,7,5,1,3};
        void Awake() => gameObject.SetActive(false);
    }

    public sealed partial class HarborWorld
    {
        ExplorationStage interior, activity, shore;
        internal bool ChangingStage {get;private set;}
        internal ExplorationStage Activity => activity;
        internal ExplorationStage Shore => shore;

        void ReleaseStage(ref ExplorationStage stage)
        {
            if(!stage) return;
            var scene=stage.gameObject.scene;
            stage.gameObject.SetActive(false);
            stage=null;
            if(SceneManager.GetActiveScene()==scene)
                SceneManager.SetActiveScene(activity ? activity.gameObject.scene : interior ? interior.gameObject.scene : gameObject.scene);
            SceneManager.UnloadSceneAsync(scene);
        }
        internal void LeaveShoreScene() => ReleaseStage(ref shore);
        internal void EndActivity()
        {
            LeaveShoreScene();
            ReleaseStage(ref activity);
        }

        internal void OpenStage(int id,Action<ExplorationStage> ready)
        {
            if(!ChangingStage) StartCoroutine(LoadStage(id,ready));
        }
        IEnumerator LoadStage(int id,Action<ExplorationStage> ready)
        {
            string title=ExplorationStage.Title(id);
            var game=HarborGame.Instance;
            bool landing=id>=ExplorationStage.ShoreStart;
            ChangingStage=true;
            if(!landing) { game.Interface.Loading(title); Time.timeScale=0; }
            AsyncOperation op=null;
            try
            {
                if(Application.CanStreamedLevelBeLoaded(title))
                    op=SceneManager.LoadSceneAsync(title,LoadSceneMode.Additive);
            }
            catch(Exception e) { Debug.LogException(e); }
            if(op!=null) yield return op;
            ChangingStage=false;
            var scene=SceneManager.GetSceneByName(title);
            ExplorationStage map=null;
            if(scene.isLoaded)
                foreach(var obj in scene.GetRootGameObjects())
                    if(obj.TryGetComponent(out ExplorationStage candidate) && candidate.id==id) map=candidate;
            if(!map || !map.HasLayout())
            {
                if(scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
                if(!landing) game.Interface.Play();
                game.Notify("Map unavailable: "+title);
                yield break;
            }
            if(landing) shore=map;
            else if(id>=ExplorationStage.Camp) activity=map;
            else
            {
                LeaveEncounter();
                interior=map;
            }
            SceneManager.SetActiveScene(scene);
            try { ready(map); }
            catch(Exception e)
            {
                Debug.LogException(e);
                if(id<ExplorationStage.Camp)
                {
                    LeaveEncounter();
                    RoomIndex=-1;
                    game.Position(Spawn);
                    SetCamera(player.position);
                }
                game.Interface.Play();
                game.Notify("Could not enter "+title+".");
            }
            game.SuppressInput();
        }
#if UNITY_EDITOR
        internal void TestExplore(int id)
        {
            var ui=HarborGame.Instance.Interface;
            if(id<ExplorationStage.FrontierStart) EnterRoom(id);
            else if(id<ExplorationStage.Camp) EnterFrontier(id-ExplorationStage.FrontierStart);
            else if(id==ExplorationStage.Camp) ui.OpenClearing();
            else if(id<ExplorationStage.ShoreStart) ui.EnterHarborEvent(id-ExplorationStage.EventStart,ui.Play);
            else ui.TestShore(id-ExplorationStage.ShoreStart);
        }
#endif
    }
}
