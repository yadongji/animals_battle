using UnityEngine;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    public sealed class ItemBattleAudio:MonoBehaviour
    {
        public static ItemBattleAudio Instance{get;private set;}
        private readonly AudioClip[] _clips=new AudioClip[7];private readonly AudioSource[] _voices=new AudioSource[6];private int _voice;
        private void Awake()
        {
            Instance=this;for(int i=0;i<_voices.Length;i++){var node=new GameObject("PropAudioVoice");node.transform.SetParent(transform,false);_voices[i]=node.AddComponent<AudioSource>();_voices[i].playOnAwake=false;_voices[i].volume=.24f;}
            const int rate=22050;
            for(int kind=0;kind<_clips.Length;kind++){int length=kind==4?10000:kind==2?7000:3500;var samples=new float[length];for(int j=0;j<length;j++){float t=j/(float)rate,fade=1-j/(float)length;float hz=kind==4?65:kind==6?780:kind==1?180:kind==5?410:220+kind*140;samples[j]=(Mathf.Sin(t*hz*6.283f)+Mathf.Sin(t*(hz*2.4f)*6.283f)*.25f)*fade*fade*.4f;}var clip=AudioClip.Create("ItemBattleProcedural_"+kind,length,1,rate,false);clip.SetData(samples,0);_clips[kind]=clip;}
        }
        private void OnEnable()=>EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        private void OnDisable()=>EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);
        private void OnCue(AnimalAbilityCue cue)
        {
            if(cue.Kind>=110&&cue.Kind<=114){Play(cue.Kind==113?1:cue.Kind==112||cue.Kind==114?4:2,cue.Position);return;}
            if(cue.Kind<100||cue.Kind>105)return;Play(cue.Kind-100,cue.Position);
            if(cue.Kind==104)EventBus.Instance.Publish(new PaperImpactEvent{EntityId=cue.EntityId,Position=cue.Position,Duration=.22f,Amplitude=.22f});
        }
        public void Play(int kind,Vector3 point){if(kind<0||kind>=_clips.Length)return;var source=_voices[_voice++%_voices.Length];source.transform.position=point;source.PlayOneShot(_clips[kind]);}
        private void OnDestroy(){foreach(var clip in _clips)if(clip)Destroy(clip);if(Instance==this)Instance=null;}
    }
}
