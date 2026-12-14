using UnityEngine;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        void BuildRooms()
        {
            // Only the room under the camera renders. Each room shares a doorway at
            // the centre of its south wall so a save can always return to the right street.
            for(int id=0;id<RoomNames.Length;id++)
            {
                Vector2 at=RoomCentre(id);
                if (!SceneArt(RoomNames[id]+" Room"))
                {
                    var spr=HarborArt.Room(id);
                    var room=HarborArt.Place(transform,RoomNames[id],spr,at,1,-50);
                    room.transform.localScale=new Vector3(20.6f/spr.bounds.size.x,11.56f,1);
                }
                Block(at.x-8.48f,0,2.5f,12); Block(at.x+8.48f,0,2.5f,12);
                Block(at.x,4.2f,21,3.36f); Block(at.x,-5.2f,21,1.35f);
                var glow=Glow(at+Vector2.down*4.3f,1.75f,new Color(1f,.81f,.32f,.48f));
                glow.sortingOrder=-14;
                var sign=HarborArt.Place(transform,"Exit",HarborPaving.FerrySign(),at+new Vector2(1.05f,-4.87f),.72f,-7);
                sign.color=new Color(1f,.87f,.62f);
            }
        }
    }
}
