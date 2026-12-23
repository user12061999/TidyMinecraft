using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlockyTidy
{
    // Pixel coordinates start at the lower left. All sprites share one point-filtered atlas.
    internal sealed class CabinArt : IDisposable
    {
        readonly Texture2D atlas = new Texture2D(128,64,TextureFormat.RGBA32,false)
            { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp, name="Cedar HUD" };
        readonly List<Sprite> sprites = new List<Sprite>();
        public readonly Sprite Chest, Lid, Slot, Frame, Button, Star;
        int ox,oy;

        void Paint(int x,int y,int w,int h,string hex)
        {
            Color c=VoxelRoom.Tint(hex);
            for(int i=x;i<x+w;i++) for(int j=y;j<y+h;j++) atlas.SetPixel(ox+i,oy+j,c);
        }

        Sprite Cut(int width,int height,int border=0)
        {
            var s=Sprite.Create(atlas,new Rect(ox,oy,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*border);
            sprites.Add(s);
            return s;
        }

        void FrameRect(int width,int height,string border,string face,string shine,string shade)
        {
            Paint(1,0,width-2,height,border);
            Paint(0,1,width,height-2,border);
            Paint(1,1,width-2,height-2,shade);
            Paint(1,3,width-2,height-4,face);
            Paint(2,height-2,width-4,1,shine);
        }

        public CabinArt()
        {
            atlas.SetPixels32(new Color32[atlas.width*atlas.height]);
            const string dark="492E35", cream="FFF3BF";
            FrameRect(38,16,dark,"B66035","F8B655","713536");
            Paint(1,12,36,3,"582937");
            Paint(3,13,32,2,"311E2D");
            Paint(2,9,34,2,"E6893D");
            Paint(2,5,34,1,"91402F");
            foreach(int x in new[]{3,30})
            {
                Paint(x,1,5,11,dark);
                Paint(x+1,2,3,10,"E59731");
                Paint(x+1,10,3,2,"FFE072");
                Paint(x+2,4,1,1,cream);
            }
            Paint(10,2,18,9,dark);
            Paint(11,3,16,7,"633535");
            Chest=Cut(38,16);
            ox=40;
            FrameRect(38,10,dark,"D77937","FFE49B","8E412A");
            Paint(2,5,34,1,"B05B2D");
            foreach(int x in new[]{3,30})
            {
                Paint(x,1,5,8,dark);
                Paint(x+1,1,3,8,"FFBC3E");
                Paint(x+1,6,3,2,cream);
            }
            Lid=Cut(38,10);
            ox=80;
            FrameRect(20,20,"172F40","335066","678394","203541");
            Paint(2,2,16,16,"71949A");
            Paint(2,4,16,14,"496C76");
            Paint(3,5,14,12,"3C5967");
            Slot=Cut(20,20);
            ox=102;
            FrameRect(15,15,"192F42","2C4955","587A7C","1D3846");
            Frame=Cut(15,15,4);
            oy=18;
            FrameRect(15,15,"643834","DB7435","FFD579","A4482A");
            Button=Cut(15,15,4);
            ox=119; oy=0;
            Paint(3,0,1,7,"FFCE4B"); Paint(0,3,7,1,"FFCE4B"); Paint(2,2,3,3,"FFFAB8");
            Star=Cut(7,7);
            atlas.Apply(false,true);
        }

        public void Dispose()
        {
            foreach(var sprite in sprites) Object.Destroy(sprite);
            Object.Destroy(atlas);
        }
    }
}
