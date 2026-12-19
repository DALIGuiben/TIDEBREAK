using UnityEngine;

namespace Tidebreak
{
    public enum FxArt { Glow, Ring, Smoke, Spark, Debris, Splash, Bubble, Shell, Mortar, Missile, Torpedo, Bomb, Tracer, Coin, Chevron, Sweep, Heal, Rain, Snow, Ember, Cloud, Lightning, Oil, Wake }
    public enum DecorationArt { Palm, Pine, CharredTree, Rock, House, Lighthouse, Pier, Warehouse, FuelTank, Floe, Lava }
    public enum UiGlyph { Coin, Heart, Shield, Wave, Star, EmptyStar, Lock, Pause, Play, Fast, Gear, Home, Restart, Sell, Upgrade, Target, Close, Check, Skull, Anchor, Medal, Music, Sound, Vibrate, Airstrike, Surge, Overdrive }

    /// <summary>Original, local SDF illustrations for effects, scenery and interface symbols.</summary>
    public static class ArtMisc
    {
        static readonly Color Ink = S.Hex("#182631"), Gold = S.Hex("#f2c14e"), Foam = S.Hex("#c2f4ef");
        static readonly Color Ember = S.Hex("#ff7c36"), Red = S.Hex("#d23a2c"), Cyan = S.Hex("#67dced");

