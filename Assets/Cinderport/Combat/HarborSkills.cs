using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // IDs match the art atlas and the save. Cast effects live in the current scene.
    internal sealed class HarborSkills : MonoBehaviour
    {
        internal readonly struct Entry
        {
            internal readonly string name, description;
            internal readonly int cost, seconds;
            internal readonly bool stamina;
            internal Entry(string title, string text, int price, int cooldown = 0, bool physical = false)
            {
                name = title;
                description = text;
                cost = price;
                seconds = cooldown;
                stamina = physical;
            }
            internal string Cost => cost + (stamina ? " STA" : cost == 100 ? " Fury" : " MP");
        }

        internal static readonly Entry[] All = {
            new Entry("Heal", "Recover health. Only casts when you are hurt.", Stamina.HealCost, 0, true),
            new Entry("Lightning", "Call a storm of lightning strikes around you.", HeroGrowth.LightningCost),
            new Entry("Shield", "Become immune to damage for a short time.", HeroGrowth.ShieldCost),
            new Entry("Fireball", "Launch a fireball that bursts on contact and burns the ground.", 10, 4),
            new Entry("Frost Nova", "Chill nearby enemies, slowing their movement for 2.5 seconds.", 16, 8),
            new Entry("Wind Slash", "Send a cutting gust through enemies in a straight line.", 20, 5, true),
            new Entry("Whirlwind", "Sweep nearby enemies three times as you move.", 35, 12, true),
            new Entry("Meteor", "Call down a meteor ahead of you to stun nearby foes.", 100, 30),
            new Entry("Dawnlight", "Raise a circle of light. Stand inside to recover up to five hearts.", 100, 30)
        };

        static readonly Entry Ember = new Entry("Ember", "A small spark. Hits one foe for 1 damage. Upgrade it in One last loaf.", 4, 3);
        static bool IsEmber(int id) => id == HarborProgress.FireSkill && HarborGame.Instance &&
            HarborGame.Instance.Progress.HasEmber && (HarborGame.Instance.Progress.InTraining || !HarborGame.Instance.AllAccess);
        internal static Entry Get(int id) => IsEmber(id) ? Ember : All[id];

        internal static void Cast(int id, Transform hero, bool pad)
        {
            var fx = new GameObject(Get(id).name);
            fx.transform.SetParent(InlandCombat.FxRoot, false);
            var spell = fx.AddComponent<HarborSkills>();
            spell.StartCoroutine(spell.Run(id, hero, pad));
        }

        readonly HashSet<Component> hit = new HashSet<Component>();

        void Pulse(Vector2 at, float radius, Color color, HitKind kind, int damage, bool ranged = false)
        {
            InlandFade.Create(InlandCombat.FxRoot, BossArt.Ring, at, Vector3.one * .35f,
                Vector3.one * radius * 2, color, .9f, .3f, 11);
            BossArt.Burst(InlandCombat.FxRoot, at, color, color, 12, 1, radius * 2, .04f, .13f, .4f, order:12);
            if (damage == 0) return;
            hit.Clear();
            foreach (var col in Physics2D.OverlapCircleAll(at, radius))
            {
                var target = ArmoryStrike.Target(col);
                if (target && ArmoryStrike.Visible(at, col, target) && hit.Add(target))
                    ArmoryStrike.Apply(target, damage, kind, 3, ranged);
            }
        }

        IEnumerator Run(int id, Transform hero, bool pad)
        {
            Vector2 start = (Vector2)hero.position + InlandCombat.PlayerCenterOffset;

            int power = HarborGame.HarborBonus;
            var fire = new Color(1,.42f,.14f);
            var ice = new Color(.32f,.86f,1);
            InlandCombat.Play(id == 4 || id == 8 ? "chime" : "whoosh", .45f);
            if (id == 4) Pulse(start, 3.3f, ice, HitKind.Frost, 3 + power);
            else if (id == 6 || id == 8)
            {
                bool heal = id == 8;
                if (heal)
                {
                    var ring = BossArt.NewSprite(transform, "Sanctuary", BossArt.Ring, new Color(1,.85f,.34f,.8f), 2);
                    ring.transform.position = start;
                    ring.transform.localScale = Vector3.one * 5;
                }
                int ticks = heal ? 5 : 3;
                for (int i=0; i<ticks && hero && InlandCombat.PlayerAlive; i++)
                {
                    Vector2 at = (Vector2)hero.position + InlandCombat.PlayerCenterOffset;
                    if (heal)
                    {
                        Pulse(start, 2.5f, Color.yellow, HitKind.Normal, 0);
                        if (Vector2.Distance(at,start) <= 2.5f) PlayerHealth.Instance.HealPlayer();
                    }
                    else Pulse(at, 2.2f, new Color(.75f,.5f,1), HitKind.Tide, 2 + power);
                    if (i+1 < ticks) yield return new WaitForSeconds(heal ? 1 : .32f);
                }
            }
            else
            {
                bool meteor = id == 7, wind = id == 5, ember = IsEmber(id);
                float range = meteor || ember ? 4 : 7;
                Vector2 dir = AimInput.AttackDirection(start,range,false,pad);
                PlayerController.Instance.FaceAttack(dir,.3f);
                Vector2 end = InlandCombat.Sweep(start, start + dir * range, .17f, hero, airborne:true);
                Vector2 pos = meteor ? end + Vector2.up * 5 : start;
                var art = BossArt.NewSprite(transform, "Spell", HarborArt.SkillIcon(id), Color.white, 14);
                art.transform.localScale = Vector3.one * (meteor ? 1.8f : wind ? 1.45f : ember ? .48f : .85f);
                art.transform.rotation = Quaternion.Euler(0,0,meteor ? 45 : Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg + (wind ? 0 : 135));
                if (meteor) InlandFade.Create(InlandCombat.FxRoot,BossArt.Ring,end,Vector3.one*6,Vector3.one,fire,.9f,.52f,9);
                art.transform.position = pos;
                var tick = new WaitForFixedUpdate();
                while (hero && InlandCombat.PlayerAlive && (pos-end).sqrMagnitude > .0001f)
                {
                    Vector2 next = Vector2.MoveTowards(pos, end, (meteor || ember ? 10 : 14)*Time.fixedDeltaTime);
                    if (!meteor)
                    {
                        foreach (var cast in Physics2D.CircleCastAll(pos,wind ? .62f : .27f,dir,Vector2.Distance(pos,next)))
                        {
                            var target = ArmoryStrike.Target(cast.collider);
                            if (!target || !ArmoryStrike.Visible(pos,cast.collider,target) || !hit.Add(target)) continue;
                            if (ember)
                            {
                                if (target is TheBeginning post) post.EmberHit();
                                else ArmoryStrike.Resolve(target,1,HitKind.Spark,0,null,ranged:true);
                                next = end = cast.centroid;
                                break;
                            }
                            if (!wind) { next = end = cast.centroid; break; }
                            ArmoryStrike.Apply(target,4+power,HitKind.Thrust,7,ranged:true);
                        }
                    }
                    art.transform.position = pos = next;
                    yield return tick;
                }
                art.enabled = false;
                if (ember)
                {
                    BossArt.Burst(InlandCombat.FxRoot,pos,fire,Color.yellow,5,.45f,1.25f,.04f,.08f,.2f,order:12);
                }
                else if (!wind && hero && InlandCombat.PlayerAlive)
                {
                    InlandCombat.Play("boom", .42f);
                    Pulse(end, meteor ? 3 : 1.65f, fire, meteor ? HitKind.Slam : HitKind.Spark, (meteor ? 12 : 4) + power, ranged:true);
                    if (!meteor)
                    {
                        yield return new WaitForSeconds(.55f);
                        if (InlandCombat.PlayerAlive) Pulse(end, 1.65f, fire, HitKind.Spark, 2, ranged:true);
                    }
                }
            }
            Destroy(gameObject);
        }
    }
}
