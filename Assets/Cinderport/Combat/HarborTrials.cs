using UnityEngine;

namespace Cinderport
{
    public sealed partial class WayfarerEnemy
    {
        int trial=-1;
        Vector2 arena;
        SpriteRenderer[] zones;
        int zoneCount;
        bool dash;
        static readonly Sprite[] trialArt=new Sprite[3];
        internal int TrialPhase=>health*3>maximum*2?1:health*3>maximum?2:3;
        internal int TrialHealth=>health;
        internal void BeginKeeper(int floor,Vector2 at,Transform target,System.Action done,bool patrol=false)
        {
            Begin(floor%4,at,target,true);
            maximum=health=patrol ? 7+floor%4*3 : 24+floor%4*10;
            keeperDown=done;
            SetLife();
        }
        System.Action keeperDown;

        internal void BeginTrial(int kind,Vector2 at,Transform target,System.Action<int> win)
        {
            trial=kind; arena=at;
            BeginGuardian(2,at+Vector2.up,target,_=>win(kind));
            maximum=health=320+kind*28;
            body.sprite=TrialArt(kind);
            restingScale=body.transform.localScale=Vector3.one*2.9f;
            life.transform.localPosition=Vector3.up*1.65f;
            life.transform.localScale=new Vector3(3,.2f,1);
            hue=kind==0?new Color(1,.57f,.18f):kind==1?new Color(.72f,.45f,1):new Color(.44f,1,.54f);
            fill.color=hue;
            zones=new SpriteRenderer[7];
            for(int i=0;i<zones.Length;i++)
            {
                zones[i]=BossArt.NewSprite(transform,"Warning",BossArt.Disc,Color.clear,-21);
                zones[i].enabled=false;
            }
            ready=1.5f;
            SetLife();
        }
        Transform reveal;
        Coroutine entrance;

        internal void StartEntrance()
        {
            life.gameObject.SetActive(false);
            reveal=new GameObject("Sanctum entrance").transform;
            reveal.SetParent(transform,false);
            entrance=StartCoroutine(RevealGuardian());
        }

        internal void FinishEntrance()
        {
            if(entrance!=null) StopCoroutine(entrance);
            entrance=null;
            if(reveal) Destroy(reveal.gameObject);
            body.transform.localPosition=Vector3.zero;
            body.transform.localRotation=Quaternion.identity;
            body.color=Color.white;
        }

        System.Collections.IEnumerator RevealGuardian()
        {
            // World time stays paused until the player chooses Fight.
            var parts=new SpriteRenderer[18];
            for(int i=0;i<parts.Length;i++)
            {
                var sprite=trial==0 ? BossArt.Ellipse : trial==1 ? BossArt.Square :
                    i%3==0 ? HarborRebirthArt.ButterflyOpen : BossArt.Disc;
                parts[i]=BossArt.NewSprite(reveal,"Arrival",sprite,hue,-8);
            }
            voice.PlayOneShot(BossArt.Synth(trial==0?"splash":trial==1?"starlight":"handbell"),.55f);
            float elapsed=0;
            bool landed=false;
            while(reveal)
            {
                float t=Mathf.SmoothStep(0,1,elapsed/1.1f);
                float lift=trial==0 ? -1.45f : trial==1 ? 2.25f : -.6f;
                body.transform.localPosition=Vector3.up*(lift*(1-t)+.07f*Mathf.Sin(elapsed*3));
                body.transform.localRotation=Quaternion.Euler(0,0,trial==1 ? (1-t)*-45 : 0);
                body.color=Color.Lerp(new Color(.22f,.19f,.34f,.12f),Color.white,t);
                if(!landed && t>.84f)
                {
                    landed=true;
                    voice.PlayOneShot(BossArt.Synth(trial==0?"buckler":trial==1?"chime":"sizzle"),.4f);
                }
                for(int i=0;i<parts.Length;i++)
                {
                    var piece=parts[i].transform;
                    float phase=i*2.4f+elapsed;
                    float f=Mathf.Repeat(i*.618f+elapsed*.32f,1);
                    float fade=Mathf.Sin(f*Mathf.PI);
                    if(trial==0)
                    {
                        piece.localPosition=new Vector3(Mathf.Sin(i*4.3f)*(1.3f+f*2.7f),-1.1f+fade*.42f-f*.38f,0);
                        piece.localScale=new Vector3(.22f+f*.85f,.08f,1);
                        parts[i].color=new Color(.48f,.92f,1,fade*.82f);
                    }
                    else if(trial==1)
                    {
                        float radius=1.95f+(1-t)*2+i%3*.55f;
                        piece.localPosition=new Vector3(Mathf.Cos(phase)*radius,Mathf.Sin(phase)*radius*.62f,0);
                        piece.localRotation=Quaternion.Euler(0,0,45);
                        piece.localScale=Vector3.one*(.055f+.16f*fade);
                        parts[i].color=Color.Lerp(hue,Color.white,fade);
                    }
                    else
                    {
                        piece.localPosition=new Vector3((i%2==0?1:-1)*(1.4f+i%4*.46f)+Mathf.Sin(phase*2)*.36f,f*3.6f-1.62f,0);
                        piece.localScale=Vector3.one*(i%3==0 ? .92f : .14f);
                        parts[i].color=new Color(1,.96f,.65f,fade);
                    }
                }
                yield return null;
                elapsed+=Time.unscaledDeltaTime;
            }
        }

