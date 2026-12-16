using UnityEngine;

namespace Cinderport
{
    public sealed partial class WayfarerEnemy
    {
        const float RiftRadius=1.65f, RiftWarning=1.28f;
        Vector2 stillPoint, riftPoint, flankBend;
        float stillTime, riftTime, riftCooldown;
        int eclipse;
        bool eclipseUsed;
        KnightDuelArt duel;
        internal int DuelGuards { get; private set; }
        internal int DuelCounters { get; private set; }
        internal bool LastFury => finalChain && isActiveAndEnabled;

        // The second crest and both halves of a dash own their places in the
        // sequence. Only choose a new pattern between complete moves.
        bool CommittedPair => followThrough || combo[chain]==KnightMove.Return ||
            (chain>0 && combo[chain-1]==KnightMove.Waves);
        bool WaterBreaking => riftTime>0;

        void WatchFooting(float dt,Vector2 player)
        {
            riftCooldown=Mathf.Max(0,riftCooldown-dt);
            if((player-stillPoint).sqrMagnitude>1 || eclipse!=0 || WaterBreaking)
            {
                stillPoint=player;
                stillTime=0;
            }
            else stillTime+=dt;
        }

        void SelectStrike(Vector2 player,float dt)
        {
            if(moonlit && eclipse==0 && !CommittedPair && !huntDrink && step!=Footwork.Flank)
            {
                if(!eclipseUsed && !Desperate && health*100<=maximum*35)
                {
                    eclipseUsed=true;
                    eclipse=1;
                    step=Footwork.Approach;
                    stillTime=0;
                    voice.PlayOneShot(BossArt.Synth("bell peal"),.54f);
                }
                else if(step!=Footwork.Pursuit && stillTime>=3.2f && riftCooldown<=0)
                {
                    // Use an independent, fixed ground marker. No parry cue.
                    riftPoint=player;
                    riftTime=RiftWarning;
                    step=Footwork.Approach;
                    walking=false;
                    duel.Rift(riftPoint,RiftRadius,0);
                    voice.PlayOneShot(BossArt.Synth("frost chord"),.44f);
                    return;
                }
            }
            Telegraph(player,dt);
        }

        void BreakWater(float dt,Vector2 player)
        {
            riftTime=Mathf.Max(0,riftTime-dt);
            if(WaterBreaking)
            {
                duel.Rift(riftPoint,RiftRadius,1-riftTime/RiftWarning);
                return;
            }
            duel.Break(riftPoint,RiftRadius);
            voice.PlayOneShot(BossArt.Synth("splash"),.75f);
            if((player-riftPoint).sqrMagnitude<=RiftRadius*RiftRadius)
                PlayerHealth.Instance.ResolveHit(2,transform,false,recoveryLimit:.55f);
            riftCooldown=6.2f;
            stillTime=0;
            stillPoint=player;
            ready=.11f;
        }

        // A genuine curved step around the hero, followed by a fresh tell.
        // Select the open side once, including with the hero against a rail.
        void Flank(Vector2 player)
        {
            var away=stepFrom-player;
            Vector2 facing=PlayerController.Instance.AttackFacing;
            if(facing.sqrMagnitude<.01f)
                facing=PlayerController.Instance.FacingLeft ? Vector2.left : Vector2.right;
            facing.Normalize();
            var side=Vector2.Perpendicular(facing);
            Vector2 OpenSide(Vector2 axis)
            {
                var a=KeepOnLanding(player+axis*3.45f);
                var b=KeepOnLanding(player-axis*3.45f);
                return (a-player).sqrMagnitude>(b-player).sqrMagnitude ? axis : -axis;
            }
            side=OpenSide(side);
            stepTo=KeepOnLanding(player-facing*1.69f);
            if((stepTo-player).sqrMagnitude<1 || (stepTo-stepFrom).sqrMagnitude<1)
            {
                // If already behind the hero, cross to the other shoulder.
                if(away.sqrMagnitude>.2f) side=OpenSide(Vector2.Perpendicular(away.normalized));
                stepTo=KeepOnLanding(player+side*1.72f);
            }
            Vector2 middle=away.normalized+(stepTo-player).normalized;
            if(middle.sqrMagnitude>.4f) side=middle.normalized;
            flankBend=KeepOnLanding(player+side*3.45f);
            step=Footwork.Flank;
            ready=stepTime=finalChain?.28f:moonlit?.34f:.41f;
            Ripple(stepFrom);
            voice.PlayOneShot(BossArt.Synth("trail wind"),.38f);
        }

        void ContinueEclipse(Vector2 player)
        {
            // First two cuts cross the hero. Turn back for the rising slash,
            // then make space for one large crescent, never a second wave.
            if(eclipse==4)
            {
                eclipse=0;
                ready=.14f;
                PlanStep(player,false,false);
                return;
            }
            eclipse++;
            ready=.09f;
            step=Footwork.Approach;
            if(eclipse==4)
            {
                ready=.30f;
                DrawBack(player);
            }
        }

        string EclipseCue => eclipse switch
        {
            1 => "Eclipse    /    Three cuts, then a crescent",
            2 => "Eclipse    /    Return cut    2 / 3",
            3 => "Eclipse    /    Final cut    3 / 3",
            _ => "Eclipse    /    Guard the great crescent"
        };

        void StartLastFury()
        {
            finalChain=true;
            NextChain(true);
            ready=Mathf.Min(ready,.09f);
            step=Footwork.Pursuit;
            duel.Fracture(fracture,visor.transform.position);
            voice.PlayOneShot(BossArt.Synth("shield strike"),.68f);
            voice.PlayOneShot(BossArt.Synth("moon breath"),.53f);
        }

        void EndDuelEffects()
        {
            if(ferryArt) ferryArt.Eclipse=0;
            duel?.Hide();
        }
    }
}
