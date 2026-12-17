using Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Cinderport
{
    // The post takes the regular blade, projectile and counter hit tests.
    // It never pays XP, loot or mastery.
    public sealed class TheBeginning : MonoBehaviour
    {
        public Transform arrival, exit;
        public SpriteRenderer teacher, firstBell, secondBell, gate;
        public Collider2D postShape;

        const float Radius = 1.85f;
        const float MeleeRadius = 1.46f;
        const float Approach = 1.7f;
        static readonly Color Brass = new Color(1f,.79f,.25f);
        static readonly Color Sky = new Color(.44f,.93f,1f);
        static readonly Color Dim = new Color(.42f,.45f,.59f);
        HarborGame game;
        HeroDefense defense;
        Camera view;
        SpriteRenderer post, circle, cue, beacon, glint, wick, flame, bead;
        Transform effects;
        float rest, elapsed, glow, gateChime;
        int initialRolls, initialSwings, misses, expectedGuard, expectedCounter;
        bool waiting, gold;
        string retry;
        internal OpeningSlime Slime { get; private set; }
        internal OpeningLesson Lesson => game.Progress.lesson;
        internal bool Targetable => game && Lesson != OpeningLesson.Leave;
        internal bool AnswerNow => waiting && defense && defense.CounterReady || Slime && Slime.Answer;
        internal bool GoldNow => gold && !waiting && InRange || Slime && Slime.Gold;
        internal bool CanLeave => game && Lesson == OpeningLesson.Leave && AtGate;
        internal bool AtGate => PlayerController.Instance &&
            Vector2.Distance(PlayerController.Instance.transform.position,exit.position) < 1.65f;
        Vector2 Center => postShape.bounds.center;
        bool SwordStep => Lesson == OpeningLesson.Walk || Lesson == OpeningLesson.Strike;
        bool ReturnToPost => (Swing || Lesson == OpeningLesson.Strike || Lesson == OpeningLesson.Ember) && !InRange;
        float Reach => SwordStep ? MeleeRadius : Radius;
        bool InRange => defense && Vector2.Distance((Vector2)defense.transform.position +
            InlandCombat.PlayerCenterOffset, Center) <= Reach;
        bool Swing => Lesson == OpeningLesson.Guard || Lesson == OpeningLesson.GuidedCounter || Lesson == OpeningLesson.Counter;
        float Windup => misses >= 3 ? 2.45f : Approach;
        internal float Fill => AnswerNow ? defense.CounterFraction :
            Slime && Slime.Winding ? Slime.Fill :
            Lesson == OpeningLesson.Ember && PlayerController.Instance.SkillRemaining(HarborProgress.FireSkill) > 0
                ? 1 - PlayerController.Instance.SkillProgress(HarborProgress.FireSkill) :
            Lesson == OpeningLesson.Drink && defense.Drinking ? 1 - defense.DrinkRemaining :
            Swing && InRange ? Mathf.Clamp01(elapsed / Windup) : 0;

        internal string Goal
        {
            get
            {
                if (Slime && Slime.actor) return "Go south to leave, or practice on the slime to the right.";
                if (AnswerNow) return "Counter the post before the gold fades.";
                if (ReturnToPost) return "Step back inside the ring.";
                switch (Lesson)
                {
                    case OpeningLesson.Walk: return "Walk to the practice post.";
                    case OpeningLesson.Strike: return "Strike the post with your sword.";
                    case OpeningLesson.Ember: return "Light the post with Ember.";
                    case OpeningLesson.Roll: return "Roll away from the post.";
                    case OpeningLesson.Guard: return "Hold guard until the post hits.";
                    case OpeningLesson.Drink: return "Drink Linn's River Tonic.";
                    case OpeningLesson.GuidedCounter: return "Catch the blow, then counter.";
                    case OpeningLesson.Counter: return "Time a perfect guard and land a counter.";
                    default: return "Walk south between the two bells.";
                }
            }
        }

        internal string Prompt
        {
            get
            {
                if (AnswerNow) return HarborSettings.AttackHint + "    /    COUNTER NOW";
                if (Slime && Slime.Winding)
                    return Slime.Gold ? HarborSettings.GuardButtons + "    /    GUARD NOW" :
                        "Tap " + HarborSettings.GuardButtons + " on gold. Then attack.";
                if (ReturnToPost) return HarborSettings.MoveHint + "    /    Return to the ring";
                if (rest > 0 && retry != null) return retry;
                switch (Lesson)
                {
                    case OpeningLesson.Walk: return HarborSettings.MoveHint + "    /    Step inside the ring";
                    case OpeningLesson.Strike: return HarborSettings.AttackHint + "    /    Strike the post";
                    case OpeningLesson.Ember:
                        if (PlayerController.Instance.SkillRemaining(HarborProgress.FireSkill) > 0f)
                            return "Let the spark recharge.";
                        var key = !HarborSettings.UsingPad ? HarborSettings.KeyName(5) :
                            HarborSettings.CycleSpells ? HarborSettings.CastHint : HarborSettings.PadSkill(0);
                        return key + "    /    Cast Ember at the post";
                    case OpeningLesson.Roll: return HarborSettings.RollHint + "    /    Roll";
                    case OpeningLesson.Guard: return "Hold " + HarborSettings.GuardButtons + "    /    Block the hit";
                    case OpeningLesson.Drink:
                        if (defense.Drinking) return "Drinking...    Keep your guard down.";
                        if (HarborSettings.GuardHeld) return "Release guard to drink.";
                        return HarborSettings.DrinkHint + "    /    Drink a River Tonic";
                    case OpeningLesson.GuidedCounter:
                    case OpeningLesson.Counter:
                        if (HarborSettings.GuardHeld) return "Release guard. Tap once on gold.";
                        return gold ? HarborSettings.GuardButtons + "    /    GUARD NOW" :
                            "Tap " + HarborSettings.GuardButtons + " on gold. Then attack.";
                    default:
                        return CanLeave ? HarborSettings.UseHint + "    /    Enter Lantern Wood" :
                            HarborSettings.MoveHint + "    /    Go south to the two bells";
                }
            }
        }

        internal string Coach
        {
            get
            {
                if (AnswerNow) return "You caught it! Answer with your sword.";
                if (Slime && Slime.Winding) return "Watch the ring where it lands.";
                if (!CanLeave && Slime && Slime.actor) return "Gate open. Try the slime on the right if you like.";
                if (Swing && !InRange) return "Stay close enough for the post to reach you.";
                switch (Lesson)
                {
                    case OpeningLesson.Walk: return "Heading for Lantern Wood? Come try my post.";
                    case OpeningLesson.Strike:
                        return ActiveWeapon.Instance && ActiveWeapon.Instance.AttacksStarted > initialSwings
                            ? "Aim at the red mark. Take one step closer."
                            : "Get close and give it a good knock.";
                    case OpeningLesson.Ember: return HarborSettings.UsingPad
                        ? "Aim with the right stick. One spark costs 4 MP."
                        : "Aim with the mouse. One spark costs 4 MP.";
                    case OpeningLesson.Roll: return "Roll clear. The green bar is your stamina.";
                    case OpeningLesson.Guard: return "Brace yourself. A little damage gets through.";
                    case OpeningLesson.Drink: return "Here, take mine. Finish the whole sip.";
                    case OpeningLesson.GuidedCounter: return "I'll hold the swing at gold. Catch it, then answer.";
                    case OpeningLesson.Counter: return "One bell. Now watch the ring. I won't hold it this time.";
                    default: return "Two bells. That means \"I'm here.\" Meet me in the woods.";
                }
            }
        }

        internal void Bind(HarborGame owner)
        {
            game = owner;
            Slime = owner.World.GetComponentInChildren<OpeningSlime>();
            defense = HeroDefense.Instance;
            post = GetComponent<SpriteRenderer>();
            view = Camera.main;
            var brain = view.GetComponent<CinemachineBrain>();
            if (brain) brain.enabled = false;
            foreach (var shape in view.transform.root.GetComponentsInChildren<Collider2D>()) shape.enabled = false;
            foreach (var light in FindObjectsOfType<Light2D>())
                if (light.lightType == Light2D.LightType.Global)
                {
                    light.intensity = 1f;
                    light.color = Color.white;
                }
            view.backgroundColor = new Color(.06f,.14f,.22f);
            effects = new GameObject("Linn's practice rings").transform;
            effects.SetParent(owner.World.transform,false);
            circle = BossArt.NewSprite(effects,"Reach",BossArt.FineRing,Sky,-3);
            cue = BossArt.NewSprite(effects,"Incoming blow",BossArt.Ring,Brass,-2);
            bead = BossArt.NewSprite(effects,"Practice tap",BossArt.Disc,Sky,5);
            beacon = BossArt.NewSprite(effects,"Way out",BossArt.FineRing,Brass,-3);
            glint = BossArt.NewSprite(effects,"Brass tip",BossArt.SoftDisc,Brass,4);
            wick = BossArt.NewSprite(effects,"Wick",BossArt.Square,new Color(.22f,.1f,.12f),-2);
            wick.transform.localScale = new Vector3(.06f,.2f,1);
            flame = BossArt.NewSprite(effects,"Ember",BossArt.Disc,Brass,3);
            initialRolls = defense.Rolls;
            initialSwings = ActiveWeapon.Instance ? ActiveWeapon.Instance.AttacksStarted : 0;
            rest = .55f;
            if (Lesson == OpeningLesson.Drink) PrepareTonic();
            Bells();
            Draw();
        }

        void Bells()
        {
            firstBell.color = Lesson >= OpeningLesson.Counter ? Color.white : Dim;
            secondBell.color = Lesson == OpeningLesson.Leave ? Color.white : Dim;
            gate.gameObject.SetActive(Lesson != OpeningLesson.Leave);
            if (Slime && game.Progress.ShowOpeningSlime) Slime.Spawn();
        }

        void Advance(OpeningLesson step)
        {
            waiting = gold = false;
            elapsed = misses = 0;
            rest = .65f;
            retry = null;
            game.Progress.lesson = step;
            initialRolls = defense.Rolls;
            if (step == OpeningLesson.Strike && ActiveWeapon.Instance) initialSwings = ActiveWeapon.Instance.AttacksStarted;
            Bells();
            if (step == OpeningLesson.Counter || step == OpeningLesson.Leave)
            {
                bool last = step == OpeningLesson.Leave;
                var bell = last ? secondBell : firstBell;
                Burst(bell.bounds.center, Brass);
                InlandCombat.Play("bell peal",.6f,last ? 1.24f : 1f);
                if (last) gateChime = .32f;
            }
            else if (step != OpeningLesson.GuidedCounter) InlandCombat.Play("chime",.28f,1.15f);
            // The drinking transaction saves after the tonic has been consumed.
            if (step != OpeningLesson.GuidedCounter) game.Save();
        }

        internal void BladeHit()
        {
            if (!game || HarborGame.Blocked || Lesson != OpeningLesson.Strike || !InRange) return;
            Burst(Center,Brass);
            InlandCombat.Play("thud",.38f);
            Advance(OpeningLesson.Ember);
        }

        internal void EmberHit()
        {
            if (!game || HarborGame.Blocked || Lesson != OpeningLesson.Ember || !InRange) return;
            Burst(Center,Brass);
            Advance(OpeningLesson.Roll);
        }

        void PrepareTonic()
        {
            // A blocked training blow can bruise but never kill. Recover the
            // consumable on a resume only if this lesson still needs one.
            var life = PlayerHealth.Instance;
            if (life.IsAtFullHealth) life.RestoreLife(life.MaxLife,life.MaxLife-1,life.DefenseMultiplier);
            if (game.Bag.tonics == 0) game.Bag.AddCapped(HarborMarket.Tonic,1);
        }

        internal void Drank()
        {
            if (Lesson == OpeningLesson.Drink) Advance(OpeningLesson.GuidedCounter);
        }

        internal void CounterHit(HeroDefense hero)
        {
            if (!waiting || hero != defense || !hero.Countering || hero.PerfectGuards != expectedGuard ||
                hero.Counters != expectedCounter || HarborGame.Blocked) return;
            Burst(Center,Brass);
            Advance(Lesson == OpeningLesson.GuidedCounter ? OpeningLesson.Counter : OpeningLesson.Leave);
        }

        void Repeat(string prompt)
        {
            gold = waiting = false;
            elapsed = 0;
            rest = 1.42f;
            retry = prompt;
            misses++;
        }

        void Contact()
        {
            gold = false;
            elapsed = 0;
            if (Lesson == OpeningLesson.Guard)
            {
                defense.Absorb(4,transform,out bool blocked,canParry:false);
                if (!blocked) { Repeat("Hold guard through the hit. Try again."); return; }
                PrepareTonic();
                Advance(OpeningLesson.Drink);
                return;
            }
            int before = defense.PerfectGuards;
            defense.Absorb(1,transform,out bool braced);
            if (defense.PerfectGuards == before)
            {
                Repeat(braced ? "Too soon. Release, then tap on gold." :
                    "Missed it. Tap guard as the rings meet.");
                return;
            }
            waiting = true;
            expectedGuard = defense.PerfectGuards;
            expectedCounter = defense.Counters + 1;
        }

        void LateUpdate()
        {
            if (!game || !view || !defense) return;
            if (!HarborGame.Blocked)
            {
                if (gateChime > 0 && (gateChime -= Time.deltaTime) <= 0)
                    InlandCombat.Play("bell peal",.5f,1f);
                glow = Mathf.Max(0,glow-Time.deltaTime);
                Tick();
            }
            Draw();
        }

        void Tick()
        {
            if (Lesson == OpeningLesson.Walk && InRange && !defense.Rolling) Advance(OpeningLesson.Strike);
            else if (Lesson == OpeningLesson.Roll && defense.Rolls > initialRolls && !defense.Rolling) Advance(OpeningLesson.Guard);
            else if (waiting)
            {
                if (!defense.CounterReady) Repeat(defense.Counters == expectedCounter
                    ? "Your counter missed. Stay close to the post."
                    : "Good guard. Attack before the gold fades.");
            }
            else if (Swing)
            {
                if (!InRange || defense.Rolling || defense.Staggered)
                {
                    elapsed = 0;
                    gold = false;
                    return;
                }
                if (rest > 0) { rest -= Time.deltaTime; return; }
                elapsed += Time.deltaTime;
                if (Lesson == OpeningLesson.Guard)
                {
                    if (elapsed >= Windup) Contact();
                    return;
                }
                // Wait on the first demonstration. The exam uses the real
                // HeroDefense window and never turns an early hold into a parry.
                if (!gold && elapsed >= Windup - HeroDefense.PerfectWindow)
                {
                    gold = true;
                    InlandCombat.Play("blip",.48f,1.45f);
                }
                if (gold && (Lesson == OpeningLesson.GuidedCounter ? HarborSettings.GuardPressed : elapsed >= Windup))
                    Contact();
            }
        }

        void Burst(Vector2 point, Color color)
        {
            glow = .18f;
            BossArt.Burst(effects,point,color,HarborSettings.Flashes ? Color.white : color,
                HarborSettings.Flashes ? 12 : 5,1.5f,3.4f,.04f,.09f,.3f,order:6);
        }

        void Draw()
        {
            view.transform.SetPositionAndRotation(new Vector3(0,0,-10),Quaternion.identity);
            view.orthographicSize = Mathf.Max(6.45f,8.8f/view.aspect);
            float pulse = .5f + .5f*Mathf.Sin(Time.time*4);
            circle.enabled = Lesson != OpeningLesson.Leave && Lesson != OpeningLesson.Drink && Lesson != OpeningLesson.Roll;
            circle.transform.position = Center;
            circle.transform.localScale = Vector3.one * (2*Reach);
            circle.color = gold || waiting ? Brass : Sky;
            cue.enabled = Swing && InRange && !waiting && elapsed > 0;
            cue.transform.position = Center;
            cue.color = gold ? Brass : Color.white;
            float close = Lesson == OpeningLesson.Guard ? Windup : Windup-HeroDefense.PerfectWindow;
            cue.transform.localScale = Vector3.one * Mathf.Lerp(2*Radius+2.2f,2*Radius,elapsed/close);
            // A bead crosses the gap as the warning rings meet. It waits just
            // outside the guard on the guided beat, like the ring and chime.
            bead.enabled = cue.enabled;
            if (bead.enabled)
            {
                float t = Mathf.Clamp01(elapsed / Windup);
                Vector2 hero = (Vector2)defense.transform.position + InlandCombat.PlayerCenterOffset;
                bead.transform.position = Vector2.Lerp(Center,hero,t*t*.82f) + Vector2.up * (.36f * Mathf.Sin(t*Mathf.PI));
                bead.transform.localScale = Vector3.one * (gold ? .22f : .14f);
                bead.color = gold ? Brass : Sky;
            }
            wick.enabled = Lesson >= OpeningLesson.Ember;
            wick.transform.position = post.bounds.center + Vector3.up*.96f;
            flame.enabled = Lesson > OpeningLesson.Ember;
            flame.transform.position = wick.transform.position + Vector3.up*.12f;
            flame.transform.localScale = new Vector3(.12f,.16f+.065f*pulse,1);
            glint.enabled = gold || glow>0 || flame.enabled;
            glint.transform.position = flame.transform.position;
            glint.transform.localScale = Vector3.one*(.56f+pulse*.12f);
            glint.color = new Color(1,.76f,.25f,HarborSettings.Flashes && (gold || glow>0) ? .86f : .42f);
            beacon.enabled = Lesson == OpeningLesson.Leave;
            beacon.transform.position = exit.position;
            beacon.transform.localScale = Vector3.one*(2.3f+.22f*pulse);
            post.color = waiting || gold ? new Color(1,.88f,.5f) : Color.white;
        }
    }
}
