using UnityEngine;

namespace Cinderport
{
    public sealed partial class WayfarerEnemy
    {
        FerryStage ferryArt;
        Rect landing;
        SpriteRenderer reflection, visor, fracture, locket, bentLegs, nearCap, farCap;
        Material waterMaterial;
        internal bool CounterOnly => ferryArt;
        bool moonlit, facingLeft, cracked, guardBeat, pursuing;
        float nextDeflect;
        int chain;
        bool Frenzy => health*5<=maximum;
        float steps, echoLead, rising;
        const float LaneRadius=.79f, RushTime=.22f;
        static readonly Color MoonBlue=new Color(.32f,.9f,1);
        static readonly Color CandleGold=new Color(1,.78f,.34f);
        static Sprite fissure, foldedLegs, pendant;
        Sprite bowed;

        internal void BeginKnight(ExplorationStage map,FerryStage art,Transform target,System.Action<int> won)
        {
            ferryArt=art;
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
                if(Guard.Open) return "Kneeling    /    Catch your breath. Only counters hurt him.";
                if(!aiming) return "Perfect guard  ["+HarborSettings.GuardHint+"]   >   Counter  ["+HarborSettings.AttackHint+"]";
                if(guardBeat) return "[ "+HarborSettings.GuardHint+" ]   Guard now!";
                string attack=windup>duration-echoLead ? "Watch the reflection" : charge ? "Rush" : "Sweep";
                return attack+"    /    Perfect guard at impact    /    Counters only";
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
            if(ApplyHit(HarborProgress.KnightCounterDamage(damage),HitKind.Critical)<=0 || health<=0) return;
            Guard.AddPressure(1);
            voice.PlayOneShot(BossArt.Synth("chime"),.44f);
            if(Guard.Pressure<BossGuard.Capacity) return;
            // Six counters earn a short breather, never a normal-damage window.
            nearCap.enabled=farCap.enabled=aiming=warning.enabled=dial.enabled=false;
            ready=Guard.Recovery(this,0);
            chain=0;
            pursuing=false;
            cracked=true;
            rising=1;
            Ripple(transform.position);
        }

        Vector2 KeepOnLanding(Vector2 at) => new Vector2(Mathf.Clamp(at.x,landing.xMin+.8f,landing.xMax-.8f),
            Mathf.Clamp(at.y,landing.yMin+1.04f,landing.yMax-.78f));

        void KnightTick(float dt,Vector2 at,Vector2 player,float speed)
        {
            if(!moonlit && EncounterPhase==2)
            {
                moonlit=true;
                ferryArt.Dim(true);
                reflection.enabled=true;
                voice.PlayOneShot(BossArt.Synth("handbell"),.45f);
                Ripple(at);
            }
            if(!aiming)
            {
                ready-=dt;
                if(!Guard.Open)
                {
                    var delta=player-at;
                    if(Mathf.Abs(delta.x)>.1f) facingLeft=delta.x<0;
                    if(delta.magnitude>1.49f)
                    {
                        float pace=pursuing ? 12f : moonlit ? 6.8f : 5.35f;
                        float advance=Mathf.Min(dt*speed*pace,delta.magnitude-1.35f);
                        transform.position=KeepOnLanding(Vector2.MoveTowards(at,player,advance));
                        steps+=dt;
                        if(steps>.23f) { steps=0; Ripple(at); }
                    }
                }
                if(ready<=0) Telegraph(player);
            }
            if(aiming)
            {
                windup=Mathf.Max(0,windup-dt);
                if(!guardBeat && windup<=HeroDefense.PerfectWindow)
                {
                    guardBeat=true;
                    dial.color=CandleGold;
                    voice.PlayOneShot(BossArt.Synth("buckler"),.42f);
                }
                float progress=1-windup/duration;
                bool rush=charge && windup<RushTime;
                if(rush) transform.position=Vector2.Lerp(origin,impact,1-windup/RushTime);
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
                dial.transform.position=impact;
                dial.transform.localScale=Vector3.one*(guardBeat ? radius*2 : radius*2*(1-progress));
                if(windup<=0) KnightImpact(player);
            }
            KnightPose(dt);
        }

        void Telegraph(Vector2 player)
        {
            origin=transform.position;
            aim=(player-origin).normalized;
            if(aim.sqrMagnitude<.1f) aim=facingLeft ? Vector2.left : Vector2.right;
            cast++;
            chain++;
            guardBeat=false;
            charge=(player-origin).sqrMagnitude>8 || (moonlit ? cast%5 is 1 or 2 or 4 : cast%3 is 1 or 2);
            // A missed swing leads into a longer chase. Lock the entire lane
            // once, so a second sidestep still works and the reflection is honest.
            float overrun=pursuing ? 3.2f : 1.1f;
            impact=charge ? KeepOnLanding(origin+aim*Mathf.Max(Vector2.Distance(origin,player)+overrun,2.6f)) :
                origin+aim*.94f;
            if(charge && (impact-origin).sqrMagnitude<1f)
            {
                charge=false;
                impact=origin+aim*.94f;
            }
            echoLead=moonlit?.34f:0;
            // A delayed cut breaks the rhythm. Fast pairs still leave enough
            // time for a fresh guard press after the 0.7s anti-mash interval.
            bool delayed=cast%4==3;
            duration=windup=delayed ? (moonlit?.96f:1.11f) : Frenzy?.68f : moonlit?.72f : charge?.8f:.89f;
            radius=charge?LaneRadius:2.14f;
            hue=charge?MoonBlue:new Color(1,.55f,.27f);
            dial.color=Color.Lerp(hue,Color.white,.5f);
            warning.sprite=charge?BossArt.Square:BossArt.Disc;
            var lane=impact-origin;
            warning.transform.rotation=charge ? Quaternion.Euler(0,0,Mathf.Atan2(lane.y,lane.x)*Mathf.Rad2Deg) : Quaternion.identity;
            warning.transform.localScale=charge ? new Vector3(lane.magnitude,2*radius,1) : Vector3.one*2*radius;
            nearCap.enabled=farCap.enabled=charge;
            aiming=warning.enabled=dial.enabled=true;
            voice.PlayOneShot(BossArt.Synth(charge?"blip":"buckler"),.38f);
        }

