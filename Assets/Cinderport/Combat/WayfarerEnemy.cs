using UnityEngine;

namespace Cinderport
{
    // Each keeper belongs to one seal. The first pair teaches a timed block
    // and a sidestep, the second asks the player to read a moving target.
    public sealed partial class WayfarerEnemy : MonoBehaviour
    {
        int id, health, maximum;
        bool flowing, aiming, scout;
        float ready, windup, blink, radius;
        Transform hero;
        Vector2 home, impact, origin;
        SpriteRenderer body, warning, dial, life, fill;
        Color hue;
        AudioSource voice;
        const float WindTime = 1f;

        internal void Begin(int kind, Vector2 seal, Transform target, bool isScout=false)
        {
            scout=isScout;
            id=kind; hero=target;
            flowing=(id%2)==0;
            home=scout ? seal : seal+new Vector2(0,flowing?-2:2);
            transform.position=home;
            maximum=health=scout ? 4 + id : 7 + 2*id;
            hue=id<2 ? new Color(1,.52f,.19f) : new Color(.17f,.91f,1f);
            var contact = gameObject.AddComponent<CircleCollider2D>();
            contact.radius=scout?.5f:.65f;
            contact.isTrigger=true;
            var rb=gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType=RigidbodyType2D.Kinematic;
            rb.gravityScale=0;
            var shade=BossArt.NewSprite(transform,"Shade",BossArt.Ellipse,new Color(.04f,.02f,.13f,.44f),-18);
            shade.transform.localPosition=Vector3.down*.51f;
            shade.transform.localScale=new Vector3(1.5f,.42f,1);
            body=BossArt.NewSprite(transform,"Spirit",HarborArt.Trail(id),Color.white,-5);
            body.transform.localScale=Vector3.one*(scout?1.16f:flowing?1.42f:1.61f);
            life=BossArt.NewSprite(transform,"Health",BossArt.Square,new Color(.074f,.05f,.13f),-3);
            life.transform.localPosition=Vector3.up*1.08f;
            life.transform.localScale=new Vector3(1.43f,.16f,1);
            fill=BossArt.NewSprite(life.transform,"Remaining",BossArt.Square,hue,-2);
            SetLife();
            Color c=hue; c.a=.29f;
            warning=BossArt.NewSprite(transform,"Impact area",BossArt.Disc,c,-29);
            dial=BossArt.NewSprite(transform,"Timing",BossArt.Ring,hue,-27);
            warning.enabled=dial.enabled=false;
            voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            if(scout && HarborGame.Instance.Area<0)
            {
                body.sortingOrder=3;
                life.sortingOrder=4;
                fill.sortingOrder=5;
                warning.sortingOrder=1;
                dial.sortingOrder=2;
            }
            ready=scout ? 1.35f : .64f;
        }

        bool elite;
        internal void BeginElite(int rank,Vector2 point,Transform target,System.Action won)
        {
            BeginKeeper(new[]{2,3,0,1}[rank],point,target,won);
            elite=true;
            scout=false;
            maximum=health=72+rank*16;
            body.transform.localScale=Vector3.one*2.05f;
            life.transform.localPosition=Vector3.up*1.54f;
            life.transform.localScale=new Vector3(2.15f,.19f,1);
            hue=fill.color=new Color(1,.65f,.2f);
            GetComponent<CircleCollider2D>().radius=.84f;
            SetLife();
        }

        void SetLife()
        {
            float amount=(float)health/maximum;
            fill.transform.localScale=new Vector3(.93f*amount,.56f,1);
            fill.transform.localPosition=new Vector3((amount-1)*.465f,0,0);
        }

        public void TakeDamage(int amount) => ReceiveHit(amount, HitKind.Normal);

