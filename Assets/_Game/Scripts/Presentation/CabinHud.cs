using UnityEngine;
using UnityEngine.UI;

namespace BlockyTidy
{
    // Text, buttons and panels live on the canvas. CabinProps draws the chests and crates behind them.
    internal sealed class CabinHud
    {
        readonly CabinArt art=new CabinArt();
        readonly CabinProps props;
        readonly Camera camera;
        readonly Canvas canvas;
        readonly RectTransform header, footer, progress, restart, note, result, action;
        readonly Font font=Resources.Load<Font>("CedarPixel");
        readonly Text score, message, heading, next;
        readonly Image star;
        readonly Campaign campaign;
        readonly Booster[] boosts=new Booster[4];
        readonly ChestView[] chests;
        readonly int slots;
        bool warning;
        const string Ink="2F3B46", Paper="FFF6D8", Drop="2B1B26";
        const float Swing=.12f, Rest=.05f, Pop=.3f, Thud=.24f, Burst=.38f; // Seconds.

        public Rect PlayArea { get; private set; }

        sealed class Booster { public RectTransform Area; public Image Plate, Icon; public Text Label; }

        sealed class ChestView
        {
            public Text Count;
            public string Caption="";
            public int Group=-1;
            public readonly RectTransform[] Sparks=new RectTransform[7];
            public float Lid, Hold, Pop, Thud, Burst;
            public bool Closing, Big;
        }

        static bool Inside(RectTransform area,Vector2 point)=>RectTransformUtility.RectangleContainsScreenPoint(area,point);
        public bool RestartAt(Vector2 point)=>Inside(restart,point);
        public bool ActionAt(Vector2 point)=>result.gameObject.activeSelf && Inside(action,point);
        public int BoosterAt(Vector2 point)=>System.Array.FindIndex(boosts,b=>Inside(b.Area,point));
        public CabinProps.Seat Chest(int slot)=>props.Chest(slot);
        public CabinProps.Seat Crate(float index)=>props.Crate(index);

        public void Dispose()
        {
            canvas.gameObject.SetActive(false);
            Object.Destroy(canvas.gameObject);
            props.Dispose();
            art.Dispose();
        }

        static RectTransform RectAt(Transform parent,string name,float x,float y,float w,float h)
        {
            var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.anchoredPosition=new Vector2(x,y);
            t.sizeDelta=new Vector2(w,h);
            return t;
        }

        static Image Draw(Transform parent,Sprite sprite,float x,float y,float w,float h)
        {
            var img=RectAt(parent,"Art",x,y,w,h).gameObject.AddComponent<Image>();
            img.sprite=sprite;
            img.raycastTarget=false;
            if(sprite && sprite.border!=Vector4.zero)
            {
                img.type=Image.Type.Sliced;
                img.pixelsPerUnitMultiplier=CabinArt.SliceScale;
            }
            return img;
        }

        // Icons keep the shared pixel size instead of stretching to fit.
        static Image Icon(Transform parent,Sprite sprite,float x,float y)
        {
            var size=sprite.rect.size/CabinArt.SliceScale;
            return Draw(parent,sprite,x,y,size.x,size.y);
        }

