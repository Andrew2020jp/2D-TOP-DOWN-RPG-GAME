using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;

namespace Cinderport
{
    // Follows the persistent player. Sample the ground on steps, never per terrain tile per frame.
    [DefaultExecutionOrder(20)]
    internal sealed class HarborFootfalls : MonoBehaviour
    {
        SpriteRenderer hero, bottle, echo;
        AudioSource rain, sounds;
        Tilemap[] ground;
        Vector2 last;
        int scene=-1;
        float stride, nextBeat, nextBreath, nextSample;
        bool reflection;
        void Awake()
        {
            hero=GetComponent<SpriteRenderer>();
            bottle=BossArt.NewSprite(transform,"Drink",null,Color.white,2);
            echo=BossArt.NewSprite(transform,"Shore reflection",null,new Color(.45f,.8f,.95f,.23f),-3);
            echo.flipY=true;
            rain=echo.gameObject.AddComponent<AudioSource>();
            sounds=bottle.gameObject.AddComponent<AudioSource>();
            rain.playOnAwake=sounds.playOnAwake=false;
            rain.volume=0;
            rain.loop=true;
        }

        bool Wet(Vector2 at,bool town)
        {
            if(town) return PortPlan.Tile(Mathf.FloorToInt(at.x),Mathf.FloorToInt(at.y))==0;
            foreach(var layer in ground)
            {
                if(!layer) continue;
                var tile=layer.GetTile(layer.WorldToCell(at));
                if(tile && (tile.name=="Water" || tile.name.StartsWith("Water Tiles_",System.StringComparison.Ordinal))) return true;
            }
            return false;
        }

        void LateUpdate()
        {
            var g=HarborGame.Instance;
            var hp=PlayerHealth.Instance;
            var guard=HeroDefense.Instance;
            bool active=g && hp && hero && hero.enabled && !hero.forceRenderingOff && !hp.isDead && !g.InMenu && !g.Busy && g.Progress!=null && !HarborWorld.Solo;
            bottle.enabled=active && guard && guard.Drinking;
            echo.enabled=false;
            if(!active)
            {
                rain.Stop();
                sounds.Stop();
                reflection=false;
                nextSample=0;
                return;
            }
            if(bottle.enabled)
            {
                float t=1-guard.DrinkRemaining;
                float lift=Mathf.SmoothStep(0,1,Mathf.Min(t*3,(1-t)*4));
                int side=hero.flipX ? -1 : 1;
                bottle.sprite=HarborArt.Supply(HarborMarket.Items[guard.DrinkKind].icon);
                bottle.sortingOrder=hero.sortingOrder+2;
                bottle.sortingLayerID=hero.sortingLayerID;
                bottle.transform.localScale=Vector3.one*(.28f/bottle.sprite.bounds.size.y);
                bottle.transform.localPosition=new Vector3(side*(.42f-.19f*lift),-.18f+lift*.46f,0);
                bottle.transform.localRotation=Quaternion.Euler(0,0,side*lift*105);
            }
            Vector2 feet=(Vector2)transform.position+Vector2.down*.44f;
            int handle=SceneManager.GetActiveScene().handle;
            if(scene!=handle)
            {
                scene=handle;
                last=feet;
                ground=FindObjectsOfType<Tilemap>();
                nextSample=stride=0;
            }
            bool inside=!g.World || g.World.IsSheltered;
            bool town=g.Area==0 && !inside;
            bool wetDay=g.World && g.Progress.Raining;
            if(wetDay && !rain.isPlaying)
            {
                rain.clip=BossArt.Synth("rain bed");
                rain.Play();
            }
            rain.volume=Mathf.MoveTowards(rain.volume,wetDay ? inside ? .026f : .115f : 0,Time.unscaledDeltaTime*.16f);
            if(!wetDay && rain.volume==0) rain.Stop();
            if(Time.timeScale<=0 || HarborGame.Blocked) { echo.enabled=reflection && !inside;return; }
            if(hp.Life*3<=hp.MaxLife)
            {
                if(Time.time>=nextBeat)
                {
                    sounds.PlayOneShot(BossArt.Synth("pulse"),.12f);
                    nextBeat=Time.time+.72f;
                }
                if(Time.time>=nextBreath)
                {
                    sounds.PlayOneShot(BossArt.Synth("breath"),.075f);
                    nextBreath=Time.time+1.42f;
                }
            }
            if(Time.time>=nextSample)
            {
                reflection=!inside && Wet(feet+Vector2.down*.45f,town) && Wet(feet+Vector2.down*.89f,town);
                nextSample=Time.time+.085f;
            }
            echo.enabled=reflection && !inside;
            if(echo.enabled)
            {
                echo.sprite=hero.sprite;
                echo.flipX=hero.flipX;
                echo.sortingOrder=hero.sortingOrder-2;
                echo.transform.localPosition=new Vector3(.023f*Mathf.Sin(Time.time*5),-.91f,0);
                echo.transform.localScale=new Vector3(1,.75f+.03f*Mathf.Sin(Time.time*4),1);
            }
            float travel=(feet-last).magnitude;
            last=feet;
            if(travel>1 || guard && guard.Rolling) { stride=0;return; }
            stride+=travel;
            if(stride<.92f) return;
            stride-=.92f;
            bool deck=town && PortPlan.Deck(feet.x,feet.y);
            bool stone=inside || town && PortPlan.Road(feet.x,feet.y);
            bool shallow=!inside && !deck && Wet(feet,town);
            sounds.PlayOneShot(BossArt.Synth(shallow?"splash":deck?"planks":stone?"gravel":"leaves"),shallow?.075f:.128f);
            if(shallow || wetDay && !inside && !deck)
                InlandFade.Create(InlandCombat.FxRoot,BossArt.FineRing,feet,Vector3.one*.06f,new Vector3(.79f,.32f,1),
                    new Color(.63f,.88f,1),.57f,.34f,hero.sortingOrder-1);
            if(shallow)
                BossArt.Burst(InlandCombat.FxRoot,feet,Color.cyan,Color.white,4,.25f,.85f,.035f,.06f,.2f);
            else if(!stone && !deck && !g.InArena)
                for(int side=-1;side<=1;side+=2)
                {
                    var blade=InlandFade.Create(InlandCombat.FxRoot,BossArt.Square,feet+new Vector2(side*.18f,.06f),
                        new Vector3(.045f,.14f,1),new Vector3(.025f,.085f,1),new Color(.66f,.82f,.25f),.8f,.32f,hero.sortingOrder,
                        rotation:Quaternion.Euler(0,0,-side*56));
                    blade.gameObject.AddComponent<Reed>().side=side;
                }
        }

        void OnDisable()
        {
            if(rain) rain.Stop();
            if(sounds) sounds.Stop();
            if(bottle) bottle.enabled=false;
            if(echo) echo.enabled=false;
        }
    }

    internal sealed class Reed : MonoBehaviour
    {
        internal int side;
        void Update() => transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.Euler(0,0,side*8),Time.deltaTime*247);
    }
}
