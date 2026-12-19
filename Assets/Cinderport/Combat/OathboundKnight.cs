using UnityEngine;
using Clip = Cinderport.KnightMotion.Clip;

namespace Cinderport
{
    public sealed partial class WayfarerEnemy
    {
        FerryStage ferryArt;
        Rect landing;
        SpriteRenderer reflection, visor, fracture, locket, bentLegs, nearCap, farCap, landingRing;
        Material waterMaterial;
        internal bool CounterOnly => ferryArt;
        internal bool KnightUrgentCue => CounterOnly && (WaterBreaking || (aiming && guardBeat));
        bool moonlit, facingLeft, cracked, guardBeat, strikeLeft;
        float nextDeflect;
        int chain;
        KnightCombo combo;
        bool Desperate => health*10<=maximum;
        bool finalChain, feint, drinking, huntDrink, punishing;
        float sinceStrike=1;
        bool Kneeling => Guard?.Open==true;
        bool Frenzy => health*5<=maximum;
        enum Footwork { Approach, Sidestep, Retreat, Pursuit, Flank }
        Footwork step;
        bool vault, airborne, parried, walking, risingCut;
        Vector2 stepFrom, stepTo, touchdown;
        float stepTime, stride, echoLead, rising;
        const float LaneRadius=.79f, RushTime=.22f, FlightTime=.52f;
        static readonly Color MoonBlue=new Color(.32f,.9f,1);
        static readonly Color CandleGold=new Color(1,.78f,.34f);
        static readonly Color Violet=new Color(.77f,.59f,1);
        static Sprite fissure, foldedLegs, pendant;
        Sprite bowed;

        internal void BeginKnight(ExplorationStage map,FerryStage art,Transform target,System.Action<int> won)
        {
            ferryArt=art;
            KnightMotion.Prepare(art);
            combo=new KnightCombo(Random.Range(0,int.MaxValue));
            landing=map.walkArea;
            landing.position+=(Vector2)map.transform.position;
            BeginGuardian(0,map.sites[0].position,target,won);
            maximum=health=HarborProgress.KnightHealth;
            hue=MoonBlue;
            restingScale=Vector3.one*FerryStage.Scale;
            body.transform.localScale=restingScale;
            GetComponent<CircleCollider2D>().radius=.77f;
            shade.transform.localScale=new Vector3(1.84f,.39f,1);
            shade.transform.localPosition=Vector3.down*1.16f;
            ready=.74f;
            reflection=BossArt.NewSprite(transform,"Water reflection",art.idle[0],MoonBlue,-35);
            var water=Resources.Load<Shader>("FerryReflection");
            if(water && water.isSupported)
            {
                waterMaterial=new Material(water){hideFlags=HideFlags.DontSave};
                reflection.sharedMaterial=waterMaterial;
            }
            nearCap=BossArt.NewSprite(transform,"Rush start",BossArt.Disc,MoonBlue,-29);
            farCap=BossArt.NewSprite(transform,"Rush end",BossArt.Disc,MoonBlue,-29);
            nearCap.transform.localScale=farCap.transform.localScale=Vector3.one*LaneRadius*2;
            nearCap.enabled=farCap.enabled=false;
            landingRing=BossArt.NewSprite(transform,"Vault landing",BossArt.FineRing,Violet,-28);
            landingRing.enabled=false;
            reflection.flipY=true;
            reflection.enabled=false;
            visor=BossArt.NewSprite(transform,"Watch light",BossArt.Square,MoonBlue,-4);
            visor.transform.localScale=new Vector3(.21f,.052f,1);
            if(!fissure) fissure=CompanionFlourish.Glyph("Split visor",
                "..#....","...#...","...#...","....#..","...#...","..#....","..#....");
            fracture=BossArt.NewSprite(transform,"Crown fracture",fissure,CandleGold,-3);
            fracture.transform.localScale=Vector3.one*.29f;
            if(!pendant) pendant=CompanionFlourish.Glyph("Locket",
                "#.....#",".#...#.","..#.#..","..###..",".##.##.",".#####.","..###..");
            locket=BossArt.NewSprite(transform,"Sister's locket",pendant,CandleGold,-2);
            // Pivot the original lowered blade pose at the hip, over folded greaves.
            var frame=art.attack[6];
            var rect=frame.rect;
            rect.y+=32; rect.height-=32;
            bowed=Sprite.Create(frame.texture,rect,new Vector2(34/rect.width,0),frame.pixelsPerUnit,0,SpriteMeshType.FullRect);
            if(!foldedLegs) foldedLegs=SeasonArt.Paint("Kneeling",new[]{
                ".....................ddddd......",
                "...................ddnnnnnd.....",
                ".............ccc.ddnnnnnnnd.....",
                "............ccmmddnnnnnnddd.....",
                "............cmdnnnnnndddddn.....",
                "...........cmmnnnnnddd.dnnn.....",
                "...........cmmdnndddd..dnnn.....",
                "..........ccmmdnnnd....dddn.....",
                ".........ccmmmdnnnd....dsss.....",
                "........ccmmcmdnnnd....hsss.....",
                ".......ccmmccmmdnnd....hsws.....",
                "...hh.ccmmcccmmddnd....hsss.....",
                "...hsccmmcc.mmmdnnd....hsws.....",
                "..hsscmccc...mmdnndd...hsss.....",
                "..hswwssssswhhhdnndd...hssssh...",
                ".hhsshhhhhhhhhdnddd....hhsssssh.",
                ".hhh....dddddddddd.....hhhhhhhh."
            },"cmndshw",new Color32[]{new Color32(66,54,48,255),new Color32(48,39,36,255),
                new Color32(37,39,44,255),new Color32(27,28,35,255),new Color32(85,93,107,255),
                new Color32(63,69,83,255),new Color32(115,121,137,255)},0,17);
            bentLegs=BossArt.NewSprite(transform,"Folded greaves",foldedLegs,Color.white,-6);
            bentLegs.transform.localPosition=Vector3.down*1.16f;
            duel=new KnightDuelArt(transform);
            PrepareMoonlight();
            KnightPose(0);
        }

