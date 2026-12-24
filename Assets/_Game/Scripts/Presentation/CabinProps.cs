using System;
using System.Collections.Generic;
using UnityEngine;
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

        // Boxes with flat normals. Vertex alpha selects the grain in Cedar.shader: 0 flecks, 1 long boards.
        sealed class Blocks
        {
            readonly List<Vector3> vertices=new List<Vector3>(), normals=new List<Vector3>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<int> triangles=new List<int>();

            public void Add(float x,float y,float z,float w,float h,float d,string hex,float grain=0)
            {
                var color=VoxelRoom.Tint(hex);
                color.a=grain;
                var half=new Vector3(w,h,d)/2;
                for(int axis=0;axis<3;axis++)
                for(int side=-1;side<2;side+=2)
                {
                    Vector3 n=Vector3.zero, u=Vector3.zero;
                    n[axis]=side;
                    u[(axis+1)%3]=1;
                    var v=Vector3.Cross(n,u);
                    int first=vertices.Count;
                    for(int i=0;i<4;i++)
                    {
                        var corner=n+u*(i==1 || i==2 ? 1:-1)+v*(i>1 ? 1:-1);
                        vertices.Add(new Vector3(x,y,z)+Vector3.Scale(half,corner));
                        normals.Add(n);
                        colors.Add(color);
                    }
                    triangles.AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
                }
            }

            public Mesh Build(string name)
            {
                var mesh=new Mesh {name=name};
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles,0);
                return mesh;
            }
        }

        // Shelf tops, measured from the top and the bottom of the safe area.
        public const float ChestLine=-410, CrateLine=89;
        const float ChestSize=112, CrateSize=118, RigDepth=14, SkyDepth=80, Grain=.75f; // Sizes: HUD units per model unit.
        const float Margin=.002f, Cell=.076f;
        const float ChestW=2, ChestH=.84f, ChestD=.92f, CrateW=1.5f, CrateH=.56f, CrateD=1.06f, CrateGap=1.56f;
        const string Dark="54302F", Hole="2E1E27", Inside="7A4431", Rim="F0B56C", Gold="F6B533", Shine="FFE585";
        static readonly string[] Planks={"CC7F42","B8662F","D68F4C"};
        static readonly int[] Sides={-1,1}, CloudHeights={330,-400,250,-330};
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

            Mesh box=Bake("Chest",ChestBox), lid=Bake("Chest lid",ChestLid), crate=Bake("Crate",CrateBox);
            chests=new ChestModel[level.active];
            float spacing=ChestSpacing(chests.Length);
            Model("Shelf",top,Bake("Chest shelf",b=>Shelf(b,(spacing*chests.Length+20)/ChestSize,1.22f)));
            for(int i=0;i<chests.Length;i++)
            {
                var c=chests[i]=new ChestModel {Root=Group("Chest "+i,top)};
                c.Root.localPosition=Vector3.right*((i-(chests.Length-1)/2f)*spacing/ChestSize);
                c.Root.localScale=Vector3.one*ChestScale(chests.Length);
                c.Body=Group("Body",c.Root);
                c.Box=Model("Box",c.Body,box);
                c.Cover=Model("Lid",c.Body,lid);
                c.Lid=c.Cover.transform;
                c.Lid.localPosition=new Vector3(0,ChestH+.05f,ChestD/2);
                c.Item=Model("Sample",c.Root,null);
                c.Sample=c.Item.transform;
                Show(i,-1);
            }

            crates=new MeshRenderer[level.capacity];
            crateScale=Mathf.Min(1,956f/crates.Length/(CrateSize*CrateGap));
            Model("Shelf",bottom,Bake("Crate shelf",b=>Shelf(b,Mathf.Min(968f/CrateSize,crates.Length*CrateGap*crateScale+.4f),1.3f)));
            for(int i=0;i<crates.Length;i++)
            {
                crates[i]=Model("Crate "+i,bottom,crate);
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
            return renderer;
        }

        Mesh Bake(string name,Action<Blocks> draw)
        {
            var blocks=new Blocks();
            draw(blocks);
            var mesh=blocks.Build(name);
            meshes.Add(mesh);
            return mesh;
        }

        void Tint(Renderer renderer,Color color)
        {
            block.SetColor(TintId,color);
            renderer.SetPropertyBlock(block);
        }

        // Models face -Z and stand on Y=0.
        static void ChestBox(Blocks b)
        {
            const float front=-ChestD/2;
            b.Add(0,.05f,0,ChestW-.06f,.1f,ChestD-.06f,Dark);
            b.Add(0,.12f,0,ChestW-.2f,.03f,ChestD-.2f,Hole);
            for(int i=0;i<3;i++)
            {
                float y=.22f+.245f*i;
                b.Add(0,y,-(ChestD-.1f)/2,ChestW-.12f,.225f,.1f,Planks[i],Grain);
                b.Add(0,y,(ChestD-.1f)/2,ChestW-.12f,.225f,.1f,Inside,Grain);
                foreach(int s in Sides) b.Add(s*(ChestW-.1f)/2,y,0,.1f,.225f,ChestD-.12f,Planks[(i+1)%3],Grain);
            }
            foreach(int s in Sides)
            {
                // Dark boards behind the planks show through as seams.
                b.Add(0,.45f,s*(ChestD-.1f)/2,ChestW-.14f,.7f,.07f,Dark);
                b.Add(s*(ChestW-.1f)/2,.45f,0,.07f,.7f,ChestD-.14f,Dark);
                foreach(int r in Sides) b.Add(s*(ChestW-.14f)/2,.4f,r*(ChestD-.14f)/2,.18f,.8f,.18f,Dark);
                b.Add(0,ChestH,s*(ChestD-.1f)/2,ChestW+.04f,.08f,.14f,Rim);
                b.Add(s*(ChestW-.1f)/2,ChestH,0,.14f,.08f,ChestD-.1f,Rim);
                b.Add(s*.7f,.44f,front-.01f,.18f,.9f,.08f,Gold);
                b.Add(s*.7f,.885f,front+.05f,.18f,.03f,.19f,Shine);
                b.Add(s*.7f,.7f,front-.055f,.08f,.08f,.03f,Shine);
                b.Add(s*.7f,.15f,front-.055f,.08f,.08f,.03f,Shine);
            }
            b.Add(0,.43f,front-.005f,1.1f,.6f,.06f,"B06C22");
            b.Add(0,.43f,front-.02f,1.02f,.52f,.06f,"37232B");
        }

        // The origin is the hinge along the back edge.
        static void ChestLid(Blocks b)
        {
            const float mid=-ChestD/2, front=-ChestD;
            b.Add(0,.085f,mid,ChestW,.1f,ChestD,Planks[1],Grain);
            b.Add(0,.17f,mid,ChestW-.02f,.12f,ChestD-.1f,Planks[0],Grain);
            b.Add(0,.265f,mid,ChestW-.12f,.09f,ChestD-.3f,Planks[2],Grain);
            b.Add(0,.004f,mid,ChestW-.2f,.03f,ChestD-.2f,"2F5F6B");
            foreach(int s in Sides)
            {
                b.Add(0,0,mid+s*(ChestD-.1f)/2,ChestW+.04f,.07f,.14f,Rim);
                b.Add(s*(ChestW-.1f)/2,0,mid,.14f,.07f,ChestD-.1f,Rim);
                b.Add(s*(ChestW-.12f)/2,.135f,mid,.18f,.2f,ChestD+.02f,Dark);
                b.Add(s*.7f,.17f,mid,.18f,.29f,ChestD-.02f,Gold);
                b.Add(s*.7f,.32f,mid,.18f,.03f,ChestD-.28f,Shine);
                b.Add(s*.7f,.13f,front-.01f,.18f,.2f,.08f,Gold);
                b.Add(s*.7f,.13f,front-.055f,.08f,.08f,.03f,Shine);
            }
            b.Add(0,.01f,front-.05f,.34f,.3f,.1f,Gold);
            b.Add(0,.04f,front-.105f,.24f,.18f,.03f,Shine);
            b.Add(0,.02f,front-.125f,.08f,.12f,.02f,Dark);
        }

        static void CrateBox(Blocks b)
        {
            const float front=-(CrateD-.09f)/2;
            b.Add(0,.04f,0,CrateW-.04f,.08f,CrateD-.04f,Dark);
            b.Add(0,.09f,0,CrateW-.16f,.03f,CrateD-.16f,Hole);
            foreach(int s in Sides)
            {
                b.Add(s*(CrateW-.09f)/2,CrateH/2+.02f,0,.09f,CrateH-.08f,CrateD-.1f,Inside,Grain);
                b.Add(0,CrateH,s*(CrateD-.09f)/2,CrateW,.08f,.13f,Rim);
                b.Add(s*(CrateW-.09f)/2,CrateH,0,.13f,.08f,CrateD-.1f,Rim);
                foreach(int r in Sides) b.Add(s*(CrateW-.12f)/2,(CrateH-.04f)/2,r*(CrateD-.12f)/2,.15f,CrateH-.04f,.15f,Dark);
            }
            b.Add(0,CrateH/2+.02f,-front,CrateW-.06f,CrateH-.08f,.09f,Inside,Grain);
            b.Add(0,.17f,front,CrateW-.06f,.19f,.09f,Planks[1],Grain);
            b.Add(0,.39f,front,CrateW-.06f,.2f,.09f,Planks[0],Grain);
            b.Add(0,.28f,front,CrateW-.08f,.4f,.06f,Dark);
        }

        static void Shelf(Blocks b,float width,float depth)
        {
            b.Add(0,-.07f,0,width,.14f,depth,"7B442F",Grain);
            b.Add(0,-.02f,0,width-.02f,.05f,depth-.02f,"A0603C",Grain);
            b.Add(0,-.13f,-depth/2+.01f,width-.1f,.04f,.06f,Dark);
            foreach(int s in Sides) b.Add(s*(width/2-.06f),-.06f,0,.14f,.18f,depth+.03f,Dark);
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
        public Seat Crate(float index)=>At(bottom,new Vector3(CrateX(index),.2f*crateScale,-.02f),crateScale);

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
