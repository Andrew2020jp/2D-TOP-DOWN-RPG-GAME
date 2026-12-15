using System;

namespace Cinderport
{
    public sealed partial class HarborProgress
    {
        public int chartPieces, wildElites, shoalQuest, ridgeQuest, silverFish, wildHarvests, harvestHour;

        public bool ValidFrontier => (uint)chartPieces<=3 && (uint)wildElites<=15 &&
            (uint)shoalQuest<=6 && (uint)ridgeQuest<=6 && (uint)silverFish<=99 &&
            (uint)wildHarvests<=255 && (uint)harvestHour<=TotalMinutes/60 &&
            (chartPieces==3 || (shoalQuest==0 && ridgeQuest==0 && wildElites<4)) &&
            (shoalQuest<5 || WildDefeated(2)) && (ridgeQuest<5 || WildDefeated(3)) &&
            (!WildDefeated(2) || shoalQuest>0) && (!WildDefeated(3) || ridgeQuest>0);

        public bool WildDefeated(int foe) => (wildElites & (1<<foe))!=0;
        public bool WinWild(int foe)
        {
            if((uint)foe>=4 || WildDefeated(foe) || foe==2 && shoalQuest==0 || foe==3 && ridgeQuest==0) return false;
            wildElites|=1<<foe;
            return true;
        }

        public bool CanHarvestWild(int spot) => (uint)spot<8 &&
            (harvestHour!=TotalMinutes/60 || (wildHarvests & (1<<spot))==0);

        public int HarvestWild(int spot)
        {
            if(!CanHarvestWild(spot)) return 0;
            if(harvestHour!=TotalMinutes/60) wildHarvests=0;
            harvestHour=TotalMinutes/60;
            wildHarvests|=1<<spot;
            bool fishing=spot%4<2;
            chartPieces|=fishing?1:2;
            int amount=(fishing?1:2)+(spot>=4?1:0);
            if(fishing)
            {
                amount+= (Raining?1:0)+(shoalQuest==6?1:0);
                silverFish=Math.Min(99,silverFish+amount);
            }
            return amount;
        }

        public int WildStep(int quest) => quest==0 ? shoalQuest : ridgeQuest;

        // 0 accepts the commission, 1..3 operate stations, 4 retrieves the keepsake, 5 hands it in.
        public bool AdvanceWild(int quest,int action)
        {
            if((uint)quest>=2 || chartPieces!=3) return false;
            int step=WildStep(quest);
            if(step>=6 || (step==4 && !WildDefeated(quest+2))) return false;
            int required=step>=1 && step<=3 ? Frontier.Order[quest][step-1] : step;
            if(action!=required) return false;
            if(quest==0) shoalQuest++; else ridgeQuest++;
            return true;
        }
    }

    // One cell spans two world units. The same grid drives the chart, collisions and traversal checks.
    public sealed class Frontier
    {
        public enum Ground { Grass, Road, Water, Rock, Bridge, Tree, House }
        public enum Kind { Port, Route, Secret, Gate, Fish, Ore, Elder, Trader, Rest, Switch, Cache, Elite, Patrol, Camp }
        public readonly struct Site
        {
            public readonly int x,y,id;
            public readonly Kind kind;
            public readonly string name;
            public Site(int x,int y,Kind kind,string name,int id=0)
            { this.x=x; this.y=y; this.kind=kind; this.name=name; this.id=id; }
        }
        public static readonly string[] Names={"Reedwater Coast","Copperpine Ridge","Hushwick","The Drowned Choir","Cinder Aqueduct"};
        public static readonly int[][] Order={new[]{2,1,3},new[]{3,2,1}};

        public static bool IsObjective(HarborProgress p,int zone,Site site)
        {
            if(zone<2)
            {
                if(p.chartPieces!=3)
                    return (site.kind==Kind.Fish && (p.chartPieces&1)==0 ||
                            site.kind==Kind.Ore && (p.chartPieces&2)==0) && p.CanHarvestWild(site.id);
                int step=p.WildStep(zone);
                if(step>=1 && step<=4) return site.kind==Kind.Gate;
                if(step==6 && p.WildStep(1-zone)==6) return false;
                if(zone==1 || step==6 && p.ridgeQuest>=1 && p.ridgeQuest<=4) return site.kind==Kind.Route;
                return site.kind==Kind.Secret;
            }
            if(zone==2)
                return site.kind==Kind.Elder && (p.WildStep(site.id)==0 || p.WildStep(site.id)==5);
            int q=zone-3, stage=p.WildStep(q);
            if(stage>=1 && stage<=3) return site.kind==Kind.Switch && site.id==Order[q][stage-1];
            if(stage==4) return site.kind==(p.WildDefeated(q+2)?Kind.Cache:Kind.Elite);
            return site.kind==Kind.Route;
        }

