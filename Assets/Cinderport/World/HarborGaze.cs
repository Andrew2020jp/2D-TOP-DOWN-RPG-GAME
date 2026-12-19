using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Cinderport
{
    // Some three-quarter faces have one dark stripe between two white blocks.
    // Overlay just that stripe with Rusk's two pupils, following the original face.
    // The art, wardrobe, hair, glasses and poses are unchanged.
    internal sealed class HarborGaze : MonoBehaviour
    {
        SpriteRenderer actor, eyes;
        SortingGroup group;
        Vector3 position;
        Sprite expression;
        int person;
        bool natural, closed;
        float nextBlink, openAt;
        Sprite idle;
        static readonly Sprite[] Lids=new Sprite[3];

        // Some residents already have two distinct pupils. Use their original
        // expression between blinks, also in the journal and during dialogue.
        static bool NativeEyes(int id) => id==-2 || id==5 || id==25 || id==29 || id==42;

        static Sprite Blink(int id)
        {
            int shade = id==9 || id==25 || id==42 ? 2 :
                id==3 || id==4 || id==13 || id==22 || id==28 || id==39 ? 1 : 0;
            if (Lids[shade]) return Lids[shade];
            var skin=shade==2 ? new Color32(157,97,75,255) : shade==1 ?
                new Color32(197,125,82,255) : new Color32(246,179,139,255);
            var ink=new Color32(49,27,46,255);
            var tex=new Texture2D(11,5,TextureFormat.RGBA32,false) {
                name="Blink",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave
            };
            var pixels=new Color32[55];
            for (int n=0;n<pixels.Length;n++)
            {
                int x=n%11, y=n/11;
                pixels[n]=y==1 && (x<4 || x>=7) || y==2 && (x==0 || x==10) ? ink : skin;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,11,5),new Vector2(.5f,.5f),5,0,SpriteMeshType.FullRect);
            sprite.name="Blink";
            sprite.hideFlags=HideFlags.DontSave;
            return Lids[shade]=sprite;
        }

        // Keep the four story characters separate from the resident indices.
        internal static int Citizen(int id) => -1 - id;

        // Bounds in the original resident sheet, measured from the top left.
        static bool Region(int id, Sprite sprite, out Rect bounds)
        {
            Rect r;
            switch (id)
            {
                case -1: r=sprite.name=="Greetings0" ? new Rect(372,344,42,21) :
                                                       new Rect(374,354,42,20); break; // Mara
                case -2: r=new Rect(906,331,54,24); break;  // Bram
                case 5:  r=new Rect(556,511,41,19); break;  // Bryn
                case 25: r=new Rect(556,158,40,20); break;  // Miro
                case 29: r=new Rect(545,501,41,19); break;  // Tarn
                case 42: r=new Rect(884,508,56,20); break;  // Rusk
                case -3: r=new Rect(374,909,40,21); break;  // Sera
                case -4: r=new Rect(912,906,40,22); break;  // Pip
                case 0:  r=new Rect(220,183,32,18); break;  // Linn
                case 1:  r=new Rect(546,168,34,18); break;  // Orin
                case 3:  r=new Rect(1261,156,33,20); break; // Moss
                case 4:  r=new Rect(204,516,31,18); break;  // Ada
                case 6:  r=new Rect(916,521,33,18); break;  // Yva
                case 7:  r=new Rect(1280,529,31,19); break; // Kit
                case 8:  r=new Rect(190,884,33,18); break;  // Iona
                case 9:  r=new Rect(561,879,35,19); break;  // Niko
                case 10: r=new Rect(905,883,33,20); break;  // Morel
                case 11: r=new Rect(1268,886,33,18); break; // Fen
                case 12: r=new Rect(221,184,32,20); break;  // Vela
                case 13: r=new Rect(552,168,34,21); break;  // Hake
                case 14: r=new Rect(910,187,32,20); break;  // Bea
                case 15: r=new Rect(1271,186,32,20); break; // Uma
                case 17: r=new Rect(560,524,32,20); break;  // Finch
                case 18: r=new Rect(911,518,32,20); break;  // Coral
                case 19: r=new Rect(1271,514,33,20); break; // Reef
                case 20: r=new Rect(212,867,34,22); break;  // Flint
                case 21: r=new Rect(564,872,34,21); break;  // Ruby
                case 22: r=new Rect(907,874,33,21); break;  // Opal
                case 23: r=new Rect(1282,877,33,20); break; // Teo
                case 24: r=new Rect(214,191,30,17); break;  // Edda
                case 26: r=new Rect(901,182,33,18); break;  // Cleo
                case 27: r=new Rect(1252,164,32,18); break; // Sen
                case 28: r=new Rect(220,524,30,18); break;  // Iris
                case 30: r=new Rect(914,523,32,18); break;  // Alma
                case 31: r=new Rect(1272,522,32,18); break; // Lute
                case 32: r=new Rect(213,868,32,18); break;  // Nell
                case 33: r=new Rect(560,873,32,19); break;  // Skip
                case 34: r=new Rect(910,871,32,19); break;  // Mo
                case 36: r=new Rect(206,181,32,19); break;  // Elin
                case 38: r=new Rect(913,180,32,18); break;  // Fern
                case 39: r=new Rect(1266,172,30,18); break; // Zuri
                case 40: r=new Rect(189,508,33,18); break;  // Oat
                case 41: r=new Rect(553,520,32,18); break;  // Pella
                case 43: r=new Rect(1270,510,32,17); break; // Tess
                case 44: r=new Rect(241,866,31,18); break;  // Doran
                case 45: r=new Rect(566,892,32,18); break;  // Mia
                case 47: r=new Rect(1246,887,30,18); break; // Anya
                default: bounds=default; return false;
            }
            // The editor uses single-sprite crops. Eye locations are measured
            // on the original sheet, so use its rect for the coordinate conversion.
            if (sprite.name.StartsWith("Resident_") || sprite.name.StartsWith("Citizen_"))
                sprite=id<0 ? HarborArt.Citizen(-1-id) : HarborArt.Resident(id);
            bounds=new Rect(r.x-sprite.rect.x,sprite.texture.height-r.yMax-sprite.rect.y,r.width,r.height);
            return true;
        }

        internal static void Wear(SpriteRenderer resident,int id)
        {
            if (!Region(id,resident.sprite,out _)) return;
            var face=resident.gameObject.AddComponent<HarborGaze>();
            face.actor=resident;
            face.idle=resident.sprite;
            face.natural=NativeEyes(id);
            face.nextBlink=Time.time+1.3f+Mathf.Repeat(id*1.731f,3.8f);
            if (!resident.TryGetComponent(out face.group)) face.group=resident.gameObject.AddComponent<SortingGroup>();
            face.group.sortingLayerID=resident.sortingLayerID;
            face.eyes=BossArt.NewSprite(resident.transform,"Gaze",HarborArt.OpenEyes,Color.white,3);
            face.person=id;
            face.LateUpdate();
        }

        void Place(Sprite sprite, Rect r)
        {
            expression=sprite;
            float ppu=sprite.pixelsPerUnit;
            position=(r.center-sprite.pivot)/ppu;
            Vector2 size=eyes.sprite.bounds.size;
            eyes.transform.localScale=new Vector3(r.width/(ppu*size.x),r.height/(ppu*size.y),1);
        }

        void LateUpdate()
        {
            if (group.sortingOrder!=actor.sortingOrder) group.sortingOrder=actor.sortingOrder;
            eyes.sortingOrder=actor.sortingOrder+3;
            float now=Time.time;
            if (now>=nextBlink)
            {
                openAt=now+.116f;
                nextBlink=now+3.15f+Mathf.Repeat(person*1.31f+now*.67f,2.74f);
            }
            bool blink=now<openAt;
            // A hand-authored walking frame supplies its own face.
            bool visible=actor.enabled && actor.sprite && (person<0 || idle==actor.sprite) && (blink || !natural);
            if (eyes.enabled!=visible) eyes.enabled=visible;
            if (!visible) return;
            bool changed=actor.sprite!=expression || closed!=blink;
            if (changed && Region(person,actor.sprite,out var r))
            {
                closed=blink;
                eyes.sprite=blink ? Blink(person) : HarborArt.OpenEyes;
                Place(actor.sprite,r);
            }
            if (!changed && eyes.flipX==actor.flipX) return;
            eyes.flipX=actor.flipX;
            eyes.transform.localPosition=actor.flipX ? new Vector3(-position.x,position.y,0) : position;
        }

        internal static void Portrait(Image image,int id,string dialogue=null)
        {
            if (NativeEyes(id) || !Region(id,image.sprite,out var r)) return;
            var size=image.rectTransform.rect.size;
            var sheet=image.sprite.rect.size;
            float ratio=Mathf.Min(size.x/sheet.x,size.y/sheet.y);
            var child=new GameObject("Gaze",typeof(RectTransform),typeof(Image));
            child.layer=image.gameObject.layer;
            var overlay=child.GetComponent<Image>();
            overlay.sprite=HarborArt.OpenEyes;
            overlay.raycastTarget=false;
            var tr=overlay.rectTransform;
            tr.SetParent(image.rectTransform,false);
            tr.sizeDelta=r.size*ratio;
            tr.anchoredPosition=(r.center-sheet*.5f)*ratio;
            if(string.IsNullOrEmpty(dialogue)) return;
            // Match the authored beats, leaving unrelated portraits and journal entries alone.
            bool joy=dialogue.StartsWith("You heard my bell!") || dialogue.StartsWith("You're Pip's guest!") ||
                dialogue.StartsWith("All five lamps!") || dialogue.StartsWith("Can I tell you a secret?");
            bool tears=dialogue.StartsWith("She always flashes twice.");
            bool worry=tears || dialogue.Contains("distress") || dialogue.Contains("still out there") ||
                dialogue.Contains("show her?") || dialogue.StartsWith("A crack right");
            bool stern=dialogue.StartsWith("The Kiln Warden");
            bool surprised=dialogue.StartsWith("We have the flame!") || dialogue.StartsWith("I saw a red sail!");
            if(!joy && !worry && !stern && !surprised) return;
            if(joy) overlay.sprite=Blink(id);
            if(surprised) tr.localScale=new Vector3(1,1.18f,1);
            void Mark(string label,float x,float y,float w,float h,float tilt,Color tint)
            {
                var mark=new GameObject(label,typeof(RectTransform),typeof(Image));
                mark.layer=child.layer;
                var paint=mark.GetComponent<Image>();
                paint.raycastTarget=false;
                paint.color=tint;
                var rect=paint.rectTransform;
                rect.SetParent(tr,false);
                rect.sizeDelta=new Vector2(w,h);
                rect.anchoredPosition=new Vector2(x,y);
                rect.localRotation=Quaternion.Euler(0,0,tilt);
            }
            float width=tr.sizeDelta.x, height=tr.sizeDelta.y;
            for(int side=-1;side<=1;side+=2)
            {
                if(joy) Mark("Blush",side*width*.48f,-height*.53f,5,2,0,new Color(1,.35f,.28f,.72f));
                else Mark("Brow",side*width*.32f,height*.54f+(surprised?2:0),width*.29f,1.6f,
                    side*(stern?24:worry?-20:0),new Color32(56,29,42,255));
            }
            if(tears) Mark("Tear",width*.41f,-height*.68f,2,5,0,new Color32(147,225,255,244));
        }
    }
}
