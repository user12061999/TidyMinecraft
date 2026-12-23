using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlockyTidy
{
    public sealed partial class CabinGame : MonoBehaviour
    {
        [SerializeField] TextAsset levelFile;
        Level level;
        Session state;
        ItemCatalog catalog;
        Vector3[] scales;
        CabinHud hud;
        Campaign campaign;
        CabinSound sound;
        Transform board;
        MaterialPropertyBlock glow;
        Camera cam;
        Transform[] pieces;
        readonly Dictionary<Collider,int> hits = new Dictionary<Collider,int>();
        readonly HashSet<int> moving = new HashSet<int>();
        Rect safe;
        float zoom = 1, pinch;
        Vector2 start, previous, pan;
        bool tracking, dragging;
        int shaking=-1;
        float shakeLeft;
        bool[] dimmed;

        void Start()
        {
            catalog=ItemCatalog.Load();
            glow=new MaterialPropertyBlock();
            glow.SetColor("_Tint",new Color(1.22f,1.16f,1.08f,1));
#if UNITY_EDITOR
            var draft=FindFirstObjectByType<LevelDraft>();
            if(draft)
            {
                level=draft.Build();
                draft.gameObject.SetActive(false);
            }
#endif
            if(level==null && !levelFile) campaign=new Campaign();
            cam=new GameObject("Isometric camera",typeof(Camera)).GetComponent<Camera>();
            if(!FindFirstObjectByType<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
            sound=new CabinSound(gameObject);
            cam.tag="MainCamera";
            cam.transform.SetParent(transform,false);
            cam.orthographic=true;
            cam.transform.rotation=VoxelRoom.View;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=VoxelRoom.Tint("C1E4DF");
            LoadBoard();
#if UNITY_EDITOR
            if(draft && UnityEditor.SessionState.GetBool("BlockyTidy.Auto",false))
            {
                UnityEditor.SessionState.EraseBool("BlockyTidy.Auto");
                StartCoroutine(AutoPlay());
            }
#endif
        }

        void LoadBoard()
        {
            if(board)
            {
                board.gameObject.SetActive(false);
                Destroy(board.gameObject);
                hits.Clear();
                hud.Dispose();
            }
            if(campaign!=null || levelFile) level=JsonUtility.FromJson<Level>((levelFile ? levelFile : campaign.File).text);
            initialCapacity=level.capacity;
            originalGroups=System.Array.ConvertAll(level.items,p=>p.group);
            board=new GameObject("Board").transform;
            board.SetParent(transform,false);
            cam.backgroundColor=VoxelRoom.Tint(level.workshop?"B5C7E8":"C1E4DF");
            VoxelRoom.Arrange(Instantiate(catalog.Room(level.workshop),board).transform,level);
            hud=new CabinHud(transform,level,catalog,campaign);
            scales=new Vector3[level.items.Length];
            pieces=new Transform[level.items.Length];
            dimmed=new bool[pieces.Length];
            for(int i=0;i<pieces.Length;i++)
            {
                pieces[i]=Instantiate(catalog.Get(level.items[i].group).prefab,board).transform;
                hits.Add(pieces[i].GetComponent<Collider>(),i);
            }
            Restart();
        }

#if UNITY_EDITOR
        public IEnumerator AutoPlay()
        {
            if(Session.FindRoute(level,out var route)!=Session.SearchResult.Solved) yield break;
            yield return null;
            foreach(int uid in route)
            {
                Physics.SyncTransforms();
                var box=pieces[uid-1].GetComponent<BoxCollider>();
                bool found=false;
                for(int j=0;j<25;j++)
                {
                    int k=(12+j)%25;
                    var sample=box.bounds.center+(cam.transform.right*(k%5-2)+cam.transform.up*(k/5-2))*box.bounds.extents.magnitude*.24f;
                    Vector2 point=cam.WorldToScreenPoint(sample);
                    if(!hud.PlayArea.Contains(point) || !Physics.Raycast(cam.ScreenPointToRay(point),out var hit) || hit.collider!=box) continue;
                    Tap(point);
                    found=!box.enabled;
                    break;
                }
                if(!found) { Debug.LogWarning($"Auto Play stopped ({campaign?.Title ?? "Draft"}): check tap area for #{uid}."); yield break; }
                while(moving.Count>0) yield return null;
                yield return new WaitForSeconds(.12f);
            }
        }
#endif

        void Restart()
        {
            StopAllCoroutines();
            moving.Clear();
            undo=null;
            shuffled=false;
            ClearHint();
            if(level.capacity!=initialCapacity)
            {
                level.capacity=initialCapacity;
                RebuildHud();
            }
            for(int i=0;i<originalGroups.Length;i++) SetGroup(i,originalGroups[i]);
            shaking=-1;
            hud.Animate(true);
            state=new Session(level);
            foreach(var entry in hits)
            {
                var t=entry.Key.transform;
                var p=level.items[entry.Value];
                VoxelRoom.Place(t,p,catalog);
                scales[entry.Value]=t.localScale;
                t.gameObject.SetActive(true);
                entry.Key.enabled=true;
                dimmed[entry.Value]=state.Blocked(entry.Value);
                Shade(entry.Value);
            }
            zoom=1;
            pan=Vector2.zero;
            FitCamera();
            hud.Refresh(state,level,false);
            RefreshBoosters();
        }

        void Shade(int i)
        {
            var entry=catalog.groups[level.items[i].group];
            var renderer=pieces[i].GetComponent<MeshRenderer>();
            renderer.sharedMaterial=dimmed[i] ? catalog.dim : entry.prefab.GetComponent<MeshRenderer>().sharedMaterial;
            renderer.SetPropertyBlock(dimmed[i]?null:glow);
        }

        void FitCamera()
        {
            safe=Screen.safeArea;
            var area=hud.PlayArea;
            float unit=Mathf.Max(13.5f/area.width,11.25f/area.height)/zoom;
            cam.orthographicSize=unit*Screen.height/2;
            var t=cam.transform;
            Vector2 shift=area.center-new Vector2(Screen.width,Screen.height)/2;
            pan=Vector2.ClampMagnitude(pan,6*(zoom-1)/zoom);
            t.position=new Vector3(.6f,1.5f,.6f)-t.forward*25
                +t.right*(pan.x-shift.x*unit)+t.up*(pan.y-shift.y*unit);
        }

        void Update()
        {
            if (safe!=Screen.safeArea) { hud.Fit(); FitCamera(); }
            hud.Animate();
            if(shaking>=0)
            {
                shakeLeft-=Time.deltaTime;
                if(shakeLeft<=0) StopShake();
                else pieces[shaking].localPosition=VoxelRoom.Position(level.items[shaking])+
                    cam.transform.right*(.12f*Mathf.Sin(shakeLeft*59)*shakeLeft/.32f);
            }
            var screen=Touchscreen.current;
            if (screen!=null && screen.touches.Count>1 && screen.touches[0].press.isPressed && screen.touches[1].press.isPressed)
            {
                float distance=Vector2.Distance(screen.touches[0].position.ReadValue(),screen.touches[1].position.ReadValue());
                if(pinch>0) Zoom(distance/pinch);
                pinch=distance;
                tracking=false;
                return;
            }
            pinch=0;
            if(Mouse.current!=null && Mouse.current.scroll.y.ReadValue()!=0)
                Zoom(Mouse.current.scroll.y.ReadValue()>0 ? 1.15f : 1/1.15f);
            var pointer=Pointer.current;
            if(pointer==null) return;
            Vector2 point=pointer.position.ReadValue();
            if(pointer.press.wasPressedThisFrame)
            {
                tracking=true;
                dragging=false;
                previous=start=point;
            }
            if(!tracking) return;
            if(Vector2.Distance(start,point)>Mathf.Max(8,safe.width*.018f)) dragging=true;
            if(dragging && zoom>1 && hud.PlayArea.Contains(start))
            {
                pan-=(point-previous)*(2*cam.orthographicSize/Screen.height);
                FitCamera();
            }
            previous=point;
            if(!pointer.press.wasReleasedThisFrame) return;
            tracking=false;
            if(dragging) return;
            if(hud.RestartAt(point) && !hud.RestartAt(start)) return;
            Tap(point);
        }

        public void Tap(Vector2 point)
        {
            if(hud.RestartAt(point)) { Restart(); return; }
            int boost=hud.BoosterAt(point);
            if(boost>=0) { Boost(boost); return; }
            if(hud.ActionAt(point))
            {
                if(state.Result==Outcome.Won && campaign!=null) Next();
                else Restart();
                return;
            }
            if(!hud.PlayArea.Contains(point) || state.Result!=Outcome.Playing) return;
            if(!Physics.Raycast(cam.ScreenPointToRay(point),out var hit) || !hits.TryGetValue(hit.collider,out int id)) return;
            StopShake();
            ClearHint();
            var before=state.Snapshot();
            if(state.Pick(id))
            {
                undo=before;
                sound.Pick();
                hit.collider.enabled=false;
                Synchronize();
            }
            else if(state.Blocked(id))
            {
                sound.Error();
                shaking=id;
                shakeLeft=.32f;
                hud.Refresh(state,level,true);
            }
        }

        void Next()
        {
            campaign.Advance();
            LoadBoard();
        }

        IEnumerator AdvanceAfterWin()
        {
            yield return new WaitForSeconds(2.5f);
            Next();
        }

        void StopShake()
        {
            if(shaking<0) return;
            pieces[shaking].localPosition=VoxelRoom.Position(level.items[shaking]);
            shaking=-1;
            hud.Refresh(state,level,false);
        }

        void Zoom(float factor)
        {
            zoom=Mathf.Clamp(zoom*factor,1,2.5f);
            FitCamera();
        }

        void Synchronize()
        {
            hud.Refresh(state,level,false);
            for(int i=0;i<pieces.Length;i++)
            {
                var where=state.At(i);
                if(dimmed[i] && !state.Blocked(i))
                {
                    dimmed[i]=false;
                    Shade(i);
                }
                if((where==Location.ToChest || where==Location.ToTray) && moving.Add(i)) StartCoroutine(Fly(i));
            }
            RefreshBoosters();
        }

        IEnumerator Fly(int id)
        {
            var t=pieces[id];
            t.gameObject.SetActive(true);
            bool toTray=state.At(id)==Location.ToTray;
            Vector3 origin=cam.WorldToScreenPoint(t.position+Vector3.up*(.4f*t.localScale.y));
            for(float f=0;f<1;f+=Time.deltaTime/.32f)
            {
                Vector3 target;
                if(toTray)
                {
                    int index=0;
                    while(state.Tray[index]!=id) index++;
                    target=hud.Slot(index);
                }
                else target=hud.Chest(state.Destination(id));
                var p=Vector3.Lerp(origin,target,Mathf.SmoothStep(0,1,f));
                p.y+=Mathf.Sin(Mathf.PI*f)*Screen.height*.055f;
                p.z=8;
                float scale=1-.6f*f+.25f*Mathf.Sin(Mathf.PI*f)+.16f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(f*4));
                t.localScale=scales[id]*scale;
                t.position=cam.ScreenToWorldPoint(p)-Vector3.up*(.4f*t.localScale.y);
                yield return null;
            }
            moving.Remove(id);
            t.gameObject.SetActive(false);
            bool completed=false;
            if(!toTray)
            {
                int slot=state.Destination(id);
                var chest=state.Chests[slot];
                completed=chest.Arrived+1==chest.Order.count;
                hud.Land(slot,completed);
            }
            state.Arrive(id);
            Synchronize();
            if(completed) sound.Complete(state.Result==Outcome.Won);
            if(state.Result==Outcome.Lost) sound.Error();
            if(state.Result==Outcome.Won && campaign!=null)
            {
                campaign.Complete();
                if(!campaign.Last) StartCoroutine(AdvanceAfterWin());
            }
        }

        void OnDestroy()
        {
            hud?.Dispose();
            sound?.Dispose();
        }
    }
}
