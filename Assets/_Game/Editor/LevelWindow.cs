using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlockyTidy.EditorTools
{
    public sealed class LevelWindow : EditorWindow
    {
        const string Folder="Assets/_Game/Resources";
        LevelDraft draft;
        ItemCatalog catalog;
        TextAsset file;
        Vector2 scroll;
        bool snap=true;
        int brush=-1,layer;
        string report;
        bool error;
        bool overlay=true;
        Level preview;
        int previewHash;
        string[] files;
        string warnings;

        [MenuItem("Blocky Tidy/Level Editor")]
        public static void Open() => GetWindow<LevelWindow>("Blocky Tidy");

        void OnEnable()
        {
            SceneView.duringSceneGui+=SceneGUI;
            Undo.undoRedoPerformed+=Repaint;
            file=Resources.Load<TextAsset>("Bedroom");
            RefreshFiles();
            EditorApplication.playModeStateChanged+=ClearAuto;
        }
        void OnDisable()
        {
            SceneView.duringSceneGui-=SceneGUI;
            Undo.undoRedoPerformed-=Repaint;
            EditorApplication.playModeStateChanged-=ClearAuto;
        }
        static void ClearAuto(PlayModeStateChange change)
        {
            if(change==PlayModeStateChange.EnteredEditMode) SessionState.EraseBool("BlockyTidy.Auto");
        }
        void OnProjectChange()=>RefreshFiles();
        void RefreshFiles()=>files=AssetDatabase.FindAssets("t:TextAsset",new[]{Folder}).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p=>p.EndsWith(".json")).OrderBy(p=>p).ToArray();
        void OnSelectionChange() => Repaint();

        static Transform Spawn(GameObject prefab,Transform root) =>
            ((GameObject)PrefabUtility.InstantiatePrefab(prefab,root)).transform;

        public static LevelDraft Create(TextAsset asset)
        {
            var catalog=ItemCatalog.Load();
            var level=asset ? JsonUtility.FromJson<Level>(asset.text) : new Level {capacity=5,active=3,items=Array.Empty<Piece>(),orders=Array.Empty<Order>()};
            if(level?.items==null || level.orders==null) throw new ArgumentException("Select a level JSON file.");
            foreach(var p in level.items) catalog.Get(p.group);
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var d=new GameObject("Design • edit with Blocky Tidy").AddComponent<LevelDraft>();
            d.gameObject.tag="EditorOnly";
            d.source=asset;
            d.capacity=level.capacity; d.active=level.active;
            d.coverPercent=level.coverPercent>0 ? level.coverPercent : 55;
            d.orders.AddRange(level.orders);
            d.workshop=level.workshop;
            d.room=Spawn(catalog.Room(level.workshop),d.transform);
            VoxelRoom.Arrange(d.room,level);
            d.items=new GameObject("Items").transform;
            d.items.SetParent(d.transform,false);
            foreach(var p in level.items)
            {
                var t=Spawn(catalog.Get(p.group).prefab,d.items);
                VoxelRoom.Place(t,p,catalog);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            new GameObject("Playtest").AddComponent<CabinGame>();
            EditorSceneManager.MarkSceneDirty(d.gameObject.scene);
            return d;
        }

        void Load(TextAsset asset)
        {
            var next=Create(asset);
            if(!next) return;
            draft=next;
            brush=-1;
            report=null;
            var view=GetWindow<SceneView>();
            view.LookAt(new Vector3(.6f,1.5f,.6f),VoxelRoom.View,7,true,true);
            Focus();
        }

        void Save(bool copy)
        {
            var level=draft.Build();
            string path=AssetDatabase.GetAssetPath(draft.source);
            if(copy || string.IsNullOrEmpty(path))
                path=EditorUtility.SaveFilePanelInProject("Save level","Level_01","json","Choose a new JSON file",Folder);
            if(string.IsNullOrEmpty(path)) return;
            if(!path.StartsWith(Folder+"/",StringComparison.Ordinal) || !path.EndsWith(".json"))
                throw new ArgumentException("Save JSON inside "+Folder);
            File.WriteAllText(path,JsonUtility.ToJson(level,true));
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            file=draft.source=AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            EditorUtility.SetDirty(draft);
            report="Saved "+path;
        }

        void Run(Action action)
        {
            error=false;
            try { action(); }
            catch(Exception e) when (!(e is ExitGUIException)) { error=true; report=e.Message; }
        }

        void OnGUI()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) { EditorGUILayout.HelpBox("Stop Play Mode to edit.",MessageType.Info); return; }
            if(!catalog) catalog=ItemCatalog.Load();
            if(!draft) draft=FindFirstObjectByType<LevelDraft>();
            if(!catalog) { EditorGUILayout.HelpBox("Missing ItemCatalog",MessageType.Error); return; }
            EditorGUILayout.LabelField("ROOM DESIGN",EditorStyles.boldLabel);
            int selected=Array.IndexOf(files,AssetDatabase.GetAssetPath(file));
            int choice=EditorGUILayout.Popup("Levels",selected,files.Select(p=>p.Substring(Folder.Length+1)).ToArray());
            if(choice!=selected && choice>=0) file=AssetDatabase.LoadAssetAtPath<TextAsset>(files[choice]);
            file=(TextAsset)EditorGUILayout.ObjectField("Level JSON",file,typeof(TextAsset),false);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("New")) Run(()=>Load(null));
                using(new EditorGUI.DisabledScope(!file)) if(GUILayout.Button("Load")) Run(()=>Load(file));
                using(new EditorGUI.DisabledScope(!file)) if(GUILayout.Button("Duplicate")) Run(()=>{
                    var path=AssetDatabase.GenerateUniqueAssetPath(AssetDatabase.GetAssetPath(file));
                    if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(file),path)) throw new IOException("Copy failed");
                    file=AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                    RefreshFiles(); report="Copied to "+path+". Load to edit.";
                });
                if(GUILayout.Button("Catalog")) Selection.activeObject=catalog;
            }
            if(!draft)
            {
                EditorGUILayout.HelpBox(report ?? "Load Bedroom or create a level. This opens a separate design scene.",error?MessageType.Error:MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField("Editing: "+(draft.source?draft.source.name:"Untitled"),EditorStyles.boldLabel);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Save JSON")) Run(()=>Save(false));
                if(GUILayout.Button("Save As")) Run(()=>Save(true));
                if(GUILayout.Button("Validate")) Run(()=>{
                    var data=draft.Build();
                    var status=Session.FindRoute(data,out var route);
                    report=$"{data.items.Length} items, {data.items.Sum(p=>p.coveredBy.Length)} blocker links. ";
                    if(status==Session.SearchResult.Solved)
                        report+="Winning order by Items hierarchy (wait for flights after each tap):\n"+string.Join(", ",route);
                    else if(status==Session.SearchResult.LimitReached)
                        report+="Search limit reached. Solvability unknown.";
                    else
                    {
                        error=true;
                        report+="No winning order with one tap at a time. Check chest order, tray capacity and blockers.";
                    }
                });
                if(GUILayout.Button("Playtest")) Run(()=>Play(false));
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                overlay=GUILayout.Toggle(overlay,"IDs & blocker links");
                if(GUILayout.Button("Auto Play")) Run(()=>Play(true));
            }
            if(overlay && !string.IsNullOrEmpty(warnings)) EditorGUILayout.HelpBox(warnings,MessageType.Warning);
            if(!string.IsNullOrEmpty(report)) EditorGUILayout.HelpBox(report,error?MessageType.Error:MessageType.Info);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            var serialized=new SerializedObject(draft);
            EditorGUILayout.IntSlider(serialized.FindProperty("active"),1,4,"Open chests");
            EditorGUILayout.IntSlider(serialized.FindProperty("capacity"),1,8,"Tray capacity");
            EditorGUILayout.IntSlider(serialized.FindProperty("coverPercent"),1,100,"Cover threshold %");
            EditorGUILayout.LabelField("ITEMS  •  "+draft.items.childCount,EditorStyles.boldLabel);
            snap=EditorGUILayout.Toggle("Snap XZ · 0.25",snap);
            layer=EditorGUILayout.IntSlider("Brush layer",layer,0,4);
            int columns=Mathf.Max(1,(int)(position.width-30)/77);
            for(int i=0;i<catalog.groups.Length;i+=columns)
            using(new EditorGUILayout.HorizontalScope())
            {
                for(int j=i;j<Mathf.Min(i+columns,catalog.groups.Length);j++)
                {
                    var e=catalog.groups[j];
                    using(new EditorGUILayout.VerticalScope(GUILayout.Width(70)))
                    {
                        if(GUILayout.Toggle(brush==j,e.icon?e.icon.texture:null,"Button",GUILayout.Width(70),GUILayout.Height(55))!=(brush==j)) brush=brush==j?-1:j;
                        EditorGUILayout.LabelField(e.name,EditorStyles.centeredGreyMiniLabel,GUILayout.Width(70));
                    }
                }
            }
            EditorGUILayout.HelpBox(brush<0 ? "Select objects in Scene View. W: move, E: rotate, Ctrl+D: duplicate, Del: remove. Use Alt+click to select nested furniture." : "Click in Scene View to place. Esc exits the brush.",MessageType.Info);
            if(GUILayout.Button("Align scene to gameplay camera")) SceneView.lastActiveSceneView?.LookAt(new Vector3(.6f,1.5f,.6f),VoxelRoom.View,7,true,true);
            if(GUILayout.Button("Inspect selected blockers")) Run(()=>{
                var data=draft.Build(false);
                var t=Selection.activeTransform;
                if(!t || t.parent!=draft.items) throw new ArgumentException("Select a collectible in the scene.");
                int i=t.GetSiblingIndex();
                report=$"#{i+1} blocked by: "+string.Join(", ",data.items[i].coveredBy.Select(id=>$"#{id} {draft.items.GetChild(id-1).name}"));
            });
            if(GUILayout.Button("Apply grid / layer to selection")) Normalize();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("CHEST ORDER",EditorStyles.boldLabel);
            var orders=serialized.FindProperty("orders");
            var names=catalog.groups.Select(e=>e.name).ToArray();
            for(int i=0;i<orders.arraySize;i++)
            using(new EditorGUILayout.HorizontalScope())
            {
                var order=orders.GetArrayElementAtIndex(i);
                var group=order.FindPropertyRelative("group");
                var count=order.FindPropertyRelative("count");
                GUILayout.Label((i+1).ToString(),GUILayout.Width(23));
                group.intValue=EditorGUILayout.Popup(group.intValue,names);
                count.intValue=Mathf.Clamp(EditorGUILayout.IntField(count.intValue,GUILayout.Width(40)),1,99);
                if(GUILayout.Button("↑",GUILayout.Width(26)) && i>0) orders.MoveArrayElement(i,i-1);
                if(GUILayout.Button("−",GUILayout.Width(26))) { orders.DeleteArrayElementAtIndex(i); break; }
            }
            if(GUILayout.Button("+ Order"))
            {
                orders.arraySize++;
                orders.GetArrayElementAtIndex(orders.arraySize-1).FindPropertyRelative("count").intValue=3;
            }
            if(serialized.ApplyModifiedProperties()) report=null;
            if(GUILayout.Button("Rebuild orders from item counts")) Run(Recount);
            EditorGUILayout.EndScrollView();
        }

        void Play(bool auto)
        {
            var level=draft.Build();
            if(auto && Session.FindRoute(level,out _)!=Session.SearchResult.Solved)
                throw new ArgumentException("No route found. Run Validate for details.");
            SessionState.SetBool("BlockyTidy.Auto",auto);
            EditorApplication.isPlaying=true;
        }

        void Recount()
        {
            var groups=draft.items.Cast<Transform>().GroupBy(t=>LevelDraft.Group(catalog,t)).ToArray();
            Undo.RecordObject(draft,"Rebuild orders");
            draft.orders.Clear();
            var counts=groups.Select(g=>g.Count()).ToArray();
            while(counts.Any(n=>n>0))
            for(int i=0;i<groups.Length;i++)
            {
                if(counts[i]==0) continue;
                int count=Mathf.Min(3,counts[i]);
                draft.orders.Add(new Order {group=groups[i].Key,count=count});
                counts[i]-=count;
            }
            draft.active=Mathf.Clamp(draft.active,1,Mathf.Max(1,draft.orders.Count));
            report="Orders rebuilt in groups of up to three.";
        }

        void Normalize()
        {
            foreach(var t in Selection.transforms)
            {
                bool module=t.parent==draft.room;
                if(!module && t.parent!=draft.items) continue;
                Undo.RecordObject(t,"Align placement");
                Vector3 p=t.localPosition;
                if(snap || module) { p.x=LevelDraft.Snap(p.x); p.z=LevelDraft.Snap(p.z); }
                p.y=module?LevelDraft.Snap(p.y):LevelDraft.Height(LevelDraft.Layer(p.y));
                t.localPosition=p;
                float yaw=t.localEulerAngles.y;
                t.localRotation=Quaternion.Euler(0,module?Mathf.Round(yaw/90)*90:yaw,0);
                t.localScale=module?Vector3.one:Vector3.one*Mathf.Clamp(t.localScale.x,.1f,3);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            report=null;
        }

        void DrawOverlay()
        {
            int hash=HashCode.Combine(draft.GetInstanceID(),draft.coverPercent,draft.items.childCount);
            foreach(Transform t in draft.items) hash=HashCode.Combine(hash,t.GetInstanceID(),t.localToWorldMatrix,t.gameObject.activeSelf);
            foreach(Transform t in draft.room) hash=HashCode.Combine(hash,t.localToWorldMatrix);
            if(hash!=previewHash || preview==null && warnings==null)
            {
                previewHash=hash;
                try { preview=draft.Build(false); warnings=PlacementWarnings(preview); }
                catch(Exception ex) { preview=null; warnings=ex.Message; }
                Repaint();
            }
            if(preview==null) return;
            Vector3 Center(int i)=>draft.items.GetChild(i).GetComponent<BoxCollider>().bounds.center;
            for(int i=0;i<preview.items.Length;i++)
            {
                var pos=Center(i);
                var covers=preview.items[i].coveredBy;
                using(new Handles.DrawingScope(covers.Length==0?Color.green:Color.yellow))
                {
                    foreach(int id in covers) Handles.DrawAAPolyLine(4,pos,Center(id-1));
                    Handles.Label(pos,"#"+(i+1),EditorStyles.whiteBoldLabel);
                }
            }
        }

        string PlacementWarnings(Level data)
        {
            var shell=draft.room.Find("Shell");
            var floor=shell?shell.GetComponentInChildren<Renderer>():null;
            var boxes=draft.items.Cast<Transform>().Select(t=>t.GetComponent<BoxCollider>()).ToArray();
            var issues=new System.Collections.Generic.List<string>();
            var forward=VoxelRoom.View*Vector3.forward;
            for(int i=0;i<boxes.Length;i++)
            {
                var box=boxes[i];
                var b=box.bounds;
                if(floor && (b.min.x<floor.bounds.min.x || b.max.x>floor.bounds.max.x || b.min.z<floor.bounds.min.z || b.max.z>floor.bounds.max.z))
                    issues.Add($"#{i+1} outside room");
                for(int j=0;j<i;j++)
                {
                    var other=boxes[j];
                    if(Physics.ComputePenetration(box,box.transform.position,box.transform.rotation,other,other.transform.position,other.transform.rotation,out _,out float depth) && depth>.05f)
                        issues.Add($"#{i+1} overlaps #{j+1}");
                }
                if(data.items[i].coveredBy.Length!=0) continue;
                int visible=0;
                for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++)
                {
                    var origin=b.center-forward*30+VoxelRoom.View*new Vector3(.1f*x,.1f*y,0);
                    if(Physics.Raycast(origin,forward,out var hit,60) && hit.collider==box) visible++;
                }
                if(visible<10) issues.Add($"#{i+1} small tap area");
            }
            return string.Join("; ",issues.Take(6))+(issues.Count>6?$" (+{issues.Count-6})":"");
        }

        void SceneGUI(SceneView view)
        {
            if(!draft || !catalog || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var e=Event.current;
            if(overlay && e.type==EventType.Repaint) DrawOverlay();
            if(e.rawType==EventType.MouseUp && brush<0) Normalize();
            if(brush<0 || e.alt) return;
            if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape) { brush=-1; e.Use(); Repaint(); return; }
            var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
            var plane=new Plane(Vector3.up,Vector3.up*LevelDraft.Height(layer));
            if(!plane.Raycast(ray,out float distance)) return;
            var p=ray.GetPoint(distance);
            if(snap) { p.x=LevelDraft.Snap(p.x); p.z=LevelDraft.Snap(p.z); }
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
            var entry=catalog.Get(brush);
            var mesh=entry.prefab.GetComponent<MeshFilter>().sharedMesh;
            using(new Handles.DrawingScope(Color.cyan,Matrix4x4.TRS(p,Quaternion.identity,Vector3.one*entry.scale)))
                Handles.DrawWireCube(mesh.bounds.center,mesh.bounds.size);
            if(e.type==EventType.Repaint && entry.prefab.GetComponent<MeshRenderer>().sharedMaterial.SetPass(0))
                Graphics.DrawMeshNow(mesh,Matrix4x4.TRS(p,Quaternion.identity,Vector3.one*entry.scale));
            if(e.type==EventType.MouseMove) view.Repaint();
            if(e.type!=EventType.MouseDown || e.button!=0) return;
            var t=Spawn(entry.prefab,draft.items);
            t.localPosition=p;
            t.localScale=Vector3.one*entry.scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            Undo.RegisterCreatedObjectUndo(t.gameObject,"Place "+entry.name);
            Selection.activeTransform=t;
            report=null;
            e.Use(); Repaint();
        }
    }
}