        void OnDestroy()
        {
            if(bowed) Destroy(bowed);
            if(waterMaterial) Destroy(waterMaterial);
        }

        string KnightCue
        {
            get
            {
                if(vowTime>0) return "The Broken Oath    /    Watch the moonlight";
                if(Kneeling) return "Kneeling    /    Catch your breath. Only counters hurt him.";
                if(WaterBreaking) return "Cracking water    /    Move outside the ring!";
                if(eclipse!=0 && !guardBeat) return EclipseCue;
                if(step==Footwork.Flank && !aiming) return "Sidestep    /    Watch his blade";
                if(followThrough && !aiming) return "Blade up    /    Watch for the second wave";
                if(!aiming) return "Perfect guard  ["+HarborSettings.GuardHint+"]   >   Counter  ["+HarborSettings.AttackHint+"]";
                if(guardBeat) return "[ "+HarborSettings.GuardHint+" ]   Guard now!";
                if(wave) return descending ? (windup>crescent.Travel ? "Moonlight  2/2    /    Downward cut" :
                    "Falling wave    /    Guard on contact") :
                    (windup>crescent.Travel ? "Moonlight  1/2    /    Rising cut" :
                    "Rising wave    /    Guard on contact");
                if(punishing) return "Pursuit    /    Roll aside or guard";
                if(feint && duration-windup>.39f && windup>.22f) return "Feint    /    Wait for the downswing";
                if(heavy && windup>.24f) return "Moonfall    /    Wait for the downswing";
                if(windup>duration-echoLead) return "Watch the reflection    /    Wait for the strike";
                if(finalChain) return "Last stand    /    Guard at impact";
                string attack=vault ? "Plunge" : charge ? (moonlit ? "Moonrush" : "Rush") :
                    risingCut ? "Rising cut" : "Sweep";
                return attack+"    /    Guard at impact    /    Counters only";
            }
        }