        public static readonly Site[][] Sites={
            new[]{
                new Site(0,-15,Kind.Port,"Return to port"),
                new Site(23,0,Kind.Route,Names[1],1),
                new Site(-21,11,Kind.Secret,"Moss arch",2),
                new Site(16,13,Kind.Gate,Names[3],3),
                new Site(-4,-9,Kind.Fish,"Reed pool",0),new Site(-9,6,Kind.Fish,"Kingfisher bend",1),
                new Site(18,-10,Kind.Ore,"Rust seam",2),new Site(-17,0,Kind.Ore,"Salt seam",3),
                new Site(8,9,Kind.Elite,"Crown jelly",0),
                new Site(4,-11,Kind.Camp,"Campfire"),
                new Site(-14,-7,Kind.Patrol,"Sand crab",3),new Site(11,-5,Kind.Patrol,"Mote",0),
                new Site(19,6,Kind.Patrol,"Jelly",2),new Site(-17,12,Kind.Patrol,"Mote",0)
            },
            new[]{
                new Site(-23,0,Kind.Route,Names[0]),new Site(20,13,Kind.Gate,Names[4],4),
                new Site(4,9,Kind.Fish,"Cloud pool",4),new Site(9,-6,Kind.Fish,"Tin falls",5),
                new Site(18,-12,Kind.Ore,"Amber seam",6),new Site(-14,10,Kind.Ore,"Copper seam",7),
                new Site(16,4,Kind.Elite,"Basalt claw",1),
                new Site(-18,3,Kind.Camp,"Campfire"),
                new Site(-13,-7,Kind.Patrol,"Spore",0),new Site(-7,7,Kind.Patrol,"Turtle",1),
                new Site(12,12,Kind.Patrol,"Crab",3),new Site(2,-11,Kind.Patrol,"Jelly",2)
            },
            new[]{
                new Site(0,-6,Kind.Route,Names[0]),new Site(-6,3,Kind.Elder,"Nell",0),
                new Site(6,3,Kind.Elder,"Orrin",1),new Site(-5,-2,Kind.Trader,"Finch"),
                new Site(5,-2,Kind.Rest,"June")
            },
            new[]{
                new Site(0,-8,Kind.Route,Names[0]),new Site(-10,5,Kind.Switch,"Gull bell",1),
                new Site(10,-5,Kind.Switch,"Wave bell",2),new Site(10,5,Kind.Switch,"Moon bell",3),
                new Site(0,8,Kind.Cache,"Choir loft"),new Site(0,5,Kind.Elite,"Pearl wisp",2),
                new Site(-9,-4,Kind.Patrol,"Crab",3),new Site(7,0,Kind.Patrol,"Jelly",2)
            },
            new[]{
                new Site(0,-8,Kind.Route,Names[1],1),new Site(10,6,Kind.Switch,"Forge wheel",1),
                new Site(-10,-4,Kind.Switch,"Mill wheel",2),new Site(-10,6,Kind.Switch,"Spring wheel",3),
                new Site(0,8,Kind.Cache,"Water tower"),new Site(0,5,Kind.Elite,"Kilnback",3),
                new Site(8,-4,Kind.Patrol,"Mote",0),new Site(-6,1,Kind.Patrol,"Turtle",1)
            }
        };
        public readonly int zone,halfX,halfY;
        public readonly Ground[,] terrain;
        public int Width=>halfX*2+1;
        public int Height=>halfY*2+1;
        public Frontier(int zone)
        {
            this.zone=zone;
            halfX=zone<2?26:zone==2?11:13;
            halfY=zone<2?18:zone==2?8:10;
            terrain=new Ground[Width,Height];
            for(int y=-halfY;y<=halfY;y++)
                for(int x=-halfX;x<=halfX;x++)
                    terrain[x+halfX,y+halfY]=Tile(x,y);
        }
        public static bool Open(Ground g)=>g==Ground.Grass || g==Ground.Road || g==Ground.Bridge;
        // A fishing spot is usable from shore. Place the float in the adjacent water cell.
        public bool FishingBank(Site site,out int side)
        {
            side=0;
            return site.kind==Kind.Fish && FishingBank(site.x,site.y,out side);
        }

        public bool FishingBank(int tileX,int tileY,out int side)
        {
            side=0;
            int x=tileX+halfX, y=tileY+halfY;
            if((uint)x>=Width || (uint)y>=Height || !Open(terrain[x,y])) return false;
            if(x>0 && terrain[x-1,y]==Ground.Water) side=-1;
            else if(x+1<Width && terrain[x+1,y]==Ground.Water) side=1;
            return side!=0;
        }

        Ground Tile(int x,int y)
        {
            int a=Math.Abs(x), b=Math.Abs(y);
            int seed=(x+37)*7919+(y+21)*199+zone*881;
            seed=(seed*31 ^ seed>>3) & 65535;
            if(a==halfX || b==halfY) return zone==0 || zone==3?Ground.Water:Ground.Rock;
            if(zone>=3)
            {
                bool wall=zone==3 ? (a==5 && y!=-6 && y!=3 || b==2 && a>=8 && a!=10) :
                    (b==2 && a!=8 || a==4 && b>2 && b!=6);
                if(wall) return zone==3 ? Ground.Water : Ground.Rock;
                return a==0 || b==6 || a==10 ? Ground.Road : Ground.Grass;
            }
            if(zone==2)
            {
                if(Math.Abs(a-6)<=1 && (y==5 || y==6)) return Ground.House;
                if(a==10 || y==7) return Ground.Tree;
                return a==0 || a==6 || y==2 || y==-3 ? Ground.Road : Ground.Grass;
            }
            int u=zone==0?x:-x,v=zone==0?y:-y;
            int river=-6+(int)Math.Round(1.5*Math.Sin(v*.58));
            if(v>=-10 && v<=-8) river=-6;
            if(v>=5 && v<=7) river=-7;
            if(Math.Abs(u-river)<=1) return b==0 || b==12 ? Ground.Bridge : Ground.Water;
            if(a==0 || b==0 || b==12 || a==18 || Math.Abs(x-3*Math.Sin(y*.29))<.75) return Ground.Road;
            foreach(var site in Sites[zone])
                if(Math.Abs(site.x-x)<=2 && Math.Abs(site.y-y)<=2) return Ground.Grass;
            if(a==25 || b==17 || seed%13<2) return seed%5<(zone==0?1:3)?Ground.Rock:Ground.Tree;
            return Ground.Grass;
        }
    }
}
