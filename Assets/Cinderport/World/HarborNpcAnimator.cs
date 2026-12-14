using UnityEngine;
using UnityEngine.Rendering;

namespace Cinderport
{
    // The home marker, physics body and shadow stay grounded. A walk advances
    // with distance covered, including when the walker slows down for a corner.
    [DisallowMultipleComponent]
    internal sealed class HarborNpcAnimator : MonoBehaviour
    {
        // Left edge, gap, right edge and ankle height measured in pixels from
        // the lower left of each resident's original sprite. The remaining hem,
        // satchel, oar, ropes and other props stay attached to the coat.
        readonly struct Boots
        {
            internal readonly int left, gap, right, ankle;
            internal Boots(int l,int m,int r,int h) { left=l; gap=m; right=r; ankle=h; }
        }
        static readonly Boots[] Cuts = {
            new Boots(140,202,248,16),new Boots(117,169,214,16),new Boots(118,171,220,16),new Boots(90,149,201,18),
            new Boots(134,182,229,18),new Boots(120,172,222,18),new Boots(105,164,222,16),new Boots(121,168,213,17),
            new Boots(115,165,213,22),new Boots(120,172,221,20),new Boots(120,169,216,20),new Boots(112,163,211,20),
            new Boots(146,195,245,16),new Boots(121,178,232,19),new Boots(112,165,219,16),new Boots(104,159,214,16),
            new Boots(132,184,239,18),new Boots(116,173,229,18),new Boots(118,175,231,22),new Boots(119,175,228,18),
            new Boots(126,186,243,22),new Boots(124,178,233,19),new Boots(98,155,214,19),new Boots(115,171,227,19),
            new Boots(138,188,241,23),new Boots(132,190,248,27),new Boots(112,169,225,19),new Boots(101,154,209,19),
            new Boots(148,205,259,29),new Boots(105,165,225,31),new Boots(127,181,236,29),new Boots(116,171,228,29),
            new Boots(153,201,249,14),new Boots(120,180,239,29),new Boots(111,168,226,20),new Boots(119,174,231,23),
            new Boots(131,185,239,21),new Boots(115,169,226,23),new Boots(124,176,225,21),new Boots(111,166,221,21),
            new Boots(115,181,236,22),new Boots(118,174,228,19),new Boots(105,162,218,22),new Boots(104,161,212,24),
            new Boots(130,187,242,22),new Boots(126,175,224,21),new Boots(94,151,206,18),new Boots(102,153,203,18)
        };

        SpriteRenderer actor;
        Sprite still;
        Sprite[] frames;
        Transform shadow, figure, front, back;
        Vector3 natural, shadowScale, frontAt, backAt;
        readonly Sprite[] parts=new Sprite[5];
        readonly SpriteRenderer[] motes=new SpriteRenderer[2];
        readonly Vector2[] dustAt=new Vector2[2];
        float dustAge=1, phase, hold, hello;
        bool nearby;
        int person;
        Vector2 last;
        internal bool Walking => hold>0;
        internal float Cycle => phase;

        internal void Bind(int id, SpriteRenderer source, Transform foot, Sprite[] customFrames)
        {
            person=id;
            actor=source;
            still=actor.sprite;
            natural=transform.localScale;
            shadow=foot;
            shadowScale=foot.localScale;
            last=foot.position;
            if(customFrames!=null && customFrames.Length>=2 && System.Array.TrueForAll(customFrames,x=>x))
                frames=customFrames;
        }

        Transform Part(int index,string label,int x,int y,int width,int height,int order)
        {
            var rect=still.rect;
            var crop=new Rect(rect.x+x,rect.y+y,width,height);
            var piece=Sprite.Create(still.texture,crop,Vector2.zero,still.pixelsPerUnit,0,SpriteMeshType.FullRect);
            piece.hideFlags=HideFlags.DontSave;
            parts[index]=piece;
            var renderer=BossArt.NewSprite(figure,label,piece,actor.color,actor.sortingOrder+order);
            renderer.sharedMaterial=actor.sharedMaterial;
            renderer.sortingLayerID=actor.sortingLayerID;
            renderer.transform.localPosition=(new Vector2(x,y)-still.pivot)/still.pixelsPerUnit;
            return renderer.transform;
        }

