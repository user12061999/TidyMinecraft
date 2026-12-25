using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlockyTidy
{
    // Soft shade and glow, built from rings around a centre. Colours are premultiplied, see Soft.shader.
    internal sealed class SoftMesh
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> triangles=new List<int>();

        // Point takes the ring (0 centre, 1 rim) and the turn (0 to 1).
        public SoftMesh Rings(int rings,int sides,Func<float,float,Vector3> point,Func<float,Color> color)
        {
            int first=vertices.Count;
            for(int r=0;r<=rings;r++)
            for(int i=0;i<sides;i++)
            {
                vertices.Add(point(r/(float)rings,i/(float)sides));
                colors.Add(color(r/(float)rings));
                if(r==0) continue;
                int a=first+(r-1)*sides+i, b=first+(r-1)*sides+(i+1)%sides;
                triangles.AddRange(new[]{a,b,b+sides,a,b+sides,a+sides});
            }
            return this;
        }

        // Contact shade on the floor: even inside a rectangle of half size x, z, then fading out around it.
        public SoftMesh Shade(Vector3 center,float x,float z,float fade,float strength)
        {
            const int corner=5; // Points per rounded corner.
            var dark=new Color(.05f,.02f,.06f,1)*strength;
            Vector3 Corner(float turn)=>center+new Vector3(Side(turn+.25f)*x,0,Side(turn)*z);
            Rings(1,4*corner,(r,turn)=>Vector3.Lerp(center,Corner(turn),r),_=>dark);
            return Rings(5,4*corner,(r,turn)=>
            {
                float angle=(Mathf.Floor(turn*4)+turn*4%1*corner/(corner-1f))*Mathf.PI/2;
                return Corner(turn)+fade*r*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            },r=>dark*((1-r)*(1-r)*(1+2*r)));
        }

        static int Side(float turn)=>Mathf.Repeat(turn,1)<.5f ? 1:-1;

        public Mesh Build(string name)
        {
            var mesh=new Mesh {name=name};
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            return mesh;
        }

        public static MeshRenderer Show(Mesh mesh,Transform parent,Material soft)
        {
            var model=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            model.transform.SetParent(parent,false);
            model.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=model.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=soft;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return renderer;
        }
    }
}