        void Deflect()
        {
            if(Time.time<nextDeflect) return;
            nextDeflect=Time.time+.32f;
            voice.PlayOneShot(BossArt.Synth("buckler"),.25f);
            Vector2 point=(Vector2)transform.position+Vector2.up*.28f;
            InlandFade.Create(transform,BossArt.FineRing,point,Vector3.one*.47f,Vector3.one*1.6f,
                MoonBlue,HarborSettings.Flashes?.57f:.31f,.19f,-3);
        }

        // All generic damage, including multi-hit skills, goes to ReceiveHit.
        internal void AnswerParry(int damage)
        {
            if(!CounterOnly || !isActiveAndEnabled || damage<=0 || !HeroDefense.Instance ||
                !HeroDefense.Instance.ConsumeKnightParry(this)) return;
            if(ApplyHit(HarborProgress.KnightCounterDamage(damage),HitKind.Critical)<=0) return;
            HarborGame.RewardFirstCounter();
            DuelCounters++;
            voice.PlayOneShot(BossArt.Synth("blade clash"),.60f);
            if(health<=0) return;
            CombatJuice.KnightCounter(transform.position,hero.position);
            // Check HP after damage. The threshold riposte may also be the sixth,
            // before the next KnightTick starts the one-off vow.
            if(EncounterPhase==2) return;
            Guard.AddPressure(1);
            if(Guard.Pressure>=BossGuard.Capacity) Kneel();
        }

        void Kneel()
        {
            // Six counters earn a short breather, never a normal-damage window.
            ClearTelegraph();
            ready=Guard.Recovery(this,0);
            huntDrink=false;
            if(chain!=0) NextChain();
            step=Footwork.Approach;
            cracked=true;
            rising=1;
            Ripple(transform.position);
        }

        Vector2 KeepOnLanding(Vector2 at) => new Vector2(Mathf.Clamp(at.x,landing.xMin+.8f,landing.xMax-.8f),
            Mathf.Clamp(at.y,landing.yMin+1.04f,landing.yMax-.78f));

        // Spend the existing recovery on footwork. A miss always takes priority
        // over the planned step, including on the last hit of a chain.
        void PlanStep(Vector2 player,bool reset,bool missed)
        {
            stepFrom=transform.position;
            var away=stepFrom-player;
            stepTime=ready;
            step=missed ? Footwork.Pursuit : Footwork.Approach;
            if(combo[chain]==KnightMove.Waves && !missed)
            {
                ready=Mathf.Max(ready,finalChain?.17f:.26f);
                DrawBack(player);
                return;
            }
            if(missed || away.sqrMagnitude>9) return;
            var outward=away.sqrMagnitude>.001f ? away.normalized : -aim;
            var side=Vector2.Perpendicular(outward)*(cast%4<2?1:-1);
            if(combo[chain] is KnightMove.Flank or KnightMove.Sweep or KnightMove.Rise)
            {
                Flank(player);
                return;
            }
            if(moonlit && charge)
            {
                // Plant on the flank we reached so the return cut comes from the opposite side.
                float sideX=outward.x<0 ? -1 : 1;
                step=Footwork.Sidestep;
                stepTo=KeepOnLanding(player+new Vector2(sideX*1.94f,.24f));
                if(Mathf.Abs(stepTo.x-player.x)<.85f) stepTo=KeepOnLanding(stepFrom+side*1.18f);
                return;
            }
            if(combo[chain]==KnightMove.Plunge)
            {
                step=Footwork.Retreat;
                stepTo=KeepOnLanding(stepFrom+outward*Mathf.Min(2.15f,ready*9));
                if((stepTo-stepFrom).sqrMagnitude>.36f) return;
            }
            else if(!reset && !vault && cast%2!=0) return;

            // Skirt the hero, choosing the open side at a wall. Do not cross
            // through them or move the next warning after it has been locked.
            step=Footwork.Sidestep;
            float distance=Mathf.Min(1.85f,ready*7.6f);
            Vector2 end=KeepOnLanding(stepFrom+side*distance);
            if((end-stepFrom).sqrMagnitude<distance*distance*.64f)
                end=KeepOnLanding(stepFrom-side*distance);
            stepTo=end;
        }

