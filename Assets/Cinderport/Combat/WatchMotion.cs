using UnityEngine;
using P = Cinderport.WatchMotion.Pose;

namespace Cinderport
{
    internal static partial class HarborArt
    {
        internal static Sprite WatchSlice(string sheet,int id,RectInt crop,int x,int y,int ppu) =>
            Slice("Bellmaw"+sheet,id,crop,crop.height/(float)ppu,
                (crop.yMax-y)/(float)crop.height,(x-crop.x)/(float)crop.width);
    }

    // B17. Pin the shoulders while the flippers, throat and flukes move.
    // All coordinates are measured from the upper left of the original PNG.
    internal static class WatchMotion
    {
        internal const float Scale=4.1f;
        internal const float FarewellTime=2.1f, Unhook=.26f*FarewellTime;
        // Combat is paused during the close-up. A fixed-rate recording must
        // advance the water and poses together, independent of encoding time.
        internal static float CutawayStep => Time.captureDeltaTime>0 ? Time.captureDeltaTime :
            Mathf.Min(Time.unscaledDeltaTime,.08f);
        internal enum Pose
        {
            Rest, Rise, Call,
            Coast, Bank, Front, Paddle, Plunge, Turn,
            Cup, Inhale, Sing, Lift, Open, Cry,
            Down, Stroke, Kick, Curl, Flukes, Slap,
            Wince, Buck, Spent, Brace, Leap, Roll,
            Free, Look, Bow, Depart, Descend
        }

        internal readonly struct Frame
        {
            internal readonly Sprite sprite;
            internal readonly Vector2 bell, link;

            internal Frame(Sprite art,int x,int y,int bx,int by,int lx,int ly)
            {
                sprite=art;
                float unit=Scale/art.pixelsPerUnit;
                bell=new Vector2(bx-x,y-by)*unit;
                link=new Vector2(lx-x,y-ly)*unit;
            }
        }

        // The gutters vary across sheets. The last four coordinates locate
        // the clapper and the open end of the last painted iron link.
        static Frame Cut(string sheet,int cell,RectInt rect,int x,int y,int ppu,
            int bx=0,int by=0,int lx=0,int ly=0) =>
            new Frame(HarborArt.WatchSlice(sheet,cell,rect,x,y,ppu),x,y,bx,by,lx,ly);

        static Frame[] frames;
        internal static Frame Get(Pose pose)
        {
            if(frames==null || !frames[0].sprite) frames=new[]{
                new Frame(HarborArt.Full("Bellmaw"),627,627,585,622,1093,663),
                new Frame(HarborArt.Full("BellmawRise"),627,627,614,545,951,640),
                new Frame(HarborArt.Full("BellmawCall"),627,627,551,548,1137,528),

                Cut("Pass",0,new RectInt(0,0,524,500),234,268,447,198,218,379,229),
                Cut("Pass",1,new RectInt(524,0,481,500),775,266,485,747,236,945,219),
                Cut("Pass",2,new RectInt(1005,0,531,500),1279,258,465,1280,224,1409,232),
                Cut("Pass",3,new RectInt(0,500,500,524),264,762,485,247,718,415,740),
                Cut("Pass",4,new RectInt(500,500,491,524),730,822,491,679,809,832,716),
                Cut("Pass",5,new RectInt(991,500,545,524),1250,773,483,1220,731,1362,757),

                Cut("Song",0,new RectInt(0,0,500,504),272,279,469,273,240,416,251),
                Cut("Song",1,new RectInt(500,0,505,504),766,264,470,765,221,894,224),
                Cut("Song",2,new RectInt(1005,0,531,504),1268,262,475,1268,219,1400,230),
                Cut("Song",3,new RectInt(0,504,485,520),233,724,459,226,653,357,714),
                Cut("Song",4,new RectInt(485,504,503,520),736,757,461,706,717,855,723),
                Cut("Song",5,new RectInt(988,504,548,520),1247,762,464,1208,706,1345,731),

                Cut("Flukes",0,new RectInt(0,0,518,493),222,243,413,185,196,352,208),
                Cut("Flukes",1,new RectInt(518,0,520,493),742,252,444,711,203,868,205),
                Cut("Flukes",2,new RectInt(1038,0,498,493),1251,265,447,1214,222,1372,189),
                Cut("Flukes",3,new RectInt(0,493,480,531),245,785,468,219,754,384,766),
                Cut("Flukes",4,new RectInt(480,493,506,531),713,834,491,666,821,809,739),
                Cut("Flukes",5,new RectInt(986,493,550,531),1236,744,462,1241,677,1381,731),

                Cut("Recoil",0,new RectInt(0,0,520,457),227,277,448,183,225,355,228),
                Cut("Recoil",1,new RectInt(520,0,505,457),755,194,485,766,122,919,207),
                Cut("Recoil",2,new RectInt(1025,0,511,510),1228,254,479,1178,209,1356,167),
                Cut("Recoil",3,new RectInt(0,457,468,567),242,763,488,213,730,382,728),
                Cut("Recoil",4,new RectInt(468,457,523,567),729,657,494,754,541,909,580),
                Cut("Recoil",5,new RectInt(991,510,545,514),1242,768,489,1210,698,1361,742),

                Cut("Freedom",0,new RectInt(0,0,505,495),235,238,509),
                Cut("Freedom",1,new RectInt(505,0,517,495),773,244,521),
                Cut("Freedom",2,new RectInt(1022,0,514,495),1282,260,518),
                Cut("Freedom",3,new RectInt(0,495,533,529),239,787,496),
                Cut("Freedom",4,new RectInt(533,495,496,529),765,802,507)
            };
            return frames[(int)pose];
        }