        void KnightImpact(Vector2 player)
        {
            nearCap.enabled=farCap.enabled=aiming=warning.enabled=dial.enabled=false;
            var lane=impact-origin;
            bool Hit(Vector2 pos)
            {
                float u=charge ? Mathf.Clamp01(Vector2.Dot(pos-origin,lane)/lane.sqrMagnitude) : 1;
                return (pos-(origin+lane*u)).sqrMagnitude<=radius*radius;
            }
            int damage=moonlit?3:2;
            new HarborParty.Strike().Test(damage,Hit);
            pursuing=!Hit(player);
            // A normal block starts the hero's usual one-second immunity.
            // End it before the next guard window (fastest pair is ~0.79s apart).
            if(!pursuing) PlayerHealth.Instance.ResolveHit(damage,transform,true,recoveryLimit:.55f);
            if(!this || !isActiveAndEnabled) return;
            voice.PlayOneShot(BossArt.Synth(charge?"splash":"whoosh"),.58f);
            var angle=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);
            if(charge)
            {
                for(int i=1;i<=3;i++) Ripple(Vector2.Lerp(origin,impact,.25f*i));
            }
            else
            {
                InlandFade.Create(transform.parent,BossArt.CounterWave,impact,Vector3.one*2,Vector3.one*radius*2,
                    CandleGold,HarborSettings.Flashes?.8f:.46f,.24f,-7,rotation:angle);
            }
            BossArt.Burst(transform.parent,impact,hue,CandleGold,HarborSettings.Flashes?15:7,1,4,.04f,.12f,.34f,0,.64f,false,-6);
            recoil=.32f;
            bool reset=chain>=(Frenzy?6:moonlit?5:3);
            ready=reset && !pursuing ? (moonlit?.28f:.43f) : Frenzy?.11f:.14f;
            if(reset) chain=0;
        }

        void Ripple(Vector2 at)
        {
            InlandFade.Create(transform.parent,BossArt.FineRing,at+Vector2.down*1.14f,
                new Vector3(.48f,.12f,1),new Vector3(2.65f,.69f,1),MoonBlue,.5f,.52f,-17);
        }

        // Idle slices are 100 pixels wide, thrusts 180. Keep the pivot on the
        // armor, not midway between the heel and the moving sword tip.
        void DrawKnight(SpriteRenderer sprite,float remaining,bool mirrored)
        {
            float reach=charge?RushTime:.15f;
            int frame=aiming ? Mathf.Clamp((int)(8*(duration-remaining)/(duration-reach)),0,8) :
                recoil>0 ? 8+(int)(8*(1-recoil/.32f)) : -1;
            sprite.sprite=frame<0 ? ferryArt.idle[(int)(Time.time*9)%8] : ferryArt.attack[frame];
            sprite.flipX=facingLeft;
            float x=(frame<0?14:frame>=8 && frame<14?30:frame>=4 && frame<8?58:54)*(facingLeft?-1:1)*FerryStage.Scale/16;
            var offset=new Vector2(x,.22f);
            if(mirrored)
            {
                float preview=aiming && echoLead>0 ? Mathf.Clamp01((reach+echoLead-windup)/reach) : 0;
                Vector2 lead=Vector2.Lerp(origin,impact,preview)-(Vector2)transform.position;
                if(aiming) offset+=lead;
                offset.x+=.052f*Mathf.Sin(Time.time*7);
                offset.y=Mathf.Max(landing.yMin+.52f-transform.position.y,offset.y-1.93f);
                sprite.transform.localScale=new Vector3(FerryStage.Scale,FerryStage.Scale*.56f,1);
                sprite.color=new Color(.36f,.86f,1,aiming?.89f:.52f);
            }
            else
            {
                visor.enabled=frame<8 || frame>=14;
                visor.transform.localPosition=new Vector3((frame>=4&&frame<8?.06f:.19f)*(facingLeft?-1:1),1.075f,0);
                fracture.enabled=cracked && visor.enabled;
                fracture.transform.localPosition=visor.transform.localPosition+Vector3.up*.05f;
            }
            sprite.transform.localPosition=offset;
        }

        void KnightPose(float dt)
        {
            body.color=blink>0 && HarborSettings.Flashes ? MoonBlue : Color.white;
            recoil=Mathf.Max(0,recoil-dt);
            if(!Guard.Open) rising=Mathf.Max(0,rising-dt*6);
            bentLegs.enabled=locket.enabled=rising>0;
            reflection.enabled=moonlit && rising<=0;
            body.transform.localScale=restingScale;
            body.transform.localRotation=Quaternion.identity;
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
            if(moonlit) DrawKnight(reflection,windup-echoLead,true);
        }
    }
}