        void Advance(float dt,Vector2 at,Vector2 player,float speed)
        {
            Vector2 next=at,delta=player-at;
            if(step==Footwork.Flank)
            {
                float t=Mathf.SmoothStep(0,1,1-ready/stepTime);
                next=Vector2.Lerp(Vector2.Lerp(stepFrom,flankBend,t),Vector2.Lerp(flankBend,stepTo,t),t);
            }
            else if(step==Footwork.Retreat || step==Footwork.Sidestep)
                next=Vector2.Lerp(stepFrom,stepTo,Mathf.SmoothStep(0,1,1-ready/stepTime));
            else if(delta.magnitude>1.49f)
            {
                float pace=step==Footwork.Pursuit ? (finalChain ? 21f : Frenzy ? 17f : moonlit ? 15f : 12f) :
                    finalChain ? 13f : Frenzy ? 10.6f : moonlit ? 9.2f : 5.35f;
                next=KeepOnLanding(Vector2.MoveTowards(at,player,Mathf.Min(dt*speed*pace,delta.magnitude-1.35f)));
            }
            next=BossBody.Advance(solidBody,next,out _);
            transform.position=next;
            if(Mathf.Abs(player.x-next.x)>.1f) facingLeft=player.x<next.x;
            walking=(next-at).sqrMagnitude>.000001f;
            float previous=stride;
            stride+=Vector2.Distance(at,next)/2.45f;
            if((int)(previous*2)!=(int)(stride*2)) Ripple(next);
        }

        // Only the body rises. The contact shadow and the actual hit stay on
        // the floor. The water samples this same path a fraction of a beat early.
        Vector2 GroundAt(float remaining)
        {
            if(vault) return Vector2.Lerp(origin,touchdown,Mathf.SmoothStep(0,1,1-remaining/FlightTime));
            return charge ? Vector2.Lerp(origin,impact,1-remaining/RushTime) : origin;
        }

        float Lift(float remaining)
        {
            if(!vault || !aiming) return 0;
            float t=Mathf.Clamp01(1-remaining/FlightTime);
            return 4*t*(1-t)*1.27f;
        }

        void NextChain(bool opening=false)
        {
            chain=0;
            combo.Roll(moonlit,Frenzy,finalChain,opening);
        }

        void KnightTick(float dt,Vector2 at,Vector2 player,float speed)
        {
            walking=false;
            sinceStrike+=dt;
            // React to the start of a real drink once, never to a button press.
            // The vow and a guard break are earned opportunities to heal.
            bool sipping=HeroDefense.Instance && HeroDefense.Instance.Drinking;
            if(sipping && !drinking && !Kneeling && vowTime<=0) huntDrink=true;
            drinking=sipping;
            if(!moonlit && EncounterPhase==2)
            {
                BeginMoonlight();
            }
            if(vowTime>0)
            {
                VowPose(dt,player);
                return;
            }
            if(moonlit) WatchFooting(dt,player);
            if(WaterBreaking)
            {
                BreakWater(dt,player);
                KnightPose(dt);
                return;
            }
            if(!aiming)
            {
                if(Desperate && !finalChain && eclipse==0 && !CommittedPair) StartLastFury();
                if(huntDrink && !followThrough && !Kneeling && eclipse==0)
                {
                    ready=Mathf.Min(ready,.08f);
                    step=Footwork.Pursuit;
                }
                ready-=dt;
                if(!Kneeling && !followThrough) Advance(dt,at,player,speed);
                if(ready<=0 && !Kneeling) SelectStrike(player,dt);
            }
            if(aiming && wave) TickWave(dt,player);
            else if(aiming)
            {
                windup=Mathf.Max(0,windup-dt);
                if(windup<=HeroDefense.PerfectWindow) SignalGuard();
                float progress=1-windup/duration;
                if(vault && !airborne && windup<=FlightTime)
                {
                    airborne=true;
                    solidBody.enabled=false;
                    Ripple(origin);
                    voice.PlayOneShot(BossArt.Synth("whoosh"),.29f);
                }
                if (charge) RushTo(GroundAt(windup));
                else if (vault) transform.position=GroundAt(windup);
                // Both markers stay in world space. The water and the armored body
                // read the same locked endpoints, even when the player rolls away.
                warning.transform.position=charge ? (origin+impact)*.5f : impact;
                warning.color=InlandCombat.A(hue,.18f+.22f*progress);
                if(charge)
                {
                    nearCap.transform.position=origin;
                    farCap.transform.position=impact;
                    nearCap.color=farCap.color=warning.color;
                }
                if(vault) landingRing.transform.position=impact;
                dial.transform.position=impact;
                dial.transform.localScale=Vector3.one*(guardBeat ? radius*2 : radius*2*(1-progress));
                if(windup<=0) KnightImpact(player);
            }
            KnightPose(dt);
        }