        internal static Sprite Bell => HarborArt.WatchSlice("Freedom",5,
            new RectInt(1029,495,507,529),1266,853,1180);

        // Poses are held up to the next key, in percent of the existing
        // action. A shorter windup still reaches its release on the hit.
        internal enum Clip
        {
            Swim, Turn, Entrance, Peal, Echo, Breakers, Dive, Undertow, Sweep, TwinIn, TwinOut,
            Exhale, Settle, FollowThrough, Flinch, Counter, Broken, FirstChain, LastChain, Farewell
        }
        internal static readonly (int at,Pose pose)[][] Keys={
            new[]{(0,P.Rest),(14,P.Paddle),(28,P.Stroke),(43,P.Down),(55,P.Coast),(68,P.Kick),(82,P.Bank),(92,P.Rest)},
            new[]{(0,P.Bank),(18,P.Paddle),(35,P.Front),(65,P.Paddle),(82,P.Bank)},
            new[]{(0,P.Down),(5,P.Coast),(10,P.Kick),(14,P.Curl),(18,P.Brace),(22,P.Rise),(26,P.Lift),
                (30,P.Leap),(35,P.Cry),(41,P.Call),(57,P.Open),(62,P.Paddle),(67,P.Front),(72,P.Cup),
                (77,P.Front),(84,P.Paddle),(91,P.Bank),(96,P.Rest)},
            new[]{(0,P.Bank),(12,P.Paddle),(24,P.Front),(38,P.Cup),(62,P.Inhale),(82,P.Sing)},
            new[]{(0,P.Sing),(14,P.Inhale),(27,P.Front),(42,P.Paddle),(55,P.Open),(76,P.Call)},
            new[]{(0,P.Turn),(12,P.Curl),(27,P.Brace),(43,P.Rise),(56,P.Lift),(68,P.Leap),(84,P.Roll),(94,P.Slap)},
            new[]{(0,P.Kick),(9,P.Bank),(16,P.Plunge),(25,P.Flukes),(42,P.Coast),(57,P.Stroke),
                (67,P.Curl),(74,P.Rise),(85,P.Lift),(94,P.Cry)},
            new[]{(0,P.Paddle),(13,P.Front),(23,P.Inhale),(35,P.Sing),(52,P.Inhale),(69,P.Cup),(87,P.Front),(96,P.Sing)},
            new[]{(0,P.Coast),(12,P.Stroke),(22,P.Turn),(33,P.Curl),(49,P.Plunge),(63,P.Flukes),
                (81,P.Kick),(89,P.Coast),(95,P.Down),(99,P.Slap)},
            new[]{(0,P.Paddle),(12,P.Front),(23,P.Cup),(40,P.Front),(51,P.Paddle),(64,P.Rise),(75,P.Open),(87,P.Call)},
            new[]{(0,P.Call),(11,P.Cry),(23,P.Roll),(37,P.Lift),(49,P.Rise),(62,P.Paddle),(73,P.Front),(82,P.Inhale),(91,P.Sing)},
            new[]{(0,P.Sing),(14,P.Inhale),(28,P.Front),(49,P.Paddle),(72,P.Rest)},
            new[]{(0,P.Call),(17,P.Open),(35,P.Paddle),(57,P.Bank),(82,P.Rest)},
            new[]{(0,P.Slap),(19,P.Down),(36,P.Coast),(54,P.Stroke),(75,P.Turn),(91,P.Rest)},
            new[]{(0,P.Wince),(56,P.Coast),(82,P.Rest)},
            new[]{(0,P.Wince),(14,P.Buck),(40,P.Lift),(55,P.Wince),(67,P.Spent),(89,P.Paddle)},
            new[]{(0,P.Wince),(15,P.Spent),(76,P.Wince),(87,P.Paddle)},
            new[]{(0,P.Brace),(16,P.Buck),(32,P.Lift),(45,P.Leap),(60,P.Cry),(74,P.Open),(86,P.Paddle),(95,P.Rest)},
            new[]{(0,P.Curl),(14,P.Brace),(24,P.Rise),(36,P.Roll),(50,P.Cry),(64,P.Call),(79,P.Open),(91,P.Rest)},
            new[]{(0,P.Spent),(6,P.Paddle),(10,P.Front),(17,P.Lift),(26,P.Free),(33,P.Depart),
                (39,P.Look),(55,P.Bow),(81,P.Descend)}
        };

        internal static Frame Sample(Clip clip,float t)
        {
            var keys=Keys[(int)clip];
            int i=keys.Length-1;
            while(i>0 && keys[i].at>t*100) i--;
            return Get(keys[i].pose);
        }

        // The flukes hit first. The shoulders keep travelling until the
        // displaced water lifts them, then settle with a much smaller overshoot.
        // Sample in seconds so a hit reaction can change the pose mid-stroke.
        internal const float TailSettle=.66f;
        internal static void TailRecoil(float age,ref float y,ref float pitch,ref float dx)
        {
            if(age<0 || age>=TailSettle) return;
            float plunge=Mathf.SmoothStep(0,1,age/.19f);
            float lift=Mathf.SmoothStep(0,1,(age-.19f)/.25f);
            float settle=Mathf.SmoothStep(0,1,(age-.44f)/(TailSettle-.44f));
            y+=-.13f*(1-plunge)-.76f*(plunge-lift)+.16f*(lift-settle);
            pitch+=-6*(1-plunge)+8*(plunge-lift)-2*(lift-settle);
            dx-=.32f*(Mathf.SmoothStep(0,1,age/.24f)-Mathf.SmoothStep(0,1,(age-.24f)/(TailSettle-.24f)));
        }
    }
}
