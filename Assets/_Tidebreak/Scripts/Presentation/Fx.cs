using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Pooled sprite-only combat feedback, floating damage and short world-space tracers.</summary>
    public sealed class Fx : MonoBehaviour
    {
        sealed class Particle
        {
            public Transform transform; public SpriteRenderer renderer; public Vector2 velocity; public float life, duration, spin, grow;
        }
        sealed class Flyby
        {
            public Transform transform; public Vector2 start, end; public float time, duration;
        }
        readonly List<Particle> particles = new List<Particle>(192);
        readonly List<LineRenderer> lines = new List<LineRenderer>(48);
        readonly List<Flyby> flybys = new List<Flyby>(4);
        readonly List<float> lineLife = new List<float>(48);
        readonly List<TextMesh> numbers = new List<TextMesh>(80);
        readonly List<float> numberLife = new List<float>(80);
        ArtCache art; Material lineMaterial;
        Weather weather;
        float weatherTimer;
        public bool ReducedMotion { get; set; }
        public bool ScreenShake { get; set; } = true;
        public bool DamageNumbers { get; set; } = true;
        public float Shake { get; private set; }
        public void SetWeather(Weather value) { weather=value; weatherTimer=0; }
        void Awake()
        {
            art=GetComponent<ArtCache>(); if(!art)art=gameObject.AddComponent<ArtCache>();
            lineMaterial=new Material(Shader.Find("Sprites/Default"));
        }
        public void Handle(BattleEvent e)
        {
            switch(e.type)
            {
                case EventType.Fire: Trace(e.a,e.b,new Color(1,.79f,.4f),.045f,.08f); Emit(e.a,FxArt.Glow,Gold(),.25f,.08f,Vector2.zero); break;
                case EventType.FlagshipFire: Trace(e.a,e.b,new Color(.66f,.92f,1),.025f,.12f); break;
                case EventType.Impact:
                    if(e.value>.3f) Burst(e.a,e.value>1.1f?8:4,e.value>1.1f?1.1f:.5f);
                    break;
                case EventType.Hit:
                    if(DamageNumbers&&e.value>=6) Number(e.a,Mathf.RoundToInt(e.value),new Color(1,.9f,.65f));
                    break;
                case EventType.Kill:
                {
                    var enemy=e.obj as Enemy;
                    if(enemy!=null&&enemy.def.boss) Burst(e.a,20,2.1f);
                    else if(enemy!=null&&enemy.domain==Domain.Air)
                    {
                        Emit(e.a,FxArt.Smoke,new Color(.38f,.44f,.48f,.9f),.7f,1.3f,Vector2.down*.7f);
                        for(int i=0;i<8;i++)Emit(e.a+Random.insideUnitCircle*.2f,FxArt.Spark,new Color(1,.59f,.25f),.2f,.52f,new Vector2(Mathf.Sin(i*1.7f)*1.2f,-1.7f));
                    }
                    else if(enemy!=null&&enemy.domain==Domain.Submerged)
                    {
                        Emit(e.a,FxArt.Ring,new Color(.4f,.83f,.89f,.76f),1.1f,.72f,Vector2.zero);
                        for(int i=0;i<9;i++)Emit(e.a+Random.insideUnitCircle*.3f,FxArt.Bubble,Foam(),.28f,.9f,Vector2.up*Random.Range(.35f,1.4f));
                    }
                    else Burst(e.a,10,1);
                    if(enemy!=null&&enemy.domain==Domain.Surface)Emit(e.a,FxArt.Oil,new Color(1,1,1,.88f),1.35f,3.8f,Vector2.zero);
                    Emit(e.a,FxArt.Ring,new Color(1,.75f,.35f,.85f),.62f,.38f,Vector2.zero);
                    if(DamageNumbers&&e.value>0)Number(e.a,Mathf.RoundToInt(e.value),Gold());
                    Emit(e.a,FxArt.Coin,Gold(),.33f,.72f,Vector2.up*.7f);
                    break;
                }
                case EventType.Leak: Burst(e.a,15,1.5f); if(ScreenShake)Shake=Mathf.Max(Shake,ReducedMotion ? .08f : .42f); break;
                case EventType.Lightning: Trace(e.a,e.b,new Color(.68f,.92f,1),.1f,.18f); for(int i=0;i<5;i++)Emit(Vector2.Lerp(e.a,e.b,i/5f),FxArt.Spark,Foam(),.38f,.22f,Random.insideUnitCircle*1.6f); break;
                case EventType.Surge:
                    for(int i=0;i<4;i++)Emit(e.a,FxArt.Ring,new Color(.43f,.9f,.92f,.8f),.7f+i*.35f,.7f+i*.08f,Vector2.zero);
                    for(int i=0;i<14;i++)Emit(e.a+Random.insideUnitCircle*2,FxArt.Splash,Foam(),.34f,.5f,Random.insideUnitCircle*1.4f);
                    break;
                case EventType.Airstrike:
                    for(int i=0;i<2;i++)
                    {
                        var go=new GameObject("Allied airstrike jet"); var jet=go.AddComponent<SpriteRenderer>(); jet.sprite=art.Jet(); jet.sortingOrder=14; jet.color=i==0?new Color(.9f,.96f,1):new Color(1,.82f,.48f);
                        go.transform.localScale=Vector3.one*.8f;
                        var start=e.a+new Vector2(-10,-1.8f+i*3.6f); var end=e.a+new Vector2(10,-1.8f+i*3.6f);
                        go.transform.position=start; flybys.Add(new Flyby{transform=go.transform,start=start,end=end,duration=2.1f});
                    }
                    for(int i=0;i<7;i++){Vector2 p=e.a+new Vector2((i-3)*.43f,2.7f);Emit(p,FxArt.Bomb,new Color(1,.63f,.31f),.38f,.72f,new Vector2(.15f,-3.4f));}
                    break;
                case EventType.Heal: Emit(e.a,FxArt.Heal,new Color(.45f,1,.68f),.75f,.8f,Vector2.up*.3f); break;
                case EventType.SonarPulse: Emit(e.a,FxArt.Sweep,new Color(.4f,.9f,1,.8f),1.8f,1.2f,Vector2.zero); break;
                case EventType.BossSpawn: Emit(e.a,FxArt.Ring,new Color(1,.2f,.14f,.9f),2.2f,1.4f,Vector2.zero); if(ScreenShake)Shake=Mathf.Max(Shake,ReducedMotion ? .05f : .22f); break;
                case EventType.TowerDisabled: Emit(e.a,FxArt.Smoke,new Color(.32f,.38f,.42f,.88f),.8f,2f,Vector2.up*.08f); Emit(e.a,FxArt.Ring,new Color(1,.43f,.18f,.85f),.5f,.42f,Vector2.zero); break;
                case EventType.TitanSurface: Emit(e.a,FxArt.Splash,new Color(.54f,.94f,1,.9f),e.value>0?1.8f:1.1f,.75f,Vector2.zero); Emit(e.a,FxArt.Ring,new Color(.6f,.95f,1,.88f),2.3f,.9f,Vector2.zero); break;
                case EventType.Coins: Emit(e.a,FxArt.Coin,Gold(),.45f,.9f,Vector2.up*.5f); if(DamageNumbers&&e.value>0)Number(e.a,Mathf.RoundToInt(e.value),Gold()); break;
                case EventType.BossPhase: Emit(e.a,FxArt.Ring,new Color(1,.24f,.17f,.9f),1.7f,.8f,Vector2.zero); break;
            }
        }
        static Color Gold()=>new Color(1,.79f,.4f);
        static Color Foam()=>new Color(.7f,.96f,1);
        void Burst(Vector2 at,int count,float power)
        {
            Emit(at,FxArt.Glow,new Color(1,.48f,.2f,.8f),.9f*power,.22f,Vector2.zero);
            Emit(at,FxArt.Ring,new Color(1,.79f,.45f,.8f),.7f*power,.28f,Vector2.zero);
            Emit(at,FxArt.Smoke,new Color(.5f,.58f,.6f,.8f),.95f*power,1.1f,Vector2.up*.22f);
            for(int i=0;i<count;i++)
            {
                float a=2*Mathf.PI*i/count+Random.Range(-.2f,.2f); var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Emit(at,FxArt.Spark,i%3==0?new Color(1,.88f,.45f):new Color(1,.42f,.2f),Random.Range(.18f,.33f)*power,Random.Range(.22f,.46f),dir*Random.Range(1f,3.8f)*power);
                if(i%3==0)Emit(at,FxArt.Debris,new Color(.57f,.62f,.64f),Random.Range(.12f,.22f),Random.Range(.38f,.8f),dir*Random.Range(.6f,2.2f));
            }
            for(int i=0;i<5;i++)Emit(at+Random.insideUnitCircle*.45f,FxArt.Splash,new Color(.45f,.85f,.9f,.8f),Random.Range(.12f,.22f),.35f,Random.insideUnitCircle*2.2f);
            if(ScreenShake&&!ReducedMotion)Shake=Mathf.Max(Shake,.13f*power);
        }
        void Emit(Vector2 at,FxArt artKind,Color tint,float scale,float life,Vector2 velocity)
        {
            Particle p=null; foreach(var candidate in particles)if(candidate.life<=0){p=candidate;break;}
            if(p==null)
            {
                var sr=new GameObject("Pooled combat FX").AddComponent<SpriteRenderer>();
                sr.sortingOrder=18; p=new Particle{transform=sr.transform,renderer=sr}; particles.Add(p);
            }
            p.transform.position=at; p.transform.rotation=Quaternion.Euler(0,0,Random.Range(0,360));
            p.transform.localScale=Vector3.one*scale; p.renderer.sprite=art.Effect(artKind); p.renderer.color=tint; p.renderer.enabled=true;
            p.velocity=velocity; p.duration=p.life=Mathf.Max(.05f,life); p.spin=Random.Range(-240,240); p.grow=artKind==FxArt.Ring?1.7f:Random.Range(.3f,1.3f);
        }
        void Trace(Vector2 a,Vector2 b,Color color,float width,float life)
        {
            LineRenderer line=null; int index=-1;
            for(int i=0;i<lines.Count;i++)if(lineLife[i]<=0){line=lines[i];index=i;break;}
            if(!line)
            {
                line=new GameObject("Pooled weapon trace").AddComponent<LineRenderer>(); line.sharedMaterial=lineMaterial; line.positionCount=2; line.useWorldSpace=true; line.sortingOrder=17;
                lines.Add(line); lineLife.Add(0); index=lines.Count-1;
            }
            line.SetPosition(0,a);line.SetPosition(1,b);line.startWidth=line.endWidth=width;line.startColor=line.endColor=color;line.enabled=true;lineLife[index]=life;
        }
        void Number(Vector2 at,int value,Color color)
        {
            int index=-1;for(int i=0;i<numbers.Count;i++)if(numberLife[i]<=0){index=i;break;}
            TextMesh mesh;
            if(index<0)
            {
                var go=new GameObject("Pooled damage number"); mesh=go.AddComponent<TextMesh>(); mesh.font=Resources.GetBuiltinResource<Font>("Arial.ttf"); mesh.characterSize=.12f;mesh.fontSize=48;mesh.anchor=TextAnchor.MiddleCenter;mesh.alignment=TextAlignment.Center;
                go.GetComponent<MeshRenderer>().sortingOrder=25;numbers.Add(mesh);numberLife.Add(0);index=numbers.Count-1;
            }
            else mesh=numbers[index];
            mesh.text=value.ToString();mesh.color=color;mesh.transform.position=at+Vector2.up*.35f;numberLife[index]=.72f;
        }
        void Update()
        {
            float dt=Time.deltaTime; Shake=Mathf.MoveTowards(Shake,0,dt*2.6f);
            weatherTimer-=dt;
            if(weatherTimer<=0)
            {
                weatherTimer=weather==Weather.Storm ? .025f : weather==Weather.Rain ? .055f : weather==Weather.Snow ? .16f : weather==Weather.Ash ? .12f : weather==Weather.Fog ? .65f : 2f;
                if(weather==Weather.Rain||weather==Weather.Storm)
                { var p=new Vector2(Random.Range(-15f,15f),Random.Range(-8f,9f)); Emit(p,FxArt.Rain,new Color(.55f,.83f,.9f,.4f),Random.Range(.22f,.38f),Random.Range(.32f,.58f),new Vector2(-.9f,-5.6f)); }
                else if(weather==Weather.Snow)
                { var p=new Vector2(Random.Range(-15f,15f),Random.Range(-8f,9f)); Emit(p,FxArt.Snow,new Color(.86f,.97f,1,.8f),Random.Range(.12f,.28f),2.2f,new Vector2(Random.Range(-.25f,.25f),-.42f)); }
                else if(weather==Weather.Ash)
                { var p=new Vector2(Random.Range(-15f,15f),Random.Range(-8f,9f)); Emit(p,FxArt.Ember,new Color(1,.5f,.24f,.8f),Random.Range(.1f,.2f),1.8f,new Vector2(Random.Range(-.4f,.4f),Random.Range(.2f,.8f))); }
                else if(weather==Weather.Fog)
                { var p=new Vector2(Random.Range(-15f,15f),Random.Range(-8f,9f)); Emit(p,FxArt.Cloud,new Color(.72f,.84f,.88f,.12f),Random.Range(1.8f,3.4f),5.5f,new Vector2(.12f,0)); }
            }
            foreach(var p in particles)
            {
                if(p.life<=0)continue;p.life-=dt;float t=1-Mathf.Clamp01(p.life/p.duration);
                p.transform.position+=(Vector3)(p.velocity*dt);p.transform.Rotate(0,0,p.spin*dt);
                p.transform.localScale=Vector3.one*Mathf.Max(.015f,p.transform.localScale.x+p.grow*dt);
                var col=p.renderer.color;col.a=Mathf.SmoothStep(1,0,t);p.renderer.color=col;
                if(p.life<=0)p.renderer.enabled=false;
            }
            for(int i=flybys.Count-1;i>=0;i--)
            {
                var flyby=flybys[i];
                if(!flyby.transform){flybys.RemoveAt(i);continue;}
                flyby.time+=dt; float t=Mathf.Clamp01(flyby.time/flyby.duration);
                flyby.transform.position=Vector2.Lerp(flyby.start,flyby.end,t)+Vector2.up*(Mathf.Sin(t*Mathf.PI)*.55f);
                if(t>=1){Destroy(flyby.transform.gameObject);flybys.RemoveAt(i);}
            }
            for(int i=0;i<lines.Count;i++)if(lineLife[i]>0){lineLife[i]-=dt;if(lineLife[i]<=0)lines[i].enabled=false;else{var c=lines[i].startColor;c.a=Mathf.Clamp01(lineLife[i]*12);lines[i].startColor=lines[i].endColor=c;}}
            for(int i=0;i<numbers.Count;i++)if(numberLife[i]>0){numberLife[i]-=dt;numbers[i].transform.position+=Vector3.up*dt*.55f;var c=numbers[i].color;c.a=Mathf.Clamp01(numberLife[i]*2);numbers[i].color=c;}
        }
        void OnDestroy(){if(lineMaterial)Destroy(lineMaterial);}
    }
}

