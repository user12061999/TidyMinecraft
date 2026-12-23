#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BlockyTidy
{
    // Lives only in the design scene. Play mode and JSON export use the same snapshot.
    public sealed class LevelDraft : MonoBehaviour
    {
        public Transform room,items;
        public TextAsset source;
        public bool workshop;
        public int capacity=5,active=3,coverPercent=55;
        public List<Order> orders=new List<Order>();
        public static int Layer(float y) => Mathf.Max(0,Mathf.RoundToInt((y-VoxelRoom.Base)/VoxelRoom.Step));
        public static float Height(int layer) => VoxelRoom.Base+layer*VoxelRoom.Step;
        public static float Snap(float x) => Mathf.Round(x/VoxelRoom.Grid)*VoxelRoom.Grid;

        public static int Group(ItemCatalog catalog,Transform t)
        {
            var prefab=PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            for(int i=0;i<catalog.groups.Length;i++) if(prefab && catalog.groups[i].prefab==prefab) return i;
            throw new ArgumentException($"{t.name}: use an item prefab from the palette.");
        }

        public Level Build(bool validate=true)
        {
            var catalog=ItemCatalog.Load();
            var data=new Level { workshop=workshop,active=active,capacity=capacity,orders=orders.ToArray(),coverPercent=coverPercent,
                items=new Piece[items.childCount],modules=new ModulePose[room.childCount] };
            var template=catalog.Room(workshop).transform;
            if(room.childCount!=template.childCount) throw new ArgumentException("Restore deleted room modules before saving.");
            foreach(Transform t in room)
            {
                var p=t.localPosition/VoxelRoom.Grid;
                if(!template.Find(t.name)) throw new ArgumentException("Unknown module: "+t.name);
                data.modules[t.GetSiblingIndex()]=new ModulePose { name=t.name,x=Mathf.RoundToInt(p.x),y=Mathf.RoundToInt(p.y),
                    z=Mathf.RoundToInt(p.z),turn=Mathf.RoundToInt(t.localEulerAngles.y/90) };
            }
            var boxes=new BoxCollider[items.childCount];
            foreach(Transform t in items)
            {
                int i=t.GetSiblingIndex(), group=Group(catalog,t);
                var entry=catalog.Get(group);
                var pos=t.localPosition;
                var scale=t.localScale;
                if(!t.gameObject.activeSelf || scale.x<=0 || (scale-Vector3.one*scale.x).sqrMagnitude>.0001f ||
                    Vector3.Dot(t.up,Vector3.up)<.9999f || Mathf.Abs(pos.y-Height(Layer(pos.y)))>.001f)
                    throw new ArgumentException($"Item {i+1}: use uniform scale, Y rotation and a valid layer.");
                boxes[i]=t.GetComponent<BoxCollider>();
                if(!boxes[i] || !boxes[i].enabled) throw new ArgumentException($"Item {i+1}: missing collider.");
                data.items[i]=new Piece {free=true,group=group,worldX=pos.x,worldZ=pos.z,layer=Layer(pos.y),
                    yaw=t.localEulerAngles.y,scale=scale.x/entry.scale};
            }
            Physics.SyncTransforms();
            Bake(data,boxes);
            if(validate)
            {
                if(active<1 || active>4 || capacity<1 || capacity>8) throw new ArgumentException("Use 1–4 chests and 1–8 slots.");
                foreach(var o in orders) catalog.Get(o.group);
                _=new Session(data);
            }
            return data;
        }

        // Compare oriented collider silhouettes in the orthographic gameplay view.
        // Depth order breaks ties consistently, so projected edges cannot form cycles.
        static void Bake(Level level,BoxCollider[] boxes)
        {
            Vector3 right=VoxelRoom.View*Vector3.right, up=VoxelRoom.View*Vector3.up, forward=VoxelRoom.View*Vector3.forward;
            var samples=new List<Ray>(256);
            var covers=new List<int>();
            for(int i=0;i<boxes.Length;i++)
            {
                var bounds=boxes[i].bounds;
                var center=bounds.center;
                float radius=bounds.extents.magnitude;
                samples.Clear(); covers.Clear();
                for(int x=-15;x<=15;x+=2) for(int y=-15;y<=15;y+=2)
                {
                    var ray=new Ray(center-forward*30+(right*x+up*y)*(radius/16),forward);
                    if(boxes[i].Raycast(ray,out _,60)) samples.Add(ray);
                }
                if(samples.Count==0) throw new ArgumentException($"Item {i+1} has no selectable area.");
                var p=level.items[i];
                for(int j=0;j<boxes.Length;j++)
                {
                    if(i==j) continue;
                    var other=boxes[j].bounds;
                    var delta=other.center-center;
                    if(delta.sqrMagnitude<.0001f) throw new ArgumentException($"Items {i+1} and {j+1} occupy the same position.");
                    var q=level.items[j];
                    if(q.layer==p.layer+1 && Mathf.Abs(q.worldX-p.worldX)<.001f && Mathf.Abs(q.worldZ-p.worldZ)<.001f)
                    {
                        covers.Add(j+1);
                        continue;
                    }
                    if(Vector3.Dot(forward,delta)>=0 || Vector3.ProjectOnPlane(delta,forward).magnitude>radius+other.extents.magnitude) continue;
                    int hits=0;
                    foreach(var ray in samples) if(boxes[j].Raycast(ray,out _,60)) hits++;
                    if(hits*100>=samples.Count*level.coverPercent) covers.Add(j+1);
                }
                p.coveredBy=covers.ToArray();
            }
        }
    }
}
#endif
