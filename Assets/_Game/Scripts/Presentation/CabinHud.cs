using UnityEngine;
using UnityEngine.UI;

namespace BlockyTidy
{
    internal sealed class CabinHud
    {
        readonly CabinArt art=new CabinArt();
        readonly ItemCatalog catalog;
        readonly Canvas canvas;
        readonly RectTransform header, footer, progress;
        readonly Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        readonly Text score, message, restart;
        readonly Campaign campaign;
        readonly RectTransform result;
        readonly Text heading,action;
        bool warning;
        readonly Text[] boosts=new Text[4];
        public int BoosterAt(Vector2 point)
        {
            for(int i=0;i<boosts.Length;i++)
                if(RectTransformUtility.RectangleContainsScreenPoint(boosts[i].rectTransform,point)) return i;
            return -1;
        }
        public void Boosters(bool idle,bool undo,bool shuffle,bool extra)
        {
            for(int i=0;i<boosts.Length;i++)
            {
                bool enabled=i==0?undo:idle && (i==1 || (i==2?shuffle:extra));
                boosts[i].transform.parent.GetComponent<Image>().color=enabled?Color.white:new Color(.45f,.45f,.5f);
            }
        }
        public void Notify(string text)=>message.text=text;
        public bool ActionAt(Vector2 point) => result.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(action.rectTransform,point);
        readonly Image[] tray, cells;
        readonly ChestView[] chests;
        const string Ink="233B49", Paper="FFF6D8";
        public Rect PlayArea { get; private set; }
        public bool RestartAt(Vector2 point) => RectTransformUtility.RectangleContainsScreenPoint(restart.rectTransform,point);
        public Vector3 Chest(int slot) => chests[slot].Root.position;
        public Vector3 Slot(int slot) => tray[slot].transform.position;
        public void Dispose() { canvas.gameObject.SetActive(false); Object.Destroy(canvas.gameObject); art.Dispose(); }

        sealed class ChestView
        {
            public RectTransform Root, Lid;
            public Image Icon;
            public Text Count;
            public readonly RectTransform[] Stars=new RectTransform[7];
            public float TimeLeft;
            public bool Complete;
        }

        static RectTransform RectAt(Transform parent,string name,float x,float y,float w,float h)
        {
            var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.anchoredPosition=new Vector2(x,y);
            t.sizeDelta=new Vector2(w,h);
            return t;
        }

        static Image Draw(Transform parent,Sprite sprite,float x,float y,float w,float h,string color="FFFFFF")
        {
            var img=RectAt(parent,"Art",x,y,w,h).gameObject.AddComponent<Image>();
            img.sprite=sprite;
            img.raycastTarget=false;
            img.color=VoxelRoom.Tint(color);
            if(sprite && sprite.border!=Vector4.zero)
            {
                img.type=Image.Type.Sliced;
                img.pixelsPerUnitMultiplier=.19f;
            }
            return img;
        }

