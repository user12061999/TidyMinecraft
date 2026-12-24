using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlockyTidy
{
    // Pixel art for the flat HUD parts. All sprites share one atlas and one pixel size.
    // Each art pixel covers several texels: bilinear filtering then keeps edges sharp and pixels even on any screen.
    internal sealed class CabinArt : IDisposable
    {
        const int Width=112, Height=28, Texels=4;
        public const float Pixel=5; // HUD units per art pixel.
        public const float SliceScale=Texels/Pixel;
        const string Outline="2B1B26";

        readonly Color32[] pixels=new Color32[Width*Height*Texels*Texels];
        readonly Texture2D atlas=new Texture2D(Width*Texels,Height*Texels,TextureFormat.RGBA32,false)
            { filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp, name="Cedar HUD" };
        readonly List<Sprite> sprites=new List<Sprite>();
        public readonly Sprite Sign, Button, Disabled, Track, Fill, Paper, Star, Spark, Undo, Hint, Shuffle, Slot, Restart;
        int ox,oy;

        void Paint(int x,int y,int w,int h,string hex)
        {
            Color32 c=VoxelRoom.Tint(hex);
            for(int j=(oy+y)*Texels;j<(oy+y+h)*Texels;j++)
            for(int i=(ox+x)*Texels;i<(ox+x+w)*Texels;i++) pixels[j*Width*Texels+i]=c;
        }

        Sprite Cut(int width,int height,int border=0)
        {
            var area=new Rect(ox*Texels,oy*Texels,width*Texels,height*Texels);
            var s=Sprite.Create(atlas,area,Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*(border*Texels));
            sprites.Add(s);
            ox+=width+1;
            return s;
        }

        // A bevelled plate: light along the top, a darker lip along the bottom.
        Sprite Plate(string outline,string face,string shine,string shade)
        {
            const int size=11;
            Paint(1,0,size-2,size,outline);
            Paint(0,1,size,size-2,outline);
            Paint(1,1,size-2,2,shade);
            Paint(1,3,size-2,size-4,face);
            Paint(2,size-2,size-4,1,shine);
            return Cut(size,size,4);
        }

        static string Ink(char c)=>c switch
        {
            'k'=>Outline, 'w'=>"FFF6D8",
            'y'=>"FFCE45", 'l'=>"FFF3B0", 'o'=>"E8952B",
            's'=>"C7D3D3", 'S'=>"8FA3A8",
            'g'=>"8EDB5A", 'G'=>"4FAE4C", 'b'=>"6FC8EE", 'B'=>"3A8FD0",
            'r'=>"EDB068", 'R'=>"B4632F", 'd'=>"54302F",
            _=>null
        };

        // Rows run from top to bottom. Dots are transparent.
        Sprite Icon(params string[] rows)
        {
            for(int y=0;y<rows.Length;y++)
            for(int x=0;x<rows[y].Length;x++)
                if(Ink(rows[y][x]) is string hex) Paint(x,rows.Length-1-y,1,1,hex);
            return Cut(rows[0].Length,rows.Length);
        }

        public CabinArt()
        {
            Sign=Plate(Outline,"6A3E37","96614A","4A2A2D");
            Button=Plate("17323B","3C8A8E","86D3C6","245A62");
            Disabled=Plate("33303A","7C8288","A3AAAE","565B63");
            Paint(1,0,5,7,Outline);
            Paint(0,1,7,5,Outline);
            Paint(1,1,5,5,"3F2A36");
            Track=Cut(7,7,2);
            Paint(0,0,5,5,"FFB938");
            Paint(0,0,5,1,"E8952B");
            Paint(0,3,5,1,"FFE795");
            Fill=Cut(5,5,2);
            Paint(1,0,3,5,"FFF6D8");
            Paint(0,1,5,3,"FFF6D8");
            Paper=Cut(5,5,2);
            Paint(3,0,1,7,"FFCE4B");
            Paint(0,3,7,1,"FFCE4B");
            Paint(2,2,3,3,"FFFAB8");
            Spark=Cut(7,7);

            ox=0;
            oy=13;
            Restart=Icon(
                "...kkkk.kk.",
                "..kwwwwkwk.",
                ".kwwwwwwwk.",
                "kwwkkkwwwk.",
                "kwk..kwwwk.",
                "kwk..kkkkk.",
                "kwk........",
                "kwwk...kkk.",
                ".kwwkkkwwk.",
                "..kwwwwwk..",
                "...kkkkk...");
            Undo=Icon(
                "....kk.......",
                "...kwk.......",
                "..kwwkkkkkk..",
                ".kwwwwwwwwwk.",
                "kwwwwwwwwwwwk",
                ".kwwwkkkkkwwk",
                "..kwwk...kwwk",
                "...kwk...kwwk",
                "....kk.kkkwwk",
                "......kwwwwk.",
                "......kkkkk..");
            Hint=Icon(
                "...kkkkk...",
                "..kyyyyyk..",
                ".kyllyyyyk.",
                "kyllyyyyyyk",
                "kylyyyyyyyk",
                "kyyyyyyyyok",
                ".kyyyyyyok.",
                "..kyyyyok..",
                "...kyyok...",
                "...kssSk...",
                "...ksSSk...",
                "....kkk....");
            Shuffle=Icon(
                ".........kk...",
                "kkkkkkkkkkgk..",
                "kgggggggggggk.",
                "kGGGGGGGGGGGGk",
                "kkkkkkkkkkGk..",
                "...kk....kk...",
                "..kbkkkkkkkkkk",
                ".kbbbbbbbbbbbk",
                "kBBBBBBBBBBBBk",
                "..kBkkkkkkkkkk",
                "...kk.........");
            Slot=Icon(
                "kkkkkkkkkkkk",
                "krrrrrrrrrrk",
                "krddddddddrk",
                "krdddwwdddrk",
                "krdddwwdddrk",
                "krdwwwwwwdrk",
                "krdwwwwwwdrk",
                "krdddwwdddrk",
                "krdddwwdddrk",
                "krddddddddrk",
                "kRRRRRRRRRRk",
                "kkkkkkkkkkkk");
            Star=Icon(
                "......k......",
                ".....kyk.....",
                ".....kyk.....",
                "....klyyk....",
                "kkkkklyykkkkk",
                "kyylllyyyyyok",
                ".kyyyyyyyyok.",
                "..kyyyyyyok..",
                "..kyyyyyyok..",
                ".kyyyyoyyyok.",
                ".kyyokkkyyok.",
                ".kkkk...kkkk.");
            atlas.SetPixels32(pixels);
            atlas.Apply(false,true);
        }

        public void Dispose()
        {
            foreach(var sprite in sprites) Object.Destroy(sprite);
            Object.Destroy(atlas);
        }
    }
}
