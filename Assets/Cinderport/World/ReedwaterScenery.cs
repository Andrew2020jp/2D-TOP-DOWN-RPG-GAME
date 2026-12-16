#if UNITY_EDITOR
using UnityEngine;
using Ground=Cinderport.Frontier.Ground;

namespace Cinderport
{
    public sealed partial class HarborWorld
    {
        // Authored once into the additive scene. Keep the navigation and combat
        // lanes open. Buildings and solid props follow their painted edges.
        void DressReedwater()
        {
            void Put(string name,Sprite art,float x,float y,float h,int order=-17)
            {
                var at=new Vector2(x,y);
                var prop=WildPlace(name,art,at,h,order);
                // Herbs are low enough to wade through and moored boats float.
                if(art!=HarborArt.Supply(1) && art!=HarborArt.Prop(5) && name!="Meadow" && !WildWater(at)) Solidify(prop);
            }
            void Shelter(string label,Sprite art,float x,float y,float h) =>
                Solidify(WildPlace(label,art,new Vector2(x,y),h,-17));
            void Garden(float x,float y)
            {
                Put("Sea lavender",HarborArt.Prop(5),x,y,.92f);
                Put("Starwort",HarborArt.Supply(1),x+.75f,y-.21f,.68f);
            }
            void Stores(float x,float y)
            {
                Put("Rope and crates",HarborArt.Prop(7),x,y,1.32f);
                Put("Salt sacks",HarborArt.Market(5),x+1,y-.26f,.95f);
            }

            // Shellfish market facing the landing. Leave the pier and the path
            // to the camp clear for a full party.
            Shelter("Ivo's fish stall",HarborArt.Market(0),4,-14.58f,2.63f);
            WildBuilding("Wharf shed",5,new Vector2(7.9f,-14.34f),3.75f);
            Put("Repair bench",HarborArt.Market(7),7.12f,-16.43f,1.1f);
            Put("Net basket",WharfDetails.Creel,5.38f,-16.14f,.92f);
            Put("Catch of the day",WharfDetails.Creel,2.49f,-15.3f,.79f);
            WildLamp(new Vector2(2.22f,-14.6f));
            Garden(8.96f,-15.24f);
            Shelter("Canvas by the fire",CampArt.Tent,6,-20.04f,2.12f);
            Put("Soup pot",CampArt.Pot,6.78f,-22.06f,.68f);
            Shelter("Fresh catch",HarborArt.Market(0),-5.54f,-16.1f,1.92f);
            Put("Fish box",HarborArt.Prop(7),-6.8f,-16.55f,1.06f);

            // The village crossroads and its eastern orchard.
            WildBuilding("Pella's cottage",-3,new Vector2(4.2f,5.35f),3.74f);
            Shelter("Sunshade",HarborArt.Market(1),7.36f,4.5f,2.32f);
            Put("Fish kettle",CampArt.Pot,5.25f,3.66f,.82f);
            Garden(2.12f,5.06f);
            Shelter("Water well",HarborArt.Market(3),-3.48f,3.32f,2.01f);
            Garden(-4.69f,3.45f);
            Put("Rest bench",HarborArt.Market(7),-4.85f,-2.03f,1.2f);
            Put("Orchard cart",HarborArt.Market(6),12.83f,1.59f,1.55f);
            Put("Apple tree",HarborArt.Prop(4),10.91f,2.03f,3.1f);
            Garden(13.52f,1.32f);

            // The wreck, watch and warehouse each hide a different bell.
            Put("Grounded hull",HarborArt.Prop(2),-38.2f,-21,3.95f);
            Stores(-34.62f,-20.51f);
            Put("Broken mast",HarborArt.Supply(0),-36.6f,-18.66f,1.29f);
            WildBuilding("Old watch light",-4,new Vector2(-4.7f,21.48f),5.23f);
            Put("Signal fire",CampArt.Fire,-6.14f,19.71f,1.01f);
            Garden(-2.23f,21.14f);
            WildBuilding("Sail loft",5,new Vector2(40.28f,19.42f),4.12f);
            Stores(41.56f,17.63f);
            WildLamp(new Vector2(38.04f,18.48f));
            Put("Rust seam hoist",HarborArt.Market(4),38.63f,-19.73f,3.2f);
            Stores(34.01f,-18.21f);
            Put("Salt seam cart",HarborRebirthArt.CaravanCart,-36.91f,.45f,1.94f);
            Put("Salt scales",HarborArt.Market(5),-35.46f,.1f,1.12f);

            // Repeating motifs along the bank. Fishing floats are on the water.
            Shelter("Net shelter",CampArt.Tent,-20.06f,13.51f,2.34f);
            Shelter("Drying nets",HarborArt.Market(0),-22.51f,13.07f,2.13f);
            Put("Mooring",HarborArt.Prop(2),-15.77f,11.56f,2.5f);
            Put("Boat hook",WharfDetails.Creel,-19.78f,11.68f,.87f);
            WildLamp(new Vector2(-20,11.23f));
            for(int side=-1;side<=1;side+=2)
            {
                Put("Chapel column",HarborArt.Trail(7),32+side*2.42f,26,2.28f);
                Garden(31.69f+side*2.5f,25.56f);
                Put("Sanctum basin",HarborArt.Trail(5),16+side*3.28f,20.35f,1.53f);
                Put("Sea grass",HarborArt.Prop(5),16+side*2.41f,20.24f,.86f);
            }

            // Herbs never stop movement. Keep small meadow scatter walkable too.
            var random=new System.Random(7441);
            for(int x=1;x<Wild.Width-1;x++)
            for(int y=1;y<Wild.Height-1;y++)
            {
                if(Wild.terrain[x,y]!=Ground.Grass || random.Next(4)!=0) continue;
                var pt=WildAt(x-Wild.halfX,y-Wild.halfY);
                bool clear=true;
                foreach(var site in Frontier.Sites[0])
                    if((pt-WildAt(site.x,site.y)).sqrMagnitude<5) { clear=false;break; }
                if(!clear) continue;
                var art=random.Next(5)==0 ? HarborArt.Supply(0) : HarborArt.Supply(1);
                Put("Meadow",art,pt.x+.37f,pt.y-.48f,.35f+random.Next(5)*.081f,order:-31);
            }
        }
    }
}
#endif
