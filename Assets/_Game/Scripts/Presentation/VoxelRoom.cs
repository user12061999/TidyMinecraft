using UnityEngine;

namespace BlockyTidy
{
    public static class VoxelRoom
    {
        public const float Grid=.25f, Base=.06f, Step=.82f;
        public static readonly Quaternion View=Quaternion.Euler(35.264f,45,0);
        public static readonly Color Glow=new Color(1.22f,1.16f,1.08f,1); // Brightens pieces that can be taken.
        public static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            return color;
        }

        public static void Arrange(Transform room,Level level)
        {
            if(level.modules==null) return;
            foreach(var m in level.modules)
            {
                var t=room.Find(m.name);
                if(!t) throw new System.ArgumentException("Unknown room module: "+m.name);
                t.localPosition=new Vector3(m.x,m.y,m.z)*Grid;
                t.localRotation=Quaternion.Euler(0,m.turn*90,0);
            }
        }

        public static Vector3 Position(Piece item)
        {
            float y=Base+Step*item.layer;
            if(item.free) return new Vector3(item.worldX,y,item.worldZ);
            // Reproduce the original grid layout when importing a v1 bedroom.
            float depth=item.x==item.z ? (item.x%2==0 ? -.23f : .24f) : 0;
            return new Vector3(item.x*1.36f+.085f*Mathf.Sin(item.x*17+item.z*3)+depth,y,
                item.z*1.36f+.085f*Mathf.Sin(item.z*7-item.x*23)+depth);
        }

        public static void Place(Transform t,Piece item,ItemCatalog catalog)
        {
            t.localPosition=Position(item);
            t.localRotation=Quaternion.Euler(0,item.free ? item.yaw : 15*Mathf.Sin(item.x*3+item.z*19),0);
            t.localScale=Vector3.one*(catalog.groups[item.group].scale*(item.free ? item.scale : 1));
        }
    }
}
