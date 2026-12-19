using System.Collections.Generic;
using UnityEngine;
using static Cinderport.WatchWater;

namespace Cinderport
{
    // The current material is shared with later visits. Only this fight's
    // renderer receives the storm. The foam dies with the whale, even on skip.
    internal sealed class WatchStorm : MonoBehaviour
    {
        static readonly int Storm=Shader.PropertyToID("_WatchStorm");
        const int Width=416, Height=96;
        readonly List<Vector2> feet=new List<Vector2>(12);
        SpriteRenderer current;
        MaterialPropertyBlock properties;
        WatchWater spray;
        Vector2 origin;
        float strength, surgeAt=-10, epicentre;
        int frame=-1;

        internal void Rig(SpriteRenderer water,Vector2 quay)
        {
            current=water;
            properties=new MaterialPropertyBlock();
            var landmarks=transform.parent ? transform.parent.Find("Local landmarks") : null;
            if(!landmarks) return;
            origin=quay+new Vector2(-Width*.5f/Scale,6.5f);
            foreach(Transform prop in landmarks)
            {
                if(prop.name!="Drowned arcade" || !prop.TryGetComponent<SpriteRenderer>(out var arch)) continue;
                // Both supports have a broad plinth just above the sprite's foot.
                var bounds=arch.bounds;
                for(int side=-1;side<=1;side+=2)
                    feet.Add((new Vector2(bounds.center.x+side*bounds.size.x*.306f,
                        bounds.min.y+.068f*bounds.size.y)-origin)*Scale);
            }
            if(feet.Count>0) spray=Create(transform,"Arcade spray",Width,Height,-21);
        }

        internal void Surge(float time,float x)
        {
            surgeAt=time;
            epicentre=(x-origin.x)*Scale;
            frame=-1;
        }

        void Tint(float amount)
        {
            if(!current || strength==amount) return;
            strength=amount;
            current.GetPropertyBlock(properties);
            properties.SetFloat(Storm,amount);
            current.SetPropertyBlock(properties);
        }

        void OnDisable() => Tint(0);

        internal void Draw(float time,float amount)
        {
            Tint(amount);
            if(!spray) return;
            // Counter the motion of the parent even between texture updates.
            spray.transform.position=origin+new Vector2(Width,Height)*(.5f/Scale);
            float age=time-surgeAt;
            if(amount<=0 || age>=1.65f) { spray.Layer.enabled=false; return; }
            int tick=Mathf.FloorToInt(age*30);
            if(frame==tick) return;
            frame=tick;
            spray.Clear();
            for(int i=0;i<feet.Count;i+=2) Swell(feet[i],feet[i+1],tick/30f);
            for(int i=0;i<feet.Count;i++)
            {
                var foot=feet[i];
                float t=tick/30f-.22f-Mathf.Abs(foot.x-epicentre)*.00185f;
                if(t<=0 || t>=.88f) continue;
                int seed=i*37+Mathf.FloorToInt(surgeAt*13);
                float size=.7f+Seed(seed)*.35f;
                float fall=t/.88f;
                spray.Splash(foot.x,foot.y,-22,35*size,fall,seed,7);
                spray.Splash(foot.x,foot.y,20,29*size,fall,seed+9,6);
                spray.Ripple(foot.x,foot.y,6+19*fall,2+5*fall,time,Fade(Ice,1-fall));
            }
            spray.Show((HarborSettings.Flashes ? .81f : .57f)*Mathf.Min(1,amount*2));
        }

        // One swell runs along the arcade. It passes through each opening
        // but meets the piers first, where the two plumes rise.
        void Swell(Vector2 left,Vector2 right,float age)
        {
            for(int x=(int)left.x-16;x<=right.x+16;x++)
            {
                float t=age-.22f-Mathf.Abs(x-epicentre)*.00185f;
                if(t<-.22f || t>.54f) continue;
                float edge=Mathf.Clamp01(1+Mathf.Min(x-left.x,right.x-x)/16);
                float run=Mathf.SmoothStep(0,1,(t+.22f)/.28f);
                float ebb=Mathf.SmoothStep(0,1,(t-.08f)/.46f);
                float chop=Noise(x*.21f+surgeAt+t*6);
                float swell=(run-ebb)*edge;
                float y=left.y-17+run*17-ebb*9+chop*3;
                float h=(7+7*Noise(x*.077f-t*2)+chop*3)*swell;
                for(int j=0;j<h;j++)
                {
                    float foam=Field(x*.49f,j*.58f-t*9);
                    float d=h-j;
                    var ink=d<1+foam*2 ? Foam : d<4+chop ? Ice :
                        foam>.74f ? Aqua : d<7 ? Teal : Blue;
                    spray.Dot(x,(int)y+j,Fade(ink,Mathf.Min(1,swell*2)*Mathf.Min(1,j*.32f)));
                }
            }
        }
    }
}
