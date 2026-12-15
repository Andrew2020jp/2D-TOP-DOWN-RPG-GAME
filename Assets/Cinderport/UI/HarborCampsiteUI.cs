using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        // The clearing has its own unscaled movement. Outside actors and the return position
        // stay frozen even when the player opens a recipe, a story or a conversation.
        static readonly Vector2[] CampPlaces={
            new Vector2(-308,93),new Vector2(310,103),new Vector2(0,-22),
            new Vector2(-231,-94),new Vector2(0,139),new Vector2(231,-94),new Vector2(0,-252)
        };
        static readonly string[] CampLabels={"Sleep","Cook","Camp stories","Kael","Luna","Aria","Leave camp"};
        Vector2 campFeet;
        TravelerGait campGait;
        Image campWalker,campFlame,campLight;
        RectTransform campShade;
        TMP_Text campPrompt;
        int campNearest;
        bool campPad,campPS;

        bool CampPresent(int i)=>i<3 || i==6 || game.Progress.Recruited(i-3);

        void EnterCampMap()
        {
            campFeet=new Vector2(0,-146);
            campGait=default;
            DrawCampMap();
        }
        void DrawCampMap()
        {
            Begin(Page.Campsite,Play);
            Fill(root,Hex(0x0c1820),true);
            var scene=Box(root,"Camp clearing",0,0,1280,720);
            bool night=game.Progress.IsNight;
            Color shade=night?Hex(0x8796d3):Color.white;
            Panel(scene,0,0,1280,720,night?Hex(0x6576b3):Color.white,CampArt.Clearing());
            Image Place(Sprite sprite,float x,float y,float h,Color tint)
            {
                float width=h*sprite.rect.width/sprite.rect.height;
                return Panel(scene,x,y+h*.5f,width,h,tint,sprite);
            }
            void Shadow(float x,float y,float width)
            {
                Panel(scene,x,y,width,width*.23f,Hex(0x0c1020,.45f),BossArt.Ellipse);
            }
            var rng=new System.Random(703);
            for(int i=-5;i<=5;i++)
            {
                Place(HarborArt.Prop(i%3==1?4:3),i*126,199+rng.Next(59),213,shade);
                if(Mathf.Abs(i)>1) Place(HarborArt.Prop(3),i*124,-439+rng.Next(27),191,shade);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=2;j>=-3;j--)
                {
                    Place(HarborArt.Prop(j==0?4:3),side*rng.Next(537,621),j*99,193,shade);
                    Place(HarborArt.Prop(5),side*rng.Next(441,500),j*83,62,shade);
                }
                for(int j=0;j<11;j++)
                    Place(HarborArt.Prop(5),side*rng.Next(149,435),rng.Next(-285,-217),rng.Next(30,58),shade);
                Place(HarborArt.Prop(6),side*112,-243,92,shade);
                Panel(scene,side*112,-173,154,154,Hex(0xffad46,night?.66f:.2f),BossArt.SoftDisc);
                Place(HarborArt.Market(7),side*201,-133,62,shade);
            }
            Place(HarborArt.Prop(7),406,110,82,shade);
            Place(HarborArt.Prop(7),-423,108,74,shade);
            for(int i=0;i<CampPlaces.Length;i++)
            {
                if(!CampPresent(i)) continue;
                int index=i;
                var at=CampPlaces[i];
                float height=i==0?138:i==6?55:78;
                Shadow(at.x,at.y,i==0?246:84);
                var sprite=i==0?CampArt.Tent:i==1?CampArt.Pot:i==2?CampArt.Fire:i==6?HarborArt.Trail(10):HarborParty.LoadFrames(i-3)[0];
                if(i==2) campLight=Panel(scene,0,7,418,364,Hex(0xffac39,.55f),BossArt.SoftDisc);
                var prop=Place(sprite,at.x,at.y,height,i==0 || i==1 || i==6?shade:Color.white);
                if(i==2) campFlame=prop;
                if(i==5) prop.rectTransform.localScale=new Vector3(-1,1,1);
                if(i==6) prop.rectTransform.localRotation=Quaternion.Euler(0,0,90);
                float y=at.y+height+20;
                var plate=Panel(scene,at.x,y,i==2?170:138,31,Hex(0x10152d,.88f));
                Label(plate.transform,CampLabels[i],0,0,165,29,17,i>=3 && i<=5?Mint:Gold,TextAnchor.MiddleCenter,true);
                var hit=Panel(scene,at.x,at.y+height*.5f+12,i==0?208:131,height+43,Color.clear);
                hit.raycastTarget=true;
                var button=hit.gameObject.AddComponent<Button>();
                button.navigation=new Navigation{mode=Navigation.Mode.None};
                button.onClick.AddListener(()=>UseCampPlace(index));
            }
            campShade=Panel(scene,0,0,64,16,Hex(0x131628,.5f),BossArt.Ellipse).rectTransform;
            campWalker=Place(TravelerSkin.CampFrame(true,0),0,0,78,Color.white);
            PlaceWalker();
            var heading=Panel(scene,0,312,362,48,Hex(0x111b33,.91f));
            Label(heading.transform,"Trail camp",0,0,319,45,25,Gold,TextAnchor.MiddleCenter,true);
            var help=Panel(scene,0,-313,950,51,Hex(0x0c1428,.94f));
            campPrompt=Label(help.transform,"",0,0,924,47,19,Cream);
            UpdateCampPrompt();
        }

        void UseCampPlace(int i)
        {
            if(page!=Page.Campsite || !CampPresent(i)) return;
            if(i==6){Play();return;}
            if(i<3){ CampPage(DrawCampMap,i,i,null);return; }
            int id=i-3;
            var p=game.Progress;
            p.TryCampChat(id,out int gain);
            if(gain>0) game.Save();
            ShowCampChat(id,HarborCamp.CampChatLine(id,p.CompanionBondTier(id),p.IsNight,p.HasCompanionRelic(id),p.campVisits),gain,DrawCampMap);
        }
        bool CampOpen(Vector2 at)
        {
            if(Mathf.Abs(at.x)>411 || at.y< -254 || at.y>195) return false;
            if(Mathf.Abs(Mathf.Abs(at.x)-201)<51 && at.y> -145 && at.y< -103) return false;
            for(int i=0;i<6;i++)
            {
                if(!CampPresent(i)) continue;
                Vector2 delta=at-CampPlaces[i];
                if(Mathf.Abs(delta.x)<(i==0?109:45) && delta.y> -19 && delta.y<(i==0?92:48)) return false;
            }
            return true;
        }
        void PlaceWalker()
        {
            campShade.anchoredPosition=campFeet;
            campWalker.rectTransform.anchoredPosition=campFeet+Vector2.up*39;
        }
        void UpdateCampPrompt()
        {
            int last=campNearest;
            campNearest=-1;
            float best=101;
            for(int i=0;i<CampPlaces.Length;i++)
            {
                if(!CampPresent(i)) continue;
                float distance=Vector2.Distance(campFeet,CampPlaces[i]);
                if(i==0) distance=Mathf.Max(0,distance-40);
                if(i==2) distance=Mathf.Max(0,distance-26);
                if(distance<best){best=distance;campNearest=i;}
            }
            if(last==campNearest && campPad==HarborSettings.UsingPad && campPS==HarborSettings.PlayStation && campPrompt.text.Length!=0) return;
            campPad=HarborSettings.UsingPad;
            campPS=HarborSettings.PlayStation;
            string action=campNearest<0?"Interact":CampLabels[campNearest];
            campPrompt.text=HarborSettings.MoveHint+"    Move          [ "+HarborSettings.UseHint+" ]    "+action+
                "          [ "+(HarborSettings.UsingPad?HarborSettings.CancelPad:"Esc")+" ]    Leave camp";
        }
        void WalkCamp(bool escape,Gamepad pad)
        {
            if(escape || pad!=null && pad.buttonEast.wasPressedThisFrame){Play();return;}
            var move=HarborSettings.CampMove();
            Vector2 delta=move*(Mathf.Min(Time.unscaledDeltaTime,.08f)*265);
            var was=campFeet;
            var step=campFeet+Vector2.right*delta.x;
            if(CampOpen(step)) campFeet=step;
            step=campFeet+Vector2.up*delta.y;
            if(CampOpen(step)) campFeet=step;
            float t=Time.unscaledTime;
            campGait.Advance(move.x,move.y,Vector2.Distance(was,campFeet)/56,t);
            bool vertical=campGait.Vertical;
            int frame=vertical?(campGait.Up?4:0)+(campGait.Walking && campGait.Step%2==1?1+campGait.Step/2%2:0)
                :campGait.Walking?4+campGait.Step:0;
            var sprite=TravelerSkin.CampFrame(vertical,frame);
            campWalker.sprite=sprite;
            campWalker.rectTransform.sizeDelta=new Vector2(78*sprite.rect.width/sprite.rect.height,78);
            campWalker.rectTransform.localScale=new Vector3(!vertical && campGait.Left?-1:1,1,1);
            PlaceWalker();
            campFlame.rectTransform.localScale=new Vector3(Mathf.Sin(t*7)>0?1:-1,1+.053f*Mathf.Sin(t*13),1);
            campLight.rectTransform.localScale=Vector3.one*(1+.05f*Mathf.Sin(t*8));
            UpdateCampPrompt();
            if(campNearest>=0 && (HarborSettings.Interact || Input.GetKeyDown(KeyCode.Return))) UseCampPlace(campNearest);
        }
    }
}
