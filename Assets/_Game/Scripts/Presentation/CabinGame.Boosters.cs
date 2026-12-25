using System.Collections.Generic;
using UnityEngine;

namespace BlockyTidy
{
    public sealed partial class CabinGame
    {
        Session undo;
        int[] originalGroups;
        int initialCapacity,hinted=-1;
        bool shuffled;

        void RebuildHud()
        {
            hud.Dispose();
            hud=new CabinHud(transform,cam,level,catalog,campaign);
            FitCamera();
        }

        void ClearHint()
        {
            if(hinted>=0) Shade(hinted);
            hinted=-1;
            lighting.Point(null);
        }

        void RefreshBoosters()
        {
            bool playing=state.Result==Outcome.Playing;
            hud.Boosters(moving.Count==0 && playing,moving.Count==0 && undo!=null && state.Result!=Outcome.Won,!shuffled,level.capacity==initialCapacity);
        }

        void Boost(int button)
        {
            if(moving.Count!=0 || state.Result==Outcome.Won) return;
            if(state.Result==Outcome.Lost && button!=0) return;
            if(button==0 && undo==null || button==2 && shuffled || button==3 && level.capacity!=initialCapacity) return;
            ClearHint();
            StopShake();
            if(button==0)
            {
                state=undo;
                undo=null;
                for(int i=0;i<pieces.Length;i++)
                {
                    var t=pieces[i];
                    bool visible=state.At(i)==Location.Board;
                    t.gameObject.SetActive(visible || state.At(i)==Location.Tray);
                    t.GetComponent<BoxCollider>().enabled=visible;
                    if(!visible) continue;
                    VoxelRoom.Place(t,level.items[i],catalog);
                    dimmed[i]=state.Blocked(i);
                    Shade(i);
                }
                for(int i=0;i<state.Tray.Count;i++) seats[state.Tray[i]]=i;
                Physics.SyncTransforms();
            }
            else if(button==1)
            {
                var status=state.FindRemaining(out var route);
                if(route.Length==0)
                {
                    hud.Notify(status==Session.SearchResult.NoRoute?"Try Undo or add a slot":"No hint found. Try another move.");
                    return;
                }
                hinted=route[0]-1;
                var tint=new MaterialPropertyBlock();
                tint.SetColor("_Tint",new Color(1.9f,1.7f,.8f,1));
                pieces[hinted].GetComponent<MeshRenderer>().SetPropertyBlock(tint);
                lighting.Point(pieces[hinted]);
                hud.Notify("Tap the highlighted "+catalog.groups[level.items[hinted].group].name);
                return;
            }
            else if(button==2)
            {
                if(!Shuffle()) { hud.Notify("No safe shuffle found"); return; }
                shuffled=true;
                undo=null;
            }
            else
            {
                level.capacity++;
                RebuildHud();
            }
            sound.Pick();
            Synchronize();
            hud.Animate(true);
        }

        void SetGroup(int id,int group)
        {
            if(level.items[id].group==group) return;
            level.items[id].group=group;
            var entry=catalog.Get(group);
            var t=pieces[id];
            t.name=entry.name;
            t.GetComponent<MeshFilter>().sharedMesh=entry.prefab.GetComponent<MeshFilter>().sharedMesh;
            VoxelRoom.Place(t,level.items[id],catalog);
            Shade(id);
        }

        bool Shuffle()
        {
            // Keep the layout, tray and chest reservations fixed. Commit only a solvable permutation.
            var ids=new List<int>();
            for(int i=0;i<pieces.Length;i++) if(state.At(i)==Location.Board) ids.Add(i);
            var original=ids.ConvertAll(id=>level.items[id].group);
            var groups=original.ToArray();
            for(int attempt=0;attempt<4;attempt++)
            {
                for(int i=groups.Length-1;i>0;i--)
                {
                    int j=Random.Range(0,i+1);
                    (groups[i],groups[j])=(groups[j],groups[i]);
                }
                bool changed=false;
                for(int i=0;i<ids.Count;i++)
                {
                    changed|=groups[i]!=original[i];
                    level.items[ids[i]].group=groups[i];
                }
                bool ok=changed && state.FindRemaining(out _,400,6)==Session.SearchResult.Solved;
                for(int i=0;i<ids.Count;i++) level.items[ids[i]].group=original[i];
                if(!ok) continue;
                for(int i=0;i<ids.Count;i++) SetGroup(ids[i],groups[i]);
                return true;
            }
            return false;
        }
    }
}
