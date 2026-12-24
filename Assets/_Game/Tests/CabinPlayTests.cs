using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using System.Linq;

namespace BlockyTidy.Tests
{
    public class CabinPlayTests
    {
#if UNITY_EDITOR
        const string Save="BlockyTidy.PlayTests";
        [SetUp] public void Setup()
        {
            Campaign.TestKey=Save;
            PlayerPrefs.SetInt(Save,2);
        }
        [TearDown] public void Cleanup()
        {
            Campaign.TestKey=null;
            PlayerPrefs.DeleteKey(Save);
        }

        [UnityTest] public IEnumerator BoostersRestoreBoardAndRespectRestart()
        {
            yield return SceneManager.LoadSceneAsync("Gameplay");
            yield return null;
            var game=Object.FindFirstObjectByType<CabinGame>();
            var boxes=game.GetComponentsInChildren<BoxCollider>();
            Mesh[] Models()=>boxes.Select(b=>b.GetComponent<MeshFilter>().sharedMesh).ToArray();
            var original=Models();
            void Press(string label)=>game.Tap(FindLabel(label).transform.position);
            Press("HINT");
            Assert.IsNotNull(FindLabel("Tap the highlighted"));
            var seed=Random.state;
            try { Random.InitState(74); Press("SHUFFLE"); }
            finally { Random.state=seed; }
            var shuffled=Models();
            Assert.IsFalse(original.SequenceEqual(shuffled));
            CollectionAssert.AreEquivalent(original,shuffled);
            Press("SHUFFLE");
            CollectionAssert.AreEqual(shuffled,Models());
            Press("RESTART");
            CollectionAssert.AreEqual(original,Models());
            Physics.SyncTransforms();
            foreach(int uid in new[]{29,30,3,11,20})
            {
                game.Tap(Camera.main.WorldToScreenPoint(boxes[uid-1].bounds.center));
                yield return new WaitForSeconds(.45f);
            }
            Assert.IsNotNull(FindLabel("Tray full"));
            Press("UNDO");
            Assert.IsTrue(boxes[19].enabled);
            Assert.IsNotNull(FindLabel("Only one space"));
            Press("+1 SLOT");
            Press("+1 SLOT");
            game.Tap(Camera.main.WorldToScreenPoint(boxes[19].bounds.center));
            yield return new WaitForSeconds(.45f);
            Assert.IsNotNull(FindLabel("Only one space"));
            Press("RESTART");
            Assert.IsTrue(boxes.All(b=>b.enabled));
        }

        [UnityTest] public IEnumerator WaitingPiecesStayVisibleInTheirCrates()
        {
            yield return SceneManager.LoadSceneAsync("Gameplay");
            yield return null;
            Physics.SyncTransforms();
            var game=Object.FindFirstObjectByType<CabinGame>();
            var cam=Camera.main;
            var boxes=game.GetComponentsInChildren<BoxCollider>();
            void CheckCrates(params int[] waiting)
            {
                float left=0, top=FindLabel("UNDO").transform.position.y;
                foreach(int uid in waiting)
                {
                    var piece=boxes[uid-1].transform;
                    var p=cam.WorldToScreenPoint(piece.position);
                    Assert.IsTrue(piece.gameObject.activeInHierarchy,"Hidden item "+uid);
                    Assert.That(p.y,Is.InRange(0f,top));
                    Assert.That(p.x,Is.GreaterThan(left).And.LessThan(Screen.width));
                    left=p.x;
                }
            }
            foreach(int uid in new[]{29,30})
            {
                game.Tap(cam.WorldToScreenPoint(boxes[uid-1].bounds.center));
                yield return new WaitForSeconds(.45f);
            }
            CheckCrates(29,30);
            game.Tap(FindLabel("+1 SLOT").transform.position);
            yield return null;
            CheckCrates(29,30);
            game.Tap(FindLabel("UNDO").transform.position);
            yield return null;
            CheckCrates(29);
            Assert.IsTrue(boxes[29].enabled);
            Assert.Greater(cam.WorldToScreenPoint(boxes[29].transform.position).y,FindLabel("UNDO").transform.position.y);
        }

        [UnityTest] public IEnumerator CampaignAutoPlayAndResume()
        {
            PlayerPrefs.DeleteKey(Save);
            yield return SceneManager.LoadSceneAsync("Gameplay");
            yield return null;
            float speed=Time.timeScale;
            try
            {
                Time.timeScale=3;
                for(int i=0;i<Campaign.Count;i++)
                {
                    var game=Object.FindFirstObjectByType<CabinGame>();
                    Assert.IsNotNull(FindLabel("LEVEL "+(i+1)));
                    yield return game.AutoPlay();
                    Assert.IsNotNull(FindLabel("Room tidy"));
                    Assert.AreEqual(i+1,PlayerPrefs.GetInt(Save));
                    if(i==0)
                    {
                        yield return new WaitForSeconds(2.7f);
                        Assert.IsNotNull(FindLabel("LEVEL 2"));
                        yield return SceneManager.LoadSceneAsync("Gameplay");
                        yield return null;
                    }
                    else
                    {
                        game.Tap(FindLabel(i<Campaign.Count-1?"NEXT LEVEL":"PLAY FROM START").transform.position);
                        yield return null;
                    }
                }
                Assert.AreEqual(0,PlayerPrefs.GetInt(Save));
                Assert.IsNotNull(FindLabel("Tap three apples"));
            }
            finally { Time.timeScale=speed; }
        }
#endif
        static Text FindLabel(string prefix) => Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
            .First(t=>t.text.StartsWith(prefix));

#if UNITY_EDITOR
        [UnityTest] public IEnumerator GeneratedRouteWinsWithScreenTaps()
        {
            var level=JsonUtility.FromJson<Level>(Resources.Load<TextAsset>("Bedroom").text);
            Assert.AreEqual(Session.SearchResult.Solved,Session.FindRoute(level,out var route));
            yield return PlayRoute(route,false);
        }
#endif

