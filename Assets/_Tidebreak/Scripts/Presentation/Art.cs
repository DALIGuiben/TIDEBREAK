using UnityEngine;
namespace Tidebreak
{
    // Original layered raster silhouettes. No external assets or runtime downloads.
    public static class Art
    {
        public static Sprite Sprite(int kind)
        {
            const int size=128; var t=new Texture2D(size,size,TextureFormat.RGBA32,false); t.filterMode=FilterMode.Bilinear;
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float u=(x-63.5f)/64, v=(y-63.5f)/64; Color c=Color.clear;
                if(kind==0) c=Color.white;
                if(kind==1)
                {
                    float hull=.46f*(1-Mathf.Pow(Mathf.Max(0,v),2)*.9f);
                    if(Mathf.Abs(u)<hull&&v>-.8f&&v<.95f) c=new Color(.3f,.41f,.46f);
                    if(Mathf.Abs(u)<hull-.065f&&v>-.72f&&v<.82f) c=new Color(.78f,.86f,.86f);
                    if(Mathf.Abs(u)<.22f&&v>-.28f&&v<.36f) c=new Color(.18f,.3f,.39f);
                    if(Mathf.Abs(u)<.14f&&v>.01f&&v<.29f) c=new Color(.36f,.87f,.94f);
                    if(Mathf.Abs(u)<.04f&&v>.36f&&v<.7f) c=new Color(.97f,.8f,.48f);
                    if(Mathf.Abs(u)<.22f&&v<-.47f&&v>-.55f) c=new Color(.18f,.3f,.39f);
                }
                if(kind==2||kind==3||kind==5)
                {
                    float r=Mathf.Max(Mathf.Abs(u)*.86f+Mathf.Abs(v)*.45f,Mathf.Abs(v));
                    if(r<.85f) c=new Color(.14f,.22f,.27f);
                    if(r<.73f) c=new Color(.58f,.68f,.68f);
                    if(r<.58f) c=new Color(.2f,.34f,.4f);
                    if(kind==5&&r<.4f&&r>.34f) c=Color.white;
                    if(kind!=5&&Mathf.Abs(u)<.3f&&Mathf.Abs(v)<.3f) c=new Color(.73f,.84f,.84f);
                    if(kind==2&&Mathf.Abs(u)<.09f&&v>.05f&&v<.95f) c=new Color(.3f,.46f,.54f);
                    if(kind==3&&Mathf.Abs(Mathf.Abs(u)-.19f)<.065f&&v>.05f&&v<.78f) c=new Color(.3f,.46f,.54f);
                }
                if(kind==4)
                {
                    float angle=Mathf.Atan2(v,u); float r=Mathf.Sqrt(u*u+v*v); float edge=.82f+.08f*Mathf.Sin(angle*5)+.04f*Mathf.Cos(angle*9);
                    if(r<edge+.07f) c=new Color(.12f,.54f,.57f);
                    if(r<edge) c=new Color(.91f,.81f,.61f);
                    if(r<edge-.12f) c=new Color(.19f,.46f,.33f);
                    if(r<edge-.23f) c=new Color(.25f,.56f,.37f);
                    float rock=(u+.2f)*(u+.2f)*2+(v-.13f)*(v-.13f)*3;
                    if(rock<.09f) c=new Color(.32f,.43f,.4f);
                    if(rock<.045f) c=new Color(.46f,.54f,.46f);
                }
                t.SetPixel(x,y,c);
            }
            t.Apply(); var sprite=UnityEngine.Sprite.Create(t,new Rect(0,0,size,size),new Vector2(.5f,.5f),128); sprite.name="Tidebreak art "+kind; return sprite;
        }
    }
}
