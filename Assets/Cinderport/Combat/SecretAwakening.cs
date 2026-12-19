using UnityEngine;

namespace Cinderport
{
    internal static partial class HarborArt
    {
        // Match the clock rim or the moth's collar, not the changing reach of
        // the claws and wings. Pivots are measured down from each cell's top.
        static readonly int[] SecretAnchor={344,319,319,307, 318,323,319,288};
        internal static Sprite[] SecretFrames(int foe)
        {
            var frames=new Sprite[4];
            for(int i=0;i<4;i++)
            {
                var rect=new RectInt(i%2*627,i/2*627,627,627);
                frames[i]=Slice(foe==0?"CopperRising":"MoonUnfolding",i,rect,
                    627f/(foe==0 ? 496 : 565),1-SecretAnchor[foe*4+i]/627f);
            }
            return frames;
        }
    }

    public sealed partial class WayfarerEnemy
    {
        Sprite[] waking;
        Sprite secretRest;
        float riseTime;
        bool uncaged;

        internal void WakeAtSeal()
        {
            secretRest=body.sprite;
            waking=HarborArt.SecretFrames(guardian);
        }

        // This plays on the arena floor during the existing opening grace
        // period, even after skipping the illustrated cut-in. No extra hit.
        bool StepFromSeal(float dt)
        {
            if(waking==null || riseTime>=.71f) return false;
            ready-=dt;
            riseTime+=dt;
            bool copper=guardian==0;
            float beat=copper ? .4f : .29f;
            float t=riseTime;
            body.sprite=t<.16f ? waking[0] : t<beat ? waking[1] :
                t<beat+.14f ? waking[2] : t<.67f ? waking[3] : secretRest;
            float lift=copper ? .19f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/beat)) :
                .52f*Mathf.Sin(Mathf.PI*t/.76f);
            body.transform.localPosition=Vector3.up*lift;
            if(!uncaged && t>=beat)
            {
                uncaged=true;
                var point=(Vector2)transform.position+Vector2.up*(copper ? -1.04f : .38f);
                voice.PlayOneShot(BossArt.Synth(copper?"buckler":"starlight"),.43f);
                BossArt.Burst(transform.parent,point,hue,copper ? Color.yellow : Color.cyan,
                    HarborSettings.Flashes ? 24 : 10,1.5f,4,.05f,.12f,.57f);
                InlandFade.Create(transform,BossArt.FineRing,point,
                    Vector3.one*.68f,new Vector3(5,copper?1.47f:4,1),hue,.36f,
                    HarborSettings.Flashes?.58f:.32f,-12);
            }
            return true;
        }

        void GuardianFrame(float progress)
        {
            if(waking==null) return;
            if(aiming)
            {
                // The hammer winds all the way up, the rush draws the claws
                // in. Moonfall folds both wings around the refuge.
                bool gather=charge || sanctuary;
                body.sprite=progress<.22f ? secretRest : progress<.78f ?
                    waking[gather?0:1] : waking[gather?3:2];
            }
            else if(recoil>.14f) body.sprite=waking[charge||sanctuary?3:2];
            else if(guardian==1)
            {
                int wing=Mathf.FloorToInt(Time.time*6)%6;
                body.sprite=wing==1?waking[1]:wing==4?waking[2]:wing==3||wing==5?waking[3]:secretRest;
            }
            else body.sprite=secretRest;
        }
    }
}
