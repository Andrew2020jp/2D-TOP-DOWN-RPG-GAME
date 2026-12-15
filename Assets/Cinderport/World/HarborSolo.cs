using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        // Keep the movement collider and camera target. The trial owns all temporary stats.
        internal static HarborWorld Solo => Current && Current.soloBody ? Current : null;
        internal int SoloId => Floor / 4;
        internal int SoloLife { get; private set; }
        internal int SoloMax => 14 + HarborGame.Instance.Progress.CompanionLevel(SoloId) + (SoloId == 0 ? 5 : 0);
        internal readonly float[] SoloReady = new float[2];
        SpriteRenderer soloBody, traveler;
        CompanionGait soloGait;
        Sprite[] soloWalk, soloStrike;
        Vector2 lastSoloPosition;
        float swingUntil, nextSwing, hurtUntil;
        bool facingLeft;
        HarborParty restingParty;
        AudioSource soloSound;
        int rescueWave;
        internal SpriteRenderer SoloSprite => soloBody;
        internal string SoloTask => SoloId == 0 ? "Protect the ferry crew" : SoloId == 1 ? "Trace the stars" : "Treat the patient";
        internal bool Rescuing => rescueWave > 0;

        void BeginSolo()
        {
            restingParty = HarborGame.Instance.Party;
            if (restingParty) restingParty.gameObject.SetActive(false);
            traveler = player.GetComponent<SpriteRenderer>();
            traveler.forceRenderingOff = true;
            soloSound = depthRoot.AddComponent<AudioSource>();
            soloSound.playOnAwake = false;
            soloWalk = HarborParty.LoadFrames(SoloId);
            soloStrike = HarborParty.LoadAttackFrames(SoloId);
            soloBody = BossArt.NewSprite(depthRoot.transform, HarborCompanions.All[SoloId].name,
                soloWalk[0], Color.white, traveler.sortingOrder);
            soloBody.sharedMaterial = traveler.sharedMaterial;
            soloBody.sortingLayerID = traveler.sortingLayerID;
            lastSoloPosition = player.position;
            soloGait = default;
            SoloLife = SoloMax;
            SoloReady[0] = SoloReady[1] = swingUntil = nextSwing = hurtUntil = 0;
            UpdateSolo();
        }

        void EndSolo()
        {
            if (traveler) traveler.forceRenderingOff = false;
            if (restingParty) restingParty.gameObject.SetActive(true);
            traveler = soloBody = null;
            restingParty = null;
            rescueWave = 0;
        }

        void UpdateSolo()
        {
            Vector2 pos = player.position;
            Vector2 step = pos - lastSoloPosition;
            lastSoloPosition = pos;
            soloGait.Advance(step.x, step.y, step.magnitude, Time.time);
            soloBody.transform.position = pos + Vector2.down * .44f;
            soloBody.enabled = traveler.enabled;
            soloBody.sortingOrder = traveler.sortingOrder;
            bool striking = Time.time < swingUntil && soloStrike.Length >= 3;
            soloBody.sprite = striking ? soloStrike[Mathf.Clamp(2-(int)((swingUntil-Time.time)*10),0,2)]
                : soloWalk[soloGait.Frame % soloWalk.Length];
            soloBody.flipX = striking ? facingLeft : soloGait.FlipX;
            soloBody.color = Time.time < hurtUntil - .38f ? new Color(1,.55f,.55f) : Color.white;
        }

        internal void SoloHurt(int damage)
        {
            if (Time.time < hurtUntil || damage <= 0) return;
            hurtUntil = Time.time + .65f;
            SoloLife = Mathf.Max(0, SoloLife - damage);
            if (SoloLife > 0) return;
            var game = HarborGame.Instance;
            Outside();
            game.Interface.Play();
            game.Interface.Notify("Back at the harbor. Your seals are safe. Retry at the glowing stone.");
        }

        // slot -1 is the basic attack. Slot 2 is always passive.
        internal void SoloCast(int slot)
        {
            if (!InlandCombat.CanAct || slot < -1 || slot > 1 || Time.time < nextSwing ||
                (slot >= 0 && Time.time < SoloReady[slot])) return;
            var game = HarborGame.Instance;
            var p = game.Progress;
            int id = SoloId, level = p.CompanionLevel(id), passive = p.CompanionRank(id,2);
            int rank = slot < 0 ? 0 : p.CompanionRank(id,slot);
            bool heal = id == 2 && slot == 0;
            bool aid = heal && Rescuing && Vector2.Distance(player.position,DepthPoint(2)) < 2.5f;
            float range = slot == 1 ? 4.4f : id == 0 ? (slot == 0 ? 3 : 2.1f) : id == 1 ? 7.8f : 5;
            Vector2 at = player.position;
            WayfarerEnemy nearest = null;
            float distance = range;
            var enemies = depthRoot.GetComponentsInChildren<WayfarerEnemy>();
            foreach (var foe in enemies)
            {
                float d = Vector2.Distance(at,foe.transform.position);
                if (d > distance || !ArmoryStrike.Visible(at,foe.GetComponent<Collider2D>(),foe)) continue;
                nearest = foe;
                distance = d;
            }
            if (heal && !aid && SoloLife == SoloMax) { game.Notify("Already at full health."); return; }
            if (!heal && !nearest) { if (slot >= 0) game.Notify("Move closer to a spirit."); return; }
            if (slot >= 0) SoloReady[slot] = Time.time + (slot == 1 ? 6 : heal ? 5 : 2.8f)
                - (id == 1 ? .3f * passive : 0);
            nextSwing = Time.time + (id == 0 ? .43f : .52f);
            swingUntil = Time.time + .3f;
            facingLeft = nearest ? nearest.transform.position.x < at.x : soloGait.FlipX;
            if (id == 0 && Stamina.Instance) Stamina.Instance.RefreshStamina(2 * passive);
            soloSound.PlayOneShot(BossArt.Synth(id == 0 ? "whoosh" : "chime"),.3f);
            if (slot == 1 || heal)
                InlandFade.Create(depthRoot.transform,BossArt.Ring,at,Vector3.one*.4f,
                    Vector3.one*(heal ? 3f : range*2), Lamps[id], .72f,.35f,11);
            BossArt.Burst(depthRoot.transform,at,Lamps[id],Color.white,10,.6f,2,.05f,.14f,.35f);
            if (heal)
            {
                SoloLife = Mathf.Min(SoloMax,SoloLife + 3 + rank + passive);
                if (aid) AdvanceRescue();
                return;
            }
            int power = (slot < 0 ? 4 : slot == 0 ? 9 : 13) + level/3 + rank*2 + (p.HasCompanionRelic(id) ? 2 : 0) + (p.WonDepth(id) ? 1 : 0);
            if (id == 1 && slot == 0)
            {
                Vector2 dir = ((Vector2)nearest.transform.position-at).normalized;
                var bolt = CompanionStarBolt.Launch(at,dir,nearest,power,HarborCompanions.BoltSpeed(level));
                bolt.transform.SetParent(depthRoot.transform,true);
                return;
            }
            var kind = slot < 0 ? HitKind.Normal : id == 1 ? HitKind.Frost : HitKind.Slam;
            foreach (var foe in enemies)
            {
                if (foe != nearest && (slot != 1 || Vector2.Distance(at,foe.transform.position)>range ||
                    !ArmoryStrike.Visible(at,foe.GetComponent<Collider2D>(),foe))) continue;
                foe.ReceiveHit(power,kind);
                if (HarborGame.Blocked) break;
            }
        }

        void AdvanceRescue()
        {
            if (!InDepth || DepthChecked(2)) return;
            var game = HarborGame.Instance;
            if (++rescueWave > 2)
            {
                rescueWave = 0;
                DepthSolved(2);
                return;
            }
            var at = DepthPoint(2);
            if (SoloId == 2)
            {
                game.Notify(rescueWave == 1 ? "Stay by the patient. Cast Mending Chime twice." : "The fever is fading. Ring once more.");
                return;
            }
            var guard = new GameObject("Boarding spirit");
            guard.transform.SetParent(depthRoot.transform,false);
            var raider = guard.AddComponent<WayfarerEnemy>();
            int cell = Maze.sites[2];
            foreach (int offset in new[]{1,-1,Maze.width,-Maze.width})
                if (Maze.path[cell+offset]) { at = Cell(cell+offset); break; }
            raider.BeginKeeper(Floor,at,player,AdvanceRescue,true);
            game.Notify("Guard the ferry crew    /    Wave "+rescueWave+" of 2");
        }
    }
}