        internal int ReceiveHit(int amount, HitKind kind)
        {
            if (health <= 0 || amount <= 0 || HarborGame.Blocked) return 0;
            amount = Mathf.Min(health, amount);
            health -= amount;
            CombatJuice.HitEnemy(transform.position, amount, kind);
            SetLife();
            blink=.092f;
            BossArt.Burst(transform.parent,transform.position,hue,Color.white,health>0?4:14,
                .8f,2.9f,.045f,.1f,.45f);
            if (health==0)
            {
                gameObject.SetActive(false);
                var game=HarborGame.Instance;
                if (keeperDown!=null) keeperDown();
                else if (defeated!=null) defeated(guardian);
                else if (scout && game.Area<0)
                {
                    HarborGame.AwardExperience(12);
                    game.CollectForgeLoot(HarborArmory.Spirit,false);
                }
                else game.Dispel(id,scout);
                Destroy(gameObject);
            }
            else
            {
                EnemyStatus.Apply(gameObject, kind);
                if (kind == HitKind.Slam && trial<0)
                {
                    aiming = warning.enabled = dial.enabled = false;
                    ready = .62f;
                    if(safeRing) safeRing.enabled=false;
                }
                if (trial<0 && hero && (kind == HitKind.Thrust || kind == HitKind.Slam))
                {
                    Vector2 at = transform.position;
                    Vector2 away = (at - (Vector2)hero.position).normalized;
                    transform.position = InlandCombat.Sweep(at, at + away * .48f, .4f, transform);
                }
                voice.PlayOneShot(BossArt.Synth("thud"),.29f);
            }
            return amount;
        }

        void Update()
        {
            if (HarborGame.Blocked || !hero || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            float dt=Time.deltaTime;
            blink-=dt;
            bool enraged=elite && health*2<=maximum;
            body.color=blink>0 && HarborSettings.Flashes ? hue : enraged ? new Color(1,.52f,.43f) : Color.white;
            TryGetComponent(out EnemyStatus status);
            if (status && status.Stunned) return;
            float t=Time.time*3f+id;
            body.transform.localPosition=Vector3.up*(flowing ? .15f+.105f*Mathf.Sin(t) : .035f*Mathf.Sin(t));
            Vector2 p=hero.position;
            Vector2 at=transform.position;
            body.flipX=p.x>at.x;
            if(trial>=0) { TrialTick(dt,at,p,status ? status.MoveScale : 1); return; }
            if(defeated!=null) { GuardianTick(dt,at,p,status ? status.MoveScale : 1); return; }
            if (!aiming)
            {
                bool alert=Vector2.Distance(home,p)<(scout?4.25f:6.5f);
                Vector2 goal=home+new Vector2(.7f*Mathf.Cos(t*.35f),.3f*Mathf.Sin(t*.35f));
                if (alert)
                {
                    goal=home+Vector2.ClampMagnitude(p-home,3.15f);
                    if ((p-at).magnitude < (flowing?2.4f:1.4f)) goal=at;
                }
                var dest=Vector2.MoveTowards(at,goal,dt*(alert?2.4f:1.6f)*(status ? status.MoveScale : 1));
                transform.position=keeperDown==null ? dest : InlandCombat.Sweep(at,dest,.48f,transform);
                if(keeperDown!=null && !InlandCombat.LineOfSight(at,p,transform)) return;
                if (!alert || (p-at).magnitude > (flowing?5.5f:3.75f)) return;
                ready-=dt;
                if (ready>0) return;
                origin=transform.position; impact=p;
                aiming=true;
                windup=WindTime;
                radius = scout ? 1f : id==0 ? 1.12f : id==1 ? 1.39f : id==2 ? 1.55f : 1.95f;
                if(elite) radius+=enraged?.82f:.43f;
                warning.enabled=dial.enabled=true;
                warning.transform.localScale=Vector3.one*radius*2;
                voice.PlayOneShot(BossArt.Synth("blip"),.32f);
            }
            windup-=dt;
            if (windup>(id==2 || id==3 ? .49f : .68f)) impact=p;
            if (!flowing && windup < .24f)
            {
                var dashPoint=Vector2.Lerp(origin,impact,1f-windup/.24f);
                transform.position=elite ? InlandCombat.Sweep(at,dashPoint,.48f,transform) : dashPoint;
            }
            warning.transform.position=dial.transform.position=impact;
            dial.transform.localScale=Vector3.one*(radius*2f*Mathf.Clamp01(windup/WindTime)+.25f);
            dial.color=windup<.2f ? Color.white : hue;
            if (windup>0) return;
            aiming=warning.enabled=dial.enabled=false;
            voice.PlayOneShot(BossArt.Synth(scout?"thud":id<2?"boom":"splash"),.45f);
            BossArt.Burst(transform.parent,impact,hue,Color.white,14,1.8f,4.2f,.08f,.14f,.38f,0,radius*.4f);
            if (Vector2.Distance(p,impact)<radius+.16f && (!elite || InlandCombat.LineOfSight(transform.position,p,transform)))
                PlayerHealth.Instance.TakeDamage(scout || flowing?1:2,transform);
            ready=enraged ? .73f : scout ? 2.1f : id==3 ? 1.1f : 1.52f;
        }
    }
}
