using UnityEngine;

namespace Cinderport
{
    // Each keeper belongs to one seal. The first pair teaches a timed block
    // and a sidestep, the second asks the player to read a moving target.
    public sealed partial class WayfarerEnemy : MonoBehaviour
    {
        int id, health, maximum;
        bool flowing, aiming, scout;
        float ready, windup, windDuration, blink, radius;
        Transform hero;
        Vector2 home, impact, origin;
        Vector3 restingScale;
        SpriteRenderer body, warning, dial, life, fill, shade;
        Color hue;
        AudioSource voice;
        const float ImpactPadding = .16f;

        internal void Begin(int kind, Vector2 seal, Transform target, bool isScout=false)
        {
            scout=isScout;
            id=kind; hero=target;
            flowing=(id%2)==0;
            home=scout ? seal : seal+new Vector2(0,flowing?-2:2);
            transform.position=home;
            maximum=health=scout ? 4 + id : 11 + 3*id;
            hue=id<2 ? new Color(1,.52f,.19f) : new Color(.17f,.91f,1f);
            var contact = gameObject.AddComponent<CircleCollider2D>();
            contact.radius=scout?.5f:.65f;
            contact.isTrigger=true;
            var rb=gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType=RigidbodyType2D.Kinematic;
            rb.gravityScale=0;
            shade=BossArt.NewSprite(transform,"Shade",BossArt.Ellipse,new Color(.04f,.02f,.13f,.44f),-18);
            shade.transform.localPosition=Vector3.down*.51f;
            shade.transform.localScale=new Vector3(1.5f,.42f,1);
            body=BossArt.NewSprite(transform,"Spirit",HarborArt.Trail(id),Color.white,-5);
            restingScale=body.transform.localScale=Vector3.one*(scout?1.16f:flowing?1.42f:1.61f);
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
            restingScale=body.transform.localScale=Vector3.one*2.05f;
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

        void OnDisable()
        {
            LastStand.Cancel(this);
            if(IsBellmaw) EndWatch();
            if(duel!=null) EndDuelEffects();
        }

        public void TakeDamage(int amount) => ReceiveHit(amount, HitKind.Normal);

        float resistSlamUntil;

        internal int ReceiveHit(int amount, HitKind kind, bool ranged=false)
        {
            // A finisher can change hit kind. Delivery, fixed by the attacking
            // object at launch, still determines whether it can reach the sea.
            if (IsBellmaw && (!ranged || Submerged)) return 0;
            if (!CounterOnly) return ApplyHit(amount,kind);
            if (health>0 && amount>0 && !HarborGame.Blocked) Deflect();
            return 0;
        }

        int ApplyHit(int amount, HitKind kind)
        {
            if (health <= 0 || amount <= 0 || HarborGame.Blocked) return 0;
            if (ChapterBoss) amount=Mathf.Min(amount,HarborProgress.BossHitLimit(maximum));
            amount = Mathf.Min(health, amount);
            health -= amount;
            if(ChapterBoss)
            {
                if(health<=0) LastStand.Cancel(this);
                else if (!ferryArt && !IsBellmaw) LastStand.TryBegin(this,health,maximum,coast>=0 ? coast+1 : trial>=0 ? trial : guardian+1,hue);
            }
            CombatJuice.HitEnemy(transform.position, amount, kind);
            SetLife();
            blink=.092f;
            if(IsBellmaw && health>0) FlinchOnHit();
            BossArt.Burst(transform.parent,transform.position,hue,Color.white,health>0?4:14,
                .8f,2.9f,.045f,.1f,.45f);
            if (health==0)
            {
                if (solidBody) solidBody.enabled=false;
                if(IsBellmaw)
                {
                    enabled=false;
                    GetComponent<CircleCollider2D>().enabled=false;
                    defeated(guardian);
                    return amount;
                }
                if(ferryArt)
                {
                    BeginFarewell();
                    defeated(guardian);
                    return amount;
                }
                if(!ChapterBoss) CombatJuice.FinishingBlow(this,body);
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
            else if (!CounterOnly && !IsBellmaw)
            {
                bool boss = ChapterBoss;
                bool resisted = boss && kind == HitKind.Slam && Time.time < resistSlamUntil;
                if (!resisted) EnemyStatus.Apply(gameObject, kind);
                if (boss && kind == HitKind.Slam && !resisted) resistSlamUntil = Time.time + 5f;
                if (kind == HitKind.Slam && trial<0 && !resisted)
                {
                    aiming = warning.enabled = dial.enabled = false;
                    castArt?.Cancel();
                    recoil=0;
                    fieldRecovery=0;
                    body.transform.localRotation=Quaternion.identity;
                    body.transform.localScale = restingScale;
                    ready = OpenToCounter ? Mathf.Max(ready,.62f) : .62f;
                    if(safeRing) safeRing.enabled=false;
                }
                if (trial<0 && hero && !resisted && (kind == HitKind.Thrust || kind == HitKind.Slam))
                {
                    Vector2 at = transform.position;
                    Vector2 away = Apart(at, hero.position);
                    transform.position = InlandCombat.Sweep(at, at + away * .48f, .4f, transform);
                }
                voice.PlayOneShot(BossArt.Synth("thud"),.29f);
            }
            return amount;
        }

        Vector2 Apart(Vector2 at, Vector2 player)
        {
            Vector2 away = at - player;
            if (away.sqrMagnitude < .0001f) away = home - player;
            if (away.sqrMagnitude < .0001f) away = Vector2.right;
            return away.normalized;
        }

        void MoveSpaced(Vector2 at, Vector2 target, Vector2 player, float step)
        {
            // Space ordinary foes without adding a collider that can trap the player
            // in a narrow hall or block a roll. The impact marker stays where it was aimed.
            float gap = elite ? 1.44f : scout ? .99f : 1.19f;
            Vector2 away = Apart(at, player);
            if ((target - player).sqrMagnitude < gap * gap)
                target = player + away * gap;
            if ((at - player).sqrMagnitude < gap * gap)
                target = player + away * gap;
            Vector2 next = Vector2.MoveTowards(at, target, step);
            transform.position = InlandCombat.Sweep(at, next, .4f, transform);
        }

        void Update()
        {
            if (HarborGame.Blocked || !hero || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            float dt=Time.deltaTime;
            blink-=dt;
            // Seal keepers accelerate at half health. Scouts keep their original timing.
            bool enraged=!scout && !IsBellmaw && health*2<=maximum;
            body.color=blink>0 && HarborSettings.Flashes ? hue : enraged ? new Color(1,.52f,.43f) : Color.white;
            TryGetComponent(out EnemyStatus status);
            if (status && status.Stunned)
            {
                if (trial<0 && defeated==null)
                {
                    Vector2 held = transform.position;
                    MoveSpaced(held, held, hero.position, dt * 4.8f);
                }
                return;
            }
            if (IsBellmaw)
            {
                WatchTick(dt,hero.position);
                if(breakers!=null)
                {
                    breakers.Animate(watchTime,dt);
                    Swim(dt);
                }
                return;
            }
            if (ferryArt)
            {
                KnightTick(dt,transform.position,hero.position,status ? status.MoveScale : 1);
                return;
            }
            if (waking!=null && StepFromSeal(dt)) return;
            if (fleeing) { Flee(dt*(status ? status.MoveScale : 1)); return; }
            float t=Time.time*3f+id;
            body.transform.localPosition=Vector3.up*(flowing ? .15f+.105f*Mathf.Sin(t) : .035f*Mathf.Sin(t));
            Vector2 p=hero.position;
            Vector2 at=transform.position;
            body.flipX=seaActor ? p.x<at.x : p.x>at.x;
            if(trial>=0 || defeated!=null)
            {
                float speed=status ? status.MoveScale : 1;
                if(trial>=0) TrialTick(dt,at,p,speed);
                else GuardianTick(dt,at,p,speed);
                if(ChapterBoss) CastPose(dt);
                return;
            }
            if (!aiming)
            {
                bool alert=Vector2.Distance(home,p)<(scout?4.25f:6.5f);
                Vector2 goal=home+new Vector2(.7f*Mathf.Cos(t*.35f),.3f*Mathf.Sin(t*.35f));
                if (alert)
                {
                    goal=home+Vector2.ClampMagnitude(p-home,3.15f);
                    if ((p-at).magnitude < (flowing?2.4f:1.4f)) goal=at;
                }
                float speed = (p - at).sqrMagnitude < 1.42f ? 5.8f : alert ? 2.4f : 1.6f;
                MoveSpaced(at,goal,p,dt*speed*(status ? status.MoveScale : 1));
                if(!InlandCombat.LineOfSight(transform.position,p,transform)) return;
                if (!alert || (p-at).magnitude > (flowing?5.5f:3.75f)) return;
                ready-=dt;
                if (ready>0) return;
                origin=transform.position; impact=p;
                PrepareFieldMove();
                aiming=true;
                windDuration=windup=elite ? 1.02f : scout ? 1.08f : enraged ? 1.04f : 1.22f;
                radius = scout ? 1f : id==0 ? 1.12f : id==1 ? 1.39f : id==2 ? 1.55f : 1.95f;
                if(elite) radius+=enraged?.82f:.43f;
                warning.enabled=dial.enabled=true;
                warning.transform.localScale=Vector3.one * (radius + ImpactPadding) * 2;
                voice.PlayOneShot(BossArt.Synth("blip"),.32f);
            }
            float trackingUntil = windDuration - (elite ? .38f : .27f);
            bool wasTracking=windup>trackingUntil;
            windup-=dt;
            if (windup>trackingUntil) impact=p;
            else if (wasTracking) voice.PlayOneShot(BossArt.Synth("blip"),.23f);
            if (!flowing && windup < .24f)
            {
                Vector2 end = impact + Apart(origin, impact) * .92f;
                var dashPoint=Vector2.Lerp(origin,end,1f-windup/.24f);
                MoveSpaced(at,dashPoint,p,dt * 18f);
            }
            else MoveSpaced(at, at, p, dt * 5.8f);
            float charge=1f-Mathf.Clamp01(windup/windDuration);
            warning.color=InlandCombat.A(hue,Mathf.Lerp(.23f,.59f,charge));
            warning.transform.position=dial.transform.position=impact;
            dial.transform.localScale=Vector3.one*((radius+ImpactPadding)*2f*Mathf.Clamp01(windup/windDuration)+.15f);
            dial.color=windup<.2f ? Color.white : hue;
            if (windup>0) return;
            aiming=warning.enabled=dial.enabled=false;
            fieldRecovery=RecoveryTime;
            voice.PlayOneShot(BossArt.Synth(scout?"thud":id<2?"boom":"splash"),.45f);
            BossArt.Burst(transform.parent,impact,hue,Color.white,14,1.8f,4.2f,.08f,.14f,.38f,0,radius*.4f);
            new HarborParty.Strike().Disc(impact, radius + ImpactPadding, scout || flowing ? 1 : 2, transform);
            if (Vector2.Distance(p,impact)<radius+ImpactPadding && InlandCombat.LineOfSight(transform.position,p,transform))
                PlayerHealth.Instance.TakeDamage(scout || flowing?1:2,transform);
            ready=enraged ? (elite ? .73f : 1.05f) : scout ? 2.1f : id==3 ? 1.35f : 1.67f;
        }
    }
}
