using UnityEngine;

namespace Cinderport
{
    public sealed partial class InlandEnemy
    {
        enum FieldBody { Other, Slime, Ghost, Grape }
        FieldBody family;
        Sprite original;
        Sprite[] attack;
        int pose=-1;
        float drift;

        void BindMotion()
        {
            if(Opening || passive || !body || !body.sprite) return;
            original=body.sprite;
            if(original.texture.name=="Ghost")
            {
                family=FieldBody.Ghost;
                attack=GhostArt.Frames;
                drift=Mathf.Repeat(GetInstanceID()*.37f,1);
                return;
            }

            // The old desktop preview reuses the demo's resource archive.
            // Keep its animator in control when the newer clips are absent.
            bool grape=GetComponent<Grape>();
            if(!grape && !original.texture.name.StartsWith("spr_Blue_slime_")) return;
            var moves=FieldAttacks.Load();
            if(!moves) return;
            attack=grape ? moves.grape : moves.hop;
            family=grape ? FieldBody.Grape : FieldBody.Slime;
        }

        void Brace(float k,Vector2 target)
        {
            if(family==FieldBody.Other) return;
            if(Mathf.Abs(target.x-transform.position.x)>.05f) body.flipX=target.x<transform.position.x;
            if(family==FieldBody.Slime) pose=Mathf.Min(6,(int)(k*7));
            else if(family==FieldBody.Grape) pose=Mathf.Min(2,(int)(k*3));
            else pose=k<.35f ? 0 : k<.79f ? 1 : 2;
        }

        void HopFrame(float k)
        {
            if(family==FieldBody.Slime) pose=7+Mathf.Min(7,(int)(k*8));
            if(family==FieldBody.Grape) pose=3+Mathf.Min(2,(int)(k*3));
        }

        // Override the sampled image only while the move owns it. In particular
        // L03 should never fire the Grape animation event from a melee hop.
        void DrawMotion()
        {
            if(family==FieldBody.Other) return;
            if(family==FieldBody.Ghost)
            {
                if(!HarborGame.Blocked) drift=Mathf.Repeat(drift+Time.deltaTime*1.8f,1);
                body.sprite=pose>=0 ? attack[pose] : blink>0 ? attack[4] :
                    drift<.5f ? original : attack[0];
            }
            else if(pose>=0) body.sprite=attack[pose];
        }

        void ReleaseMotion()
        {
            if(pose>=0 && body && original) body.sprite=original;
            pose=-1;
        }
    }

    // L02 has only a single authored idle sprite. Keep its 16-PPU palette,
    // centre and silhouette as its tail curls and it draws in a breath.
    internal static class GhostArt
    {
        static Sprite[] frames;
        static Color32 Ink(int value) => new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,255);
        static readonly Color32[] palette={ new Color32(0,0,0,0), Ink(0x116066), Ink(0x333333),
            Ink(0x7bdde4), Ink(0xa6f9ff), Ink(0xe1fdff), Ink(0xffffff) };
        static Sprite Draw(int i,params string[] rows) =>
            SeasonArt.Paint("Ghost"+i,rows,".mkdsbw",palette,6f/18f,16);
        internal static Sprite[] Frames => frames ??= new[] {
            Draw(0,
                ".........kkk........",
                ".......kkbbskk......",
                "......kbbsssssk.....",
                "......kbssssssk.....",
                ".....kbsswkswksk....",
                ".....kbsskkskksk....",
                ".....kbssssssssk....",
                "....kkbsssssssdkk...",
                "...kbddssssmmdsssk..",
                "...kssdsssmmmmdsdk..",
                "....kmdsssmmmmdkk...",
                ".....kbsssdmmdsk....",
                ".....kbssssddsdk....",
                "......kbsssssdk.....",
                ".....kbssssssdk.....",
                "...kkbssssssdk......",
                "..kbddddddddk.......",
                "...kkkkkkkkk........"),
            Draw(1,
                "....................",
                "..........kkk.......",
                "........kkbbskk.....",
                ".......kbbsssssk....",
                "......kbssssssssk...",
                ".....kbsskksskkdk...",
                ".....kbssssssssdkk..",
                ".....kbsssssssdssk..",
                ".....kbsddsmmsdbsk..",
                "......kbbbsddsdmk...",
                "......kssddsssdk....",
                "..kk..kbssssssdk....",
                "..kbkkbssssssdk.....",
                "...kbbsssssssdk.....",
                "....kdddddddk.......",
                ".....kkkkkkk........",
                "....................",
                "...................."),
            Draw(2,
                "........kkk.........",
                "......kkbbskk.......",
                "....kkbbsssssk......",
                "....kbsssssssk......",
                "..kkbsswkswksdk.kk..",
                ".kbsbsskkskksdkkbsk.",
                ".kssbssssssssdsdssk.",
                "..kddsssdmmdsddsdk..",
                "...kkssmmmmmdsskk...",
                "....kssmmmmmdsdk....",
                "....kbssdmmdssdk....",
                ".....kbsssddsdk.....",
                ".....kbssssssdk.....",
                "......kbsssssdk.....",
                ".......kbsssdk......",
                "......kbsssdk.......",
                ".....kbddddk........",
                "......kkkkk........."),
            Draw(3,
                "....................",
                "..........kkkk......",
                "........kkbbbskk....",
                "......kkbsssssssk...",
                "....kkbbssskssskk...",
                "...kbbssssskkskksk..",
                "...kdsbsssssssssdk..",
                "....kddsssmmmmmmddk.",
                ".....kbssmmmmmmmmsk.",
                "....kbsssmmmmmmmmsk.",
                "...kbssbsmmmmmmmdk..",
                "...kbssbsdmmmmmddk..",
                "..kbssssdssdddddk...",
                ".kbddddssssssddk....",
                "..kkkkdddddddk......",
                "......kkkkkkk.......",
                "....................",
                "...................."),
            Draw(4,
                ".......kkk..........",
                ".....kkbbskk........",
                "....kbbsssssk.......",
                "....kbskssskk.......",
                "..kkbsssksskdk......",
                ".kbsbssksdsskk......",
                ".kssbssssmmmdk......",
                "..kddssssdmmdk......",
                "...kkbsssssssdk.....",
                "....kbsssdssddk.....",
                ".....kbssssdssk.....",
                "......kbssssdkk.....",
                ".......kbsssdk......",
                "........kbsssk......",
                ".........kbssskk....",
                "..........kbbsssk...",
                "...........kdddddk..",
                "............kkkkk...")
        };
    }
}
