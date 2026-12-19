using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Procedurally synthesized offline SFX and two layered ambient music loops.</summary>
    public sealed class Audio : MonoBehaviour
    {
        const int Rate = 22050;
        static readonly string[] Cues = { "cannon","gatling","flak","missile","torpedo","zap","mortar","explosion","boss-explosion","splash","coin","build","upgrade","click","error","horn","leak","boss","victory","defeat" };
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly AudioSource[] voices = new AudioSource[12];
        AudioSource music;
        Task<Dictionary<string,float[]>> synthesis;
        bool battleTrack, initialized;
        int voiceIndex;
        public float sfxVolume = .8f, musicVolume = .6f;
        void Awake()
        {
            for(int i=0;i<voices.Length;i++) { voices[i]=gameObject.AddComponent<AudioSource>(); voices[i].playOnAwake=false; voices[i].spatialBlend=0; }
            music=gameObject.AddComponent<AudioSource>(); music.playOnAwake=false; music.loop=true; music.spatialBlend=0; music.volume=musicVolume;
            synthesis=Task.Run(SynthesizeAll);
        }
        void Update()
        {
            if(music)music.volume=musicVolume;
            if(initialized||!synthesis.IsCompleted)return;
            initialized=true;
            if(synthesis.IsFaulted) { Debug.LogError("TIDEBREAK audio synthesis failed: "+synthesis.Exception); return; }
            foreach(var item in synthesis.Result) { var clip=AudioClip.Create("Tidebreak "+item.Key,item.Value.Length,1,Rate,false); clip.SetData(item.Value,0); clips[item.Key]=clip; }
            SetMusic(battleTrack);
        }
        const int MusicLength=Rate*8;
        public void Play(string cue)
        {
            if(!clips.TryGetValue(cue,out var clip))return;
            var source=voices[voiceIndex++%voices.Length]; source.Stop(); source.clip=clip; source.volume=sfxVolume; source.Play();
        }
        public void SetMusic(bool battle)
        {
            battleTrack=battle;
            if(!initialized)return;
            string key=battle?"music-battle":"music-menu";
            if(music.clip==clips[key]&&music.isPlaying)return;
            music.clip=clips[key]; music.volume=musicVolume; music.Play();
        }
        static Dictionary<string,float[]> SynthesizeAll()
        {
            var all=new Dictionary<string,float[]>();
            for(int i=0;i<Cues.Length;i++)
            {
                string cue=Cues[i]; float duration=cue=="victory"||cue=="defeat"?1.8f:cue=="boss-explosion"||cue=="boss"?1.2f:.42f;
                int count=(int)(Rate*duration); var samples=new float[count]; uint rng=(uint)(3119+i*7919);
                float f0=cue=="coin"?880:cue=="zap"?620:cue=="cannon"||cue=="mortar"||cue=="explosion"||cue=="boss-explosion"?68:cue=="horn"||cue=="boss"?145:320;
                for(int n=0;n<count;n++)
                {
                    float t=n/(float)Rate, x=t/duration, env;
                    if(cue=="victory"||cue=="defeat") env=Mathf.Clamp01(Mathf.Min(x*12,(1-x)*8));
                    else env=Mathf.Pow(Mathf.Clamp01(1-x),cue=="coin"?2.6f:cue=="splash"?1.7f:3.2f);
                    rng= rng*1664525+1013904223; float noise=((rng>>8)/8388608f)-1;
                    float sweep=cue=="missile"?1-x:cue=="zap"?x:1;
                    float frequency=f0*(.62f+1.25f*sweep);
                    float tone=Mathf.Sin(2*Mathf.PI*frequency*t)+.28f*Mathf.Sin(2*Mathf.PI*frequency*2.02f*t);
                    float transient=(cue=="cannon"||cue=="flak"||cue=="explosion"||cue=="boss-explosion"||cue=="splash")?noise*.75f:noise*.16f;
                    if(cue=="coin"||cue=="upgrade"||cue=="victory") tone+=.5f*Mathf.Sin(2*Mathf.PI*(f0*1.5f)*t)*Mathf.Clamp01((x-.18f)*4);
                    samples[n]=Mathf.Clamp((tone*.32f+transient)*env,-1,1);
                }
                all[cue]=samples;
            }
            all["music-menu"]=Music(false);
            all["music-battle"]=Music(true);
            return all;
        }
        static float[] Music(bool combat)
        {
            var s=new float[MusicLength]; float[] notes=combat?new[]{110f,130.81f,164.81f,146.83f,98f,123.47f,146.83f,130.81f}:new[]{130.81f,164.81f,196f,164.81f,110f,146.83f,164.81f,146.83f};
            int beat=Rate;
            for(int n=0;n<s.Length;n++)
            {
                float t=n/(float)Rate; int step=n/beat; float local=(n%beat)/(float)beat; float note=notes[step%notes.Length];
                float chord=Mathf.Sin(2*Mathf.PI*note*t)*.055f+Mathf.Sin(2*Mathf.PI*note*1.5f*t)*.022f+Mathf.Sin(2*Mathf.PI*note*.5f*t)*.035f;
                float swell=.65f+.35f*Mathf.Sin(2*Mathf.PI*t/8);
                float pulse=combat?(local<.08f?Mathf.Sin(Mathf.PI*local/.08f)*.08f:0):0;
                s[n]=(chord+pulse)*swell;
            }
            return s;
        }
        void OnDestroy() { if(music)Destroy(music); foreach(var v in voices)if(v)Destroy(v); foreach(var c in clips.Values)if(c)Destroy(c); clips.Clear(); }
    }
}