        Text Label(Transform parent,string caption,float x,float y,float w,float h,int size,string color=Paper,bool shadow=true)
        {
            var text=RectAt(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
            text.raycastTarget=false;
            text.font=font;
            text.fontSize=size;
            text.alignment=TextAnchor.MiddleCenter;
            text.color=VoxelRoom.Tint(color);
            text.text=caption;
            if(!shadow) return text;
            var drop=text.gameObject.AddComponent<Shadow>();
            drop.effectColor=VoxelRoom.Tint(Drop);
            drop.effectDistance=new Vector2(size,-size)/10; // One font pixel.
            return text;
        }

        public CabinHud(Transform root,Camera camera,Level level,ItemCatalog catalog,Campaign campaign)
        {
            this.campaign=campaign;
            this.camera=camera;
            slots=level.capacity;
            props=new CabinProps(camera.transform,level,catalog);
            canvas=new GameObject("Cabin HUD",typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(root,false);
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            header=RectAt(canvas.transform,"Orders",0,0,1000,0);
            footer=RectAt(canvas.transform,"Inventory",0,0,1000,0);
            header.anchorMin=header.anchorMax=new Vector2(.5f,1);
            footer.anchorMin=footer.anchorMax=new Vector2(.5f,0);

            Draw(header,art.Sign,-129,-82,690,106);
            Label(header,campaign?.Title ?? "CEDAR CABIN",-286,-82,360,86,44);
            Icon(header,art.Star,-60,-80);
            score=Label(header,"",92,-82,230,86,44,"FFD766");
            restart=Draw(header,art.Button,356,-82,236,106).rectTransform;
            Icon(restart,art.Restart,-73,4);
            Label(restart,"RESTART",34,2,160,106,32);
            Draw(header,art.Track,0,-168,948,34);
            progress=Draw(header,art.Fill,-469,-168,0,24).rectTransform;
            progress.pivot=new Vector2(0,.5f);

            chests=new ChestView[level.active];
            for(int i=0;i<chests.Length;i++)
            {
                var v=chests[i]=new ChestView();
                float x=(i-(chests.Length-1)/2f)*CabinProps.ChestSpacing(chests.Length);
                var t=RectAt(header,"Chest "+i,x,CabinProps.ChestLine,280,232);
                t.localScale=Vector3.one*CabinProps.ChestScale(chests.Length);
                v.Count=Label(t,"",0,6,142,63,46);
                for(int j=0;j<v.Sparks.Length;j++)
                {
                    v.Sparks[j]=Icon(t,art.Spark,0,0).rectTransform;
                    v.Sparks[j].gameObject.SetActive(false);
                }
            }

            string[] labels={"UNDO","HINT","SHUFFLE","+1 SLOT"};
            Sprite[] icons={art.Undo,art.Hint,art.Shuffle,art.Slot};
            for(int i=0;i<4;i++)
            {
                var plate=Draw(footer,art.Button,(i-1.5f)*240,304,224,132);
                boosts[i]=new Booster {Plate=plate,Area=plate.rectTransform,
                    Icon=Icon(plate.transform,icons[i],0,24),Label=Label(plate.transform,labels[i],0,-37,224,50,34)};
            }
            note=Draw(footer,art.Paper,0,412,970,62).rectTransform;
            note.GetComponent<Image>().color=new Color(1,1,1,.8f);
            message=Label(note,"",0,1,970,78,37,Ink,false);

            result=RectAt(canvas.transform,"Result",0,0,760,400);
            Draw(result,null,0,0,6000,6000).color=new Color(.11f,.07f,.12f,.45f);
            Draw(result,art.Sign,0,0,760,400);
            star=Icon(result,art.Star,0,125);
            star.transform.localScale=Vector3.one*1.6f;
            heading=Label(result,"",0,30,730,90,60);
            action=Draw(result,art.Button,0,-98,500,120).rectTransform;
            next=Label(action,"",0,2,500,116,44);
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

        // Call after every camera change: the chests and crates hang from the camera.
        public void Follow()=>props.Place(camera,canvas.scaleFactor);

        public void Boosters(bool idle,bool undo,bool shuffle,bool extra)
        {
            for(int i=0;i<boosts.Length;i++)
            {
                bool enabled=i==0?undo:idle && (i==1 || (i==2?shuffle:extra));
                var b=boosts[i];
                b.Plate.sprite=enabled ? art.Button : art.Disabled;
                b.Icon.canvasRenderer.SetAlpha(enabled ? 1:.5f);
                b.Label.canvasRenderer.SetAlpha(enabled ? 1:.6f);
            }
        }

        // The paper strip keeps the message readable when the room is zoomed in behind it.
        public void Notify(string text)
        {
            message.text=text;
            note.sizeDelta=new Vector2(message.preferredWidth+56,62);
            note.gameObject.SetActive(text.Length>0);
        }

        public void Land(int slot,bool complete)
        {
            var v=chests[slot];
            v.Pop=Pop;
            // A full chest sparkles when its lid falls instead.
            if(complete) v.Closing=true;
            else { v.Burst=Burst; v.Big=false; }
        }

        void Show(int slot)
        {
            var v=chests[slot];
            v.Count.text=v.Caption;
            v.Count.fontSize=v.Caption.Length>3 ? 34:46;
            props.Show(slot,v.Group);
        }

        public void Animate(bool reset=false)
        {
            if(warning) note.localScale=Vector3.one*(1+.045f*Mathf.Sin(Time.time*8));
            props.Drift();
            float dt=Time.deltaTime;
            for(int i=0;i<chests.Length;i++)
            {
                var v=chests[i];
                if(reset)
                {
                    v.Hold=v.Pop=v.Thud=v.Burst=0;
                    v.Closing=false;
                    v.Lid=v.Group<0 ? 0:1;
                    Show(i);
                }
                bool open=!v.Closing && v.Hold<=0 && v.Group>=0;
                v.Lid=Mathf.MoveTowards(v.Lid,open ? 1:0,dt/Swing);
                if(v.Closing && v.Lid==0)
                {
                    // Swap to the next order while the lid hides it.
                    v.Closing=false;
                    v.Hold=Rest;
                    v.Thud=Thud;
                    v.Burst=Burst;
                    v.Big=true;
                    Show(i);
                }
                else v.Hold-=dt;
                v.Pop=Mathf.Max(0,v.Pop-dt);
                v.Thud=Mathf.Max(0,v.Thud-dt);
                v.Burst=Mathf.Max(0,v.Burst-dt);
                float pop=Mathf.Sin(Mathf.PI*v.Pop/Pop), thud=Mathf.Sin(Mathf.PI*v.Thud/Thud);
                props.Pose(i,Mathf.SmoothStep(0,1,v.Lid),1+.2f*pop,.05f*pop+.13f*thud);
                float f=1-v.Burst/Burst, bounce=Mathf.Sin(f*Mathf.PI);
                for(int j=0;j<v.Sparks.Length;j++)
                {
                    var spark=v.Sparks[j];
                    spark.gameObject.SetActive(v.Burst>0 && (v.Big || j%2==0));
                    float angle=.31f+j*.42f;
                    spark.anchoredPosition=new Vector2(0,v.Big ? 60:105)+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(54+f*132);
                    spark.localScale=Vector3.one*bounce*(v.Big?1.4f:.87f);
                }
            }
        }

        public void Refresh(Session state,Level level,bool blocked)
        {
            score.text=$"{state.Collected} / {level.items.Length}";
            progress.sizeDelta=new Vector2(938f*state.Collected/level.items.Length,24);
            for(int i=0;i<chests.Length;i++)
            {
                var c=state.Chests[i];
                var v=chests[i];
                v.Group=c.Order==null ? -1 : c.Order.group;
                v.Caption=c.Order==null ? "OK" : $"{c.Arrived}/{c.Order.count}";
                if(!v.Closing) Show(i);
            }
            bool last=state.Tray.Count==slots-1;
            for(int i=0;i<slots;i++) props.Warn(i,last && i==slots-1);
            bool won=state.Result==Outcome.Won;
            result.gameObject.SetActive(state.Result!=Outcome.Playing);
            heading.text=won ? (campaign?.Last==true?"Room tidy! All clear!":"Room tidy!") : "Tray full!";
            next.text=won && campaign!=null ? (campaign.Last?"PLAY FROM START":"NEXT LEVEL") : "TRY AGAIN";
            warning=state.Result==Outcome.Playing && state.Tray.Count>0 && last;
            star.color=won ? Color.white : new Color(.45f,.42f,.5f);
            note.localScale=Vector3.one;
            message.color=VoxelRoom.Tint(blocked || warning ? "9A3425" : Ink);
            Notify(state.Result!=Outcome.Playing ? "" : blocked ? "Take the top item first" :
                warning ? "Only one space left!" : campaign?.Index==0 ?
                (state.Collected>=3 ? "Now collect the logs" : state.Tray.Count>0 ? "Logs wait in the tray. Tap the apples!" : "Tap three apples to fill the chest") :
                campaign?.Index==1 ? "Take the bright items to uncover the dim ones" : "Tap items to fill the matching chests");
        }
    }
}
