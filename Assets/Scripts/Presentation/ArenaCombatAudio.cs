using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Presentation
{
    public sealed class ArenaCombatAudio:MonoBehaviour
    {
        internal static ArenaCombatAudio Current{get;private set;}
        internal int DribblePlayCount{get;private set;}
        internal void PlayKoImpact(Vector3 position,bool isFinal)
        {
            var clip=_balloonBoom?_balloonBoom:_wall?_wall:_body;
            if(!clip)return;
            var voice=_voices[_voice++%_voices.Length];
            voice.transform.position=position;
            voice.clip=clip;
            voice.pitch=isFinal?.50f:.68f;
            SetVolume(voice,isFinal?.85f:.65f);
            if(ArenaCombatFeedbackTuning.Current.EnableAudio)voice.Play();
            ArenaDynamicMusicDirector.Instance?.NotifyAccent(isFinal?1f:.65f);
        }
        internal void PlayBasketballDribble(Vector3 position)
        {
            if(!_basketballBounce)return;var voice=_voices[_voice++%_voices.Length];voice.transform.position=position;voice.clip=_basketballBounce;voice.pitch=.96f;
            SetVolume(voice,AllStarCombatTuning.Current.BallDribbleVolume);if(ArenaCombatFeedbackTuning.Current.EnableAudio)voice.Play();DribblePlayCount++;
        }
        private readonly AudioSource[] _voices=new AudioSource[8];private int _voice;
        private readonly float[] _baseVoiceVolumes=new float[8];
        private void SetVolume(AudioSource source,float volume){source.volume=volume;for(int i=0;i<8;i++)if(_voices[i]==source){_baseVoiceVolumes[i]=volume;break;}}
        private AudioSource _localHurtVoice;
        private AudioClip _body,_chair,_wall,_whoosh,_localHurt;
        private readonly AudioClip[] _emotes=new AudioClip[5];
        public int EmotePlayCount{get;private set;}
        public int WhooshCount{get;private set;}public float LastWhooshPitch{get;private set;}public AudioClip WhooshClip=>_whoosh;
        public float LastPitch{get;private set;}public int PlayCount{get;private set;}
        public AudioClip BodyClip=>_body;
        private AudioClip _burp;
        private AudioClip _bury;
        private AudioClip _durianPop;
        private AudioClip _bossGlass;public int BossGlassCount{get;private set;}
        private AudioClip _pandaGlint,_pandaBubblePop;
        private AudioClip _catSlap,_balloonBoom,_suctionPop,_balloonBeep,_basketballBounce,_roosterSquawk;
        public int PandaGlintCount{get;private set;}public int PandaBubblePopCount{get;private set;}
        internal void PlayPandaDetail(Vector3 position,bool pop)
        {
            var clip=pop?_pandaBubblePop:_pandaGlint;if(!clip)return;
            var voice=_voices[_voice++%_voices.Length];voice.transform.position=position;voice.clip=clip;voice.pitch=1;SetVolume(voice,pop?.22f:.10f);
            if(ArenaCombatFeedbackTuning.Current.EnableAudio)voice.Play();if(pop)PandaBubblePopCount++;else PandaGlintCount++;
        }
        private void OnBoss(BossAccessoryChangedEvent e)
        {
            if(!e.PlayBreakFeedback||e.State!=2||!_bossGlass)return;var source=_voices[_voice++%_voices.Length];source.transform.position=e.Position;source.clip=_bossGlass;source.pitch=1.05f;SetVolume(source,ArenaCombatFeedbackTuning.Current.ImpactVolume*.8f);if(ArenaCombatFeedbackTuning.Current.EnableAudio)source.Play();BossGlassCount++;
        }
        public int DurianPopCount{get;private set;}
        private readonly AudioSource[] _buryVoices=new AudioSource[6];
        private readonly AnimalEntity[] _buryActors=new AnimalEntity[6];
        public int BuryPlayCount{get;private set;}
        public AudioClip BuryClip=>_bury;
        public bool IsBuryAudioPlaying(int id)=>id>0&&id<_buryVoices.Length&&((_buryVoices[id]&&_buryVoices[id].isPlaying)||(AnimalVoiceSystem.Instance&&AnimalVoiceSystem.Instance.IsPlayingEvent(id,EVoiceEvent.Bury)));
        public int BurpCount{get;private set;}
        private void OnEnable(){Current=this;EventBus.Instance.Subscribe<BossAccessoryChangedEvent>(OnBoss);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Subscribe<AnimalEmoteEvent>(OnEmote);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnAbility);}
        private void OnDisable(){if(Current==this)Current=null;}
        private AudioClip _fart;
        private AudioClip _chestnutCrunch,_chestnutSkid;
        internal int ChestnutCrunchCount{get;private set;}internal int ChestnutSlipSoundCount{get;private set;}
        private AudioClip _pandaSpin;internal int PandaSpinPlayCount{get;private set;}
        private void OnAbility(AnimalAbilityCue cue)
        {
            if(cue.Kind==AnimalBeetlePassiveComp.PounceLaunchCue||cue.Kind==AnimalBeetlePassiveComp.PounceMissCue){var v=_voices[_voice++%_voices.Length];v.transform.position=cue.Position;v.clip=cue.Kind==AnimalBeetlePassiveComp.PounceLaunchCue?_whoosh:_body;v.pitch=.8f;SetVolume(v,.5f);if(ArenaCombatFeedbackTuning.Current.EnableAudio)v.Play();return;}
            if(cue.Kind==54||cue.Kind==ComedyCueKinds.ChestnutSlip)
            {
                var nutVoice=_voices[_voice++%_voices.Length];nutVoice.transform.position=cue.Position;nutVoice.clip=cue.Kind==54?_chestnutCrunch:_chestnutSkid;
                nutVoice.pitch=cue.Kind==54?1.22f:.92f;SetVolume(nutVoice,cue.Kind==54?.42f:.52f);
                if(ArenaCombatFeedbackTuning.Current.EnableAudio)nutVoice.Play();if(cue.Kind==54)ChestnutCrunchCount++;else ChestnutSlipSoundCount++;return;
            }
            if(cue.Kind==AnimalPandaPassiveComp.SpinCueKind){var windVoice=_voices[_voice++%_voices.Length];windVoice.transform.position=cue.Position;windVoice.clip=_pandaSpin;windVoice.pitch=cue.Text=="老板旋风!"?.92f:1.12f;SetVolume(windVoice,.65f);if(ArenaCombatFeedbackTuning.Current.EnableAudio)windVoice.Play();PandaSpinPlayCount++;return;}
            if(cue.Kind==53){var fartVoice=_voices[_voice++%_voices.Length];fartVoice.transform.position=cue.Position;fartVoice.clip=_fart;fartVoice.pitch=.86f;SetVolume(fartVoice,.8f);if(ArenaCombatFeedbackTuning.Current.EnableAudio)fartVoice.Play();return;}
            if(cue.Kind>=40&&cue.Kind<=43){var s=_voices[_voice++%_voices.Length];s.transform.position=cue.Position;s.clip=cue.Kind==40?_balloonBoom:cue.Kind==43?_balloonBeep:_suctionPop;s.pitch=cue.Kind==42?.8f:1;SetVolume(s,cue.Kind==43?.13f:.6f);if(ArenaCombatFeedbackTuning.Current.EnableAudio)s.Play();return;}
            if(cue.Kind>=46&&cue.Kind<=48){var s=_voices[_voice++%_voices.Length];s.transform.position=cue.Position;bool refusal=cue.Kind==47&&cue.Text!=null&&cue.Text.StartsWith("举不动",System.StringComparison.Ordinal);s.clip=cue.Kind==47?(refusal?_roosterSquawk:_body):_basketballBounce;s.pitch=cue.Kind==48?.84f:cue.Kind==47&&!refusal?(string.IsNullOrEmpty(cue.Text)?.96f:.78f):1.05f;SetVolume(s,cue.Kind==47?.72f:.75f);if(ArenaCombatFeedbackTuning.Current.EnableAudio)s.Play();return;}
            if(cue.Kind==27)
            {
                DurianPopCount++;ArenaDynamicMusicDirector.Instance?.NotifyAccent(.3f);var pop=_voices[_voice++%_voices.Length];
                pop.transform.position=cue.Position;pop.clip=_durianPop;pop.pitch=1;SetVolume(pop,.7f);if(ArenaCombatFeedbackTuning.Current.EnableAudio)pop.Play();return;
            }
            if(cue.Kind==16){PlayBury(cue.EntityId);return;}
            if(cue.Kind==17||cue.Kind==18){StopBury(cue.EntityId);return;}
            if(cue.Kind!=10)return;ArenaDynamicMusicDirector.Instance?.NotifyAccent(.45f);BurpCount++;var actor=ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor(cue.EntityId);
            if(actor&&AnimalVoiceSystem.Instance&&AnimalVoiceSystem.Instance.TryPlayVoice(actor,EVoiceEvent.Burp,true))return;
            var source=_voices[_voice++%_voices.Length];source.Stop();source.transform.position=cue.Position;source.clip=_burp;source.pitch=actor&&actor.AnimalConfigId==1003?1.3f:actor&&actor.AnimalConfigId==1001?.75f:1;SetVolume(source,.6f);
            if(ArenaCombatFeedbackTuning.Current.EnableAudio)source.Play();
        }
        private void PlayBury(int id)
        {
            if(id<1||id>=_buryVoices.Length)return;var actor=ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor(id);if(!actor)return;
            StopBury(id);_buryActors[id]=actor;BuryPlayCount++;
            if(AnimalVoiceSystem.Instance&&AnimalVoiceSystem.Instance.TryPlayVoice(actor,EVoiceEvent.Bury,true))return;
            var source=_buryVoices[id];source.transform.position=actor.transform.position;source.clip=_bury;source.loop=true;source.pitch=1;source.volume=.4f;
            if(ArenaCombatFeedbackTuning.Current.EnableAudio)source.Play();
        }
        private void StopBury(int id)
        {if(id<1||id>=_buryVoices.Length)return;if(_buryVoices[id])_buryVoices[id].Stop();AnimalVoiceSystem.Instance?.StopVoiceEvent(id,EVoiceEvent.Bury);_buryActors[id]=null;}
        private void LateUpdate()
        {
            for(int i=1;i<_buryActors.Length;i++)if(_buryActors[i])
            {if(!_buryActors[i].IsAlive||!(_buryActors[i].Cat&&_buryActors[i].Cat.IsBurying))StopBury(i);else{_buryVoices[i].transform.position=_buryActors[i].transform.position;_buryVoices[i].volume=.4f*(ArenaDynamicMusicDirector.Instance?ArenaDynamicMusicDirector.Instance.CombatGain(_buryActors[i].transform.position):1);}}
            for(int i=0;i<8;i++)if(_voices[i]&&_voices[i].isPlaying)_voices[i].volume=_baseVoiceVolumes[i]*(ArenaDynamicMusicDirector.Instance?ArenaDynamicMusicDirector.Instance.CombatGain(_voices[i].transform.position):1);
        }
        public void PlayWallBounce(int id,Vector3 point,int count)
        {
            Play(new HitFeedbackEvent{TargetId=id,Kind=EHitFeedbackKind.WallSlam,Position=point,PhysicalContact=true});
            var source=_voices[(_voice-1)%_voices.Length];source.pitch=Mathf.Clamp(ArenaCombatFeedbackTuning.Current.WallPitch+(count-1)*ArenaCombatFeedbackTuning.Current.WallComboPitchStep,.2f,2.3f);LastPitch=source.pitch;
        }
        private void OnReset(WorldPresentationResetEvent data){foreach(var voice in _voices)if(voice)voice.Stop();if(_localHurtVoice)_localHurtVoice.Stop();for(int i=1;i<_buryVoices.Length;i++)StopBury(i);}
        private void Awake()
        {
            Current=this;
            if(Camera.main&&!FindFirstObjectByType<AudioListener>())Camera.main.gameObject.AddComponent<AudioListener>();
            _body=Synthesize("ProceduralBodyHit",.16f,145,.38f);_chair=Synthesize("ProceduralChairClang",.23f,95,.7f);_wall=Synthesize("ProceduralWallThud",.27f,62,.5f);
            _whoosh=CreateWhoosh();
            _chestnutCrunch=Synthesize("ChestnutStuffCrunch",.11f,740,.85f);_chestnutSkid=Synthesize("ChestnutSkid",.21f,570,.52f);
            _pandaSpin=CreatePandaSpinWind();
            _balloonBoom=Synthesize("ComicBalloonBoom",.28f,62,.85f);_suctionPop=Synthesize("ComicSuctionPop",.13f,360,.16f);_balloonBeep=Synthesize("MagneticWarningBeep",.06f,1200,.02f);
            _catSlap=CreateCatHiss("CatMaodieSlapHiss",.27f,100401);_basketballBounce=CreateBasketballBounce();_roosterSquawk=CreateRoosterSquawk();
            _burp=CreateBurp();_fart=CreateFart();
            _bury=CreateBury();
            _durianPop=CreateDurianPop();
            _bossGlass=CreateBossGlass();
            _pandaGlint=CreatePandaDetail(false);_pandaBubblePop=CreatePandaDetail(true);
            for(int i=1;i<_buryVoices.Length;i++){var node=new GameObject("CatBuryAudio_"+i);node.transform.SetParent(transform,false);var source=node.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=.65f;source.minDistance=3;source.maxDistance=26;source.dopplerLevel=0;_buryVoices[i]=source;}
            _localHurt=CreateLocalHurtClip();
            var hurtNode=new GameObject("LocalHurtAudio2D");hurtNode.transform.SetParent(transform,false);
            _localHurtVoice=hurtNode.AddComponent<AudioSource>();_localHurtVoice.playOnAwake=false;_localHurtVoice.spatialBlend=0f;_localHurtVoice.dopplerLevel=0;
            _emotes[0]=CreateEmoteClip("EmoteLaugh",5001);
            _emotes[1]=CreateEmoteClip("EmoteCry",5002);
            _emotes[2]=CreateEmoteClip("EmoteQuestion",5003);
            _emotes[3]=CreateEmoteClip("EmoteRage",5004);
            _emotes[4]=CreateEmoteClip("EmoteThumbs",5005);
            for(int i=0;i<_voices.Length;i++)
            {
                var node=new GameObject("ImpactAudioVoice"+i);node.transform.SetParent(transform,false);var voice=node.AddComponent<AudioSource>();
                voice.playOnAwake=false;voice.spatialBlend=.65f;voice.minDistance=3;voice.maxDistance=28;voice.rolloffMode=AudioRolloffMode.Linear;voice.dopplerLevel=0;_voices[i]=voice;
            }
        }
        private static AudioClip CreatePandaSpinWind()
        {
            const int rate=22050;var samples=new float[9261];var random=new System.Random(100149);float filtered=0;
            for(int i=0;i<samples.Length;i++){float t=i/(float)rate,u=i/(float)(samples.Length-1);filtered=Mathf.Lerp(filtered,(float)random.NextDouble()*2-1,.12f);float envelope=Mathf.Sqrt(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)));float swish=.35f+.65f*Mathf.Abs(Mathf.Sin(t*Mathf.PI*5.5f));samples[i]=(filtered*.9f+Mathf.Sin(t*Mathf.PI*144)*.17f)*envelope*swish*1.5f;}
            var clip=AudioClip.Create("BossWindmill_HeavyWind",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreateBossGlass()
        {
            const int rate=22050;var samples=new float[6615];var random=new System.Random(100133);for(int i=0;i<samples.Length;i++){float t=i/(float)rate;float noise=(float)random.NextDouble()*2-1;float ring=Mathf.Sin(t*2*Mathf.PI*2540)+Mathf.Sin(t*2*Mathf.PI*3863)*.5f;samples[i]=(ring*.2f+noise*.45f)*Mathf.Exp(-t*27);}
            var clip=AudioClip.Create("BossGlasses_CrackTinkle",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreatePandaDetail(bool pop)
        {
            const int rate=22050;var samples=new float[2646];
            for(int i=0;i<samples.Length;i++){float t=i/(float)rate,frequency=pop?450+1100*Mathf.Exp(-t*42):2100;float wave=Mathf.Sin(t*Mathf.PI*2*frequency)+(pop?0:Mathf.Sin(t*Mathf.PI*2*3290)*.33f);samples[i]=wave*Mathf.Exp(-t*(pop?44:30))*.55f;}
            var clip=AudioClip.Create(pop?"PandaNoseBubble_Pop":"PandaSunglasses_Ding",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreateDurianPop()
        {
            const int rate=22050;var samples=new float[5512];var random=new System.Random(210227);
            for(int i=0;i<samples.Length;i++){float t=i/(float)rate;float pop=Mathf.Sin(Mathf.PI*2*(420*t-2200*t*t))*Mathf.Exp(-t*65)*.8f;float spray=t>.035f?((float)random.NextDouble()*2-1)*Mathf.Exp(-(t-.035f)*17)*.35f:0;samples[i]=Mathf.Clamp(pop+spray,-1,1);}
            var clip=AudioClip.Create("DurianCorkPopAndCartoonSpritz",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }

        private static AudioClip CreateBury()
        {
            const int rate=22050;var samples=new float[33075];var random=new System.Random(10042102);float previous=0;
            for(int i=0;i<samples.Length;i++){float time=i/(float)rate,phase=Mathf.Repeat(time*10,1);float pulse=Mathf.Pow(Mathf.Sin(phase*Mathf.PI),1.7f);float gap=time>.6f&&time<.8f?.12f:1;float noise=(float)(random.NextDouble()*2-1);samples[i]=Mathf.Clamp((noise-previous*.7f)*pulse*gap*.4f,-1,1);previous=noise;}
            var clip=AudioClip.Create("CatLitterScratch_ShShaSha",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreateBurp()
        {
            const int rate=22050;var samples=new float[8820];float phase=0;
            for(int i=0;i<samples.Length;i++){float n=i/(float)samples.Length;phase+=2*Mathf.PI*(135-80*n+Mathf.Sin(n*52)*18)/rate;float rasp=Mathf.Sin(phase)+Mathf.Sin(phase*2.08f)*.35f; samples[i]=rasp*Mathf.Sin(n*Mathf.PI)*Mathf.Exp(-n*2)*.65f;}
            var clip=AudioClip.Create("CartoonBurp",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreateWhoosh()
        {
            const int rate=22050;var samples=new float[(int)(rate*.18f)];var random=new System.Random(3001);float filtered=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)samples.Length;filtered=Mathf.Lerp(filtered,(float)(random.NextDouble()*2-1),.18f+.48f*t);
                samples[i]=(filtered*.75f+Mathf.Sin(i/(float)rate*2*Mathf.PI*(95-40*t))*.16f)*Mathf.Pow(Mathf.Sin(Mathf.PI*t),1.7f);
            }
            var clip=AudioClip.Create("ProceduralPalmWhoosh",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreateLocalHurtClip()
        {
            const int rate=22050;const float dur=.22f;var samples=new float[(int)(rate*dur)];var rng=new System.Random(909);
            float phase=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,n=i/(float)samples.Length;
                float subFreq=Mathf.Lerp(118f,42f,Mathf.Pow(n,.6f));
                phase+=2*Mathf.PI*subFreq/rate;
                float thud=Mathf.Sin(phase)*Mathf.Exp(-n*5.2f)*.82f;
                float slap=(float)(rng.NextDouble()*2-1)*Mathf.Exp(-n*22f)*.55f;
                float attack=Mathf.Min(1f,t/.002f);
                samples[i]=Mathf.Clamp((thud+slap)*attack,-1f,1f);
            }
            var clip=AudioClip.Create("ProceduralLocalHurt",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreateEmoteClip(string name,int emoteId)
        {
            const int rate=22050;float dur=emoteId==5001?.26f:emoteId==5002?.28f:emoteId==5004?.24f:.18f;
            var samples=new float[(int)(rate*dur)];var rnd=new System.Random(emoteId);
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,n=i/(float)samples.Length;
                float env=Mathf.Sin(Mathf.PI*n);
                float sample;
                if(emoteId==5001){float pulse=Mathf.Sin(n*Mathf.PI*3f);float f=520+160*Mathf.Sign(pulse);sample=Mathf.Sin(2*Mathf.PI*f*t)*Mathf.Abs(pulse);}
                else if(emoteId==5002){float f=Mathf.Lerp(560,240,n)+Mathf.Sin(n*26f)*25f;sample=Mathf.Sin(2*Mathf.PI*f*t);}
                else if(emoteId==5003){float f=Mathf.Lerp(360,820,n*n);sample=Mathf.Sin(2*Mathf.PI*f*t);}
                else if(emoteId==5004){sample=((float)(rnd.NextDouble()*2-1)*.65f+Mathf.Sin(2*Mathf.PI*140*t)*.35f);}
                else{float f=n<.5f?520:760;sample=Mathf.Sin(2*Mathf.PI*f*t);}
                samples[i]=Mathf.Clamp(sample*env*.75f,-1,1);
            }
            var clip=AudioClip.Create(name,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private void OnEmote(AnimalEmoteEvent e)
        {
            int id=EmoteArtLibrary.NormalizeEmoteId(e.EmoteId);int idx=id-5001;
            if(idx<0||idx>=_emotes.Length||!_emotes[idx])return;
            var actor=ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor(e.EntityId);
            if(actor&&AnimalVoiceSystem.HasCustomEmoteClip(actor.AnimalConfigId,id)){EmotePlayCount++;return;}
            var t=ArenaCombatFeedbackTuning.Current;
            var source=_voices[_voice++%_voices.Length];source.Stop();
            source.transform.position=actor?actor.transform.position+Vector3.up*.5f:Vector3.zero;
            source.clip=_emotes[idx];source.pitch=1f;SetVolume(source,Mathf.Clamp01(t.ImpactVolume*1.1f));
            EmotePlayCount++;if(t.EnableAudio)source.Play();
        }
        private void OnAttack(AnimalAttackEvent attack)
        {
            var actor=ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor(attack.EntityId);if(!actor)return;
            if(attack.IsWeapon)
            {
                if(actor.AnimalConfigId==1005){var ballVoice=_voices[_voice++%_voices.Length];ballVoice.transform.position=actor.transform.position;ballVoice.clip=_basketballBounce;ballVoice.pitch=1.18f;SetVolume(ballVoice,.26f);if(ArenaCombatFeedbackTuning.Current.EnableAudio)ballVoice.Play();}
                return;
            }
            var t=ArenaCombatFeedbackTuning.Current;float basis=actor.AnimalConfigId==1001?t.PandaWhooshPitch:actor.AnimalConfigId==1003?t.RatWhooshPitch:1;
            var source=_voices[_voice++%_voices.Length];source.Stop();source.transform.position=actor.transform.position+Vector3.up*.2f;
            var customHiss=actor.Cat&&AnimalVoiceSystem.Instance?AnimalVoiceSystem.Instance.PickCustomClip(actor.AnimalConfigId,EVoiceEvent.Hiss):null;source.clip=actor.Cat?(customHiss?customHiss:_catSlap):_whoosh;source.pitch=Mathf.Clamp(basis+Mathf.Max(0,attack.ComboIndex-1)*(actor.Cat?.09f:t.WhooshComboStep),.2f,3);SetVolume(source,actor.Cat?.80f:t.WhooshVolume);
            LastWhooshPitch=source.pitch;WhooshCount++;if(t.EnableAudio&&!(actor.Panda&&actor.HeldItem==null))source.Play();
        }
        private static AudioClip Synthesize(string name,float duration,float frequency,float noiseMix)
        {
            const int rate=22050;var samples=new float[Mathf.CeilToInt(duration*rate)];var random=new System.Random(741);
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;float age=t/duration;float envelope=Mathf.Min(1,t/.002f)*Mathf.Exp(-age*6);
                float wave=Mathf.Sin(2*Mathf.PI*frequency*(t+.025f*(1-Mathf.Exp(-t*35))));
                float noise=(float)(random.NextDouble()*2-1);float metal=Mathf.Sin(t*frequency*2*Mathf.PI*5.73f)*.18f;
                samples[i]=Mathf.Clamp((wave*(1-noiseMix)+noise*noiseMix+metal)*envelope*.85f,-1,1);
            }
            var clip=AudioClip.Create(name,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        internal static AudioClip CreateCatHiss(string name,float duration,int seed)
        {
            const int rate=44100;int count=Mathf.Max(1024,Mathf.CeilToInt(duration*rate));var samples=new float[count];var rng=new System.Random(seed);
            float lp1=0,bp1=0,lp2=0,bp2=0,lp3=0,bp3=0,prevNoise=0,growlPhase=0,smackPhase=0;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)rate,u=i/(float)(count-1);
                float white=(float)(rng.NextDouble()*2-1);
                float hpNoise=white-prevNoise*.82f;prevNoise=white;
                // Formant 1: wide-open angry mouth "HAAH" cavity (1780Hz -> 1260Hz)
                float f1=2f*Mathf.Sin(Mathf.PI*Mathf.Lerp(1780f,1260f,u)/rate);
                float h1=white-lp1-.30f*bp1;bp1+=f1*h1;lp1+=f1*bp1;
                // Formant 2: sharp feline palate/teeth "KH/SH" sibilance (3750Hz -> 4650Hz)
                float f2=2f*Mathf.Sin(Mathf.PI*Mathf.Lerp(3750f,4650f,u)/rate);
                float h2=hpNoise-lp2-.34f*bp2;bp2+=f2*h2;lp2+=f2*bp2;
                // Formant 3: bright breathy "SSS" air jet (6900Hz)
                float f3=2f*Mathf.Sin(Mathf.PI*6900f/rate);
                float h3=hpNoise-lp3-.48f*bp3;bp3+=f3*h3;lp3+=f3*bp3;
                // Angry glottal throat rasp at onset ("KHH-AAA!!") + tiny physical paw snap
                float growlFreq=Mathf.Lerp(215f,132f,Mathf.Clamp01(t/.12f));growlPhase+=2f*Mathf.PI*growlFreq/rate;
                float glottal=Mathf.Sin(growlPhase)+Mathf.Sin(growlPhase*2f)*.45f+Mathf.Sin(growlPhase*3f)*.22f;
                float throatGate=Mathf.Exp(-t*22f);
                float raspMod=1f-.26f*throatGate*(.5f-.5f*Mathf.Sin(growlPhase));
                smackPhase+=2f*Mathf.PI*Mathf.Lerp(540f,190f,Mathf.Clamp01(t/.022f))/rate;
                float spitBurst=(Mathf.Sin(smackPhase)*.35f+bp2*.85f)*Mathf.Min(1f,t/.0025f)*Mathf.Exp(-t*55f);
                float env=Mathf.Min(1f,t/.010f)*(u<.52f?1f:Mathf.Pow(1f-(u-.52f)/.48f,1.55f));
                float hissBody=(bp1*.68f*raspMod+bp2*1.05f+bp3*.58f+glottal*.11f*throatGate)*env;
                float raw=(hissBody+spitBurst*.65f)*1.38f;
                samples[i]=(float)System.Math.Tanh(raw)*.92f;
            }
            var clip=AudioClip.Create(name,count,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreateBasketballBounce()
        {
            const int rate=22050;var samples=new float[4410];float p=0;
            for(int i=0;i<samples.Length;i++){float t=i/(float)rate;float freq=155f+210f*Mathf.Exp(-t*48f);p+=2f*Mathf.PI*freq/rate;float ring=Mathf.Sin(p)+Mathf.Sin(p*2.65f)*.32f;samples[i]=Mathf.Clamp(ring*Mathf.Min(1f,t/.002f)*Mathf.Exp(-t*18f)*.9f,-1f,1f);}
            var clip=AudioClip.Create("RoosterBasketball_Pong",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        private static AudioClip CreateRoosterSquawk()
        {
            const int rate=22050;var samples=new float[5512];var rng=new System.Random(100547);float p=0;
            for(int i=0;i<samples.Length;i++){float t=i/(float)rate,u=i/(float)(samples.Length-1);float freq=Mathf.Lerp(640f,960f,Mathf.Sin(u*Mathf.PI))+Mathf.Sin(t*130f)*95f;p+=2f*Mathf.PI*freq/rate;float squawk=(Mathf.Sin(p)+Mathf.Sin(p*2f)*.55f+Mathf.Sin(p*3f)*.3f)*.55f;float flap=((float)rng.NextDouble()*2-1)*.32f*Mathf.Abs(Mathf.Sin(t*42f));samples[i]=Mathf.Clamp((squawk+flap)*Mathf.Sin(u*Mathf.PI)*Mathf.Exp(-u*1.8f)*1.1f,-1f,1f);}
            var clip=AudioClip.Create("RoosterKick_SquawkFlap",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        public void Play(HitFeedbackEvent hit)
        {
            if(hit.Kind==EHitFeedbackKind.None)return;var tuning=ArenaCombatFeedbackTuning.Current;
            if(hit.Kind==EHitFeedbackKind.HeavyMelee||hit.Kind==EHitFeedbackKind.Weapon||hit.Kind==EHitFeedbackKind.WallSlam||hit.Kind==EHitFeedbackKind.BodySlam)ArenaDynamicMusicDirector.Instance?.NotifyAccent(.35f);
            float pitch=hit.Kind==EHitFeedbackKind.Weapon?tuning.ChairPitch:hit.Kind==EHitFeedbackKind.WallSlam?tuning.WallPitch:
                hit.Kind==EHitFeedbackKind.Item?tuning.ItemPitch:hit.ComboIndex>=3?tuning.ComboPitches.z:hit.ComboIndex==2?tuning.ComboPitches.y:tuning.ComboPitches.x;
            var source=_voices[_voice++%_voices.Length];source.Stop();source.transform.position=hit.Position;source.pitch=Mathf.Clamp(pitch,.2f,3);
            source.clip=hit.Kind==EHitFeedbackKind.WallSlam?_wall:hit.Kind==EHitFeedbackKind.Weapon?_chair:_body;
            SetVolume(source,tuning.ImpactVolume);LastPitch=source.pitch;PlayCount++;
            if(tuning.EnableAudio)
            {
                source.Play();
                var local=ArenaWorld.Instance?ArenaWorld.Instance.LocalPlayer:null;
                if(local&&hit.TargetId==local.EntityId&&_localHurtVoice&&_localHurt)
                {
                    bool heavy=hit.Kind==EHitFeedbackKind.WallSlam||hit.Kind==EHitFeedbackKind.BodySlam||hit.Kind==EHitFeedbackKind.HeavyMelee||hit.Kind==EHitFeedbackKind.Weapon;
                    _localHurtVoice.pitch=heavy?.82f:1.02f;
                    _localHurtVoice.PlayOneShot(_localHurt,Mathf.Clamp01(tuning.ImpactVolume*(heavy?1.45f:1.15f)));
                }
            }
        }
        private static AudioClip CreateFart(){const int rate=22050;var samples=new float[11025];for(int i=0;i<samples.Length;i++){float t=i/(float)rate;float envelope=Mathf.Sin(Mathf.PI*i/samples.Length);samples[i]=Mathf.Sin(t*(170-t*180)*Mathf.PI*2+Mathf.Sin(t*950)*1.6f)*envelope*.55f;}var clip=AudioClip.Create("ShibaComicFart",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;}
        private void OnDestroy(){if(_chestnutCrunch)Destroy(_chestnutCrunch);if(_chestnutSkid)Destroy(_chestnutSkid);if(_pandaSpin)Destroy(_pandaSpin);if(_fart)Destroy(_fart);if(_basketballBounce)Destroy(_basketballBounce);if(_roosterSquawk)Destroy(_roosterSquawk);if(_balloonBoom)Destroy(_balloonBoom);if(_suctionPop)Destroy(_suctionPop);if(_balloonBeep)Destroy(_balloonBeep);if(_catSlap)Destroy(_catSlap);EventBus.Instance.Unsubscribe<BossAccessoryChangedEvent>(OnBoss);if(_bossGlass)Destroy(_bossGlass);if(_pandaGlint)Destroy(_pandaGlint);if(_pandaBubblePop)Destroy(_pandaBubblePop);for(int i=1;i<_buryVoices.Length;i++)StopBury(i);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Unsubscribe<AnimalEmoteEvent>(OnEmote);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnAbility);if(_bury)Destroy(_bury);if(_burp)Destroy(_burp);if(_durianPop)Destroy(_durianPop);if(_body)Destroy(_body);if(_chair)Destroy(_chair);if(_wall)Destroy(_wall);if(_whoosh)Destroy(_whoosh);if(_localHurt)Destroy(_localHurt);for(int i=0;i<_emotes.Length;i++)if(_emotes[i])Destroy(_emotes[i]);}
    }
}
