using UnityEngine;

namespace Cinderport
{
    // A detail on the road, not a gate or a quest stage. Visiting again
    // after Linn's reply changes what hangs from the far end of the silk.
    [DisallowMultipleComponent]
    public sealed class CrossingBells : MonoBehaviour
    {
        [SerializeField] SpriteRenderer nearBell, farBell;
        AudioSource voice;
        Quaternion nearRest, farRest;
        bool ringing;
        int beat;
        float elapsed, lastHit;

        internal Vector2 Reach => (Vector2)nearBell.transform.position + Vector2.down*.76f;
        internal bool Paired => farBell.enabled;

        void Awake()
        {
            if (!nearBell || !farBell) { enabled=false; return; }
            nearRest=nearBell.transform.localRotation;
            farRest=farBell.transform.localRotation;
            farBell.enabled=false;
            voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
        }

        internal void SetReply(bool replied) => farBell.enabled=replied;

        internal void Ring()
        {
            if (ringing || !isActiveAndEnabled) return;
            ringing=true;
            beat=0;
            elapsed=0;
            Strike();
        }

        void Strike()
        {
            lastHit=elapsed;
            voice.pitch=beat==0 ? .93f : 1.17f;
            voice.PlayOneShot(BossArt.Synth("chime"),beat==0 ? .49f : .36f);
            // Keep the call and both replies readable with sound muted.
            var origin = beat==0 ? nearBell : farBell;
            var color = beat==0 ? new Color(1,.83f,.39f) : new Color(.55f,1,.87f);
            InlandFade.Create(transform,BossArt.Ring,origin.bounds.center,
                Vector3.one*.45f,Vector3.one*1.4f,color,HarborSettings.Flashes ? .82f : .44f,.52f,10);
            beat++;
        }

        void Update()
        {
            if (!ringing || Time.deltaTime<=0) return;
            elapsed+=Time.deltaTime;
            if (Paired && (beat==1 && elapsed>=1.15f || beat==2 && elapsed>=1.73f)) Strike();
            float t=elapsed-lastHit;
            // A quick tug, then let the weight of the clapper settle.
            float angle=34f*Mathf.Sin(t*17f)*Mathf.Exp(-4.2f*t);
            nearBell.transform.localRotation=nearRest*Quaternion.Euler(0,0,beat==1 ? angle : 0);
            farBell.transform.localRotation=farRest*Quaternion.Euler(0,0,beat>1 ? -angle : 0);
            if (t<1.05f || Paired && beat<3) return;
            ringing=false;
            nearBell.transform.localRotation=nearRest;
            farBell.transform.localRotation=farRest;
            if (HarborGame.Blocked || !PlayerHealth.Instance || PlayerHealth.Instance.isDead) return;
            HarborGame.Instance.Notify(Paired ? "Two notes in reply. The bell swings against the wind." :
                "One note. A strand of silk runs into the hedge.");
        }
    }
}
