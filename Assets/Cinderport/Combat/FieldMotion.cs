using UnityEngine;

namespace Cinderport
{
    internal static partial class HarborArt
    {
        // F01-F04 and S01-S03. Each sheet has four columns and two rows.
        // Keep the shell/torso pinned to the same point even as a claw, wing
        // or flame reaches beyond it. Coordinates refer to the full PNG.
        readonly struct Pose
        {
            readonly int x,y,ppu;
            public Pose(int x,int y,int ppu) { this.x=x; this.y=y; this.ppu=ppu; }
            public Sprite Cut(string sheet,int cell)
            {
                int column=cell%4;
                var rect=new RectInt(column*1774/4,cell<4?0:443,
                    (column+1)*1774/4-column*1774/4,cell<4?443:444);
                return Slice(sheet,cell,rect,rect.height/(float)ppu,
                    (rect.yMax-y)/(float)rect.height,(x-rect.x)/(float)rect.width);
            }
        }

        static readonly string[] FieldSheets={
            "MoteTurtleMoves","CoalCounterMoves", "JellyCrabMoves","TideCounterMoves",
            "RunnerGullMoves","ShoalCounterMoves", "WispMoves"
        };
        static readonly Pose[][] Anchors={
            new[]{new Pose(233,225,340),new Pose(677,232,340),new Pose(1101,223,338),new Pose(1556,225,341),
                  new Pose(227,222,340),new Pose(658,225,342),new Pose(1142,211,343),new Pose(1536,230,335)},
            new[]{new Pose(236,654,316),new Pose(674,659,312),new Pose(1107,635,322),new Pose(1555,659,313),
                  new Pose(236,655,320),new Pose(662,648,316),new Pose(1092,647,314),new Pose(1536,659,316)},
            new[]{new Pose(226,225,368),new Pose(669,261,369),new Pose(1042,211,367),new Pose(1549,209,363),
                  new Pose(223,234,366),new Pose(653,206,365),new Pose(1147,228,367),new Pose(1559,230,366)},
            new[]{new Pose(238,652,316),new Pose(679,656,323),new Pose(1124,655,320),new Pose(1552,654,318),
                  new Pose(219,668,301),new Pose(679,659,308),new Pose(1105,665,305),new Pose(1542,663,302)},
            new[]{new Pose(221,224,353),new Pose(665,225,350),new Pose(1095,216,354),new Pose(1547,221,351),
                  new Pose(236,224,349),new Pose(675,216,346),new Pose(1092,220,350),new Pose(1543,212,346)},
            new[]{new Pose(222,620,286),new Pose(676,624,284),new Pose(1112,640,288),new Pose(1550,618,287),
                  new Pose(226,623,285),new Pose(678,602,283),new Pose(1102,634,284),new Pose(1548,623,286)},
            new[]{new Pose(231,223,296),new Pose(669,222,300),new Pose(1154,229,301),new Pose(1543,213,298),
                  new Pose(226,662,296),new Pose(668,666,297),new Pose(1059,664,299),new Pose(1557,674,300)}
        };
        static readonly Sprite[][] fieldMoves=new Sprite[7][];
        internal static Sprite[] FieldMoves(int family)
        {
            var frames=fieldMoves[family];
            if(frames!=null && frames[0]) return frames;
            frames=new Sprite[8];
            for(int i=0;i<frames.Length;i++)
            {
                bool wisp=family==6;
                int sheet=wisp?6:(family/2)*2+i/4;
                int cell=wisp?i:(family%2)*4+i%4;
                frames[i]=Anchors[family][i].Cut(FieldSheets[sheet],cell);
            }
            return fieldMoves[family]=frames;
        }
    }

    public sealed partial class WayfarerEnemy
    {
        const float RecoveryTime=.34f;
        Sprite fieldIdle;
        Sprite[] fieldFrames;
        Vector2 lastStep;
        float gait,fieldRecovery;
        bool reach,hasAttacked;
        int fieldFamily => seaActor ? id+3 : id;

        void PrepareFieldMove()
        {
            // Longer leaps start tucked into the shell. At a steady distance,
            // alternate attacks while keeping the actual aim and timing intact.
            float distance=Vector2.Distance(origin,impact);
            reach=hasAttacked ? !reach : distance>=2.55f;
            hasAttacked=true;
        }

        void LateUpdate()
        {
            if(ChapterBoss || !body || !hero || HarborGame.Blocked || health<=0 ||
                !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            Vector2 here=transform.position;
            if(!fieldIdle)
            {
                fieldIdle=body.sprite;
                fieldFrames=HarborArt.FieldMoves(fieldFamily);
                lastStep=here;
                gait=Mathf.Repeat(GetInstanceID()*.37f,4);
            }
            float dt=Time.deltaTime;
            float step=Vector2.Distance(here,lastStep);
            lastStep=here;
            bool stunned=EnemyStatus.StunnedOn(this);
            float h=flowing ? .14f : 0;
            float lean=0;
            Sprite pose=fieldIdle;
            if(fleeing) body.flipX=true;
            // Keep the striking frame legible even during a flurry of player hits.
            bool striking=aiming ? windup<=(flowing ? .115f : .24f) : fieldRecovery>RecoveryTime*.72f;
            if(stunned || blink>0 && !striking)
            {
                pose=fieldFrames[7];
                lean=-.055f;
                fieldRecovery=Mathf.Max(0,fieldRecovery-dt);
            }
            else if(aiming || fieldRecovery>0)
            {
                Vector2 aim=impact-origin;
                if(Mathf.Abs(aim.x)>.01f) body.flipX=seaActor ? aim.x<0 : aim.x>0;
                int move=reach ? 4 : 0;
                float launch=flowing ? .115f : .24f;
                if(aiming)
                {
                    float length=defeated==null ? windDuration : duration;
                    float load=Mathf.Clamp01((length-windup)/(length-launch));
                    pose=fieldFrames[move+(windup<=launch ? 2 : load<.25f ? 0 : 1)];
                    float spring=Mathf.Clamp01(1-windup/launch);
                    lean=-.083f*load+.18f*spring;
                    h+=(flowing ? .12f : -.04f)*load+.11f*Mathf.Sin(spring*Mathf.PI);
                }
                else
                {
                    float k=1-fieldRecovery/RecoveryTime;
                    pose=fieldFrames[move+(k<.29f ? 2 : 3)];
                    lean=.1f*(1-k);
                    h-=.065f*Mathf.Sin(k*Mathf.PI);
                    fieldRecovery=Mathf.Max(0,fieldRecovery-dt);
                }
            }
            else
            {
                // Gulls beat their wings in place. Steps of grounded enemies
                // advance by distance, so a blocked crab doesn't run on the spot.
                float frequency=fieldFamily==5 ? 10 : flowing || fieldFamily==6 ? 5.5f : 1.6f;
                gait=Mathf.Repeat(gait+dt*frequency+Mathf.Min(step,.24f)*(fleeing ? 5 : 2.3f),4);
                int frame=(int)gait;
                if(fieldFamily==5)
                    pose=frame==0 ? fieldIdle : fieldFrames[frame==2?0:4];
                else if(frame==1 || frame==3)
                    pose=fieldFrames[frame==1?0:4];
                h+=(flowing || fieldFamily==6 ? .074f : .034f)*Mathf.Sin(gait*Mathf.PI*.5f);
            }
            body.sprite=pose;
            body.transform.localPosition=new Vector3((body.flipX!=seaActor?1:-1)*lean,h,0);
        }
    }
}
