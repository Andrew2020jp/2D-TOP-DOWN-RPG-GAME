using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        // One speech bubble at a time, even in the crowded market. Its tail
        // sits above the nearest speaker, in the same space as the quest pin.
        enum Cue { Talk, Task, Favor, Shop, Letter }
        SpriteRenderer speakerCue;
        static readonly Sprite[] cueSprites = new Sprite[5];

        static Sprite CueSprite(Cue cue)
        {
            int index = (int)cue;
            if (cueSprites[index]) return cueSprites[index];
            var ink = new Color32(32,23,49,255);
            var accent = new Color32(255,238,190,255);
            string[] symbol;
            switch (cue)
            {
                case Cue.Task:
                    accent = new Color32(255,201,80,255);
                    symbol = new[] {"...##...", "...##...", "...##...", "...##...", "........", "...##..."};
                    break;
                case Cue.Favor:
                    accent = new Color32(147,222,255,255);
                    symbol = new[] {"..####..", ".##..##.", "....##..", "...##...", "........", "...##..."};
                    break;
                case Cue.Shop:
                    accent = new Color32(255,196,69,255);
                    symbol = new[] {"..####..", ".##..##.", ".#.##.#.", ".#.##.#.", ".##..##.", "..####.."};
                    break;
                case Cue.Letter:
                    accent = new Color32(116,246,204,255);
                    symbol = new[] {"########", "#......#", "###..###", "#..##..#", "#......#", "########"};
                    break;
                default:
                    symbol = new[] {"........", "........", "##.##.##", "##.##.##", "........", "........"};
                    break;
            }
            var tex = new Texture2D(14,14,TextureFormat.RGBA32,false) {
                name=cue.ToString(), filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.DontSave
            };
            for (int y=0; y<14; y++)
            for (int x=0; x<14; x++)
            {
                int edge = Mathf.Min(x,13-x,y-3,13-y);
                bool corner = (x<2 || x>11) && (y==3 || y==13) || (x==0 || x==13) && (y==4 || y==12);
                bool tail = y<3 && x>=6-y && x<=7+y;
                bool mark = x>=3 && x<11 && y>=5 && y<=10 && symbol[10-y][x-3]=='#';
                Color color = Color.clear;
                if (tail || (edge>=0 && !corner)) color = mark || (y==0 || y==13) ? accent : ink;
                tex.SetPixel(x,y,color);
            }
            tex.Apply(false,true);
            var sprite = Sprite.Create(tex,new Rect(0,0,14,14),new Vector2(.5f,0),28,0,SpriteMeshType.FullRect);
            sprite.name = tex.name;
            sprite.hideFlags = HideFlags.DontSave;
            return cueSprites[index]=sprite;
        }

        static Cue ResidentCue(int id, bool goal, HarborProgress p)
        {
            if (HarborMail.Pending(p,id)>=0) return Cue.Letter;
            if (goal) return Cue.Task;
            var job = HarborErrand.For(id);
            if (job!=null && !job.Done(p) ||
                id==HarborProgress.Grete && !p.songReturned ||
                id==HarborProgress.Finch && p.wish==0 ||
                id==HarborProgress.Doran && !p.passportReward ||
                HarborProgress.CarriesVerse(id) && !p.Met(id)) return Cue.Favor;
            return HarborPeople.MarketFolk(id) || id==39 ? Cue.Shop : Cue.Talk;
        }

        bool ShowSpeaker(int who, bool showGoal, Vector2 goal)
        {
            bool local = HarborPeople.Local(who);
            bool companion = HarborCompanions.IsAction(who);
            if (!HarborSettings.ShowHints || HarborGame.Blocked || !PlayerHealth.Instance || PlayerHealth.Instance.isDead ||
                !(local || companion || area==0 && !Inside && who>=0 && who<4))
            {
                if (speakerCue) speakerCue.enabled=false;
                return false;
            }
            int id = who-HarborPeople.First;
            int compId = HarborCompanions.FromAction(who);
            Vector2 p = companion ? CompanionPoint(compId) : local ? LocalPoint(id) : Spots[who];
            bool atGoal = showGoal && (p-goal).sqrMagnitude < .04f;
            Cue cue = companion ? (HarborGame.Instance.Progress.Recruited(compId) ? Cue.Talk : Cue.Favor) :
                local ? ResidentCue(id,atGoal,HarborGame.Instance.Progress) :
                who==1 || who==2 ? Cue.Shop : atGoal ? Cue.Task : Cue.Talk;
            var sprite = CueSprite(cue);
            if (!speakerCue) speakerCue = BossArt.NewSprite(transform,"Speaker",sprite,Color.white,16);
            speakerCue.sprite=sprite;
            speakerCue.enabled=true;
            float lift = local || companion ? 1.48f : Mathf.Max(1.48f, people[who].bounds.max.y-p.y+.22f);
            speakerCue.transform.position=p+Vector2.up*(lift+.045f*Mathf.Sin(Time.time*3.4f));
            return atGoal;
        }
    }
}
