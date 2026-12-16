using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        TMP_Text lessonWords, lessonAction;
        Image lessonTimer;
        readonly Image[] lessonMarks = new Image[(int)OpeningLesson.Leave-1];

        void BuildBeginning()
        {
            var yard = game.World.Yard;
            var card = Panel(root,0,0,604,112,Hex(0x0c162c,.94f)).rectTransform;
            card.anchorMin = card.anchorMax = new Vector2(.5f,1);
            card.anchoredPosition = new Vector2(0,-76);
            Panel(card,-300,0,4,112,Gold);
            Panel(card,-248,0,76,86,Hex(0x253855));
            Panel(card,-248,0,70,80,Color.white,yard.teacher.sprite).preserveAspect = true;
            Label(card,"THE BEGINNING    /    LINN",-54,34,284,22,15,Gold,TextAnchor.MiddleLeft,true);
            for (int i=0;i<lessonMarks.Length;i++)
                lessonMarks[i] = Panel(card,111+23*i,34,18,5,Edge);
            lessonWords = Label(card,"",42,7,476,30,17,Cream,TextAnchor.MiddleLeft);
            lessonAction = Label(card,"",42,-25,476,30,20,Mint,TextAnchor.MiddleLeft,true);
            Panel(card,42,-46,476,4,Edge);
            lessonTimer = Panel(card,42,-46,476,4,Mint);
            lessonTimer.rectTransform.pivot = new Vector2(0,.5f);
            lessonTimer.rectTransform.anchoredPosition = new Vector2(-196,-46);
            toast = BottomText(156,620,38,17,Mint);
            toast.transform.parent.gameObject.SetActive(false);
            toastEnd = 0;
        }

        void UpdateBeginning()
        {
            var yard = game.World.Yard;
            int step = (int)yard.Lesson-1;
            for (int i=0;i<lessonMarks.Length;i++)
                lessonMarks[i].color = i < step ? Gold : i == step ? Mint : Edge;
            lessonWords.text = yard.Coach;
            lessonAction.text = yard.Prompt;
            lessonAction.color = lessonTimer.color = yard.AnswerNow || yard.GoldNow || yard.CanLeave ? Gold : Mint;
            lessonTimer.rectTransform.localScale = new Vector3(yard.Fill,1,1);
            toast.transform.parent.gameObject.SetActive(Time.unscaledTime < toastEnd);
        }

        void PauseBeginning()
        {
            var panel = Frame(root,0,0,642,432);
            Label(panel,"THE BEGINNING",0,150,590,38,27,Gold,TextAnchor.MiddleCenter,true);
            Label(panel,game.Objective,0,96,584,40,20,Cream);
            ActionButton(panel,"Resume",0,28,310,Play,true);
            ActionButton(panel,"Settings",0,-36,310,()=>Settings(0));
            ActionButton(panel,"Save and leave",0,-100,310,game.QuitToMenu);
            Label(panel,"Continue returns you to this lesson.",0,-162,570,32,16,Mint);
            Select(0);
        }
    }
}