        [UnityTest] public IEnumerator PlayThroughAndRestart() => PlayRoute(SessionTests.Route,true);

        static IEnumerator PlayRoute(int[] route,bool checkRestart)
        {
            yield return SceneManager.LoadSceneAsync("Gameplay");
            yield return null;
            var game=Object.FindFirstObjectByType<CabinGame>();
            Physics.SyncTransforms();
            float speed=Time.timeScale;
            try
            {
                Time.timeScale=4;
                var items=game.GetComponentsInChildren<BoxCollider>();
                foreach(int uid in route)
                {
                    var item=items[uid-1];
                    game.Tap(Camera.main.WorldToScreenPoint(item.bounds.center));
                    Assert.IsFalse(item.enabled,"Missed item "+uid);
                    yield return new WaitForSeconds(.75f);
                }
                Assert.IsNotNull(FindLabel("Room tidy"));
                if(!checkRestart) yield break;
                game.Tap(FindLabel("RESTART").transform.position);
                Physics.SyncTransforms();
                Assert.IsTrue(items.All(i=>i.enabled && i.gameObject.activeInHierarchy));
                foreach(int uid in new[]{29,30,3,11,20})
                {
                    game.Tap(Camera.main.WorldToScreenPoint(items[uid-1].bounds.center));
                    Assert.IsFalse(items[uid-1].enabled,"Missed tray item "+uid);
                    yield return new WaitForSeconds(.65f);
                }
                Assert.IsNotNull(FindLabel("Tray full"));
            }
            finally
            {
                Time.timeScale=speed;
            }
        }

        [UnityTest] public IEnumerator SceneLoadsAndTopPiecesAreReachable()
        {
            yield return SceneManager.LoadSceneAsync("Gameplay");
            yield return null;
            var cam=Camera.main;
            Assert.IsTrue(cam.orthographic);
            var pieces=Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None);
            Assert.AreEqual(30,pieces.Length);
            Physics.SyncTransforms();
            foreach(var piece in pieces)
            {
                if(piece.transform.position.y<.8f) continue;
                var p=cam.WorldToViewportPoint(piece.bounds.center);
                Assert.That(p.x,Is.InRange(0f,1f));
                Assert.That(p.y,Is.InRange(0f,1f));
                Assert.IsTrue(Physics.Raycast(cam.ViewportPointToRay(p),out var hit));
                Assert.AreSame(piece,hit.collider);
            }
        }

        [UnityTest] public IEnumerator UnblockedItemsHaveAccessibleTapArea()
        {
            yield return SceneManager.LoadSceneAsync("Gameplay");
            yield return null;
            Physics.SyncTransforms();
            var cam=Camera.main;
            var items=Object.FindFirstObjectByType<CabinGame>().GetComponentsInChildren<BoxCollider>();
            var level=JsonUtility.FromJson<Level>(Resources.Load<TextAsset>("Bedroom").text);
            var state=new Session(level);
            for(int i=0;i<items.Length;i++)
            {
                if(state.Blocked(i)) continue;
                var center=items[i].bounds.center;
                int count=0;
                for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++)
                {
                    var sample=center+.105f*(cam.transform.right*x+cam.transform.up*y);
                    var ray=cam.ScreenPointToRay(cam.WorldToScreenPoint(sample));
                    if(Physics.Raycast(ray,out var hit) && hit.collider==items[i]) count++;
                }
                Assert.GreaterOrEqual(count,15,$"Item {i+1} has too little tap area");
            }
        }

        [UnityTest] public IEnumerator TappingBlockedItemPreservesStackUntilTopIsPicked()
        {
            yield return SceneManager.LoadSceneAsync("Gameplay");
            yield return null;
            Physics.SyncTransforms();
            var game=Object.FindFirstObjectByType<CabinGame>();
            var items=game.GetComponentsInChildren<BoxCollider>();
            var bottom=items[0];
            var top=items[25];
            var renderer=bottom.GetComponent<MeshRenderer>();
            var dim=renderer.sharedMaterial;
            game.Tap(Camera.main.WorldToScreenPoint(bottom.bounds.center));
            Assert.IsNotNull(FindLabel("Take the top"));
            Assert.IsTrue(bottom.enabled);
            game.Tap(Camera.main.WorldToScreenPoint(top.bounds.center));
            Assert.AreNotSame(dim,renderer.sharedMaterial);
            game.Tap(FindLabel("RESTART").transform.position);
            Assert.AreSame(dim,renderer.sharedMaterial);
            yield return new WaitForSeconds(.5f);
            Assert.IsTrue(top.enabled && top.gameObject.activeSelf);
        }
    }
}