        Text Label(Transform parent,string caption,float x,float y,float w,float h,int size,string color=Paper)
        {
            var text=RectAt(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
            text.raycastTarget=false;
            text.font=font;
            text.fontSize=size;
            text.fontStyle=FontStyle.Bold;
            text.alignment=TextAnchor.MiddleCenter;
            text.color=VoxelRoom.Tint(color);
            text.text=caption;
            return text;
        }

        public CabinHud(Transform root,Level level,ItemCatalog catalog,Campaign campaign)
        {
            this.campaign=campaign;
            this.catalog=catalog;
            canvas=new GameObject("Cabin HUD",typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(root,false);
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            header=RectAt(canvas.transform,"Orders",0,0,1000,0);
            footer=RectAt(canvas.transform,"Inventory",0,0,1000,0);
            header.anchorMin=header.anchorMax=new Vector2(.5f,1);
            footer.anchorMin=footer.anchorMax=new Vector2(.5f,0);
            Draw(header,art.Frame,-125,-85,690,112);
            Label(header,campaign?.Title ?? "CEDAR CABIN",-290,-83,340,83,43);
            Draw(header,null,-104,-83,4,53,"628783");
            Draw(header,art.Star,-51,-81,52,52);
            score=Label(header,"",91,-83,214,86,45,"FFE18B");
            Draw(header,art.Button,355,-85,235,112);
            restart=Label(header,"RESTART",355,-83,235,112,38);
            Draw(header,null,0,-171,924,29,Ink);
            progress=Draw(header,null,-455,-171,910,15,"FFBE3C").rectTransform;
            progress.pivot=new Vector2(0,.5f);
            chests=new ChestView[level.active];
            for(int i=0;i<chests.Length;i++)
            {
                float w=948f/chests.Length;
                var v=chests[i]=new ChestView();
                var t=v.Root=RectAt(header,"Chest "+i,-474+w*(i+.5f),-345,280,232);
                t.localScale=Vector3.one*Mathf.Min(1,w/300);
                v.Lid=Draw(t,art.Lid,0,44,266,70).rectTransform;
                Draw(t,art.Chest,0,-47,266,112);
                v.Icon=Draw(t,null,0,67,132,132);
                v.Count=Label(t,"",0,-64,142,63,42);
                for(int j=0;j<v.Stars.Length;j++)
                {
                    v.Stars[j]=Draw(t,art.Star,0,0,32,32).rectTransform;
                    v.Stars[j].gameObject.SetActive(false);
                }
            }
            tray=new Image[level.capacity]; cells=new Image[tray.Length];
            Draw(footer,art.Frame,0,145,956,220);
            for(int i=0;i<tray.Length;i++)
            {
                float w=910f/tray.Length, x=-455+w*(i+.5f), side=Mathf.Min(w-9,173);
                cells[i]=Draw(footer,art.Slot,x,147,side,side);
                tray[i]=Draw(footer,null,x,150,side*.73f,side*.73f);
            }
            string[] labels={"UNDO","HINT","SHUFFLE","+1 SLOT"};
            for(int i=0;i<4;i++)
            {
                var button=Draw(footer,art.Button,(i-1.5f)*240,317,226,100);
                boosts[i]=Label(button.transform,labels[i],0,0,226,100,36);
            }
            message=Label(footer,"",0,412,970,78,35,Ink);
            result=RectAt(canvas.transform,"Result",0,0,760,370);
            Draw(result,art.Frame,0,0,760,370);
            Draw(result,art.Star,0,115,80,80);
            heading=Label(result,"",0,30,730,90,57);
            Draw(result,art.Button,0,-85,470,116);
            action=Label(result,"",0,-85,470,116,42);
            result.gameObject.SetActive(false);
            Fit();
        }

        public void Fit()
        {
            Rect safe=Screen.safeArea;
            float s=Mathf.Min(safe.width/1000f,safe.height/1840f);
            canvas.scaleFactor=s;
            float dx=(safe.center.x-Screen.width*.5f)/s;
            header.anchoredPosition=new Vector2(dx,(safe.yMax-Screen.height)/s);
            footer.anchoredPosition=new Vector2(dx,safe.yMin/s);
            result.anchoredPosition=(safe.center-new Vector2(Screen.width,Screen.height)/2)/s;
            PlayArea=Rect.MinMaxRect(safe.xMin,safe.yMin+452*s,safe.xMax,safe.yMax-462*s);
            Canvas.ForceUpdateCanvases();
        }

        public void Land(int slot,bool complete)
        {
            var v=chests[slot];
            v.Complete=complete;
            v.TimeLeft=.38f;
        }

        public void Animate(bool reset=false)
        {
            if(warning) message.transform.localScale=Vector3.one*(1+.045f*Mathf.Sin(Time.time*8));
            foreach(var v in chests)
            {
                if(!reset && v.TimeLeft<=0) continue;
                v.TimeLeft=reset ? 0 : Mathf.Max(0,v.TimeLeft-Time.deltaTime);
                float f=1-v.TimeLeft/.38f;
                float bounce=Mathf.Sin(f*Mathf.PI);
                v.Lid.anchoredPosition=new Vector2(0,44-bounce*(v.Complete?48:12));
                v.Icon.transform.localScale=Vector3.one*(v.Complete?1-.9f*bounce:1+.23f*bounce);
                for(int i=0;i<v.Stars.Length;i++)
                {
                    var star=v.Stars[i];
                    star.gameObject.SetActive(v.TimeLeft>0 && (v.Complete || i%2==0));
                    float angle=.31f+i*.42f;
                    star.anchoredPosition=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(54+f*132);
                    star.localScale=Vector3.one*bounce*(v.Complete?1.4f:.87f);
                }
            }
        }

        public void Refresh(Session state,Level level,bool blocked)
        {
            score.text=$"{state.Collected} / {level.items.Length}";
            progress.localScale=new Vector3((float)state.Collected/level.items.Length,1,1);
            for(int i=0;i<chests.Length;i++)
            {
                var c=state.Chests[i];
                var v=chests[i];
                v.Icon.sprite=c.Order==null ? art.Star : catalog.groups[c.Order.group].icon;
                v.Count.text=c.Order==null ? "OK" : $"{c.Arrived}/{c.Order.count}";
            }
            for(int i=0;i<tray.Length;i++)
            {
                int id=i<state.Tray.Count ? state.Tray[i] : -1;
                tray[i].enabled=id>=0;
                if(id>=0)
                {
                    tray[i].sprite=catalog.groups[level.items[id].group].icon;
                    tray[i].color=new Color(1,1,1,state.At(id)==Location.Tray ? 1:.35f);
                }
                cells[i].color=id<0 && state.Tray.Count==tray.Length-1 ? new Color(1,.48f,.45f) : Color.white;
            }
            bool won=state.Result==Outcome.Won;
            result.gameObject.SetActive(state.Result!=Outcome.Playing);
            heading.text=won ? (campaign?.Last==true?"Room tidy! All clear!":"Room tidy!") : "Tray full!";
            action.text=won && campaign!=null ? (campaign.Last?"PLAY FROM START":"NEXT LEVEL") : "TRY AGAIN";
            warning=state.Result==Outcome.Playing && state.Tray.Count>0 && state.Tray.Count==tray.Length-1;
            message.transform.localScale=Vector3.one;
            message.color=VoxelRoom.Tint(blocked || warning ? "9A3425" : Ink);
            message.text=state.Result!=Outcome.Playing ? "" : blocked ? "Take the top item first" :
                warning ? "Only one space left!" : campaign?.Index==0 ?
                (state.Collected>=3 ? "Now collect the logs" : state.Tray.Count>0 ? "Logs wait in the tray. Tap the apples!" : "Tap three apples to fill the chest") :
                campaign?.Index==1 ? "Take the bright items to uncover the dim ones" : "Tap items to fill the matching chests";
        }
    }
}
