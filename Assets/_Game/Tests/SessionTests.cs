using System;
using NUnit.Framework;
using UnityEngine;

namespace BlockyTidy.Tests
{
    public class SessionTests
    {
        static Level SmallLevel() => new Level {
            active=1, capacity=1,
            orders=new[] { new Order {group=0,count=1}, new Order {group=1,count=1} },
            items=new[] { new Piece {group=0}, new Piece {group=1,x=1} }
        };

        [TestCase(true)]
        [TestCase(false)]
        public void FullTrayWaitsForFlights(bool trayFirst)
        {
            var s=new Session(SmallLevel());
            Assert.IsTrue(s.Pick(0));
            Assert.IsFalse(s.Pick(0));
            Assert.IsTrue(s.Pick(1));
            s.Arrive(trayFirst ? 1 : 0);
            Assert.AreEqual(Outcome.Playing,s.Result);
            s.Arrive(trayFirst ? 0 : 1);
            Assert.AreEqual(Location.ToChest,s.At(1));
            Assert.AreEqual(0,s.Tray.Count);
            s.Arrive(1);
            Assert.AreEqual(Outcome.Won,s.Result);
        }

        [Test] public void StacksAreDerivedFromCoordinates()
        {
            var level=SmallLevel();
            level.items[0].x=1;
            Assert.Throws<ArgumentException>(()=>new Session(level));
            level.items[0].layer=2;
            Assert.Throws<ArgumentException>(()=>new Session(level));
            level.items[0].layer=1;
            var state=new Session(level);
            Assert.IsFalse(state.Pick(1));
            Assert.IsTrue(state.Pick(0));
            Assert.IsTrue(state.Pick(1));
        }

        [Test] public void EveryProjectedBlockerMustLeave()
        {
            var level=new Level {active=1,capacity=5,orders=new[]{new Order {count=3}},items=new[]{
                new Piece {free=true,scale=1,coveredBy=new[]{2,3}},
                new Piece {free=true,scale=1,worldX=.6f},new Piece {free=true,scale=1,worldZ=.6f}}};
            var s=new Session(level);
            Assert.IsTrue(s.Pick(1));
            Assert.IsFalse(s.Pick(0));
            Assert.IsTrue(s.Pick(2));
            Assert.IsTrue(s.Pick(0));
            level.items[2].coveredBy=new[]{1};
            Assert.Throws<ArgumentException>(()=>new Session(level));
        }

        [Test] public void FullTrayLosesWhenIdle()
        {
            var s=new Session(SmallLevel());
            Assert.IsTrue(s.Pick(1));
            Assert.IsFalse(s.Pick(0));
            s.Arrive(1);
            Assert.AreEqual(Outcome.Lost,s.Result);
        }

        [Test] public void NoOverbooking()
        {
            var level=SmallLevel();
            level.items[1].group=level.orders[1].group=0;
            var s=new Session(level);
            Assert.IsTrue(s.Pick(0));
            Assert.IsTrue(s.Pick(1));
            Assert.AreEqual(1,s.Chests[0].Reserved);
            Assert.AreEqual(Location.ToTray,s.At(1));
        }

        [Test] public void BlockerReleasedOnPick()
        {
            var level=SmallLevel();
            level.items[1].blocker=1;
            var s=new Session(level);
            Assert.IsFalse(s.Pick(1));
            Assert.IsTrue(s.Pick(0));
            Assert.IsTrue(s.Pick(1));
            level.items[0].blocker=2;
            Assert.Throws<ArgumentException>(() => new Session(level));
        }

        public static readonly int[] Route = {26,27,28,29,30,4,7,2,10,6,12,1,8,3,9,15,18,21,13,16,24,5,19,23,14,17,25,11,20,22};

#if UNITY_EDITOR
        [Test] public void SearchDistinguishesBlockedLevelFromBudgetLimit()
        {
            var level=SmallLevel();
            level.items[0].coveredBy=new[]{2};
            Assert.AreEqual(Session.SearchResult.LimitReached,Session.FindRoute(level,out var partial,0));
            Assert.IsEmpty(partial);
            Assert.AreEqual(Session.SearchResult.NoRoute,Session.FindRoute(level,out var impossible));
            Assert.IsEmpty(impossible);
            level.capacity=2;
            Assert.AreEqual(Session.SearchResult.Solved,Session.FindRoute(level,out var route));
            CollectionAssert.AreEqual(new[]{2,1},route);
        }

        [Test] public void SearchBacktracksWhenWrongTrayPickBlocksProgress()
        {
            var level=SmallLevel();
            level.capacity=2;
            level.items[0].coveredBy=new[]{3};
            level.items=new[]{level.items[0],level.items[1],new Piece {x=2,group=2}};
            level.orders=new[]{level.orders[0],level.orders[1],new Order {group=2,count=1}};
            Assert.AreEqual(Session.SearchResult.Solved,Session.FindRoute(level,out var route));
            CollectionAssert.AreEqual(new[]{3,1,2},route);
        }
#endif

        [Test] public void BedroomHasWinningRoute()
        {
            var level=JsonUtility.FromJson<Level>(Resources.Load<TextAsset>("Bedroom").text);
            var state=new Session(level);
            foreach(int uid in Route)
            {
                Assert.IsTrue(state.Pick(uid-1),"Item "+uid);
                state.Arrive(uid-1);
                for(int i=0;i<level.items.Length;i++) if(state.At(i)==Location.ToChest) state.Arrive(i);
            }
            Assert.AreEqual(Outcome.Won,state.Result);
        }
    }
}