        void Telegraph(Vector2 player,float dt)
        {
            origin=transform.position;
            aim=(player-origin).normalized;
            if(aim.sqrMagnitude<.1f) aim=facingLeft ? Vector2.left : Vector2.right;
            cast++;
            rushStopped=false;
            guardBeat=airborne=false;
            var move=eclipse switch
            {
                1 => KnightMove.Rush, 2 => KnightMove.Return,
                3 => KnightMove.Rise, 4 => KnightMove.Waves,
                _ => combo[chain]
            };
            punishing=huntDrink && !followThrough && eclipse==0;
            if(punishing) huntDrink=false;
            bool pursuing=step==Footwork.Pursuit || punishing;
            wave=followThrough || (!pursuing && move==KnightMove.Waves);
            vault=!pursuing && move==KnightMove.Plunge;
            charge=!wave && !vault && (pursuing || (player-origin).sqrMagnitude>8 ||
                move==KnightMove.Rush || move==KnightMove.Return);
            feint=!charge && move==KnightMove.Feint;
            heavy=feint || (!charge && move==KnightMove.Moonfall);
            risingCut=!charge && (move==KnightMove.Rise || (move==KnightMove.Flank && cast%2==0));
            echoLead=moonlit?.34f:0;
            if(followThrough && Mathf.Abs(aim.x)>.001f) facingLeft=aim.x<0;
            strikeLeft=facingLeft;
            returnCut=charge && move==KnightMove.Return;
            if(wave) { BeginWave(player); return; }
            // A missed swing leads into a longer chase. Lock the entire lane
            // once, so a second sidestep still works and the reflection is honest.
            float overrun=punishing ? 3.8f : pursuing ? 3.2f : moonlit ? 1.86f : 1.1f;
            impact=vault ? KeepOnLanding(player) : charge ?
                KeepOnLanding(origin+aim*Mathf.Max(Vector2.Distance(origin,player)+overrun,2.6f)) : origin+aim*.94f;
            if(vault)
            {
                // From close range clear the hero and turn in the air. Choose
                // both the landing and the facing now, never during the leap.
                float side=facingLeft?1:-1;
                touchdown=KeepOnLanding(impact+new Vector2(1.29f*side,.18f));
                var across=KeepOnLanding(impact+new Vector2(-1.29f*side,.18f));
                if(Mathf.Abs(touchdown.x-impact.x)<.85f ||
                    ((touchdown-origin).sqrMagnitude<2.56f && Mathf.Abs(across.x-impact.x)>.85f))
                    touchdown=across;
                strikeLeft=touchdown.x>impact.x;
            }
            if(charge && (impact-origin).sqrMagnitude<1f)
            {
                charge=false;
                impact=origin+aim*.94f;
            }
            float lead=eclipse==1 ? 1.46f : eclipse!=0 ? .62f : punishing ? .57f : feint ? (finalChain?.90f:Frenzy?.98f:moonlit?1.06f:1.16f) :
                heavy ? (finalChain?.75f:Frenzy?.84f:.94f) :
                vault ? (finalChain?.68f:Frenzy?.72f:moonlit?.77f:.98f) :
                finalChain?.62f:Frenzy?.66f:moonlit?.68f:charge?.8f:.89f;
            // Telegraph also ticks on this frame. Even a drink punish must
            // leave room for another press after the 0.70 s guard lockout.
            duration=windup=Mathf.Max(lead,.75f-sinceStrike+dt);
            radius=charge?LaneRadius:vault?1.62f:2.14f;
            hue=charge?MoonBlue:vault?Violet:new Color(1,.55f,.27f);
            dial.color=Color.Lerp(hue,Color.white,.5f);
            warning.sprite=charge?BossArt.Square:BossArt.Disc;
            var lane=impact-origin;
            warning.transform.rotation=charge ? Quaternion.Euler(0,0,Mathf.Atan2(lane.y,lane.x)*Mathf.Rad2Deg) : Quaternion.identity;
            warning.transform.localScale=charge ? new Vector3(lane.magnitude,2*radius,1) : Vector3.one*2*radius;
            nearCap.enabled=farCap.enabled=charge;
            landingRing.enabled=vault;
            if(vault) landingRing.transform.localScale=Vector3.one*(2*radius);
            aiming=warning.enabled=dial.enabled=true;
            voice.PlayOneShot(BossArt.Synth(heavy?"shield strike":charge?"blip":vault?"handbell":"buckler"),.38f);
        }