        internal static Sprite TrialArt(int kind)
        {
            if(trialArt[kind]) return trialArt[kind];
            string[] rows=kind==0 ? new[]{
                "       #######       ","     ##+yyyyy+##     ","    #+yy+++++yy+#    ","   #yy+#######+++#   ",
                "  ##y+#oo...oo#++##  "," #+++#oo....***#+++# "," #yy+#o....****#+yy# "," #+++#...****..#+++# ",
                "  ##++#..**...#++##  ","   #+++#######+++#   ","  ##yy+++++++++yy##  "," #+y##yy#####yy##y+# ",
                "#+++#.#++yyy++#.#+++#","#+++#.o#######o.#+++#"," #+# .o.ooooo.o. #+# ","  #  .o...*...o.  #  ",
                "    .o...***...o.    ","   o..o...*...o..o   ","  o  o..o...o..o  o  ","    o  o  .  o  o    "
            } : kind==1 ? new[]{
                "#                       #","##          *          ##","#o#        ***        #o#","#*o#      * y *      #o*#",
                " #*o##     ***     ##o*# "," #*ooo###   *   ###ooo*# ","  #o**..o#######o..**o#  ","  #.ooo....ooo....ooo.#  ",
                "   #..o.*.o***o.*.o..#   ","    #..o..*yyy*..o..#    ","     ##.oo.***.oo.##     ","       #..ooooo..#       ",
                "        ##..o..##        ","          #.o.#          ","           #o#           ","            .o#          ",
                "             .o#         ","             #o#         ","            #o#          ","           #*#           "
            } : new[]{
                "  +  +           +  +  ","  y  y  +     +  y  y  ","+ yy y  y     y  y yy +"," yy+yy yy     yy yy+yy ",
                "  yy *yy  + +  yy* yy  ","   yy*   *y*y*   *yy   ","     +yy*o***o*yy+     "," ##    #o**y**o#    ## ",
                " #*####*********####*# ","  #*ooo#*******#ooo*#  ","   ####**o***o**####   ","      #*##***##*#      ",
                "      #**o***o**#      ","       #*******#       ","      o#**###**#o      ","     oo*#*ooo*#*oo     ",
                "    o**oo#####oo**o    ","   oo*oo*******oo*oo   ","  o..oo*********oo..o  "," .  .ooo*******ooo.  . "
            };
            int w=rows[0].Length,h=rows.Length;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            Color32[] colors={new Color32(29,17,44,255),new Color32(219,127,59,255),new Color32(255,223,130,255),
                new Color32(254,251,220,255),kind==1?new Color32(167,100,255,255):new Color32(63,192,161,255),
                kind==1?new Color32(58,44,131,255):new Color32(22,84,94,255)};
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                int i=x<rows[y].Length ? "#+y*o.".IndexOf(rows[y][x]) : -1;
                texture.SetPixel(x,h-y-1,i<0 ? Color.clear : (Color)colors[i]);
            }
            texture.Apply(false,true);
            return trialArt[kind]=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,h);
        }
        void Zone(Vector2 point,float w,float h,bool circle)
        {
            var z=zones[zoneCount++];
            z.sprite=circle?BossArt.Disc:BossArt.Square;
            z.transform.position=point;z.transform.localScale=new Vector3(w,h,1);z.enabled=true;
        }
        void TrialTick(float dt,Vector2 at,Vector2 p,float speed)
        {
            int phase=TrialPhase-1;
            if(!aiming)
            {
                if(ready<=.35f) OpenToCounter=false;
                if(!OpenToCounter && (at-p).sqrMagnitude>5)
                    transform.position=BossBody.Advance(solidBody,Vector2.MoveTowards(at,p,dt*speed*(1.2f+phase*.45f)),out _);
                ready-=dt;
                if(ready>0) return;
                aiming=true; cast++; zoneCount=0;
                origin=at;impact=p;
                dash=trial==0 && cast%3!=0;
                duration=windup=1.28f-.15f*phase;
                if(dash)
                {
                    var line=impact-origin;
                    Zone((impact+origin)*.5f,line.magnitude+1.4f,1.4f,false);
                    zones[0].transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg);
                    for(int i=0;i<phase;i++) Zone(origin+Vector2.up*(i==0?2:-2),2,2,true);
                }
                else if(trial==0)
                {
                    zones[0].transform.rotation=Quaternion.identity;
                    Zone(at,5+phase,5+phase,true);
                }
                else if(trial==1)
                {
                    Zone(p,2.9f,2.9f,true);
                    for(int i=0;i<3+phase;i++)
                    {
                        float angle=cast+i*2*Mathf.PI/(3+phase);
                        Zone(p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*3.1f,2.2f,2.2f,true);
                    }
                }
                else
                {
                    for(int i=-1;i<=1;i++) Zone(new Vector2(p.x+4*i,arena.y),1.08f,10,false);
                    if(phase>=1 || cast%2==0) Zone(new Vector2(arena.x,p.y),16,1.1f,false);
                    if(phase==2) Zone(new Vector2(arena.x,p.y+(p.y>arena.y?-3:3)),16,1.1f,false);
                }
                BeginCast();
                voice.PlayOneShot(BossArt.Synth("blip"),.42f);
            }
            windup-=dt;
            bool hit=false;
            var strike = new HarborParty.Strike();
            for(int i=0;i<zoneCount;i++)
            {
                var z=zones[i];
                float urgency=Mathf.Clamp01(1-windup/duration);
                z.color=InlandCombat.A(Color.Lerp(hue,Color.white,urgency*urgency*.35f),.28f+.48f*urgency);
                if(windup>0) continue;
                bool InZone(Vector2 at)
                {
                    Vector2 local=z.transform.InverseTransformPoint(at);
                    return z.sprite==BossArt.Disc ? local.sqrMagnitude<.25f : Mathf.Abs(local.x)<.5f && Mathf.Abs(local.y)<.5f;
                }
                strike.Test(phase==2?3:2, InZone);
                hit |= InZone(p);
                z.enabled=false;
                BossArt.Burst(transform.parent,z.transform.position,hue,Color.white,12,1,3,.06f,.13f,.35f);
            }
            if(windup>0) return;
            if(dash) transform.position=BossBody.Advance(solidBody,impact,out _);
            ReleaseCast();
            if(hit) PlayerHealth.Instance.TakeDamage(phase==2?3:2,transform);
            voice.PlayOneShot(BossArt.Synth(trial==0?"splash":"thud"),.48f);
            OpenToCounter=phase!=2 || cast%2==0;
            ready=OpenToCounter ? Guard.Recovery(this,1.35f) : .32f;
            aiming=false;
        }
    }
}
