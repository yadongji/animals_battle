using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.UI;
namespace ArenaAnimals.Presentation
{
    public sealed class ArenaDynamicMusicDirector:MonoBehaviour
    {
        public static ArenaDynamicMusicDirector Instance{get;private set;}
        public static readonly string[] Folders={"normal","intense","chill_slack","boss_threat","carnival","podium"};
        public ArenaAudioMixProfile Profile;
        public EArenaMusicState CurrentState{get;private set;}
        public bool IsReloading{get;private set;}
        public string LastReloadError{get;private set;}="";
        public int StateChangeCount{get;private set;}public int ScratchCount{get;private set;}
        public float DuckFactor=>_duck;public float CurrentGain{get;private set;}
        public float LowPassFrequency=>_filters[0]?_filters[0].cutoffFrequency:22000;
        public float CrossfadeProgress=>_fade;
        public int LoadedExternalClipCount{get{int count=0;for(int i=0;i<6;i++)count+=_external[i]?.Count??0;return count;}}
        public AudioSource TrackA=>_tracks[0];public AudioSource TrackB=>_tracks[1];
        private readonly AudioSource[] _tracks=new AudioSource[2];private readonly AudioLowPassFilter[] _filters=new AudioLowPassFilter[2];
        private readonly AudioClip[] _fallback=new AudioClip[6];private readonly List<AudioClip>[] _external=new List<AudioClip>[6];
        private readonly List<AudioClip> _ownedExternal=new(24),_retired=new(24);private readonly EArenaMusicState[] _trackStates=new EArenaMusicState[2];
        private readonly float[] _weights=new float[2];private AudioSource _scratch;private AudioClip _scratchClip;private int _active;private bool _started,_hasState;private float _fade=1,_outStart,_duck=1,_accentUntil,_forceIntenseUntil;private EArenaMusicState? _preview;private HudSnapshot _hud;
        private void Awake()
        {
            Instance=this;if(!Profile)Profile=ArenaAudioMixProfile.Current;
            for(int i=0;i<6;i++){_fallback[i]=CartoonMusicSynth.Loop((EArenaMusicState)i);_external[i]=new List<AudioClip>(4);}
            for(int i=0;i<2;i++){var root=new GameObject(i==0?"DynamicMusic_A":"DynamicMusic_B");root.transform.SetParent(transform,false);var track=root.AddComponent<AudioSource>();track.playOnAwake=false;track.loop=true;track.spatialBlend=0;track.dopplerLevel=0;track.volume=0;track.priority=192;_tracks[i]=track;_filters[i]=root.AddComponent<AudioLowPassFilter>();_filters[i].cutoffFrequency=22000;}
            var scratch=new GameObject("ComedyRecordScratch");scratch.transform.SetParent(transform,false);_scratch=scratch.AddComponent<AudioSource>();_scratch.playOnAwake=false;_scratch.spatialBlend=0;_scratch.priority=64;_scratchClip=CartoonMusicSynth.RecordScratch();_scratch.clip=_scratchClip;
            EventBus.Instance.Subscribe<HudSnapshot>(OnHud);EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnAbility);EventBus.Instance.Subscribe<PodiumPresentationEvent>(OnPodium);
        }
        private void Start(){_started=true;Transition(EArenaMusicState.Normal,false,true);ReloadMusic();}
        private void OnHud(HudSnapshot h)=>_hud=h;
        private void OnPodium(PodiumPresentationEvent e){if(e.Active){_preview=null;Transition(EArenaMusicState.Podium,false);}else _hasState=false;}
        private void OnHit(HitFeedbackEvent hit)
        {
            if(hit.Kind==EHitFeedbackKind.HeavyMelee||hit.Kind==EHitFeedbackKind.Weapon||hit.Kind==EHitFeedbackKind.WallSlam)NotifyAccent(.35f);
            if(hit.TargetId==(GameEntry.Instance?.NetService?.LocalEntityId??1)&&hit.HasImpact&&CurrentState==EArenaMusicState.ChillSlack)InterruptChill();
        }
        private void OnAbility(AnimalAbilityCue cue)
        {if(cue.Kind==10)NotifyAccent(.45f);if(cue.Kind==7&&cue.EntityId==(GameEntry.Instance?.NetService?.LocalEntityId??1))InterruptChill();}
        private void InterruptChill(){_preview=null;_forceIntenseUntil=Time.unscaledTime+1;Transition(EArenaMusicState.Intense,true);}
        public void NotifyAccent(float duration)=>_accentUntil=Mathf.Max(_accentUntil,Time.unscaledTime+Mathf.Max(.06f,duration));
        public float CombatGain(Vector3 position)=>CurrentState==EArenaMusicState.ChillSlack&&(position-_hud.LocalPosition).sqrMagnitude>9?Mathf.Clamp01(Profile.ChillRemoteCombatGain):1;
        public void PreviewState(EArenaMusicState state){_preview=state;Transition(state,state==EArenaMusicState.BossThreat||state==EArenaMusicState.Carnival);}
        public void ReturnToAutomatic(bool scratch=true){_preview=null;_forceIntenseUntil=0;Transition(ResolveState(),scratch,true);}
        public AudioClip FallbackClip(EArenaMusicState state)=>_fallback[(int)state];
        public bool HasExternalTrack(EArenaMusicState state)=>_external[(int)state].Count>0;
        private AudioClip Pick(EArenaMusicState state){var bank=_external[(int)state];return bank.Count>0?bank[UnityEngine.Random.Range(0,bank.Count)]:Profile.EnableProceduralFallback?_fallback[(int)state]:null;}
        private EArenaMusicState ResolveState()
        {
            if(_preview.HasValue)return _preview.Value;
            if(_hud.Phase==(int)EMatchPhase.MatchSummary||(MatchPodiumPresenter.Instance&&MatchPodiumPresenter.Instance.IsActive))return EArenaMusicState.Podium;
            if(_hud.BuffRemaining>0)return EArenaMusicState.Carnival;
            if(_hud.LocalLifted||_hud.LocalPddWindow>0||_hud.ThreatActive)return EArenaMusicState.BossThreat;
            if(Time.unscaledTime<_forceIntenseUntil)return EArenaMusicState.Intense;
            if(_hud.LocalRestingChair||_hud.Status==(int)EAnimalStatus.Sleep)return EArenaMusicState.ChillSlack;
            if(_hud.Phase==(int)EMatchPhase.Combat&&(_hud.Remaining<=20||(_hud.Total>=5&&_hud.Alive==2)))return EArenaMusicState.Intense;
            return EArenaMusicState.Normal;
        }
        private void Transition(EArenaMusicState state,bool scratch,bool refresh=false)
        {
            if(_hasState&&CurrentState==state&&!refresh){if(scratch)PlayScratch();return;}
            var previous=CurrentState;bool hadState=_hasState;int next=1-_active;_outStart=_weights[_active];_active=next;_weights[next]=0;_fade=0;CurrentState=state;_hasState=true;StateChangeCount++;
            var source=_tracks[next];source.Stop();source.clip=Pick(state);source.volume=0;_trackStates[next]=state;source.pitch=state==EArenaMusicState.Intense?Profile.IntenseSpeedMultiplier:1;if(source.clip&&source.isActiveAndEnabled)source.Play();
            bool dramatic=hadState&&previous!=state&&(state==EArenaMusicState.Carnival||state==EArenaMusicState.BossThreat);if(scratch||dramatic)PlayScratch();
            EventBus.Instance.Publish(new ArenaMusicMoodEvent{State=(int)state,Warm=state==EArenaMusicState.ChillSlack,Shattered=hadState&&previous==EArenaMusicState.ChillSlack&&(scratch||dramatic)});
        }
        private void PlayScratch(){if(!_started||!_scratch||!_scratch.isActiveAndEnabled)return;ScratchCount++;_scratch.volume=Profile.ScratchVolume;_scratch.Play();}
        public void TickMusic(float dt)
        {
            if(!_started)return;var desired=ResolveState();if(!_hasState||desired!=CurrentState)Transition(desired,false);
            bool speaking=AnimalVoiceSystem.Instance&&AnimalVoiceSystem.Instance.IsAnyVoicePlaying;bool ducking=speaking||Time.unscaledTime<_accentUntil;float target=ducking?1-Mathf.Clamp01(Profile.DuckRatio):1;
            _duck=Mathf.Lerp(_duck,target,1-Mathf.Exp(-4*dt/Mathf.Max(.01f,ducking?Profile.DuckAttack:Profile.DuckRelease)));
            _fade=Mathf.Min(1,_fade+dt/Mathf.Max(.01f,Profile.CrossfadeDuration));_weights[_active]=Mathf.SmoothStep(0,1,_fade);_weights[1-_active]=_outStart*(1-_weights[_active]);
            float lowTarget=_hud.Phase==(int)EMatchPhase.CardDraft||AchievementWallView.IsOpen?Profile.UiLowPassCutoff:22000;
            CurrentGain=Profile.BaseVolume*_duck;
            for(int i=0;i<2;i++){bool audible=Profile.EnableProceduralFallback||_external[(int)_trackStates[i]].Count>0;_tracks[i].volume=audible?Mathf.Clamp01(CurrentGain*_weights[i]):0;_tracks[i].pitch=Mathf.Lerp(_tracks[i].pitch,_trackStates[i]==EArenaMusicState.Intense?Profile.IntenseSpeedMultiplier:1,1-Mathf.Exp(-8*dt));_filters[i].cutoffFrequency=Mathf.Lerp(_filters[i].cutoffFrequency,lowTarget,1-Mathf.Exp(-18*dt));}
            if(_fade>=1){var inactive=_tracks[1-_active];if(inactive.isPlaying)inactive.Stop();inactive.clip=null;for(int i=_retired.Count-1;i>=0;i--){var clip=_retired[i];if(clip==_tracks[0].clip||clip==_tracks[1].clip)continue;_ownedExternal.Remove(clip);Destroy(clip);_retired.RemoveAt(i);}}
        }
        private void Update(){if(Keyboard.current!=null&&Keyboard.current.f9Key.wasPressedThisFrame)ReloadMusic();TickMusic(Time.unscaledDeltaTime);}
        public void ReloadMusic()=>ReloadMusic(Path.Combine(Application.streamingAssetsPath,"Music"));
        public void ReloadMusic(string root){if(!IsReloading)StartCoroutine(Reload(root));}
        private IEnumerator Reload(string root)
        {
            IsReloading=true;LastReloadError="";var next=new List<AudioClip>[6];
            for(int state=0;state<6;state++)
            {
                next[state]=new List<AudioClip>();string directory=Path.Combine(root,Folders[state]);if(!Directory.Exists(directory))continue;var files=Directory.GetFiles(directory);
                foreach(var file in files)
                {
                    string extension=Path.GetExtension(file).ToLowerInvariant();AudioType type=extension==".ogg"?AudioType.OGGVORBIS:extension==".mp3"?AudioType.MPEG:extension==".wav"?AudioType.WAV:AudioType.UNKNOWN;if(type==AudioType.UNKNOWN)continue;
                    using(var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.GetFullPath(file)).AbsoluteUri,type))
                    {((DownloadHandlerAudioClip)request.downloadHandler).streamAudio=true;yield return request.SendWebRequest();if(request.result!=UnityWebRequest.Result.Success){LastReloadError=request.error;continue;}var clip=DownloadHandlerAudioClip.GetContent(request);if(!clip)continue;clip.name=Folders[state]+"/"+Path.GetFileName(file);next[state].Add(clip);_ownedExternal.Add(clip);}
                }
            }
            for(int state=0;state<6;state++){_retired.AddRange(_external[state]);_external[state].Clear();_external[state].AddRange(next[state]);}
            IsReloading=false;if(_started)Transition(CurrentState,false,true);
        }
        private void OnDestroy()
        {
            StopAllCoroutines();EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnAbility);EventBus.Instance.Unsubscribe<PodiumPresentationEvent>(OnPodium);
            for(int i=0;i<2;i++)if(_tracks[i]){_tracks[i].Stop();_tracks[i].clip=null;}if(_scratch){_scratch.Stop();_scratch.clip=null;}
            for(int i=0;i<6;i++)if(_fallback[i])Destroy(_fallback[i]);foreach(var clip in _ownedExternal)if(clip)Destroy(clip);if(_scratchClip)Destroy(_scratchClip);if(Instance==this)Instance=null;
        }
    }
}
