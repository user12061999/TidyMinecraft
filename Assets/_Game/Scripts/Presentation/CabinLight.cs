using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlockyTidy
{
    // The sun, the lantern glow, and the soft shade on the floor under furniture and pieces.
    internal sealed class CabinLight : IDisposable
    {
        // Points at the sun. Its sides must agree with the face brightness in Cedar.shader.
        static readonly Vector3 Sun=new Vector3(.36f,.82f,-.46f);
        // Middle of the glass, inside the Lanterns module.
        static readonly Vector3[] Glass={new Vector3(.06f,.27f,-2.7f),new Vector3(.06f,.27f,.45f)};
        static readonly int LampsId=Shader.PropertyToID("_Lamps"), FlameId=Shader.PropertyToID("_Flame");
        const float LampRange=2.6f;

        readonly Material soft;
        readonly GameObject sun;
        readonly Mesh foot, halo;
        readonly Transform spot;
        Mesh furniture;

        public CabinLight(Transform root,Material soft)
        {
            this.soft=soft;
            sun=new GameObject("Sun",typeof(Light));
            sun.transform.SetParent(root,false);
            sun.transform.rotation=Quaternion.LookRotation(-Sun);
            var light=sun.GetComponent<Light>();
            light.type=LightType.Directional;
            light.shadows=LightShadows.Soft;
            foot=new SoftMesh().Shade(Vector3.zero,.27f,.27f,.34f,.5f).Build("Foot shade");
            halo=new SoftMesh().Rings(12,28,(r,turn)=>1.5f*r*new Vector3(Mathf.Cos(turn*2*Mathf.PI),Mathf.Sin(turn*2*Mathf.PI)),r=>
            {
                float wide=.34f*Mathf.Pow(1-r,2.2f), core=.42f*Mathf.Pow(Mathf.Clamp01(1-r*2.7f),2.2f);
                return new Color(wide+core,.5f*wide+.72f*core,.14f*wide+.32f*core,0);
            }).Build("Halo");
            spot=Halo(root);
            Point(null);
        }

        Transform Halo(Transform parent)
        {
            var glow=SoftMesh.Show(halo,parent,soft).transform;
            glow.rotation=VoxelRoom.View;
            return glow;
        }

        // Call after the modules are in place.
        public void Dress(Transform room)
        {
            var shade=new SoftMesh();
            var lamps=new Vector4[Glass.Length];
            float floor=room.Find("Shell").position.y;
            foreach(Transform module in room)
            {
                if(module.name=="Shell" || module.name=="Carpet") continue;
                if(module.name=="Lanterns")
                {
                    for(int i=0;i<lamps.Length;i++)
                    {
                        lamps[i]=module.TransformPoint(Glass[i]);
                        lamps[i].w=LampRange*LampRange;
                    }
                    continue;
                }
                var b=module.GetComponentInChildren<Renderer>().bounds;
                if(b.min.y<floor+.1f) shade.Shade(new Vector3(b.center.x,floor+.004f,b.center.z),b.extents.x-.12f,b.extents.z-.12f,.5f,.42f);
            }
            foreach(Vector3 lamp in lamps)
            {
                var glow=Halo(room);
                glow.position=lamp-glow.forward*.6f;
            }
            if(furniture) Object.Destroy(furniture);
            furniture=shade.Build("Furniture shade");
            SoftMesh.Show(furniture,room,soft);
            Shader.SetGlobalVectorArray(LampsId,lamps);
            Animate();
        }

        // Shade on the floor under a piece.
        public MeshRenderer Foot(Transform board,Piece item)
        {
            var shade=SoftMesh.Show(foot,board,soft);
            var p=VoxelRoom.Position(item);
            shade.transform.localPosition=new Vector3(p.x,VoxelRoom.Base-.002f,p.z);
            shade.transform.localScale=Vector3.one*(item.free ? item.scale : 1);
            return shade;
        }

        // Glow around the hinted piece. Null hides it.
        public void Point(Transform piece)
        {
            spot.gameObject.SetActive(piece);
            if(piece) spot.position=piece.position+Vector3.up*.4f-spot.forward*.7f;
        }

        public void Animate()
        {
            Shader.SetGlobalFloat(FlameId,.9f+.2f*Mathf.PerlinNoise(Time.time*2.3f,.5f));
            spot.localScale=Vector3.one*(1.1f+.25f*Mathf.Sin(Time.time*6));
        }

        public void Dispose()
        {
            Shader.SetGlobalFloat(FlameId,0);
            foreach(var made in new Object[]{sun,foot,halo,furniture}) if(made) Object.Destroy(made);
        }
    }
}