        void ClearTelegraph()
        {
            nearCap.enabled=farCap.enabled=landingRing.enabled=aiming=warning.enabled=dial.enabled=false;
            moonlight.Clear();
            if (airborne && health>0)
            {
                transform.position=BossBody.Land(solidBody,transform.position,origin,landing);
                solidBody.enabled=true;
            }
            airborne=false;
        }

        void KnightImpact(Vector2 player)
        {
            ClearTelegraph();
            facingLeft=strikeLeft;
            var lane=impact-origin;
            bool Hit(Vector2 pos)
            {
                float u=charge ? Mathf.Clamp01(Vector2.Dot(pos-origin,lane)/lane.sqrMagnitude) : 1;
                return (pos-(origin+lane*u)).sqrMagnitude<=radius*radius;
            }
            int damage=moonlit?3:2;
            new HarborParty.Strike().Test(damage,Hit);
            FinishStrike(player,!Hit(player),damage);
        }

        void FinishStrike(Vector2 player,bool missed,int damage)
        {
            sinceStrike=0;
            int guards=HeroDefense.Instance ? HeroDefense.Instance.PerfectGuards : 0;
            // A normal block starts the hero's usual one-second immunity.
            // End it before the next guard window (fastest pair is 0.75s apart).
            if(!missed) PlayerHealth.Instance.ResolveHit(damage,transform,true,recoveryLimit:.55f);
            if(!this || !isActiveAndEnabled) return;
            parried=HeroDefense.Instance && HeroDefense.Instance.PerfectGuards>guards;
            if(parried) DuelGuards++;
            voice.PlayOneShot(BossArt.Synth(wave?"moon breath":charge?"splash":vault||heavy?"thud":"whoosh"),.58f);
            var angle=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);
            if(wave)
            {
                InlandFade.Create(transform.parent,BossArt.FineRing,impact,Vector3.one*.38f,
                    Vector3.one*1.83f,MoonBlue,HarborSettings.Flashes?.68f:.34f,.26f,-7);
            }
            else if(charge)
            {
                for(int i=1;i<=3;i++) Ripple(Vector2.Lerp(origin,impact,.25f*i));
            }
            else if(vault)
            {
                Ripple(touchdown);
                InlandFade.Create(transform.parent,BossArt.FineRing,impact,Vector3.one*.52f,Vector3.one*radius*2,
                    Violet,HarborSettings.Flashes?.76f:.4f,.21f,-7);
            }
            else
            {
                InlandFade.Create(transform.parent,BossArt.CounterWave,impact,Vector3.one*2,Vector3.one*radius*2,
                    moonlit ? MoonBlue : CandleGold,HarborSettings.Flashes?.8f:.46f,.24f,-7,rotation:angle);
            }
            BossArt.Burst(transform.parent,impact,hue,CandleGold,HarborSettings.Flashes?15:7,1,4,.04f,.12f,.34f,0,.64f,false,-6);
            recoil=.32f;
            if(eclipse!=0)
            {
                ContinueEclipse(player);
                return;
            }
            // Both waves belong to one move. Even a dodged opening wave gets
            // the return stroke. Each crest locks a fresh line and guard cue.
            if(wave && !descending)
            {
                followThrough=true;
                ready=.12f;
                step=Footwork.Approach;
                return;
            }
            followThrough=false;
            bool reset=++chain>=combo.Count;
            if(reset) NextChain();
            ready=finalChain ? .09f : reset && !missed ? (Frenzy?.16f:moonlit?.20f:.43f) :
                Frenzy?.11f:moonlit?.12f:.14f;
            PlanStep(player,reset,missed);
        }

