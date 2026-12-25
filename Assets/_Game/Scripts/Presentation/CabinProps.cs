using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BlockyTidy
{
    // Voxel chests, item crates, shelves and sky, lit by the same shader as the room.
    // They hang from the camera and use HUD units (1000 across), so panning or zooming never moves them.
    internal sealed class CabinProps : IDisposable
    {
        public struct Seat { public Vector3 Position; public Quaternion Rotation; public float Scale; }

        sealed class ChestModel
        {
            public Transform Root, Body, Lid, Sample;
            public MeshRenderer Box, Cover, Item;
            public float ItemScale;
        }

        // Shelf tops, measured from the top and the bottom of the safe area.
        public const float ChestLine=-410, CrateLine=89;
        const float ChestSize=112, CrateSize=118, RigDepth=14, SkyDepth=80; // Sizes: HUD units per model unit.
        const float Margin=.002f, Cell=.06f;
        const float CrateGap=1.56f;
        static readonly Vector3 Hinge=new Vector3(0,.89f,.46f); // Of the chest lid.
        static readonly int[] CloudHeights={330,-400,250,-330};
        // Turn samples the way the pieces stand in the room.
        static readonly Quaternion Facing=Quaternion.Euler(0,-30,0);
        static readonly int TintId=Shader.PropertyToID("_Tint");

        readonly ItemCatalog catalog;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly Transform rig, top, bottom, sky, backdrop;
        readonly ChestModel[] chests;
        readonly MeshRenderer[] crates;
        readonly Transform[] clouds=new Transform[4];
        readonly float crateScale;

        public static float ChestSpacing(int count)=>Mathf.Min(948f/count,340);
        public static float ChestScale(int count)=>Mathf.Min(1,ChestSpacing(count)/274);

        public CabinProps(Transform camera,Level level,ItemCatalog catalog)
        {
            this.catalog=catalog;
            rig=Group("HUD props",camera);
            // Stand the models upright in the world while they stay fixed to the tilted camera.
            var upright=Quaternion.Inverse(VoxelRoom.View)*Quaternion.Euler(0,VoxelRoom.View.eulerAngles.y,0);
            top=Group("Chests",rig);
            bottom=Group("Crates",rig);
            top.localRotation=bottom.localRotation=upright;
            top.localScale=Vector3.one*ChestSize;
            bottom.localScale=Vector3.one*CrateSize;

            chests=new ChestModel[level.active];
            float spacing=ChestSpacing(chests.Length);
            Model("Shelf",top,Shelf((spacing*chests.Length+20)/ChestSize));
            var chestShade=Shade("Chest shade",.96f,.42f,.34f);
            for(int i=0;i<chests.Length;i++)
            {
                var c=chests[i]=new ChestModel {Root=Group("Chest "+i,top)};
                c.Root.localPosition=Vector3.right*((i-(chests.Length-1)/2f)*spacing/ChestSize);
                c.Root.localScale=Vector3.one*ChestScale(chests.Length);
                SoftMesh.Show(chestShade,c.Root,catalog.soft);
                c.Body=Group("Body",c.Root);
                c.Box=Model("Box",c.Body,catalog.chest);
                c.Cover=Model("Lid",c.Body,catalog.lid);
                c.Lid=c.Cover.transform;
                c.Lid.localPosition=Hinge;
                c.Item=Model("Sample",c.Root,null);
                c.Sample=c.Item.transform;
                Show(i,-1);
            }

            crates=new MeshRenderer[level.capacity];
            crateScale=Mathf.Min(1,930f/crates.Length/(CrateSize*CrateGap));
            float width=Mathf.Min(968f/CrateSize,crates.Length*CrateGap*crateScale+.4f);
            Model("Shelf",bottom,Shelf(width));
            SoftMesh.Show(Shade("Crate shade",width/2-.28f,.5f,.28f),bottom,catalog.soft);
            for(int i=0;i<crates.Length;i++)
            {
                crates[i]=Model("Crate "+i,bottom,catalog.crate);
                crates[i].transform.localPosition=Vector3.right*CrateX(i);
                crates[i].transform.localScale=Vector3.one*crateScale;
            }

            sky=Group("Sky",camera);
            bool blue=level.workshop;
            backdrop=Model("Backdrop",sky,Flat("Sky",(0,0,1,1,blue?"9FB4DE":"A4D2D8",blue?"D3DFF7":"D9F6EE"))).transform;
            string shade=blue?"BFCFEE":"CBE8E6", body=blue?"CEDBF4":"DAF1EE", crest=blue?"DDE7F9":"E9F8F4";
            var cloud=Flat("Cloud",(0,0,1,.14f,shade,shade),(.12f,.14f,.74f,.12f,body,body),(.3f,.26f,.34f,.12f,crest,crest));
            for(int i=0;i<clouds.Length;i++)
            {
                clouds[i]=Model("Cloud "+i,sky,cloud).transform;
                clouds[i].localScale=Vector3.one*((i%2==0 ? 170:230)/Cell);
            }
        }

        static Transform Group(string name,Transform parent)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            return t;
        }

        MeshRenderer Model(string name,Transform parent,Mesh mesh)
        {
            var model=Group(name,parent).gameObject;
            model.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=model.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=catalog.voxel;
            renderer.shadowCastingMode=ShadowCastingMode.Off; // They hang above the room.
            return renderer;
        }

        Mesh Shade(string name,float x,float z,float fade)
        {
            var mesh=new SoftMesh().Shade(Vector3.up*.004f,x,z,fade,.58f).Build(name);
            meshes.Add(mesh);
            return mesh;
        }

        void Tint(Renderer renderer,Color color)
        {
            block.SetColor(TintId,color);
            renderer.SetPropertyBlock(block);
        }

        // A copy of the shelf with its ends moved apart. Only the middle stretches.
        Mesh Shelf(float width)
        {
            var mesh=Object.Instantiate(catalog.shelf);
            var vertices=mesh.vertices;
            float shift=width/2-mesh.bounds.extents.x, inner=mesh.bounds.extents.x-.5f;
            for(int i=0;i<vertices.Length;i++)
                vertices[i].x+=Mathf.Clamp(vertices[i].x/inner,-1,1)*shift;
            mesh.vertices=vertices;
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }

        // Screen-facing rectangles in a unit square, shaded from low to high. The square is shrunk into one
        // grain cell of the shader, so these keep a clean colour.
        Mesh Flat(string name,params (float x,float y,float w,float h,string low,string high)[] parts)
        {
            var mesh=new Mesh {name=name};
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var colors=new List<Color32>();
            var triangles=new List<int>();
            foreach(var p in parts)
            {
                Color low=VoxelRoom.Tint(p.low), high=VoxelRoom.Tint(p.high);
                low.a=high.a=0;
                int first=vertices.Count;
                foreach(var corner in new[]{new Vector2(p.x,p.y),new Vector2(p.x,p.y+p.h),new Vector2(p.x+p.w,p.y+p.h),new Vector2(p.x+p.w,p.y)})
                {
                    vertices.Add(Vector2.one*Margin+corner*Cell);
                    normals.Add(Vector3.back);
                }
                colors.AddRange(new Color32[]{low,high,high,low});
                triangles.AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
            }
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            meshes.Add(mesh);
            return mesh;
        }

        // Call after the camera moves or zooms. Scale is screen pixels per HUD unit.
        public void Place(Camera cam,float scale)
        {
            float unit=2*cam.orthographicSize/Screen.height;
            Rect safe=Screen.safeArea;
            var middle=new Vector2(Screen.width,Screen.height)/2;
            rig.localScale=sky.localScale=Vector3.one*(unit*scale);
            rig.localPosition=new Vector3((safe.center.x-middle.x)*unit,0,RigDepth);
            sky.localPosition=Vector3.forward*SkyDepth;
            top.localPosition=Vector3.up*((safe.yMax-middle.y)/scale+ChestLine);
            bottom.localPosition=Vector3.up*((safe.yMin-middle.y)/scale+CrateLine);
            var size=new Vector2(Screen.width,Screen.height)/scale;
            backdrop.localScale=new Vector3(size.x/Cell,size.y/Cell,1);
            backdrop.localPosition=-size*(.5f+Margin/Cell);
        }

        float CrateX(float index)=>(index-(crates.Length-1)/2f)*CrateGap*crateScale;

        static Seat At(Transform t,Vector3 point,float scale)=>new Seat {
            Position=t.TransformPoint(point), Rotation=t.rotation*Facing, Scale=t.lossyScale.x*scale };

        // World poses for travelling pieces: above a chest, or inside a crate. A fractional index lies between crates.
        public Seat Chest(int slot)=>At(chests[slot].Root,new Vector3(0,.92f,-.12f),1.02f);
        public Seat Crate(float index)=>At(bottom,new Vector3(CrateX(index),.2f*crateScale,.06f*crateScale),crateScale);

        public void Warn(int slot,bool on)=>Tint(crates[slot],on ? new Color(1.32f,.68f,.62f) : Color.white);

        // Group -1 means the chest has no more orders.
        public void Show(int slot,int group)
        {
            var c=chests[slot];
            var wood=group<0 ? new Color(.8f,.8f,.84f) : new Color(1.05f,1.05f,1.05f);
            Tint(c.Box,wood);
            Tint(c.Cover,wood);
            c.Sample.gameObject.SetActive(group>=0);
            if(group<0) return;
            var entry=catalog.Get(group);
            c.ItemScale=entry.scale;
            c.Sample.GetComponent<MeshFilter>().sharedMesh=entry.prefab.GetComponent<MeshFilter>().sharedMesh;
            c.Item.sharedMaterial=entry.prefab.GetComponent<MeshRenderer>().sharedMaterial;
            Tint(c.Item,VoxelRoom.Glow);
        }

        // Lid runs from 0 (shut) to 1 (open). The sample sinks and shrinks out of the way as it closes.
        public void Pose(int slot,float lid,float pop,float squash)
        {
            var c=chests[slot];
            float t=Time.time;
            c.Lid.localRotation=Quaternion.Euler(88*lid,0,0);
            c.Body.localScale=new Vector3(1+squash*.5f,1-squash,1+squash*.5f);
            c.Sample.localPosition=new Vector3(0,Mathf.Lerp(.35f,.92f,lid)+.025f*Mathf.Sin(t*2.1f+slot),-.12f);
            c.Sample.localRotation=Facing*Quaternion.Euler(0,7*Mathf.Sin(t*.9f+slot*1.7f),0);
            c.Sample.localScale=Vector3.one*(1.02f*c.ItemScale*pop*Mathf.SmoothStep(0,1,lid));
        }

        public void Drift()
        {
            for(int i=0;i<clouds.Length;i++)
            {
                float x=Mathf.Repeat(Time.time*(6+2*i)+i*430,1600)-1000;
                clouds[i].localPosition=new Vector3(x,CloudHeights[i],-100*(i+1)); // Own depth each, so they can overlap.
            }
        }

        public void Dispose()
        {
            foreach(var t in new[]{rig,sky})
            {
                t.gameObject.SetActive(false);
                Object.Destroy(t.gameObject);
            }
            foreach(var mesh in meshes) Object.Destroy(mesh);
        }
    }
}
