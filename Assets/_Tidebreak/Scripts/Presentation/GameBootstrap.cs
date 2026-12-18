using System.Collections.Generic;
using UnityEngine;
namespace Tidebreak
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        public MissionDefinition mission;
        public Material spriteMaterial;
        GameSession session;
        SaveService saves;
        SaveData save;
        Camera view;
        Sprite ship, cannon, repeater, island, platform, white;
        readonly List<SpriteRenderer> enemyViews = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> towerViews = new List<SpriteRenderer>();
        readonly List<LineRenderer> traces = new List<LineRenderer>();
        Material lineMaterial;
        Transform world;
        GUIStyle title, text, button;
        int page, selected = -1, speed = 1;
        bool paused, recorded;
        string notice = "Tap a gold construction platform to build. Protect the eastern harbor.";
        float pressTime;
        Vector2 press;
        static readonly Color Cyan = new Color(.28f,.84f,.95f), Gold = new Color(1,.78f,.34f);
        void Awake()
        {
            Application.targetFrameRate = 60;
            saves = new SaveService(Application.persistentDataPath); save = saves.Load();
            view = Camera.main;
            if (!view) { view = new GameObject("Ocean camera").AddComponent<Camera>(); view.tag = "MainCamera"; }
            view.orthographic = true; view.orthographicSize = 7; view.transform.position = new Vector3(0,0,-10);
            view.backgroundColor = new Color(.035f,.157f,.239f);
            lineMaterial = spriteMaterial ? new Material(spriteMaterial) : new Material(Shader.Find("Sprites/Default"));
            white = Art.Sprite(0); ship = Art.Sprite(1); cannon = Art.Sprite(2); repeater = Art.Sprite(3); island = Art.Sprite(4); platform = Art.Sprite(5);
        }
        void Begin()
        {
            if (world) Destroy(world.gameObject);
            world = new GameObject("First Contact battlefield").transform;
            enemyViews.Clear(); towerViews.Clear(); traces.Clear();
            session = new GameSession(mission); session.Fired += Shot; selected = -1; paused = false; speed = 1; recorded = false; page = 2;
            view.orthographicSize = Mathf.Max(7, 12.3f / view.aspect);
            for (int i = 0; i < 32; i++)
            {
                float x = -12 + (i * 7 % 25), y = -5.3f + (i * 11 % 23) * .47f;
                var ripple = Draw(white, new Vector2(x,y), new Vector2(.6f,.018f), new Color(.13f,.5f,.58f,.3f), -5);
                ripple.name = "Current glint";
            }
            Draw(island, new Vector2(-5,2.3f), new Vector2(4.4f,2.7f), Color.white, -3);
            Draw(island, new Vector2(1,-2.4f), new Vector2(5.6f,3.1f), Color.white, -3);
            Draw(island, new Vector2(6.8f,2.8f), new Vector2(3,2.6f), Color.white, -3);
            for (int i = 0; i < mission.route.Length - 1; i++) Line(mission.route[i],mission.route[i+1],new Color(.25f,.75f,.8f,.2f),.035f,-2);
            foreach (var p in mission.sites) Draw(platform,p,new Vector2(1,.65f),Gold,0);
            for (int i = 0; i < 4; i++) Draw(white,new Vector2(8+i*.45f,-.5f),new Vector2(.3f,1.7f),new Color(.45f,.65f,.66f),-1);
            Draw(ship,new Vector2(9.2f,.3f),new Vector2(.65f,1.4f),Cyan,0);
            notice = "FIRST CONTACT  /  Build coastal defenses, then launch wave 1.";
        }
        SpriteRenderer Draw(Sprite sprite, Vector2 pos, Vector2 scale, Color color, int order)
        {
            var go = new GameObject(sprite.name); go.transform.SetParent(world); go.transform.position = pos; go.transform.localScale = scale;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sharedMaterial = lineMaterial; renderer.color = color; renderer.sortingOrder = order; return renderer;
        }
        LineRenderer Line(Vector2 a, Vector2 b, Color color, float width, int order)
        {
            var go = new GameObject("Signal"); go.transform.SetParent(world); var l = go.AddComponent<LineRenderer>(); l.sharedMaterial = lineMaterial;
            l.positionCount = 2; l.SetPosition(0,a); l.SetPosition(1,b); l.startWidth = l.endWidth = width; l.startColor = l.endColor = color; l.sortingOrder = order; return l;
        }
        void Shot(Shot shot)
        {
            LineRenderer l = null; foreach (var candidate in traces) if (!candidate.gameObject.activeSelf) { l = candidate; break; }
            if (!l) { l = Line(shot.from,shot.to,Gold,.055f,8); traces.Add(l); }
            l.SetPosition(0,shot.from); l.SetPosition(1,shot.to); l.gameObject.SetActive(true);
        }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { if (page == 2) paused = !paused; else page = 0; }
            if (page != 2 || session == null) return;
            foreach (var l in traces) l.gameObject.SetActive(false);
            if (!paused) session.Tick(Mathf.Min(Time.deltaTime,.05f) * speed);
            if (session.Over && !recorded)
            {
                recorded = true; save.kills += session.Kills;
                if (session.Won) save.firstContactStars = Mathf.Max(save.firstContactStars,Wallet.Stars(session.Integrity,mission.integrity));
                Persist();
            }
            SyncViews();
            if (paused || session.Over) return;
            if (Input.GetMouseButtonDown(0)) { press = Input.mousePosition; pressTime = Time.unscaledTime; }
            if (Input.GetMouseButtonUp(0) && Vector2.Distance(press,Input.mousePosition) < 18 && Time.unscaledTime - pressTime < .6f)
            {
                Vector2 ui = UiPoint(Input.mousePosition);
                if (ui.y < 100 || ui.y > 590 || (selected >= 0 && ui.x > 950)) return;
                var p = (Vector2)view.ScreenToWorldPoint(Input.mousePosition); selected = -1;
                for (int i = 0; i < mission.sites.Length; i++) if (Vector2.Distance(p,mission.sites[i]) < .75f) { selected = i; break; }
                if (selected < 0) notice = "Build on gold platforms along the channel.";
            }
        }
        void SyncViews()
        {
            while (enemyViews.Count < session.enemies.Count) enemyViews.Add(Draw(ship,Vector2.zero,new Vector2(.48f,.85f),new Color(1,.45f,.36f),4));
            for (int i = 0; i < enemyViews.Count; i++)
            {
                var r = enemyViews[i]; r.gameObject.SetActive(i < session.enemies.Count); if (i >= session.enemies.Count) continue;
                var e = session.enemies[i]; r.transform.position = e.position;
                Vector2 heading = mission.route[Mathf.Min(e.waypoint,mission.route.Length-1)] - e.position;
                r.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(heading.y,heading.x)*Mathf.Rad2Deg-90);
                r.color = Color.Lerp(new Color(.4f,.14f,.12f),new Color(1,.45f,.36f),e.hp/e.spec.health);
            }
            while (towerViews.Count < session.defenses.Length) towerViews.Add(Draw(cannon,Vector2.zero,Vector2.one,Cyan,3));
            for (int i = 0; i < towerViews.Count; i++)
            {
                var d = session.defenses[i]; towerViews[i].gameObject.SetActive(d != null); if (d == null) continue;
                towerViews[i].sprite = d.spec == mission.defenses[0] ? cannon : repeater;
                towerViews[i].transform.position = d.position; towerViews[i].transform.localScale = Vector3.one * (.8f + .12f*d.level);
            }
        }
        Vector2 UiPoint(Vector2 p)
        {
            Rect safe=Screen.safeArea; float scale=Mathf.Min(safe.width/1280,safe.height/720);
            return new Vector2((p.x-safe.x-(safe.width-1280*scale)/2)/scale,
                (Screen.height-p.y-(Screen.height-safe.yMax)-(safe.height-720*scale)/2)/scale);
        }
        void Styles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 38, fontStyle = FontStyle.Bold }; title.normal.textColor = Color.white;
            text = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true }; text.normal.textColor = new Color(.94f,.96f,.98f);
            button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true, padding = new RectOffset(8,8,8,8) };
        }
        void Label(float x,float y,float w,float h,string value,bool large=false) => GUI.Label(new Rect(x,y,w,h),value,large?title:text);
        bool Button(float x,float y,float w,string value,bool enabled=true)
        {
            GUI.enabled = enabled; bool hit = GUI.Button(new Rect(x,y,w,52),value,button); GUI.enabled = true; return hit;
        }
        void Panel(Rect rect) { var old=GUI.color; GUI.color=new Color(.06f,.11f,.17f,.96f); GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=old; }
        void OnGUI()
        {
            Styles();
            Rect safe = Screen.safeArea; float scale = Mathf.Min(safe.width/1280,safe.height/720);
            Vector2 offset = new Vector2(safe.x+(safe.width-1280*scale)/2, Screen.height-safe.yMax+(safe.height-720*scale)/2);
            GUI.matrix = Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
            if (page != 2)
            {
                Label(100,100,1000,70,"TIDEBREAK",true); Label(105,169,900,50,"SEA & SKY   /   Command the ocean. Control the skies.");
                if (page == 0)
                {
                    if (Button(105,280,380,"Campaign")) page=1;
                    if (Button(105,348,380,"Settings")) page=3;
                    Label(105,455,900,110,"CORAL ARCHIPELAGO\nAn autonomous fleet is approaching Port Azure. Hold the channel.");
                }
                else if (page == 1)
                {
                    Label(105,240,900,55,"CORAL ARCHIPELAGO  /  First Contact");
                    Label(105,294,900,70,"6 waves • Surface defense • Best: " + save.firstContactStars + " / 3 stars");
                    if (Button(105,390,380,"Deploy to Port Azure")) Begin();
                    if (Button(105,460,380,"Back")) page=0;
                }
                else
                {
                    Label(105,255,650,40,"Audio volume"); save.volume=GUI.HorizontalSlider(new Rect(105,310,380,32),save.volume,0,1); AudioListener.volume=save.volume;
                    save.reducedMotion=GUI.Toggle(new Rect(105,370,500,48),save.reducedMotion,"Reduced motion",button);
                    if (Button(105,450,380,"Save & return")) { Persist(); page=0; }
                }
                return;
            }
            Panel(new Rect(0,0,1280,92));
            Label(22,14,290,60,"PORT AZURE",true);
            Label(345,20,560,55,"Credits " + session.wallet.Balance + "   |   Integrity " + session.Integrity + "/20   |   Wave " + session.Wave + "/6");
            if (Button(948,18,130,speed+"x")) speed=speed==1?2:1;
            if (Button(1095,18,160,paused?"Resume":"Pause")) paused=!paused;
            Panel(new Rect(0,604,1280,116)); Label(24,617,860,80,notice);
            string next=session.Wave < mission.waves.Length ? mission.enemies[mission.waves[session.Wave].enemy].name : "Final wave";
            if (Button(950,625,300,session.Active?"Wave in progress":"Launch: "+next,!session.Active && !session.Over && !paused)) session.StartWave();
            if (selected >= 0 && !session.Over && !paused)
            {
                Panel(new Rect(950,106,330,480)); var d=session.defenses[selected];
                Label(970,120,290,55,d==null?"CONSTRUCTION":d.spec.name);
                if (d==null)
                {
                    for(int i=0;i<mission.defenses.Length;i++)
                    {
                        var s=mission.defenses[i]; Label(970,185+i*145,285,75,s.description);
                        if(Button(970,265+i*145,285,s.name+"  /  "+s.cost,session.wallet.Balance>=s.cost)) { session.Build(selected,i); notice="Defense constructed. Upgrade it to extend range and damage."; }
                    }
                }
                else
                {
                    Label(970,182,285,110,"Level "+d.level+" / 3\nDamage "+(d.spec.damage*(1+.65f*(d.level-1))).ToString("0")+"  Range "+d.Range.ToString("0.0"));
                    if(Button(970,300,285,"Upgrade / "+d.UpgradeCost,d.level<3&&session.wallet.Balance>=d.UpgradeCost)) session.Upgrade(selected);
                    if(Button(970,365,285,"Priority: "+d.priority)) d.priority=(Priority)(((int)d.priority+1)%4);
                    if(Button(970,430,285,"Sell / "+Wallet.Refund(d.invested))) session.Sell(selected);
                }
                if(Button(970,520,285,"Close")) selected=-1;
            }
            if(paused || session.Over)
            {
                Panel(new Rect(300,170,680,370));
                Label(335,195,620,60,session.Over?(session.Won?"HARBOR SECURED":"HARBOR LOST"):"PAUSED",true);
                Label(335,275,620,85,session.Over?"Defeated "+session.Kills+"  /  Stars "+Wallet.Stars(session.Integrity,mission.integrity):"Tap platforms to build. Enemies that reach the harbor reduce integrity.");
                if(Button(335,380,270,session.Over?"Replay":"Resume")) { if(session.Over) Begin(); else paused=false; }
                if(Button(625,380,270,"Campaign")) { page=1; world.gameObject.SetActive(false); }
            }
        }
        void Persist() { try { saves.Write(save); } catch(System.Exception e) { Debug.LogError("Unable to save: "+e.Message); notice="Progress could not be saved. Check device storage."; } }
        void OnApplicationPause(bool value) { if(value) { paused=true; Persist(); } }
        void OnDestroy() { if(lineMaterial) Destroy(lineMaterial); }
    }
}
