using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    // All dimensions are in world units. The physical shore, atlas and pixel paving
    // read the same one-unit grid. Expansion takes place around the old fountain.
    internal static class PortPlan
    {
        internal const int Left=-59, Right=59, Bottom=-34, Top=33;
        internal static readonly string[] Titles={
            "Bell Square", "Ember Row", "Mint Gardens", "West Bastion", "Tidewatch",
            "High Lanterns", "Copper Orchard", "Windmill Hill", "South Pier", "Shipyard", "Beacon Isle"
        };
        internal static readonly Vector2[] Anchors={
            new Vector2(0,0), new Vector2(-29,0), new Vector2(29,0), new Vector2(-50,0), new Vector2(50,0),
            new Vector2(0,23), new Vector2(-29,23), new Vector2(29,23),
            new Vector2(0,-23), new Vector2(-29,-23), new Vector2(29,-23)
        };

        // West, south, east, north. Small stepped corners and inlets break up the quays.
        static readonly RectInt[] Islands={
            Bounds(-14,-14,14,12), Bounds(-39,-14,-19,12), Bounds(19,-14,39,12),
            Bounds(-59,-10,-44,10), Bounds(44,-10,59,10),
            Bounds(-14,17,14,33), Bounds(-42,17,-19,32), Bounds(19,17,42,32),
            Bounds(-14,-28,14,-19), Bounds(-44,-29,-19,-19), Bounds(19,-29,44,-19)
        };
        internal static readonly RectInt[] Bridges={
            Bounds(-45,-2,-38,2),Bounds(-20,-2,-13,2),Bounds(13,-2,20,2),Bounds(38,-2,45,2),
            Bounds(-20,21,-13,25),Bounds(13,21,20,25),Bounds(-20,-25,-13,-21),Bounds(13,-25,20,-21),
            Bounds(-31,11,-27,18),Bounds(-2,11,2,18),Bounds(27,11,31,18),
            Bounds(-31,-20,-27,-13),Bounds(-2,-20,2,-13),Bounds(27,-20,31,-13),
            Bounds(-2,-34,2,-27),Bounds(-39,-34,-36,-28),Bounds(-32,-33,-29,-28),
            Bounds(30,-33,33,-28),Bounds(53,-16,56,-9),Bounds(-55,-16,-52,-9)
        };
        static RectInt Bounds(int x1,int y1,int x2,int y2) => new RectInt(x1,y1,x2-x1,y2-y1);

        // These are house footprints measured from the front wall. The matching
        // sprites and facade interactions are placed by HarborTown.
        internal readonly struct Building
        {
            internal readonly int art;
            internal readonly Vector2 foot;
            internal readonly float height, width;
            internal Building(int kind,float x,float y,float h,float w)
            { art=kind; foot=new Vector2(x,y); height=h; width=w; }
            internal Rect Base => new Rect(foot.x-width*.5f,foot.y,width,height);
        }
        // Negative indices refer to the four original city buildings (1..4).
        internal static readonly Building[] Homes = {
            new Building(-1,0,3.1f,5.2f,4.1f), new Building(-2,-29,3.1f,4.55f,3.7f),
            new Building(-3,29,3.1f,4.75f,4.4f), new Building(-4,40,-22,6.05f,4.25f),
            new Building(0,-8.7f,3.25f,5.58f,4.9f), new Building(1,8.7f,3.25f,5.7f,5.15f),
            new Building(4,0,25.4f,6.72f,5.5f), new Building(3,36,3.88f,4.26f,4),
            new Building(6,-8.9f,-10.1f,4.7f,4.06f), new Building(8,8.9f,-10.1f,4.62f,4.19f),
            new Building(8,-36,4.45f,4.63f,4.23f), new Building(5,-34.9f,-9.55f,5.08f,4.95f),
            new Building(6,-23,5.15f,3.97f,3.88f), new Building(7,22.85f,4.9f,4.97f,3.9f),
            new Building(3,35,-9.55f,4.28f,4.45f), new Building(5,-37,-21.15f,5.76f,5.63f),
            new Building(8,-23.5f,-21.33f,3.96f,3.74f), new Building(2,29,25.97f,6.8f,4.57f),
            new Building(6,37,25.78f,4.32f,3.75f), new Building(3,-35.1f,25.55f,4.76f,4.21f),
            new Building(8,-24,26,4.28f,3.94f), new Building(7,-8.2f,26.2f,4.9f,4.08f),
            new Building(1,8.4f,26.16f,4.65f,4.21f), new Building(7,52,3.24f,5.17f,4.41f),
            new Building(8,-52,3.24f,5.24f,4.61f), new Building(6,23.6f,-21,4.21f,3.81f)
        };
        internal static readonly Rect[] Structures=Array.ConvertAll(Homes,h=>h.Base);
        // Goods stalls, fountains, practice posts and the big garden trees share
        // this footprint registry with the walking directions.
        static readonly List<Rect> obstacles = new List<Rect>();
        // Sweep the centre against expanded rectangles. The player collider is
        // 0.85 by 0.68 with its centre 0.11 below the sprite pivot.
        static readonly List<Rect> swept = new List<Rect>();
        static readonly byte[,] terrain = new byte[Right-Left,Top-Bottom];
        static readonly byte[,] neighborhood = new byte[Right-Left,Top-Bottom];
        const int N=Right-Left, M=Top-Bottom;
        static PortPlan()
        {
            for(int district=0;district<Islands.Length;district++)
            {
                var r=Islands[district];
                for(int y=r.yMin;y<r.yMax;y++)
                for(int x=r.xMin;x<r.xMax;x++)
                {
                    int dx=Math.Min(x-r.xMin,r.xMax-x-1);
                    int dy=Math.Min(y-r.yMin,r.yMax-y-1);
                    if(dx+dy<(district<3?2:district>=8?1:3)) continue;
                    if((district==1 || district==2) && dx<2 && (y>=7 || y< -11)) continue;
                    if(district==6 && x< -36 && y<20) continue;
                    if(district==7 && x>36 && y<20) continue;
                    if(district==8 && (x<-10 || x>=10) && y< -26) continue;
                    terrain[x-Left,y-Bottom]=1;
                    neighborhood[x-Left,y-Bottom]=(byte)district;
                }
            }
            foreach(var r in Bridges)
            {
                for(int y=r.yMin;y<r.yMax;y++)
                for(int x=r.xMin;x<r.xMax;x++)
                {
                    terrain[x-Left,y-Bottom]=2;
                    neighborhood[x-Left,y-Bottom]=(byte)Nearest(new Vector2(x+.5f,y+.5f));
                }
            }
        }

        internal static int Tile(int x,int y) =>
            x>=Left && x<Right && y>=Bottom && y<Top ? terrain[x-Left,y-Bottom] : 0;
        internal static bool Land(float x,float y) => Tile(Mathf.FloorToInt(x),Mathf.FloorToInt(y))==1;
        internal static bool Deck(float x,float y) => Tile(Mathf.FloorToInt(x),Mathf.FloorToInt(y))==2;
        internal static bool Road(float x,float y) => Land(x,y) && Street(x,y)<0;
        internal static float Street(float x,float y)
        {
            float a=Mathf.Abs(x), b=Mathf.Abs(y);
            // Long quays, island spines and the forked promenade past the fountain.
            float d=Mathf.Min(b-1.76f,Mathf.Abs(b-23)-1.66f);
            if(a<43) d=Mathf.Min(d, Mathf.Abs(a-29)-1.45f);
            if(b>12 || y< -6) d=Mathf.Min(d,a-1.6f);
            if(a<14)
            {
                if(y>-12 && y<11)
                {
                    float curve=Mathf.Sqrt(x*x+(y+2.25f)*(y+2.25f));
                    d=Mathf.Min(d,curve-4.48f);
                    d=Mathf.Min(d,Mathf.Max(Mathf.Abs(a-4.32f)-1.1f,b-8.5f));
                    d=Mathf.Min(d,Mathf.Max(Mathf.Abs(b-8.4f)-1.25f,a-5.25f));
                    d=Mathf.Min(d,Mathf.Max(Mathf.Abs(a-8.85f)-1.18f,b-11.66f));
                    if(y>8) d=Mathf.Min(d,a-1.55f);
                }
                if(y>=20) d=Mathf.Min(d,Mathf.Abs(y-24.7f)-1.32f);
            }
            else if(a<43 && b<13)
            {
                float ring=Mathf.Sqrt((a-29)*(a-29)+(y+2)*(y+2));
                d=Mathf.Min(d,Mathf.Abs(ring-5.8f)-1.12f);
                if(y>2.6f && y<9) d=Mathf.Min(d,Mathf.Abs(a-32.8f)-.94f);
                if(y>8 && y<11) d=Mathf.Min(d,Mathf.Max(Mathf.Abs(y-9.5f)-1.06f,Mathf.Abs(a-30)-3.85f));
            }
            else if(a>=44) d=Mathf.Min(d,Mathf.Max(Mathf.Abs(a-53.8f)-1.05f,-y-11));
            if(b>18.5f && a<44) d=Mathf.Min(d,Mathf.Max(Mathf.Abs(b-23)-2.1f,Mathf.Abs(a-29)-4.3f));
            return d;
        }

        static int Nearest(Vector2 p)
        {
            float best=float.MaxValue;
            int id=0;
            for(int i=0;i<Anchors.Length;i++)
            {
                float d=(Anchors[i]-p).sqrMagnitude;
                if (d<best) { best=d; id=i; }
            }
            return id;
        }

        internal static int DistrictIndex(Vector2 p)
        {
            int x=Mathf.FloorToInt(p.x), y=Mathf.FloorToInt(p.y);
            return Tile(x,y)==0 ? Nearest(p) : neighborhood[x-Left,y-Bottom];
        }
        internal static string District(Vector2 p) => Titles[DistrictIndex(p)];

        // Bake one clearance grid when the city is built. A flood from the current
        // destination is reused as the hero moves, and it also guides the map pin.
        const int NavW=2*N, NavH=2*M;
        static readonly bool[] clear=new bool[NavW*NavH];
        static readonly int[] queue=new int[NavW*NavH];
        static readonly int[] cost=new int[NavW*NavH], distance=new int[NavW*NavH], index=new int[NavW*NavH];
        static readonly int[][] toward={new int[NavW*NavH],new int[NavW*NavH]};
        static readonly int[] goals={-1,-1};
        static int replace;
        internal static void BeginTown()
        {
            obstacles.Clear();
            swept.Clear();
            goals[0]=goals[1]=-1;
        }

        internal static void Obstacle(Rect rect)
        {
            obstacles.Add(rect);
            swept.Add(Rect.MinMaxRect(rect.xMin-.45f,rect.yMin-.26f,rect.xMax+.45f,rect.yMax+.48f));
        }

        internal static void BakePaths()
        {
            for(int i=0;i<clear.Length;i++)
            {
                Vector2 p=Point(i);
                clear[i]=Tile(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.y))!=0;
                if (!clear[i]) continue;
                for(int sx=-1;sx<=1;sx+=2)
                for(int sy=-1;sy<=1;sy+=2)
                    if (Tile(Mathf.FloorToInt(p.x+sx*.48f),Mathf.FloorToInt(p.y+sy*.48f-.1f))==0)
                        clear[i]=false;
            }
            foreach(Rect r in obstacles)
            {
                int x0=Mathf.Max(0,Mathf.FloorToInt((r.xMin-Left-.5f)*2));
                int x1=Mathf.Min(NavW-1,Mathf.CeilToInt((r.xMax-Left+.5f)*2));
                int y0=Mathf.Max(0,Mathf.FloorToInt((r.yMin-Bottom-.35f)*2));
                int y1=Mathf.Min(NavH-1,Mathf.CeilToInt((r.yMax-Bottom+.6f)*2));
                for(int y=y0;y<=y1;y++)
                for(int x=x0;x<=x1;x++)
                {
                    int i=y*NavW+x;
                    var p=Point(i);
                    if(p.x>r.xMin-.47f && p.x<r.xMax+.47f && p.y>r.yMin-.29f && p.y<r.yMax+.51f)
                        clear[i]=false;
                }
            }
            // Prefer the middle of paved streets over walking right at the water's edge.
            for(int i=0;i<clear.Length;i++)
            {
                if (!clear[i]) continue;
                var p=Point(i);
                int penalty=Street(p.x,p.y)>0 && !Deck(p.x,p.y) ? 4 : 0;
                // Only interior cells are clear, even on the outermost piers.
                if(!clear[i-1] || !clear[i+1] || !clear[i-NavW] || !clear[i+NavW]) penalty+=9;
                cost[i]=penalty;
            }
        }
        static Vector2 Point(int i) => new Vector2(Left+.25f+i%NavW*.5f,Bottom+.25f+i/NavW*.5f);
        static int Cell(Vector2 p) => Mathf.Clamp(Mathf.FloorToInt((p.y-Bottom)*2),0,NavH-1)*NavW+
            Mathf.Clamp(Mathf.FloorToInt((p.x-Left)*2),0,NavW-1);
        static int OpenCell(Vector2 p)
        {
            int at=Cell(p);
            if(clear[at]) return at;
            int nearest=-1;
            float best=float.MaxValue;
            for(int y=-6;y<=6;y++) for(int x=-6;x<=6;x++)
            {
                int i=at+y*NavW+x;
                if((uint)i>=clear.Length || !clear[i]) continue;
                float d=(Point(i)-p).sqrMagnitude;
                if(d<best) { best=d; nearest=i; }
            }
            return nearest;
        }
        static int[] FindPath(int target)
        {
            for(int i=0;i<goals.Length;i++) if(goals[i]==target) return toward[i];
            replace=1-replace;
            goals[replace]=target;
            var next=toward[replace];
            Array.Clear(next,0,next.Length);
            // A single reverse search serves every hero position for this target.
            // Each tile has at most one heap entry, including during a decrease-key.
            int num=0;
            for (int i=0;i<distance.Length;i++) { distance[i]=int.MaxValue; index[i]=-1; }
            void Set(int n,int tile) { queue[n]=tile; index[tile]=n; }
            void Visit(int tile,int prior,int score)
            {
                if(!clear[tile] || score>=distance[tile]) return;
                distance[tile]=score;
                next[tile]=prior+1;
                int n=index[tile]<0 ? num++ : index[tile];
                while(n>0)
                {
                    int parent=(n-1)/2;
                    if (distance[queue[parent]]<=score) break;
                    Set(n,queue[parent]);
                    n=parent;
                }
                Set(n,tile);
            }
            Visit(target,target,0);
            while(num>0)
            {
                int i=queue[0],last=queue[--num],n=0;
                while(n*2+1<num)
                {
                    int child=n*2+1;
                    if(child+1<num && distance[queue[child+1]]<distance[queue[child]]) child++;
                    if(distance[queue[child]]>=distance[last]) break;
                    Set(n,queue[child]);
                    n=child;
                }
                if(num>0) Set(n,last);
                index[i]=-1;
                int d=distance[i]+cost[i];
                for(int s=-1;s<=1;s+=2)
                {
                    int side=i+s, above=i+s*NavW;
                    Visit(side,i,d+10);
                    Visit(above,i,d+10);
                    if(!clear[side]) continue;
                    // A diagonal cannot slip between a house and a seawall.
                    if(clear[i+NavW]) Visit(side+NavW,i,d+14);
                    if(clear[i-NavW]) Visit(side-NavW,i,d+14);
                }
            }
            return next;
        }

        static bool Line(Vector2 a,Vector2 b)
        {
            // Sampling just the grid centres allows a shortcut to clip the corner
            // of a market stall. Test the entire swept segment, including corners.
            float x0=Mathf.Min(a.x,b.x),x1=Mathf.Max(a.x,b.x);
            float y0=Mathf.Min(a.y,b.y),y1=Mathf.Max(a.y,b.y);
            float dx=b.x-a.x, dy=b.y-a.y;
            float invX=dx==0 ? 0 : 1f/dx, invY=dy==0 ? 0 : 1f/dy;
            for(int i=0;i<swept.Count;i++)
            {
                var r=swept[i];
                if(x1<=r.xMin || x0>=r.xMax || y1<=r.yMin || y0>=r.yMax) continue;
                if(dx==0 || dy==0) return false;
                float enterX=((dx>0?r.xMin:r.xMax)-a.x)*invX;
                float exitX=((dx>0?r.xMax:r.xMin)-a.x)*invX;
                float enterY=((dy>0?r.yMin:r.yMax)-a.y)*invY;
                float exitY=((dy>0?r.yMax:r.yMin)-a.y)*invY;
                if(enterX<exitY && enterY<exitX) return false;
            }
            return true;
        }

        internal static Vector2 Waypoint(Vector2 from,Vector2 goal)
        {
            // The target may be the centre of a solid NPC or a gate. The player
            // can interact before touching it. All other legs must be fully clear.
            Vector2 delta=goal-from;
            if(delta.sqrMagnitude<1.21f || Line(from,goal-delta.normalized*1.05f)) return goal;
            int cell=OpenCell(from), target=OpenCell(goal);
            if (cell<0 || target<0 || cell==target) return goal;
            var path=FindPath(target);
            if(path[cell]==0) return goal;
            int look=cell, hidden=0;
            for(int i=0;i<96 && cell!=target;i++)
            {
                cell=path[cell]-1;
                if(Line(from,Point(cell))) { look=cell; hidden=0; }
                else if(++hidden>5) break;
            }
            Vector2 at=Point(look);
            // A point touching a wall can start inside the small safety margin.
            // In that case steer back onto the path instead of returning the same point.
            if((at-from).sqrMagnitude<.001f && look!=target) return Point(path[look]-1);
            return at;
        }

        internal static bool TryPin(Vector2 from,Vector2 at,out Vector2 result)
        {
            int cell=OpenCell(at);
            result=cell<0 ? at : Point(cell);
            return cell>=0 && (result-at).sqrMagnitude<=9f && Connected(from,result);
        }

        internal static bool Connected(Vector2 from,Vector2 goal)
        {
            int a=OpenCell(from),b=OpenCell(goal);
            return a>=0 && b>=0 && FindPath(b)[a]!=0;
        }
    }
}