        void Ripple(Vector2 at)
        {
            InlandFade.Create(transform.parent,BossArt.FineRing,at+Vector2.down*1.14f,
                new Vector3(.48f,.12f,1),new Vector3(2.65f,.69f,1),MoonBlue,.5f,.52f,-17);
        }

        // Body and reflection share the animation clock. The delayed cut holds
        // its wind-up longer without stretching the final, parryable swing.
        KnightMotion.Frame ActionPose(float remaining)
        {
            if(aiming && eclipse==1 && remaining>RushTime)
                return KnightMotion.At(Clip.Moonfall,.5f*Mathf.Clamp01((duration-remaining)/.55f));
            if(wave) return WavePose(remaining);
            if(heavy)
            {
                if(feint && remaining>.22f)
                {
                    // Start down, check the blade above the shoulder, lift again.
                    // The dial and sound still signal only the real strike.
                    float t=duration-remaining;
                    // Hold the checked cut for a full frame even at 20 fps.
                    float blade=t<.32f ? .5f*t/.32f : t<.43f ? Mathf.Lerp(.5f,.76f,(t-.32f)/.11f) :
                        Mathf.Lerp(.76f,.5f,(t-.48f)/.15f);
                    return KnightMotion.At(Clip.Moonfall,blade);
                }
                // Hold the raised blade still. Only the final 0.22 s is the drop.
                float lift=Mathf.Clamp01((duration-remaining)/.43f);
                return KnightMotion.At(Clip.Moonfall,remaining>.22f ? .5f*lift : .5f+.5f*(1-remaining/.22f));
            }
            if(vault)
            {
                float progress=remaining>FlightTime ? .2f*(duration-remaining)/(duration-FlightTime) :
                    .2f+.8f*(1-remaining/FlightTime);
                return KnightMotion.At(Clip.Vault,progress);
            }
            if(charge)
            {
                if(remaining>RushTime) return KnightMotion.At(Clip.Coil,(duration-remaining)/(duration-RushTime));
                if(returnCut) return KnightMotion.At(Clip.ReturnCut,1-remaining/RushTime);
                var thrust=aim.y>.55f ? Clip.DriveHigh : aim.y<-.55f ? Clip.DriveLow : Clip.Drive;
                return KnightMotion.At(thrust,1-remaining/RushTime);
            }

            const float cut=.22f;
            return KnightMotion.At(risingCut?Clip.RisingCut:Clip.Sweep,remaining>cut ? .5f*(duration-remaining)/(duration-cut) :
                .5f+.5f*(1-remaining/cut));
        }

        KnightMotion.Frame RecoveryPose(out bool left,out bool turning)
        {
            left=facingLeft;
            turning=false;
            if(WaterBreaking)
                return KnightMotion.At(Clip.Moonfall,.5f+.5f*Mathf.Clamp01((RiftWarning-riftTime)/.34f));
            if(step==Footwork.Flank && walking)
                return KnightMotion.At(Clip.Step,Mathf.Repeat(stride,1));
            float elapsed=.32f-recoil;
            if(followThrough) return WavePose(-elapsed);
            if(strikeLeft!=facingLeft && elapsed<.11f)
            {
                left=elapsed<.065f ? strikeLeft : facingLeft;
                if(elapsed>=.025f)
                {
                    turning=true;
                    return KnightMotion.At(Clip.Turn,1-Mathf.Abs(elapsed-.065f)/.044f);
                }
            }
            // Hold contact for a few frames before recoiling or planting a foot.
            if(recoil>0 && elapsed<.045f) return ActionPose(0);
            if(step==Footwork.Retreat) return KnightMotion.At(Clip.Retreat,1-ready/stepTime);
            if(parried && recoil>0 && elapsed<.125f && step!=Footwork.Sidestep)
                return KnightMotion.At(Clip.Rebound,(elapsed-.045f)/.08f);
            if(walking) return KnightMotion.At(Clip.Step,Mathf.Repeat(stride,1));
            if(recoil>0) return KnightMotion.At(Clip.Rebound,elapsed/.32f);
            return default;
        }

