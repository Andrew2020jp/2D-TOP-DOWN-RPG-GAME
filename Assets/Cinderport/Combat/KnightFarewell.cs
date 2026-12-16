using UnityEngine;

namespace Cinderport
{
    public sealed partial class WayfarerEnemy
    {
        internal const float FarewellDuration=3.05f;
        Vector2 lastStand, staggerEnd;
        float lastLift;
        SpriteRenderer farewellLight;

        // Stop being a combatant immediately. Keep only the rig until the
        // victory page takes over, even if the return wave was already armed.
        void BeginFarewell()
        {
            enabled=false;
            GetComponent<CircleCollider2D>().enabled=false;
            ClearTelegraph();
            followThrough=false;
            reflection.enabled=true;
            bentLegs.enabled=locket.enabled=false;
            lastStand=transform.position;
            lastLift=Mathf.Max(0,body.transform.localPosition.y-.22f);
            Vector2 away=Apart(lastStand,hero.position);
            if(Mathf.Abs(away.x)>.05f) facingLeft=away.x>0;
            staggerEnd=KeepOnLanding(lastStand+away*.86f);
            staggerEnd.x=Mathf.Clamp(staggerEnd.x,landing.xMin+1.45f,landing.xMax-1.45f);
            ferryArt.Plant(staggerEnd+Vector2.up*.22f,facingLeft);
            farewellLight=BossArt.NewSprite(transform,"Locket light",BossArt.SoftDisc,CandleGold,-3);
            farewellLight.enabled=false;
            // The blade sheds the last of its moonlight on the killing blow.
            BossArt.Burst(transform,body.transform.position,MoonBlue,Color.white,
                HarborSettings.Flashes?16:7,1.4f,4,.04f,.11f,.42f,0,.23f,false,-3);
        }

        internal void FarewellPose(float before,float t)
        {
            float sign=facingLeft?-1:1;
            float stumble=Mathf.SmoothStep(0,1,t/.39f);
            transform.position=Vector2.Lerp(lastStand,staggerEnd,stumble);
            // Plant at .58, settle on the knee at .85, then let go.
            float poseTime=t<.58f ? .45f*t/.58f : t<.88f ? .45f+.18f*(t-.58f)/.30f :
                t<1.34f ? .63f+.13f*(t-.88f)/.46f : .76f+.24f*(t-1.34f)/.46f;
            float ash=Mathf.InverseLerp(1.8f,2.65f,t);
            var frame=ash>0 ? KnightMotion.Dissolve(ash) : KnightMotion.At(KnightMotion.Clip.Farewell,poseTime);
            body.sprite=reflection.sprite=frame.sprite;
            body.flipX=reflection.flipX=facingLeft;
            body.transform.localPosition=Vector3.up*(.22f+lastLift*(1-stumble));
            body.color=Color.Lerp(Color.white,MoonBlue,ash*.72f);
            reflection.transform.localPosition=new Vector2(.04f*Mathf.Sin(t*8),
                Mathf.Max(landing.yMin+.52f-transform.position.y,-1.71f));
            reflection.transform.localScale=new Vector3(FerryStage.Scale,FerryStage.Scale*.56f,1);
            reflection.color=InlandCombat.A(MoonBlue,.58f*(1-ash));
            shade.color=InlandCombat.A(shade.color,.44f*(1-ash));

            float fire=1-Mathf.InverseLerp(.38f,1.03f,t);
            visor.enabled=fracture.enabled=fire>0;
            visor.color=InlandCombat.A(Color.white,fire);
            fracture.color=InlandCombat.A(MoonlightArt.Ember,fire);
            visor.transform.localPosition=body.transform.localPosition+(Vector3)MirrorPoint(frame.eye,facingLeft);
            fracture.transform.localPosition=visor.transform.localPosition+Vector3.up*.05f;

            float gold=Mathf.InverseLerp(.94f,1.28f,t)*(1-Mathf.InverseLerp(2.38f,2.72f,t));
            locket.enabled=farewellLight.enabled=gold>0;
            locket.transform.localPosition=body.transform.localPosition+(Vector3)MirrorPoint(frame.hand,facingLeft)
                +Vector3.up*(.27f*ash-.09f);
            locket.transform.localScale=Vector3.one*.34f;
            locket.color=InlandCombat.A(CandleGold,gold);
            farewellLight.transform.localPosition=locket.transform.localPosition;
            farewellLight.transform.localScale=Vector3.one*(1.1f+.42f*ash);
            farewellLight.color=InlandCombat.A(CandleGold,gold*(HarborSettings.Flashes?.65f:.32f));

            if(before<.58f && t>=.58f)
            {
                voice.PlayOneShot(BossArt.Synth("buckler"),.34f);
                Ripple(transform.position+Vector3.right*(1.29f*sign));
            }
            if(before<.88f && t>=.88f)
            {
                voice.PlayOneShot(BossArt.Synth("thud"),.28f);
                Ripple(transform.position);
            }
            if(before<1.8f && t>=1.8f)
            {
                voice.PlayOneShot(BossArt.Synth("moon breath"),.44f);
                ferryArt.RevealBlade();
                ferryArt.Dim(false);
            }
            // Emit from the moving dissolve edge, independently of frame rate.
            int first=Mathf.FloorToInt(Mathf.InverseLerp(1.8f,2.65f,before)*9);
            for(int i=first;i<Mathf.FloorToInt(ash*9);i++)
            {
                Vector2 at=staggerEnd+new Vector2(sign*.22f,-1+i*.22f);
                BossArt.Burst(transform,at,MoonBlue,Color.white,HarborSettings.Flashes?7:3,
                    .36f,1.68f,.03f,.085f,.63f,-.45f,.39f,false,-2);
            }
            if(before<2.42f && t>=2.42f) Ripple(transform.position);
        }
    }
}
