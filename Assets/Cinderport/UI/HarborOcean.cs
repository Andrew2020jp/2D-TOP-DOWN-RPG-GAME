using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cinderport
{
    public sealed partial class HarborUI
    {
        // The crossing runs on the menu clock so the party, weather and enemies
        // at the pier stay exactly where we left them. Only discoveries persist.
        Vector2[] SeaStops,SeaLamps;
        Vector2 SeaMooring;
        int buriedIndex;
        static readonly Vector2[] DefaultStops={
            new Vector2(-394,126), new Vector2(398,-160), new Vector2(411,127)
        };
        internal static readonly string[] SeaNames={"Saltglass Cay","The Riven Gull","Beacon Reef"};
        static readonly Vector2[] DefaultLamps={new Vector2(-230,32),new Vector2(0,99),new Vector2(230,32)};
        static readonly Vector2[] SeaCaches={
            new Vector2(-262,27),new Vector2(-99,104),new Vector2(113,65),new Vector2(276,-27),new Vector2(-156,-100)
        };
        static readonly int[] SeaMelody={1,0,2};
        static readonly string[] LampNames={"Dawn","Noon","Dusk"};
        readonly Image[] seaLights=new Image[3];
        readonly RectTransform[] seaShimmer=new RectTransform[24];
        RectTransform seaBoard,seaLeviathan,seaDanger,seaNeedle,seaPearl;
        readonly Image[] wakeMarks=new Image[14];
        readonly float[] wakeTimes=new float[14];
        readonly TMP_Text[] shoreTags=new TMP_Text[3];
        Image seaRipple, boostMeter;
        float wakeDistance;
        int wakeIndex;
        Image seaPawn;
        TMP_Text seaTitle,seaHint,seaControls;
        TravelerGait seaGait;
        Vector2 seaBoat,seaFeet,seaBuried;
        int seaLanding,seaLit,seaHauls,seaSide;
        float seaClock,seaCharge,seaLane,seaRecovery,seaPull,seaBoost,seaToastUntil;
        Image seaZone;
        float pullTime;
        string seaToast;
        bool seaFound;

        Material activityWater;
        float activityClock;

        // World time is stopped during activities. Their own pause menu stops this clock.
        void WaterPanel(Transform parent, Color tint, Sprite sprite, HarborCurrent.Surface surface=HarborCurrent.Surface.Ocean)
        {
            Panel(parent,0,0,1280,720,tint,sprite);
            activityWater=HarborCurrent.For(surface);
            if(activityWater) Panel(parent,0,0,1280,720,Color.white,sprite).material=activityWater;
        }

        void Ocean(Action close)
        {
            Begin(Page.Ocean,close);
            Fill(root,Hex(0x0a182e),true);
            seaBoard=Box(root,"The Sounding Sea",0,0,1280,720);
            seaLanding=-1;
            watchIslandArt=null;
            watchLights=game.Progress.atollLanded ? 2 : 0;
            SeaStops=Activity.Positions();
            SeaMooring=Activity.arrival.localPosition;
            seaBoat=SeaMooring;
            StartApproach(returnZone < 0 ? Vector2.right : Vector2.zero);
            if(returnZone>=0)
            {
                if(returnZone==WatchDock) seaBoat=WatchIsland+Vector2.down*81;
                else if(SeaDistance(returnPoint,SeaStops[returnZone])<156) seaBoat=returnPoint;
                else seaBoat=SeaStops[returnZone]+Vector2.right*(returnZone==0?135:-135);
                returnZone=-1;
            }
            seaClock=seaBoost=seaCharge=seaRecovery=seaToastUntil=0;
            seaPawn=null;
            buriedIndex=UnityEngine.Random.Range(0,SeaCaches.Length);
            seaLit=seaHauls=0;
            WaterPanel(seaBoard,game.Progress.IsNight?Hex(0x8396ce):Color.white,Activity.surface);
            for(int i=0;i<seaShimmer.Length;i++)
                seaShimmer[i]=Panel(seaBoard,0,0,11+4*(i%3),3,Hex(0xbafbf7,.57f)).rectTransform;

            // Draw foam below the islands, the wreck and the danger stripe.
            wakeDistance=0;
            for(int i=0;i<wakeMarks.Length;i++)
            {
                wakeMarks[i]=Panel(seaBoard,0,0,36,12,Color.white,WharfDetails.Wake);
                wakeMarks[i].enabled=false;
            }
            seaRipple=Panel(seaBoard,0,0,75,26,Color.white,WharfDetails.Ripple);
            for(int i=0;i<SeaStops.Length;i++)
            {
                var at=SeaStops[i];
                if(i==1)
                {
                    SeaPicture(HarborArt.Market(11),at,104,Hex(0x887785)).rectTransform.localRotation=Quaternion.Euler(0,0,-41);
                    Panel(seaBoard,at.x,at.y-26,162,22,Hex(0x84ece8,.55f),BossArt.Ellipse);
                    SeaPicture(HarborArt.Prop(7),at+new Vector2(-64,-8),43,Color.white);
                }
                else
                {
                    SeaPicture(OceanArt.Isle,at,141,Color.white);
                    SeaPicture(HarborArt.Prop(i==0?3:4),at+new Vector2(-30,35),94,Color.white);
                    SeaPicture(i==0?HarborArt.Trail(8):HarborArt.Prop(6),at+new Vector2(38,14),i==0?36:74,Color.white);
                    SeaPicture(HarborArt.Prop(5),at+new Vector2(-11,-13),38,Color.white);
                }
                var tag=Panel(seaBoard,at.x,at.y+(i==1?82:103),200,32,Hex(0x0e1b34,.9f));
                shoreTags[i]=Label(tag.transform,SeaNames[i],0,0,194,30,17,SeaMark(i)?Mint:Gold,TextAnchor.MiddleCenter,true);
            }
            Instantiate(Activity.scenery,seaBoard,false);
            var port=Panel(seaBoard,-520,-241,182,32,Hex(0x0e1b34,.9f));
            Label(port.transform,"South Pier",0,0,164,30,17,Mint,TextAnchor.MiddleCenter,true);

            seaDanger=Panel(seaBoard,0,0,1280,106,Hex(0xda412b,.38f)).rectTransform;
            foreach(int s in new[]{-1,1}) Panel(seaDanger,0,s*52,1280,3,Hex(0xffb466));
            seaLeviathan=SeaPicture(OceanArt.DeepOne,Vector2.zero,117,Color.white).rectTransform;
            seaDanger.gameObject.SetActive(false);
            seaLeviathan.gameObject.SetActive(false);
            seaPearl=SeaPicture(HarborArt.Supply(8),Vector2.zero,53,Color.white).rectTransform;
            seaPearl.gameObject.SetActive(false);
            seaPawn=SeaPicture(HarborArt.Prop(2),seaBoat,67,Color.white);
            SeaBars("The Sounding Sea");
            var oars=Panel(seaBoard,0,-260,210,6,Ink);
            boostMeter=Panel(oars.transform,0,0,210,4,Mint);
            boostMeter.rectTransform.pivot=new Vector2(0,.5f);
            boostMeter.rectTransform.anchoredPosition=Vector2.left*105;
            SeaNotice(game.Progress.OnWatch ? SailGoal() :
                "Search the two islands and the wreck. Watch for a red wake in deep water.",4);
            DrawOcean(Vector2.zero);
        }

        Image SeaPicture(Sprite sprite,Vector2 at,float height,Color color) =>
            Panel(seaBoard,at.x,at.y,height*sprite.rect.width/sprite.rect.height,height,color,sprite);

        void SeaBars(string name)
        {
            var header=Panel(seaBoard,0,318,1232,56,Hex(0x0e1930,.95f));
            Panel(header.transform,0,-27,1232,2,Gold);
            Label(header.transform,name,-350,0,475,50,26,Gold,TextAnchor.MiddleLeft,true);
            seaTitle=Label(header.transform,"",247,0,680,48,20,Mint,TextAnchor.MiddleRight,true);
            var footer=Panel(seaBoard,0,-305,1232,88,Hex(0x0e1930,.96f));
            Panel(footer.transform,0,43,1232,2,Gold);
            seaHint=Label(footer.transform,"",0,17,1190,39,21,Cream,TextAnchor.MiddleCenter,true);
            seaControls=Label(footer.transform,"",0,-19,1190,34,17,Mint);
        }

        void SeaNotice(string message,float seconds=3)
        {
            seaToast=message;
            seaToastUntil=seaClock+seconds;
        }

        bool SeaMark(int i)=>(game.Progress.oceanFinds & (1<<i))!=0;

        void SeaReward(int i,string story)
        {
            seaFound=true;
            bool first=!SeaMark(i);
            var p=game.Progress;
            int dust=p.skillDust;
            if(first)
            {
                p.oceanFinds|=1<<i;
                p.AddDust(2);
                if(i<shoreTags.Length) shoreTags[i].color=Mint;
                game.Save();
            }
            if(first && i<3 && p.watchSailed) ReadBearing(i);
            PlayChime();
            SeaNotice(story+(p.skillDust>dust ? "    +"+(p.skillDust-dust)+" skill dust" : ""),5);
        }

        int NearShore()
        {
            for(int i=0;i<SeaStops.Length;i++)
                if(SeaDistance(seaBoat,SeaStops[i])<156) return i;
            return -1;
        }

        static float SeaDistance(Vector2 p,Vector2 centre)
        {
            var d=p-centre;
            d.y*=1.4f;
            return d.magnitude;
        }

        void SailStep(Vector2 delta)
        {
            Vector2 p=seaBoat+delta;
            p.x=Mathf.Clamp(p.x,Activity.walkArea.xMin,Activity.walkArea.xMax);
            p.y=Mathf.Clamp(p.y,Activity.walkArea.yMin,Activity.walkArea.yMax);
            for(int i=0;i<SeaStops.Length;i++)
            {
                float radius=i==1 ? 87 : 113;
                float distance=SeaDistance(p,SeaStops[i]);
                if(distance<radius)
                {
                    // Project the attempted step onto the shore ellipse, keeping tangential travel.
                    var outward=(p-SeaStops[i])*(radius/Mathf.Max(.001f,distance));
                    p=SeaStops[i]+outward;
                    if(p.y<Activity.walkArea.yMin || p.y>Activity.walkArea.yMax) return;
                }
            }
            if(game.Progress.WatchRoute && watchLights==2 && SeaDistance(p,WatchIsland)<84) return;
            seaBoat=p;
        }

        // The beast commits to the marked lane before it surfaces. It cannot
        // turn to follow a dodge. A failed crossing costs no HP or inventory.
        void WhaleStep(float dt)
        {
            seaRecovery-=dt;
            if(seaCharge<=0)
            {
                if(seaRecovery>0 || Mathf.Abs(seaBoat.x)>210 || seaPearl.gameObject.activeSelf ||
                    game.Progress.WatchRoute && seaBoat.y>93) return;
                seaSide=seaBoat.x>0?-1:1;
                seaLane=seaBoat.y;
                seaCharge=3.6f;
                seaDanger.gameObject.SetActive(true);
                seaDanger.anchoredPosition=Vector2.up*seaLane;
                if(sound) sound.PlayOneShot(BossArt.Synth("thud"),.46f);
            }
            seaCharge-=dt;
            if(seaCharge>2) return;
            seaLeviathan.gameObject.SetActive(true);
            float x=seaSide*(1-seaCharge)*835;
            seaLeviathan.anchoredPosition=new Vector2(x,seaLane+Mathf.Sin(seaClock*11)*5);
            seaLeviathan.localScale=new Vector3(seaSide,1,1);
            if(Mathf.Abs(x-seaBoat.x)<142 && Mathf.Abs(seaBoat.y-seaLane)<53)
            {
                seaBoat=SeaMooring;
                seaCharge=0;
                ClearWake();
                seaPawn.rectTransform.up=Vector2.up;
                SeaNotice("The undertow carried you back to the pier. Cross the red band at right angles.",4);
            }
            else if(seaCharge<=0)
            {
                if(!SeaMark(3))
                {
                    seaPearl.anchoredPosition=new Vector2(0,seaLane);
                    seaPearl.gameObject.SetActive(true);
                    SeaNotice("A pearl floats in the wake. Sail close to take it.",4);
                }
                else SeaNotice("The great drifter slips under the waves.");
            }
            if(seaCharge>0) return;
            seaRecovery=7;
            seaDanger.gameObject.SetActive(false);
            seaLeviathan.gameObject.SetActive(false);
        }

        void ClearWake()
        {
            seaBoost=wakeDistance=0;
            foreach(var mark in wakeMarks) mark.enabled=false;
        }

        void DrawWake(Vector2 movement)
        {
            float travel=movement.magnitude;
            if(travel>.01f)
            {
                var heading=movement/travel;
                seaPawn.rectTransform.up=heading;
                // Space each crest by distance so turns leave a curved trail, even at low FPS.
                wakeDistance+=travel;
                while(wakeDistance>=18)
                {
                    wakeDistance-=18;
                    var mark=wakeMarks[wakeIndex];
                    mark.enabled=true;
                    mark.rectTransform.up=heading;
                    // Emit under the hull so a sharp turn never paints foam off the sailed path.
                    mark.rectTransform.anchoredPosition=seaBoat-heading*wakeDistance;
                    wakeTimes[wakeIndex]=seaClock;
                    wakeIndex=(wakeIndex+1)%wakeMarks.Length;
                }
            }
            for(int i=0;i<wakeMarks.Length;i++)
            {
                var mark=wakeMarks[i];
                if(!mark.enabled) continue;
                float age=(seaClock-wakeTimes[i])/.56f;
                if(age>=1) { mark.enabled=false; continue; }
                mark.rectTransform.sizeDelta=new Vector2(25+51*age,10+10*age);
                mark.color=new Color(1,1,1,(1-age)*.86f);
            }
            float ripple=Mathf.Repeat(seaClock*.77f,1);
            seaRipple.rectTransform.anchoredPosition=seaBoat;
            seaRipple.rectTransform.localScale=Vector3.one*(.65f+ripple*.64f);
            seaRipple.color=new Color(1,1,1,travel>.01f ? 0 : .72f*Mathf.Sin(ripple*Mathf.PI));
        }

        void DrawOcean(Vector2 movement)
        {
            for(int i=0;i<seaShimmer.Length;i++)
            {
                float x=Mathf.Repeat(171*i+seaClock*(9+i%7),1270)-635;
                seaShimmer[i].anchoredPosition=new Vector2(x,(i*91)%546-246);
                seaShimmer[i].localScale=Vector3.one*(.58f+.54f*Mathf.Sin(i+seaClock*2.3f));
            }
            DrawWake(movement);
            seaPawn.rectTransform.anchoredPosition=seaBoat+Vector2.up*Mathf.Sin(seaClock*4)*3;
            boostMeter.color=seaBoost>1 ? Gold : Mint;
            boostMeter.rectTransform.sizeDelta=new Vector2(210*(seaBoost>1 ? (seaBoost-1)*2 : 1-seaBoost),4);
            DrawPassage();
            int count=game.Progress.CoastalSecrets;
            seaTitle.text=count==4?"4 / 4   •   All coastal secrets found":count+" / 4   •   Coastal secrets";
            var p=game.Progress;
            if(p.OnWatch) seaTitle.text=p.WatchRoute ? "The missing pilot   /   Watch lights   "+watchLights+" / 2" :
                "The missing pilot   /   Bearings   "+p.WatchClues+" / 3";
            if(AtWatchDock)
            {
                seaHint.text="Last Watch Atoll    /    South jetty";
                ShowSeaKeys("Sail","Land at the atoll","Return to port");
                return;
            }
            int shore=NearShore();
            bool sailing=seaCharge>0 || shore<0;
            string action=sailing ? "Row fast while moving" : SeaMark(shore) ? "Explore "+HarborWorld.CoastNames[shore] : shore==1 ? "Salvage" : "Land";
            seaHint.text=seaCharge>0?"Leviathan! Steer above or below the red wake.":
                seaClock<seaToastUntil?seaToast:shore>=0?SeaNames[shore]+(SeaMark(shore)?"     /     Revisit":"     /     Explore"):
                p.OnWatch ? SailGoal() :
                seaPearl.gameObject.activeSelf?"A pearl glows in the middle of the channel.":
                "Approach a shore to land or the listing ship to salvage its hold.";
            string status=sailing && seaBoost>0 ? (seaBoost>1 ? "Rowing fast" : "Recovering") : null;
            ShowSeaKeys("Sail",action,"Return to port",status);
        }

        void ShowSeaKeys(string move,string action,string leave,string status=null)
        {
            string exit=HarborSettings.UsingPad?HarborSettings.CancelPad:"Esc";
            seaControls.text=(move==null?"":HarborSettings.MoveHint+"    "+move+"        ")+
                (status ?? "[ "+HarborSettings.UseHint+" ]    "+action)+"        [ "+exit+" ]    "+leave;
        }

        RectTransform seaChart;
        Image seaBoatImage;
        TMP_Text chartTitle,chartHint,chartControls;
        void EnterShore(int id)
        {
            if(SeaMark(id)) game.World.EnterCoast(id);
            else game.World.OpenStage(ExplorationStage.ShoreStart+id,map=>ShowShore(id,map));
        }

        internal void ReturnToSea(int zone)
        {
            var mooring=seaBoat;
            EnterHarborEvent(0,Play);
            returnPoint=mooring;
            returnZone=zone;
        }
        int returnZone=-1;
        Vector2 returnPoint;

        void CoastChart(Action close)
        {
            var w=game.World;
            Begin(Page.Map,close);
            var frame=Frame(root,0,0,1040,682);
            Label(frame,w.CoastName,0,295,800,48,30,Gold);
            Panel(frame,0,26,817,517,Color.white,w.CoastMap);
            void Mark(Vector2 at,string label,Color c)
            {
                var p=(at-HarborWorld.RoomCentre(w.RoomIndex))*16.68f+Vector2.up*26;
                Panel(frame,p.x,p.y,21,21,Ink,BossArt.Disc);
                Panel(frame,p.x,p.y,15,15,c,BossArt.Disc);
                if(label==null) return;
                float y=p.y+(label=="Boat"?-26:26);
                var plate=Panel(frame,p.x,y,Mathf.Max(90,label.Length*10+18),28,Ink);
                Label(plate.transform,label,0,0,180,26,17,Cream);
            }
            if(w.AtAtoll)
            {
                var p=game.Progress;
                Mark(w.CoastTarget(0),"West winch",p.WinchFree(0)?Mint:Gold);
                Mark(w.CoastTarget(1),"East bell",p.WinchFree(1)?Mint:Gold);
                if(!p.bellmawFreed) Mark(w.CoastTarget(2),"Nia",p.pilotMet?Mint:Gold);
                Mark(w.CoastTarget(3),p.watchAwake && !p.bellmawFreed ? HarborWorld.WatchBoss : "North quay",
                    p.bellmawFreed ? Mint : p.PoolOpen ? Gold : Grey);
                if(p.pilotMet && !p.pennantRaised)
                {
                    for(int i=0;i<3;i++) if(!p.FlagFound(i)) Mark(w.CoastTarget(6+i),"Flag",QuestBlue);
                    if(p.FlagsFound==3) Mark(w.CoastTarget(5),"Hoist",QuestBlue);
                }
            }
            else
            {
                for(int i=0;i<3;i++)
                    Mark(w.CoastTarget(i),game.Progress.CoastSite(w.Coast,i)?"Done":"Watch "+(i+1),game.Progress.CoastSite(w.Coast,i)?Mint:Gold);
                Mark(w.CoastTarget(3),HarborWorld.CoastBosses[w.Coast],Hex(0xff8077));
            }
            Mark(w.CoastTarget(4),"Boat",Mint);
            Mark(PlayerController.Instance.transform.position,null,Color.white);
            Label(frame,w.CoastGoal,0,-240,930,38,20,Mint);
            ActionButton(frame,"Back",0,-294,190,close);
            Select(0);
        }
        void ShowShore(int id,ExplorationStage map)
        {
            if(id==0) seaBuried=map.Point(buriedIndex);
            if(id==2) SeaLamps=map.Positions();
            seaLanding=id;
            seaFound=false;
            seaLit=seaHauls=0;
            seaToastUntil=seaClock;
            seaChart=seaBoard;
            chartTitle=seaTitle; chartControls=seaControls; chartHint=seaHint;
            seaBoatImage=seaPawn;
            seaChart.gameObject.SetActive(false);
            seaBoard=Box(root,SeaNames[id],0,0,1280,720);
            WaterPanel(seaBoard,id==1?Hex(0x446488):Color.white,map.surface);
            ReadActivityScenery(Instantiate(map.scenery,seaBoard,false));
            if(id==1)
            {
                var winch=Box(seaBoard,"Winch",map.arrival.localPosition.x,map.arrival.localPosition.y,646,40);
                Panel(winch,0,0,646,40,Ink);
                Panel(winch,0,0,620,10,Edge);
                pullTime=0;
                seaPull=UnityEngine.Random.Range(-120f,120f);
                seaZone=Panel(winch,seaPull,0,128,29,Mint);
                seaNeedle=Panel(winch,-305,0,10,51,Gold).rectTransform;
            }
            else
            {
                if(id==2) for(int i=0;i<3;i++)
                {
                    var at=SeaLamps[i];
                    AddActivitySolid(SeaPicture(HarborArt.Prop(6),at+Vector2.up*48,106,Color.white));
                    seaLights[i]=SeaPicture(BossArt.SoftDisc,at+Vector2.up*86,151,Hex(0xffcf45,.8f));
                    seaLights[i].enabled=false;
                    var name=Panel(seaBoard,at.x,at.y-23,98,31,Ink);
                    Label(name.transform,LampNames[i],0,0,94,29,18,Gold);
                }
                seaFeet=map.arrival.localPosition;
                StartApproach(Vector2.up);
                seaGait=default;
                seaPawn=SeaPicture(TravelerSkin.CampFrame(true,4),seaFeet+Vector2.up*30,60,Color.white);
            }
            SeaBars(SeaNames[id]);
            seaTitle.text=id==1?"Pull the rope in the jade zone":id==2?"Light the signal lamps":"Find the buried compass";
            ShowSeaKeys(id==1?null:"Walk",id==1?"Pull":id==2?"Light":"Dig","Board boat");
        }

        void LeaveShore()
        {
            seaLanding=-1;
            Destroy(seaBoard.gameObject);
            game.World.LeaveShoreScene();
            seaBoard=seaChart;
            seaChart.gameObject.SetActive(true);
            seaTitle=chartTitle; seaHint=chartHint; seaControls=chartControls;
            seaPawn=seaBoatImage;
            seaToastUntil=seaClock;
            seaRecovery=2;
            ClearWake();
            DrawOcean(Vector2.zero);
        }

        void ShoreStep(Vector2 move,bool interact,float dt)
        {
            if(seaFound)
            {
                seaHint.text=seaToast;
                ShowSeaKeys(null,"Explore "+HarborWorld.CoastNames[seaLanding],"Board boat");
                if(interact) game.World.EnterCoast(seaLanding);
                return;
            }
            if(seaLanding==1)
            {
                ShowSeaKeys(null,"Pull","Board boat");
                // Input arrives after the frame the player saw. Honour a visible
                // hit even when the next simulation step carries the needle out.
                bool shownInZone=Mathf.Abs(seaNeedle.anchoredPosition.x-seaPull)<=64;
                pullTime+=dt*(332+seaHauls*70);
                float x=Mathf.PingPong(pullTime,610)-305;
                seaNeedle.anchoredPosition=new Vector2(x,0);
                bool aligned=Mathf.Abs(x-seaPull)<=64;
                seaZone.color=aligned ? Mint : Hex(0x397564);
                if(interact)
                {
                    if(aligned || shownInZone)
                    {
                        seaToastUntil=seaClock;
                        if(++seaHauls==3) SeaReward(1,"The chest holds a ship's log. Every page records the same tide.");
                        else { seaPull=-Mathf.Sign(seaPull)*UnityEngine.Random.Range(80f,229f);seaZone.rectTransform.anchoredPosition=new Vector2(seaPull,0);PlayChime(); }
                    }
                    else SeaNotice("The line slipped. Wait until the gold mark crosses the jade bar.",1.2f);
                }
                seaHint.text=aligned && !interact ? "Pull now!     /     "+seaHauls+" of 3 pulls" :
                    seaClock<seaToastUntil ? seaToast : "Lift the captain's chest     /     "+seaHauls+" of 3 pulls";
                return;
            }

            ShowSeaKeys("Walk",seaLanding==2?"Light":"Dig","Board boat");
            Vector2 old=seaFeet;
            Vector2 p=old+move*(dt*239);
            var bounds=game.World.Shore.walkArea;
            var norm=(p-bounds.center)*2/bounds.size;
            norm=Vector2.ClampMagnitude(norm,1);
            var next=bounds.center+Vector2.Scale(norm,bounds.size)*.5f;
            seaFeet=WalkPastScenery(old,next);
            seaGait.Advance(move.x,move.y,Vector2.Distance(old,seaFeet)/51,seaClock);
            bool vertical=seaGait.Vertical;
            int frame=vertical?(seaGait.Up?4:0)+(seaGait.Walking && seaGait.Step%2==1?1+seaGait.Step/2%2:0):
                seaGait.Walking?4+seaGait.Step:0;
            var sprite=TravelerSkin.CampFrame(vertical,frame);
            seaPawn.sprite=sprite;
            seaPawn.rectTransform.sizeDelta=new Vector2(60*sprite.rect.width/sprite.rect.height,60);
            seaPawn.rectTransform.localScale=new Vector3(!vertical && seaGait.Left?-1:1,1,1);
            seaPawn.rectTransform.anchoredPosition=seaFeet+Vector2.up*30;
            if(seaLanding==0)
            {
                Vector2 d=seaBuried-seaFeet;
                bool near=d.magnitude<48;
                string bearing=Mathf.Abs(d.x)>Mathf.Abs(d.y)?(d.x>0?"east":"west"):(d.y>0?"north":"south");
                if(interact && near)
                {
                    SeaPicture(HarborArt.Trail(9),seaBuried,53,Color.white);
                    SeaReward(0,"The compass points at the seabed. A name is etched beneath the lid.");
                }
                else if(interact) SeaNotice("Only wet sand. Try farther "+bearing+".",1.2f);
                seaHint.text=seaClock<seaToastUntil?seaToast:near?"A glint under your feet! Dig here.":
                    "Follow the needle "+bearing+"     /     "+Mathf.CeilToInt(d.magnitude/31)+" paces";
            }
            else
            {
                if(interact)
                {
                    int lamp=Array.FindIndex(SeaLamps,at=>Vector2.Distance(at,seaFeet)<77);
                    if(lamp<0) SeaNotice("Stand beside a lamp to light it.",1.3f);
                    else if(lamp==SeaMelody[seaLit])
                    {
                        seaLights[lamp].enabled=true;
                        if(++seaLit==3) SeaReward(2,"A blue light answers from below. It has been waiting for the Gull.");
                        else PlayChime();
                    }
                    else
                    {
                        foreach(var light in seaLights) light.enabled=false;
                        seaLit=0;
                        SeaNotice("The breeze snuffs out the flames. Start with the midday sun.",1.8f);
                    }
                }
                seaHint.text=seaClock<seaToastUntil?seaToast:"A sailor's riddle     /     The highest sun, then first light, then the last.";
            }
        }

        void TickOcean(bool escape,Gamepad pad)
        {
            if(clueCard)
            {
                if(escape || HarborSettings.Interact || Input.GetKeyDown(KeyCode.Return) ||
                    pad!=null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame))
                {
                    Destroy(clueCard.gameObject);
                    clueCard=null;
                }
                return;
            }
            if(escape || pad!=null && pad.buttonEast.wasPressedThisFrame)
            {
                if(seaLanding>=0) LeaveShore();
                else back?.Invoke();
                return;
            }
            float dt=Mathf.Min(Time.unscaledDeltaTime,.08f);
            seaClock+=dt;
            var move=ApproachInput();
            bool interact=HarborSettings.Interact || Input.GetKeyDown(KeyCode.Return);
            if(seaLanding>=0) { ShoreStep(move,interact,dt); return; }
            int shore=NearShore();
            if(interact && AtWatchDock) { game.World.EnterAtoll(); return; }
            if(interact && shore>=0 && seaCharge<=0) { EnterShore(shore); return; }
            if(interact && seaBoost<=0 && move.sqrMagnitude>.01f) seaBoost=1.5f;
            seaBoost=Mathf.Max(0,seaBoost-dt);
            var before=seaBoat;
            SailStep(move*(dt*(seaBoost>1?337:171)));
            Vector2 movement=seaBoat-before;
            WhaleStep(dt);
            LightPassage();
            if(seaPearl.gameObject.activeSelf && Vector2.Distance(seaBoat,seaPearl.anchoredPosition)<57)
            {
                seaPearl.gameObject.SetActive(false);
                SeaReward(3,"A pearl from the leviathan! You can hear the ocean inside.");
                seaRecovery=7;
            }
            DrawOcean(seaBoat==SeaMooring ? Vector2.zero : movement);
        }
    }
    internal static class OceanArt
    {
        static Sprite water,isle,beast;
        internal static Sprite Water=>water?water:water=Surface(false);
        internal static Sprite Isle=>isle?isle:isle=Surface(true);

        static Color32 Hue(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static Sprite Surface(bool land)
        {
            int w=land?216:320, h=land?128:180;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false)
            {
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave
            };
            var pixels=new Color32[w*h];
            var rng=new System.Random(118);
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                float swell=Mathf.PerlinNoise(x*.04f,y*.09f);
                float n=Mathf.PerlinNoise(x*.019f,y*.028f);
                int color;
                if(land)
                {
                    float radius=new Vector2((x-w/2f)/99,(y-h/2f)/56).magnitude+.12f*(swell-.5f)+.06f*(n-.5f);
                    if(radius>1.045f) continue;
                    color=radius>1.01f?0x60c6c8:radius>.98f?0xd8fff0:radius>.93f?0xb77154:
                        radius>.88f?0xeca96c:radius>.7f?0xffdb90:radius>.65f?0xaccd64:
                        n<.34f?0x469664:n<.63f?0x63b968:0x78c668;
                    if(radius<.64f && rng.Next(68)==0) color=0xcbea84;
                }
                else
                {
                    float value=n+.26f*swell+.35f*Mathf.Abs(x-160)/160f;
                    color=value<.45f?0x102953:value<.64f?0x123767:value<.79f?0x134878:
                        value<.91f?0x165a87:value<1.02f?0x176e96:0x228aa4;
                    if(swell>.64f && rng.Next(5)==0) color=0x50aabb;
                }
                pixels[y*w+x]=Hue(color);
            }
            if(!land) for(int i=0;i<380;i++)
            {
                int start=rng.Next(w-9)+w*rng.Next(h-2);
                int length=rng.Next(2,8);
                var tint=Hue(i%15==0?0x88e4d4:0x3086ac);
                for(int k=0;k<length;k++) pixels[start+k+(k==0||k==length-1?w:0)]=tint;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            sprite.hideFlags=HideFlags.DontSave;
            return sprite;
        }

        internal static Sprite DeepOne=>beast?beast:beast=SeasonArt.Paint("DeepOne",new[]{
            ".......................................00...................................",
            "......................................060.......00..........................",
            "........000....................000...0660.....0060..........................",
            "........06300.................0366000666000000660...........................",
            "........06663000..........000006666666666666666300000.......................",
            ".........066663300.......03666666666666666333333333330000...................",
            "..........0336666300...0033333333333333333333222222222333000................",
            "...........0233366330003333222233222233222232222222222222333000.............",
            "............01223333333322222222222222222221111111112222222233300...........",
            ".............012222222222227722227722227722111111111111222222222300.........",
            ".............011222222222222222222222222221110000111111111111222230.........",
            "............01222222222222222222222222221111085580111111111111111100........",
            "............01222333000011111111111111111111085580111000000000000000........",
            "...........012336600....0001111111111111111110880111009999999999990.........",
            "..........01236630.........0004444444222221111111100999919191919190.........",
            ".........01236300.............044442222222111101000999999999999900..........",
            ".........012600................0006222211111106666666666666666660...........",
            "........0100.....................0622211100004444444444444444000............",
            "........0.......................062211000....0000000000000000...............",
            "...............................062000.......................................",
            "..............................000..........................................."
        },"0123456789",new[]{Hue(0x09132d),Hue(0x18264a),Hue(0x363c75),Hue(0x406691),Hue(0x4c96a2),
            Hue(0xfff7ad),Hue(0x67dacf),Hue(0xa3eaec),Hue(0xff7c4e),Hue(0x962e50)},.5f);
    }
}