        public static Canvas Effect(FxArt kind, int size = 64)
        {
            var c = new Canvas(size);
            switch (kind)
            {
                case FxArt.Glow: c.Glow(0,0,.9f,S.A(Foam,.9f)); break;
                case FxArt.Wake:
                    c.Stroke((x,y)=>S.Segment(x,y,.45f,0,-.8f,.45f,.035f),S.A(Foam,.7f),.07f);
                    c.Stroke((x,y)=>S.Segment(x,y,.45f,0,-.8f,-.45f,.035f),S.A(Foam,.7f),.07f);
                    c.Glow(-.55f,0,.2f,S.A(Foam,.34f)); break;
                case FxArt.Ring: c.Stroke((x,y)=>S.Ring(x,y,0,0,.69f,.1f),S.A(Cyan,.9f),.12f); break;
                case FxArt.Smoke:
                    for(int i=0;i<7;i++){float x=S.Hash(i,3,7)*1.2f-.6f,y=S.Hash(i,5,9)*1.1f-.45f,r=.18f+S.Hash(i,7,11)*.22f;c.Glow(x,y,r,new Color(.32f,.39f,.42f,.65f),1.4f);}
                    break;
                case FxArt.Spark:
                case FxArt.Tracer:
                case FxArt.Lightning:
                    c.Stroke((x,y)=>S.Segment(x,y,-.85f,-.52f,.82f,.52f,kind==FxArt.Tracer?.07f:.045f),kind==FxArt.Lightning?Foam:Gold,.08f);
                    if(kind==FxArt.Lightning)c.Stroke((x,y)=>S.Segment(x,y,.05f,.04f,.37f,-.55f,.035f),Foam,.06f);
                    c.Glow(.68f,.42f,.18f,S.A(kind==FxArt.Lightning?Cyan:Gold,.9f));
                    break;
                case FxArt.Debris:
                    var shard=new[]{new Vector2(-.72f,-.6f),new Vector2(.56f,-.3f),new Vector2(.8f,.05f),new Vector2(-.18f,.69f)};
                    c.Solid((x,y)=>S.Polygon(x,y,shard),S.Hex("#788792"),Ink,c.Pixel*2,null,.07f); break;
                case FxArt.Splash:
                    c.Glow(0,-.18f,.85f,S.A(Cyan,.65f));
                    for(int i=0;i<9;i++){float a=i*2.399f,r=.35f+(i%3)*.12f,x=Mathf.Cos(a)*r,y=Mathf.Sin(a)*r;c.Fill((px,py)=>S.Ellipse(px,py,x,y,.075f,.16f),Foam);}
                    break;
                case FxArt.Bubble:
                    for(int i=0;i<5;i++){float x=(i-2)*.25f,y=(i%2)*.23f-.06f,r=.09f+(i%3)*.025f;c.Stroke((px,py)=>S.Circle(px,py,x,y,r),S.A(Foam,.9f),.025f);c.Fill((px,py)=>S.Circle(px,py,x-r*.3f,y+r*.3f,r*.18f),Color.white);}
                    break;
                case FxArt.Shell: Projectile(c,Gold,false); break;
                case FxArt.Mortar: Projectile(c,S.Hex("#ffb354"),true); break;
                case FxArt.Missile:
                    c.Glow(-.65f,0,.38f,S.A(Ember,.8f)); c.Solid((x,y)=>S.RotBox(x,y,.05f,0,.61f,.16f,0,.12f),S.Hex("#d9e1e8"),Ink,c.Pixel*2,null,.04f);
                    c.Fill((x,y)=>S.Polygon(x,y,new[]{new Vector2(.68f,0),new Vector2(.4f,.2f),new Vector2(.4f,-.2f)}),Red); break;
                case FxArt.Torpedo:
                    c.Glow(-.7f,0,.24f,Cyan); c.Solid((x,y)=>S.RotBox(x,y,0,0,.68f,.12f,0,.11f),S.Hex("#4b8790"),Ink,c.Pixel*2,null,.035f);
                    c.Stroke((x,y)=>S.Segment(x,y,-.9f,-.22f,-.48f,-.22f,.025f),Foam,.05f); break;
                case FxArt.Bomb:
                    c.Glow(0,-.55f,.2f,Ember); c.Solid((x,y)=>S.RotBox(x,y,0,0,.23f,.38f,-.3f,.16f),Ink,S.Hex("#080d11"),c.Pixel*2,null,.06f);
                    c.Fill((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.2f,.32f),new Vector2(-.5f,.58f),new Vector2(-.1f,.45f)}),Red); break;
                case FxArt.Coin:
                    c.Glow(0,0,.8f,S.A(Gold,.35f)); c.Solid((x,y)=>S.Circle(x,y,0,0,.65f),Gold,S.Hex("#9b6423"),c.Pixel*2,null,.09f);
                    c.Stroke((x,y)=>S.Circle(x,y,0,0,.43f),S.Hex("#fff0b0"),.05f); c.Fill((x,y)=>S.Box(x,y,0,0,.09f,.3f,.04f),S.Hex("#fff0b0")); break;
                case FxArt.Chevron:
                    c.Stroke((x,y)=>Mathf.Min(S.Segment(x,y,-.45f,-.42f,0,0,.09f),S.Segment(x,y,0,0,-.45f,.42f,.09f)),S.A(Foam,.9f),.16f); break;
                case FxArt.Sweep:
                    c.Fill((x,y)=>{float a=Mathf.Atan2(y,x);return a<-.6f||a>.6f?1:S.Circle(x,y,0,0,.9f);},S.A(Cyan,.38f)); c.Stroke((x,y)=>S.Circle(x,y,0,0,.88f),Foam,.035f); break;
                case FxArt.Heal:
                    c.Glow(0,0,.8f,S.A(new Color(.3f,1,.68f),.3f)); c.Fill((x,y)=>S.Box(x,y,0,0,.22f,.72f,.13f),new Color(.4f,1,.68f)); c.Fill((x,y)=>S.Box(x,y,0,0,.72f,.22f,.13f),new Color(.4f,1,.68f)); break;
                case FxArt.Rain:
                    for(int i=0;i<5;i++){float x=-.65f+i*.32f;c.Stroke((a,b)=>S.Segment(a,b,x+.14f,.58f,x-.14f,-.56f,.025f),S.A(Cyan,.62f),.05f);} break;
                case FxArt.Snow:
                    for(int i=0;i<4;i++){float x=-.48f+i*.32f,y=(i%2)*.28f;c.Glow(x,y,.12f,S.A(Foam,.85f));} break;
                case FxArt.Ember:
                    c.Glow(0,-.12f,.55f,S.A(Ember,.75f)); c.Fill((x,y)=>S.Polygon(x,y,new[]{new Vector2(0,.78f),new Vector2(.3f,.1f),new Vector2(.12f,-.58f),new Vector2(-.2f,-.3f),new Vector2(-.15f,.2f)}),Gold); break;
                case FxArt.Cloud:
                    c.Glow(-.2f,0,.48f,new Color(.55f,.67f,.7f,.4f)); c.Glow(.3f,-.05f,.42f,new Color(.55f,.67f,.7f,.45f)); break;
                case FxArt.Oil:
                    c.Fill((x,y)=>S.Ellipse(x,y,0,0,.82f,.36f),new Color(.025f,.045f,.055f,.82f));
                    c.Stroke((x,y)=>S.Ellipse(x,y,-.08f,.04f,.56f,.20f),new Color(.28f,.45f,.48f,.55f),.035f);
                    c.Fill((x,y)=>S.Ellipse(x,y,.15f,-.05f,.28f,.09f),new Color(.12f,.25f,.28f,.65f)); break;
            }
            return c;
        }
        static void Projectile(Canvas c, Color color, bool large)
        {
            c.Glow(-.66f,0,.28f,S.A(Ember,.8f));
            c.Solid((x,y)=>S.RotBox(x,y,0,0,large?.38f:.31f,large?.17f:.12f,0,.1f),color,Ink,c.Pixel*2,null,.04f);
            c.Fill((x,y)=>S.Circle(x,y,.12f,.04f,.045f),Color.white);
        }

        public static Canvas Decoration(DecorationArt kind, int size = 128)
        {
            var c=new Canvas(size);
            switch(kind)
            {
                case DecorationArt.Palm:
                    c.Solid((x,y)=>S.Segment(x,y,0,-.65f,.12f,.3f,.075f),S.Hex("#825b3b"),Ink,c.Pixel*2);
                    for(int i=0;i<7;i++){float a=i*Mathf.PI*2/7;float ex=.78f*Mathf.Cos(a),ey=.3f+.58f*Mathf.Sin(a);c.Solid((x,y)=>S.Segment(x,y,.12f,.28f,ex,ey,.085f),i%2==0?S.Hex("#3e8755"):S.Hex("#58a967"),S.Hex("#244b3c"),c.Pixel);}
                    c.Fill((x,y)=>S.Circle(x,y,.12f,.28f,.15f),Gold); break;
                case DecorationArt.Pine:
                    for(int i=0;i<3;i++){float y=-.2f+i*.28f,w=.68f-i*.15f;c.Solid((x,y0)=>S.Polygon(x,y0,new[]{new Vector2(-w,y),new Vector2(0,y+.58f),new Vector2(w,y)}),i%2==0?S.Hex("#3a7771"):S.Hex("#55938a"),Ink,c.Pixel);}
                    c.Fill((x,y)=>S.Box(x,y,0,-.52f,.1f,.2f),S.Hex("#765b45")); break;
                case DecorationArt.CharredTree:
                    c.Solid((x,y)=>S.Segment(x,y,0,-.7f,.08f,.35f,.1f),S.Hex("#403633"),Ink,c.Pixel*2);
                    for(int i=0;i<5;i++){float x=(i-2)*.25f,y=.28f+S.Hash(i,2,3)*.35f;c.Solid((a,b)=>S.Circle(a,b,x,y,.23f),i%2==0?S.Hex("#393735"):S.Hex("#593e33"),Ink,c.Pixel);}
                    c.Glow(.15f,.34f,.18f,Ember); break;
                case DecorationArt.Rock:
                    c.Solid((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.75f,-.45f),new Vector2(-.55f,.18f),new Vector2(-.12f,.55f),new Vector2(.42f,.39f),new Vector2(.74f,-.24f),new Vector2(.35f,-.55f)}),S.Hex("#68767b"),Ink,c.Pixel*2,null,.08f);
                    c.Fill((x,y)=>S.Segment(x,y,-.44f,.15f,.04f,.36f,.035f),S.Hex("#aab5b2")); break;
                case DecorationArt.House:
                    c.Solid((x,y)=>S.Box(x,y,0,-.12f,.47f,.42f,.045f),S.Hex("#ead9b5"),Ink,c.Pixel*2);
                    c.Solid((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.6f,.18f),new Vector2(0,.68f),new Vector2(.6f,.18f)}),S.Hex("#bd563e"),Ink,c.Pixel*2);
                    c.Fill((x,y)=>S.Box(x,y,0,-.28f,.11f,.23f,.025f),S.Hex("#594434")); break;
                case DecorationArt.Lighthouse:
                    c.Solid((x,y)=>S.Box(x,y,0,-.05f,.3f,.55f,.12f),S.Hex("#f0e9d6"),Ink,c.Pixel*2);
                    c.Fill((x,y)=>S.Box(x,y,0,-.1f,.31f,.12f),Red);
                    c.Solid((x,y)=>S.Box(x,y,0,.57f,.37f,.2f,.07f),S.Hex("#354b58"),Ink,c.Pixel*2);
                    c.Glow(.48f,.6f,.55f,S.A(Gold,.3f)); c.Fill((x,y)=>S.Circle(x,y,.02f,.57f,.07f),Gold); break;
                case DecorationArt.Pier:
                    for(int i=0;i<5;i++){float y=-.52f+i*.25f;c.Solid((x,y0)=>S.Box(x,y0,0,y,.78f,.09f,.025f),S.Hex("#9b7049"),Ink,c.Pixel);}
                    for(int i=0;i<4;i++){float x=-.6f+i*.4f;c.Solid((a,b)=>S.Segment(a,b,x,-.75f,x,.72f,.04f),S.Hex("#674a35"),Ink,c.Pixel);} break;
                case DecorationArt.Warehouse:
                    c.Solid((x,y)=>S.Box(x,y,0,-.1f,.68f,.42f,.05f),S.Hex("#78848a"),Ink,c.Pixel*2);
                    c.Solid((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.75f,.28f),new Vector2(-.4f,.62f),new Vector2(.55f,.62f),new Vector2(.75f,.28f)}),S.Hex("#465865"),Ink,c.Pixel*2);
                    for(int i=0;i<3;i++){float x=-.4f+i*.4f;c.Fill((a,b)=>S.Box(a,b,x,-.2f,.1f,.18f,.02f),S.Hex("#d4b86f"));} break;
                case DecorationArt.FuelTank:
                    c.Solid((x,y)=>S.Ellipse(x,y,0,-.05f,.52f,.67f),S.Hex("#858f93"),Ink,c.Pixel*2);
                    c.Fill((x,y)=>S.Box(x,y,0,-.08f,.54f,.1f),Red);
                    c.Stroke((x,y)=>S.Ellipse(x,y,0,.58f,.52f,.13f),S.Hex("#c4ceca"),.05f); break;
                case DecorationArt.Floe:
                    c.Solid((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.8f,-.2f),new Vector2(-.48f,.5f),new Vector2(.28f,.73f),new Vector2(.78f,.2f),new Vector2(.5f,-.56f),new Vector2(-.25f,-.65f)}),S.Hex("#bde2e5"),S.Hex("#60919e"),c.Pixel*2,null,.09f);
                    c.Stroke((x,y)=>S.Segment(x,y,-.35f,.3f,.05f,.4f,.025f),Color.white,.05f); break;
                case DecorationArt.Lava:
                    c.Glow(0,0,.78f,S.A(Ember,.6f)); c.Fill((x,y)=>S.Circle(x,y,0,0,.52f),S.Hex("#ef4b20"));
                    c.Fill((x,y)=>S.Segment(x,y,-.44f,.12f,.43f,-.2f,.055f),Gold); break;
            }
            return c;
        }

        public static Canvas BuildPad(bool water, int size = 128)
        {
            var c = new Canvas(size);
            Color rim = water ? S.Hex("#4b7882") : S.Hex("#89735b");
            Color deck = water ? S.Hex("#b9d3cd") : S.Hex("#d6c39b");
            c.Fill((x,y)=>S.Ellipse(x,y,.07f,-.11f,.84f,.63f),S.A(Ink,.38f));
            c.Solid((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.77f,-.38f),new Vector2(-.57f,-.62f),new Vector2(.52f,-.62f),new Vector2(.78f,-.30f),new Vector2(.78f,.38f),new Vector2(.53f,.62f),new Vector2(-.55f,.62f),new Vector2(-.78f,.36f)}),rim,Ink,c.Pixel*2,null,.06f);
            c.Solid((x,y)=>S.Box(x,y,0,0,.62f,.43f,.10f),deck,S.Hex("#263e48"),c.Pixel*2);
            for(int i=-1;i<=1;i++) c.Stroke((x,y)=>S.Segment(x,y,-.53f,i*.2f,.53f,i*.2f,.018f),S.A(rim,.7f),.04f);
            c.Fill((x,y)=>S.Box(x,y,0,0,.28f,.055f,.02f),Gold);
            c.Fill((x,y)=>S.Box(x,y,0,0,.055f,.28f,.02f),Gold);
            return c;
        }

        public static Canvas Icon(UiGlyph glyph, int size=64)
        {
            var c=new Canvas(size); Color col=WhiteFor(glyph);
            switch(glyph)
            {
                case UiGlyph.Coin: c.Solid((x,y)=>S.Circle(x,y,0,0,.67f),Gold,Ink,c.Pixel*2,null,.08f);c.Stroke((x,y)=>S.Circle(x,y,0,0,.43f),Color.white,.05f);break;
                case UiGlyph.Heart: c.Fill((x,y)=>Mathf.Min(S.Circle(x,y,-.28f,.2f,.38f),Mathf.Min(S.Circle(x,y,.28f,.2f,.38f),S.Polygon(x,y,new[]{new Vector2(-.65f,.2f),new Vector2(.65f,.2f),new Vector2(0,-.7f)}))),Red);break;
                case UiGlyph.Shield: c.Solid((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.62f,.62f),new Vector2(.62f,.62f),new Vector2(.5f,-.1f),new Vector2(0,-.72f),new Vector2(-.5f,-.1f)}),Cyan,Ink,c.Pixel*2);break;
                case UiGlyph.Wave: c.Stroke((x,y)=>S.Segment(x,y,-.8f,-.3f,-.45f,.28f,.12f),Cyan,.2f);c.Stroke((x,y)=>S.Segment(x,y,-.25f,.28f,.12f,-.3f,.12f),Cyan,.2f);c.Stroke((x,y)=>S.Segment(x,y,.25f,-.3f,.72f,.3f,.12f),Foam,.2f);break;
                case UiGlyph.Star: case UiGlyph.EmptyStar:
                    var pts=new Vector2[10];for(int i=0;i<10;i++){float a=Mathf.PI*.5f+i*Mathf.PI/5;float r=i%2==0?.75f:.34f;pts[i]=new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r);}
                    if(glyph==UiGlyph.Star)c.Solid((x,y)=>S.Polygon(x,y,pts),Gold,Ink,c.Pixel*2);else c.Stroke((x,y)=>S.Polygon(x,y,pts),Gold,.075f);break;
                case UiGlyph.Lock:
                    c.Stroke((x,y)=>S.Circle(x,y,0,.23f,.32f),col,.09f);c.Solid((x,y)=>S.Box(x,y,0,-.22f,.48f,.35f,.08f),col,Ink,c.Pixel*2);break;
                case UiGlyph.Pause:c.Fill((x,y)=>S.Box(x,y,-.24f,0,.14f,.58f),col);c.Fill((x,y)=>S.Box(x,y,.24f,0,.14f,.58f),col);break;
                case UiGlyph.Play:c.Fill((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.45f,-.68f),new Vector2(.69f,0),new Vector2(-.45f,.68f)}),col);break;
                case UiGlyph.Fast:c.Fill((x,y)=>Mathf.Min(S.Polygon(x,y,new[]{new Vector2(-.7f,-.58f),new Vector2(.05f,0),new Vector2(-.7f,.58f)}),S.Polygon(x,y,new[]{new Vector2(-.05f,-.58f),new Vector2(.7f,0),new Vector2(-.05f,.58f)})),col);break;
                case UiGlyph.Gear:
                    c.Stroke((x,y)=>S.Circle(x,y,0,0,.52f),col,.17f);c.Fill((x,y)=>S.Circle(x,y,0,0,.2f),Ink);
                    for(int i=0;i<8;i++){float a=i*Mathf.PI/4;c.Fill((x,y)=>S.RotBox(x,y,Mathf.Cos(a)*.65f,Mathf.Sin(a)*.65f,.15f,.1f,a,.04f),col);}break;
                case UiGlyph.Home:c.Solid((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.72f,0),new Vector2(0,.68f),new Vector2(.72f,0),new Vector2(.55f,-.08f),new Vector2(.55f,-.62f),new Vector2(-.55f,-.62f),new Vector2(-.55f,-.08f)}),col,Ink,c.Pixel*2);break;
                case UiGlyph.Restart:c.Stroke((x,y)=>S.Circle(x,y,0,0,.54f),col,.13f);c.Fill((x,y)=>S.Polygon(x,y,new[]{new Vector2(-.05f,.86f),new Vector2(-.62f,.56f),new Vector2(-.13f,.34f)}),col);break;
                case UiGlyph.Sell:c.Stroke((x,y)=>S.Segment(x,y,-.65f,.5f,.6f,-.58f,.09f),col,.18f);c.Fill((x,y)=>S.Circle(x,y,-.38f,.3f,.1f),col);break;
                case UiGlyph.Upgrade:c.Stroke((x,y)=>S.Segment(x,y,0,-.65f,0,.55f,.08f),col,.15f);c.Stroke((x,y)=>S.Segment(x,y,0,.55f,-.42f,.12f,.08f),col,.15f);c.Stroke((x,y)=>S.Segment(x,y,0,.55f,.42f,.12f,.08f),col,.15f);break;
                case UiGlyph.Target:c.Stroke((x,y)=>S.Circle(x,y,0,0,.62f),col,.075f);c.Stroke((x,y)=>S.Circle(x,y,0,0,.3f),col,.075f);c.Fill((x,y)=>S.Circle(x,y,0,0,.08f),col);break;
                case UiGlyph.Close:c.Stroke((x,y)=>S.Segment(x,y,-.5f,-.5f,.5f,.5f,.09f),col,.18f);c.Stroke((x,y)=>S.Segment(x,y,-.5f,.5f,.5f,-.5f,.09f),col,.18f);break;
                case UiGlyph.Check:c.Stroke((x,y)=>S.Segment(x,y,-.62f,-.03f,-.16f,-.48f,.09f),col,.18f);c.Stroke((x,y)=>S.Segment(x,y,-.16f,-.48f,.67f,.48f,.09f),col,.18f);break;
                case UiGlyph.Skull:c.Solid((x,y)=>S.Circle(x,y,0,.12f,.54f),col,Ink,c.Pixel*2);c.Fill((x,y)=>S.Circle(x,y,-.21f,.18f,.11f),Ink);c.Fill((x,y)=>S.Circle(x,y,.21f,.18f,.11f),Ink);c.Fill((x,y)=>S.Box(x,y,0,-.42f,.24f,.13f),Ink);break;
                case UiGlyph.Anchor:c.Stroke((x,y)=>S.Circle(x,y,0,.52f,.16f),Gold,.08f);c.Stroke((x,y)=>S.Segment(x,y,0,.36f,0,-.55f,.08f),Gold,.15f);c.Stroke((x,y)=>S.Segment(x,y,-.65f,-.05f,.65f,-.05f,.08f),Gold,.15f);c.Stroke((x,y)=>S.Segment(x,y,-.65f,-.05f,-.45f,-.42f,.08f),Gold,.15f);c.Stroke((x,y)=>S.Segment(x,y,.65f,-.05f,.45f,-.42f,.08f),Gold,.15f);break;
                default:c.Stroke((x,y)=>S.Circle(x,y,0,0,.58f),col,.11f);c.Fill((x,y)=>S.Circle(x,y,0,0,.18f),col);break;
            }
            return c;
        }
        static Color WhiteFor(UiGlyph g) => g==UiGlyph.Star||g==UiGlyph.Coin||g==UiGlyph.Anchor||g==UiGlyph.Medal?Gold:g==UiGlyph.Heart||g==UiGlyph.Skull?Red:Cyan;
    }
}
