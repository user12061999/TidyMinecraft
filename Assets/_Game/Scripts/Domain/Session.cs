using System;
using System.Collections.Generic;

namespace BlockyTidy
{
    [Serializable] public class Level
    {
        public int capacity, active;
        public Order[] orders;
        public Piece[] items;
        public ModulePose[] modules;
        public int coverPercent;
        public bool workshop;
    }

    [Serializable] public class ModulePose { public string name; public int x,y,z,turn; }

    [Serializable] public class Order { public int group, count; }
    [Serializable] public class Piece
    {
        public int group, x, z, layer;
        public bool free;
        public float worldX, worldZ, yaw, scale;
        public int[] coveredBy; // One-based indices baked from the gameplay camera.
        // Optional explicit one-based index. Otherwise use the piece directly above.
        public int blocker;
    }

    public enum Outcome { Playing, Won, Lost }
    public enum Location { Board, ToTray, Tray, ToChest, Collected }

    public sealed partial class Session
    {
        public sealed class Chest
        {
            public Order Order { get; internal set; }
            public int Reserved { get; internal set; }
            public int Arrived { get; internal set; }
        }

        readonly Level level;
        readonly Location[] locations;
        readonly List<int> tray = new List<int>();
        int nextOrder, flying;
        public Chest[] Chests { get; }
        public IReadOnlyList<int> Tray => tray;
        public Outcome Result { get; private set; }
        public int Collected { get; private set; }
        public int Destination(int id) => destinations[id];
        readonly int[] destinations;
        public Location At(int id) => locations[id];
        readonly int[] blockers;
        public bool Blocked(int id)
        {
            if(blockers[id]>=0 && At(blockers[id])==Location.Board) return true;
            var covers=level.items[id].coveredBy;
            if(covers!=null) foreach(int other in covers) if(At(other-1)==Location.Board) return true;
            return false;
        }

        void CheckChain(int id,byte[] visited)
        {
            if(id<0 || id>=visited.Length || visited[id]==1) throw new ArgumentException("Invalid or cyclic blocker");
            if(visited[id]==2) return;
            visited[id]=1;
            if(blockers[id]!=-1) CheckChain(blockers[id],visited);
            var covers=level.items[id].coveredBy;
            if(covers!=null) foreach(int other in covers) CheckChain(other-1,visited);
            visited[id]=2;
        }

        static int[] ResolveStacks(Piece[] items)
        {
            var tiles=new Dictionary<(int x,int z,int layer),int>();
            var result=new int[items.Length];
            for(int i=0;i<items.Length;i++)
            {
                var p=items[i];
                if(p.free)
                {
                    if(p.layer<0 || p.scale<=0) throw new ArgumentException($"Invalid placement at item {i+1}");
                    continue;
                }
                var tile=(p.x,p.z,p.layer);
                if(p.layer<0 || tiles.ContainsKey(tile)) throw new ArgumentException($"Invalid or occupied tile at item {i+1}");
                tiles.Add(tile,i);
            }
            for(int i=0;i<items.Length;i++)
            {
                var p=items[i];
                if(p.free) { result[i]=p.blocker-1; continue; }
                if(p.layer>0 && !tiles.ContainsKey((p.x,p.z,p.layer-1))) throw new ArgumentException($"Unsupported item {i+1}");
                result[i]=p.blocker-1;
                if(!tiles.TryGetValue((p.x,p.z,p.layer+1),out int above)) continue;
                if(p.blocker!=0 && result[i]!=above) throw new ArgumentException($"Conflicting blocker for item {i+1}");
                result[i]=above;
            }
            return result;
        }

        public Session(Level data)
        {
            level = data;
            blockers=ResolveStacks(data.items);
            if (data.capacity < 1 || data.active < 1 || data.orders.Length < data.active)
                throw new ArgumentException("Invalid tray or chest count");
            var balance = new Dictionary<int,int>();
            foreach (var order in data.orders)
            {
                if (order.count < 1) throw new ArgumentException("Empty order");
                balance.TryGetValue(order.group, out int n);
                balance[order.group] = n + order.count;
            }
            var visited=new byte[data.items.Length];
            for (int i = 0; i < data.items.Length; i++)
            {
                int group = data.items[i].group;
                if (!balance.ContainsKey(group) || --balance[group] < 0) throw new ArgumentException("Extra item");
                CheckChain(i,visited);
            }
            foreach (int n in balance.Values) if (n != 0) throw new ArgumentException("Missing items");
            locations = new Location[data.items.Length];
            destinations = new int[locations.Length];
            Chests = new Chest[level.active];
            for (int i = 0; i < Chests.Length; i++) Assign(i);
        }

        void Assign(int slot) => Chests[slot] = new Chest {
            Order = nextOrder < level.orders.Length ? level.orders[nextOrder++] : null
        };

        bool Reserve(int id)
        {
            int best = -1, most = -1;
            for (int i = 0; i < Chests.Length; i++)
            {
                var chest = Chests[i];
                int held = chest.Arrived + chest.Reserved;
                if (chest.Order == null || chest.Order.group != level.items[id].group ||
                    held >= chest.Order.count || held <= most) continue;
                best = i;
                most = held;
            }
            if (best < 0) return false;
            Chests[best].Reserved++;
            destinations[id] = best;
            locations[id] = Location.ToChest;
            flying++;
            return true;
        }

        public bool Pick(int id)
        {
            if (Result != Outcome.Playing || tray.Count == level.capacity || At(id) != Location.Board || Blocked(id)) return false;
            if (!Reserve(id))
            {
                tray.Add(id);
                locations[id] = Location.ToTray;
                flying++;
            }
            return true;
        }

        public void Arrive(int id)
        {
            if (At(id) == Location.ToTray) locations[id] = Location.Tray;
            else if (At(id) == Location.ToChest)
            {
                var chest = Chests[destinations[id]];
                chest.Reserved--;
                locations[id] = Location.Collected;
                Collected++;
                if (++chest.Arrived == chest.Order.count) Assign(destinations[id]);
            }
            else return;
            flying--;
            // A new order can open while a reserved tray item is still travelling.
            for (int i = 0; i < tray.Count; )
            {
                int item = tray[i];
                if (At(item) == Location.Tray && Reserve(item)) tray.RemoveAt(i);
                else i++;
            }
            if (flying != 0) return;
            if (Collected == locations.Length) Result = Outcome.Won;
            else if (tray.Count == level.capacity) Result = Outcome.Lost;
        }
    }
}