        bool MakeFigure()
        {
            if (!still || still.packed || (uint)person>=Cuts.Length) return false;
            var cut=Cuts[person];
            int w=Mathf.RoundToInt(still.rect.width),h=Mathf.RoundToInt(still.rect.height);
            // Never assume that replacement art has the layout of the original.
            if (w!=(person<24?338:346) || h!=(person<12?301:person<24?322:person<36?329:323)) return false;
            if (!TryGetComponent(out SortingGroup group)) group=gameObject.AddComponent<SortingGroup>();
            group.sortingLayerID=actor.sortingLayerID;
            group.sortingOrder=actor.sortingOrder;
            figure=new GameObject("Walking pose").transform;
            figure.SetParent(transform,false);
            Part(0,"Coat",0,cut.ankle,w,h-cut.ankle,0);
            Part(1,"Left hem",0,0,cut.left,cut.ankle,0);
            Part(2,"Right hem",cut.right,0,w-cut.right,cut.ankle,0);
            back=Part(3,"Back boot",cut.left,0,cut.gap-cut.left,cut.ankle+9,-2);
            front=Part(4,"Front boot",cut.gap,0,cut.right-cut.gap,cut.ankle+9,-1);
            backAt=back.localPosition;
            frontAt=front.localPosition;
            return true;
        }

        internal void Pose(Vector2 at, bool lookLeft, bool close)
        {
            float dt=Time.deltaTime;
            var delta=at-last;
            float distance=delta.magnitude;
            last=at;
            if (Mathf.Abs(delta.x)>.0005f || !nearby || close) actor.flipX=lookLeft;
            if (close && !nearby) hello=.26f;
            nearby=close;
            hello=Mathf.Max(0,hello-dt);
            float before=phase;
            bool wasWalking=Walking;
            if (distance>.0001f && distance<.68f && !close)
            {
                hold=.074f;
                phase=Mathf.Repeat(phase+distance/.68f,1);
                if ((before<.5f)!=(phase<.5f)) KickDust(at);
            }
            else hold=close ? 0 : Mathf.Max(0,hold-dt);

            float rise=0;
            if (Walking)
            {
                if (frames!=null)
                    actor.sprite=frames[(int)(phase*frames.Length)%frames.Length];
                else if (figure || MakeFigure())
                {
                    actor.forceRenderingOff=true;
                    if (!figure.gameObject.activeSelf) figure.gameObject.SetActive(true);
                    figure.localScale=new Vector3(lookLeft?-1:1,1,1);
                    float step=phase*2;
                    bool first=step<1;
                    float t=first?step:step-1;
                    float lift=Mathf.Sin(Mathf.PI*t);
                    rise=.029f*lift;
                    // Keep the supporting boot planted while the other clears
                    // the ground, passes it and comes down heel first.
                    float reach=(t-.5f)*.189f;
                    var swing=new Vector3(reach,.075f*lift-rise,0);
                    var plant=new Vector3(-reach,-rise,0);
                    back.localPosition=backAt+(first?swing:plant);
                    front.localPosition=frontAt+(first?plant:swing);
                }
            }
            else if (wasWalking)
            {
                if (figure) figure.gameObject.SetActive(false);
                actor.forceRenderingOff=false;
                actor.sprite=still;
            }
            if (hello>0) rise+=.034f*Mathf.Sin(Mathf.PI*hello/.26f);
            float breath=Walking?0:.011f*Mathf.Sin(2.5f*Time.time+person);
            transform.localScale=new Vector3(natural.x,natural.y*(1+breath),natural.z);
            transform.position=new Vector3(at.x,at.y+rise,transform.position.z);
            shadow.position=at;
            shadow.localScale=shadowScale*(1-rise*2);
            UpdateDust(dt);
        }

        void KickDust(Vector2 at)
        {
            if (!actor.isVisible && !actor.forceRenderingOff || !Camera.main) return;
            var cameraPos=Camera.main.transform.position;
            if (Mathf.Abs(at.x-cameraPos.x)>18 || Mathf.Abs(at.y-cameraPos.y)>9) return;
            dustAge=0;
            for (int i=0;i<2;i++)
            {
                if(!motes[i]) motes[i]=BossArt.NewSprite(shadow.parent,"Footstep",BossArt.Square,Color.clear,-23);
                dustAt[i]=at+new Vector2((i==0?-.14f:.14f),.014f);
                motes[i].enabled=true;
            }
        }

        void UpdateDust(float dt)
        {
            if (dustAge>=.23f) return;
            dustAge+=dt;
            float f=Mathf.Min(1,dustAge/.23f);
            for (int i=0;i<2;i++)
            {
                var mote=motes[i];
                mote.enabled=f<1;
                mote.color=new Color(.97f,.80f,.54f,.56f*(1-f));
                mote.transform.position=dustAt[i]+new Vector2((i==0?-.11f:.11f)*f,.1f*f);
                mote.transform.localScale=Vector3.one*((i==0?.061f:.045f)*(1-.64f*f));
            }
        }

        void OnDestroy()
        {
            foreach(var sprite in parts) if(sprite) Destroy(sprite);
            foreach(var mote in motes) if(mote) Destroy(mote.gameObject);
        }
    }
}