        void DrawKnight(SpriteRenderer sprite,float remaining,bool mirrored)
        {
            bool left=facingLeft,turning=false;
            var pose=aiming ? ActionPose(remaining) : RecoveryPose(out left,out turning);
            if(aiming && vault && remaining<=.39f) left=strikeLeft;
            float sign=left?-1:1;
            float lift=Lift(remaining);
            Vector2 offset=Vector2.up*.22f;
            if(pose.sprite) sprite.sprite=pose.sprite;
            else
            {
                sprite.sprite=ferryArt.idle[(int)(Time.time*9)%8];
                offset.x=sign*14*FerryStage.PixelSize;
            }
            sprite.flipX=left;
            if(mirrored)
            {
                if(aiming) offset+=GroundAt(remaining)-(Vector2)transform.position;
                offset.x+=.052f*Mathf.Sin(Time.time*7);
                offset.y=Mathf.Max(landing.yMin+.52f-transform.position.y,offset.y-1.93f-lift*.56f);
                sprite.transform.localScale=new Vector3(FerryStage.Scale,FerryStage.Scale*.56f,1);
                sprite.color=new Color(.36f,.86f,1,aiming?.89f:.52f);
            }
            else
            {
                offset.y+=lift;
                visor.enabled=!turning;
                visor.transform.localPosition=pose.sprite ? offset+new Vector2(pose.eye.x*sign,pose.eye.y) :
                    new Vector2(.19f*sign,1.075f);
                fracture.enabled=cracked && !turning;
                fracture.transform.localPosition=visor.transform.localPosition+Vector3.up*.05f;
            }
            sprite.transform.localPosition=offset;
        }

        void KnightPose(float dt)
        {
            body.color=blink>0 && HarborSettings.Flashes ? MoonBlue : Color.white;
            recoil=Mathf.Max(0,recoil-dt);
            if(!Kneeling) rising=Mathf.Max(0,rising-dt*6);
            bentLegs.enabled=locket.enabled=rising>0;
            reflection.enabled=moonlit && rising<=0;
            shade.transform.localScale=new Vector3(1.84f,.39f,1)*(1-.26f*Lift(windup));
            body.transform.localScale=restingScale;
            body.transform.localRotation=Quaternion.identity;
            if(moonlit) UpdateMoonlight();
            if(rising>0)
            {
                float sign=facingLeft?-1:1;
                body.sprite=bowed;
                bentLegs.flipX=body.flipX=facingLeft;
                body.transform.localPosition=new Vector2(0,-.38f*rising);
                body.transform.localRotation=Quaternion.Euler(0,0,-19*sign*rising);
                visor.enabled=fracture.enabled=true;
                visor.transform.localPosition=body.transform.localPosition+body.transform.localRotation*new Vector3(.09f*sign,1.46f,0);
                fracture.transform.localPosition=visor.transform.localPosition+Vector3.up*.06f;
                locket.transform.localPosition=new Vector2((.39f+.037f*Mathf.Sin(Time.time*6))*sign,.52f);
                locket.transform.localScale=Vector3.one*(.38f+.024f*Mathf.Sin(Time.time*7));
                return;
            }
            DrawKnight(body,windup,false);
            if(moonlit)
            {
                float dim=eclipse==1 ? Mathf.Clamp01((duration-windup)*1.7f) : eclipse>1 ? 1 : 0;
                ferryArt.Eclipse=Mathf.MoveTowards(ferryArt.Eclipse,dim,dt*2.8f);
                duel.Tick(dt,visor,finalChain,step==Footwork.Flank && walking,body);
            }
            if(moonlit) DrawKnight(reflection,windup-echoLead,true);
        }
    }
}
