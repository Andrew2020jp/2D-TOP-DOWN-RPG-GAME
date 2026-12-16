using UnityEngine;

namespace Cinderport
{
    // A scene has four independently editable floors, or one guardian room.
    public sealed class TrialStage : MonoBehaviour
    {
        [Range(0,11)] public int floor;
        public bool arena;
        public Transform arrival;
        public Transform[] sites;
        public Transform patrols;
        public SpriteRenderer guardian;

        public static string SceneName(int floor,bool arena) =>
            (arena ? HarborDepths.Bosses : HarborDepths.Names)[floor/4];

        // The three lamps match the inscription, companion task and sentry on the chart.
        static readonly Sprite[,] steps=new Sprite[3,8];
        internal static Sprite StairArt(int trial,int seals)
        {
            if(steps[trial,seals]) return steps[trial,seals];
            Color32 Ink(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            Color32 Lamp(int bit)=>Ink((seals&bit)==0 ? 0x492d48 : 0x71ffdb);
            var palette=new[]{
                Ink(0x161325), Ink(0x33253a), Ink(0x67434a), Ink(0xbd8044), Ink(0xffdc80),
                Ink(trial==0?0x84503e:trial==1?0x4c537d:0x446661),
                Ink(trial==0?0xd09057:trial==1?0x849acc:0x83ac86),
                Ink(trial==0?0xffca82:trial==1?0xc0eaff:0xd3df9a),
                Lamp(1),Lamp(2),Lamp(4),Ink(seals==7?0x93fff0:0xc78849)
            };
            return steps[trial,seals]=SeasonArt.Paint("TrialStairs"+trial+"_"+seals,new[]{
                "      ##############      ",
                "    ##++++++++++++++##    ",
                "   #++##====##====##++#   ",
                "  #+=#11#==#22#==#33#=+#  ",
                "  #=#1111##2222##3333#=#  ",
                "  #::#11#::#22#::#33#::#  ",
                " ######################## ",
                " #HMM#..............#HMM# ",
                " #MSS#....******....#MSS# ",
                " #SS#...##########...#SS# ",
                " #MH#...MMMMMMMMMM...#MH# ",
                " #SS#..#SSSSSSSSSS#..#SS# ",
                " #SM#..#HHHHHHHHHH#..#SM# ",
                " #SS#.#MMMMMMMMMMMM#.#SS# ",
                " #MH#.#SSSSSSSSSSSS#.#MH# ",
                "##SS##HHHHHHHHHHHHHH##SS##",
                "#+==+#MMMMMMMMMMMMMM#+==+#",
                "#=::=#SSSSSSSSSSSSSS#=::=#",
                "#SSS#HHHHHHHHHHHHHHHH#SSS#",
                "#MMM#MMMMMMMMMMMMMMMM#MMM#",
                "####SSSSSSSSSSSSSSSSSS####",
                "   ####################   "
            },"#.:=+SMH123*",palette,0,17);
        }

        void OnEnable() => SpriteContour.FitStage(gameObject);

        void Awake()
        {
            // The editor displays every floor side by side. Never briefly overlap the port.
            gameObject.SetActive(false);
        }
    }
}
