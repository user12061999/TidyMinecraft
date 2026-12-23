using System;

namespace BlockyTidy
{
    public sealed partial class Session
    {
        public enum SearchResult { Solved, NoRoute, LimitReached }

        // Snapshot before a tap, including earlier taps still in flight.
        Session(Session source)
        {
            level=source.level;
            blockers=source.blockers;
            locations=(Location[])source.locations.Clone();
            destinations=(int[])source.destinations.Clone();
            flying=source.flying;
            tray.AddRange(source.tray);
            nextOrder=source.nextOrder;
            Collected=source.Collected;
            Result=source.Result;
            Chests=new Chest[source.Chests.Length];
            for(int i=0;i<Chests.Length;i++)
            {
                var c=source.Chests[i];
                Chests[i]=new Chest {Order=c.Order,Arrived=c.Arrived,Reserved=c.Reserved};
            }
        }

        public Session Snapshot()
        {
            var copy=new Session(this);
            copy.Settle();
            return copy;
        }

        void Settle()
        {
            while(flying>0)
                for(int i=0;i<locations.Length;i++)
                    if(At(i)==Location.ToChest || At(i)==Location.ToTray) Arrive(i);
        }

        public static SearchResult FindRoute(Level data,out int[] route,int budget=20000)
            => new Session(data).FindRemaining(out route,budget,500);

        public SearchResult FindRemaining(out int[] route,int budget=1000,int milliseconds=15)
        {
            var root=Snapshot();
            var data=level;
            var path=new int[Array.FindAll(root.locations,l=>l==Location.Board).Length];
            var timer=System.Diagnostics.Stopwatch.StartNew();
            SearchResult Visit(Session s,int depth)
            {
                if(s.Result==Outcome.Won) return SearchResult.Solved;
                if(s.Result==Outcome.Lost) return SearchResult.NoRoute;
                if(depth>=512) return SearchResult.LimitReached;
                // Try direct deliveries before spending tray space.
                for(int pass=0;pass<2;pass++)
                for(int id=0;id<data.items.Length;id++)
                {
                    if(timer.ElapsedMilliseconds>=milliseconds) return SearchResult.LimitReached;
                    if(s.At(id)!=Location.Board || s.Blocked(id)) continue;
                    bool direct=false;
                    foreach(var chest in s.Chests)
                        if(chest.Order?.group==data.items[id].group) { direct=true; break; }
                    if(direct!=(pass==0)) continue;
                    if(budget--<=0) return SearchResult.LimitReached;
                    var child=new Session(s);
                    if(!child.Pick(id)) continue;
                    child.Settle();
                    path[depth]=id+1;
                    var result=Visit(child,depth+1);
                    if(result!=SearchResult.NoRoute) return result;
                }
                return SearchResult.NoRoute;
            }
            var status=Visit(root,0);
            route=status==SearchResult.Solved ? path : Array.Empty<int>();
            return status;
        }
    }
}
