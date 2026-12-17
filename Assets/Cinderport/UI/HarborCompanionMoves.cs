using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        static readonly (CompanionMove move, string title, string cue)[][] MoveGuide =
        {
            new[] {
                (CompanionMove.ShieldDrive, "Shield drive", "Steps in from the flank and drives the enemy back."),
                (CompanionMove.ShieldLift, "Rising shield", "Strikes upward in close quarters or while guarding you."),
                (CompanionMove.GroundSlam, "Leaping slam", "Slams the ground when foes crowd around him.")
            },
            new[] {
                (CompanionMove.StarShot, "Star shot", "Plants her feet to aim a homing star at your target."),
                (CompanionMove.VaultShot, "Vault shot", "Springs back to fire a follow-up or shoot at close range."),
                (CompanionMove.Moonfrost, "Frost bloom", "Plants her staff to slow a cluster of ordinary foes.")
            },
            new[] {
                (CompanionMove.Mend, "Mending light", "Heals you first, then the ally with the lowest share of HP."),
                (CompanionMove.BellSweep, "Bell sweep", "Swings her bell low to drive nearby enemies back."),
                (CompanionMove.BellEcho, "Distant echo", "Sends a single note to strike one enemy out of reach.")
            }
        };

        // The paused page samples the same poses and ranks as combat. Its
        // unscaled clock never spawns world effects or touches skill timers.
        void CompanionMoves(int id, Action back)
        {
            Begin(Page.People, back);
            var frame = Frame(root,0,0,1000,580);
            var profile = HarborCompanions.All[id];
            Label(frame,profile.name + "   /   Moves",-222,231,458,54,32,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,profile.role,248,231,404,44,21,Mint,TextAnchor.MiddleRight,true);
            Panel(frame,0,195,904,2,Edge);

            var guide = MoveGuide[id];
            var response = CompanionTactics.FollowUp(id);
            string responseName = string.Empty;
            var portraits = new Image[guide.Length];
            var ranks = new int[guide.Length];
            for (int i = 0; i < guide.Length; i++)
            {
                var clip = guide[i];
                if (clip.move == response) responseName = clip.title;
                int slot = CompanionTactics.Secondary(clip.move) ? 1 : 0;
                int skill = id * 3 + slot;
                int rank = ranks[i] = game.Progress.CompanionRank(id,slot);
                var cell = Panel(frame,(i-1)*308,-5,290,360,Blue).transform;
                Color tone = CompanionSkillFx.Tint(skill);
                Panel(cell,0,179,290,3,tone);
                Label(cell,clip.title,0,144,262,40,24,Cream,TextAnchor.MiddleCenter,true);
                Panel(cell,0,29,254,191,InlandCombat.A(tone,.16f),BossArt.SoftDisc);
                Panel(cell,-10,-39,105,19,Hex(0x060d20,.7f),BossArt.Ellipse);
                portraits[i] = Panel(cell,0,0,1,1,Color.white);
                portraits[i].name = "Move " + clip.move;
                Panel(cell,0,-65,248,1,Edge);
                Label(cell,HarborCompanions.SkillNames[skill]+"   Lv. "+rank,0,-86,260,32,18,tone,TextAnchor.MiddleCenter,true);
                Label(cell,clip.cue,0,-133,246,66,17,Cream);
            }

            bool half = true, paused = false;
            Label(frame,"Counter follow-up   /   " + responseName,-258,-220,386,25,18,Gold,TextAnchor.MiddleLeft,true);
            Label(frame,"One ally per 6 s. Uses the skill's cooldown.",-258,-245,386,25,17,Grey,TextAnchor.MiddleLeft);
            TMP_Text speed = null, play = null;
            speed = ActionButton(frame,"Speed  0.5x",32,-232,160,()=>{
                half = !half;
                speed.text = half ? "Speed  0.5x" : "Speed  1x";
            }).GetComponentInChildren<TMP_Text>();
            play = ActionButton(frame,"Pause",202,-232,148,()=>{
                paused = !paused;
                play.text = paused ? "Play" : "Pause";
            }).GetComponentInChildren<TMP_Text>();
            ActionButton(frame,"Back",372,-232,158,back,true);
            Select(0);

            IEnumerator Animate()
            {
                var frames = HarborParty.LoadAttackFrames(id);
                var idle = HarborParty.LoadFrames(id)[0];
                var spec = HarborCompanions.Combat[id];
                float clock = 0;
                while (frame && frame.gameObject.activeInHierarchy)
                {
                    for (int i = 0; i < guide.Length; i++)
                    {
                        CompanionMove move = guide[i].move;
                        float time = Mathf.Repeat(clock - i * .25f, 1.48f);
                        float windup = CompanionTactics.Windup(id, move);
                        float phase = time < windup ? time / windup :
                            time < windup + spec.active ? 1 + (time - windup) / spec.active :
                            2 + (time - windup - spec.active) / spec.recover;
                        Vector2 offset = Vector2.zero;
                        Sprite pose = phase < 3 ? CompanionMotion.Attack(id,frames,ranks[i],move,phase,
                            Vector2.right,out offset) : idle;
                        var image = portraits[i];
                        var rect = image.rectTransform;
                        const float pixels = 96;
                        if (image.sprite != pose)
                        {
                            image.sprite = pose;
                            rect.sizeDelta = pose.rect.size * (pixels / pose.pixelsPerUnit);
                            rect.pivot = new Vector2(pose.pivot.x / pose.rect.width, pose.pivot.y / pose.rect.height);
                        }
                        rect.anchoredPosition = new Vector2(-10,-39) + offset * pixels;
                    }
                    yield return null;
                    if (!paused) clock += Time.unscaledDeltaTime * (half ? .5f : 1);
                }
            }
            StartCoroutine(Animate());
        }
    }
}
