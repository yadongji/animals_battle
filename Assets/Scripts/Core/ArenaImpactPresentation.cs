using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Core
{
    // Presentation events only. Neither simulation clock nor physical roots are ever paused.
    public sealed class ArenaImpactPresentation:MonoBehaviour
    {
        private readonly float[] _wallLast=new float[6];private readonly int[] _wallCounts=new int[6];
        private ArenaCombatAudio _audio;
        private void Awake(){_audio=GetComponent<ArenaCombatAudio>();for(int i=0;i<6;i++)_wallLast[i]=-100;}
        private void OnEnable(){EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnAbility);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);}
        private void OnReset(WorldPresentationResetEvent e){for(int i=0;i<6;i++){_wallLast[i]=-100;_wallCounts[i]=0;}}
        private void OnAbility(AnimalAbilityCue e){if(e.Kind==12)PresentWallBounce(e.EntityId,e.Position);}
        public int WallBounceCount(int id)=>id>0&&id<6?_wallCounts[id]:0;
        public void PresentWallBounce(int id,Vector3 position)
        {
            if(id<1||id>=6)return;float now=Time.unscaledTime;
            if(now-_wallLast[id]<.065f)return;
            _wallCounts[id]=now-_wallLast[id]<=ArenaCombatFeedbackTuning.Current.WallComboWindow?_wallCounts[id]+1:1;_wallLast[id]=now;
            _audio?.PlayWallBounce(id,position,_wallCounts[id]);
            EventBus.Instance.Publish(new WallBouncePresentationEvent{EntityId=id,Position=position,Count=_wallCounts[id]});
        }
        private void OnHit(HitFeedbackEvent hit)
        {
            if(hit.Kind==EHitFeedbackKind.None||!hit.HasImpact)return;
            PaperBillboardVisual.PresentHit(hit);
            bool heavy=hit.Kind!=EHitFeedbackKind.LightMelee&&hit.Kind!=EHitFeedbackKind.Item;
            var local=ArenaWorld.Instance?ArenaWorld.Instance.LocalPlayer:null;
            bool localVictim=local&&hit.TargetId==local.EntityId;
            var color=localVictim?new Color(1,.24f,.2f):heavy?new Color(1,.77f,.18f):Color.white;
            GetComponent<CombatParticlePool>()?.Burst(hit.Position,color,ArenaCombatFeedbackTuning.Current.SparkCount*(heavy||localVictim?2:1));
            ArenaVisuals.Ring(hit.Position,heavy?1.35f:.85f,localVictim?new Color(1,.2f,.18f):color,heavy?.26f:.17f);
            if(hit.Kind==EHitFeedbackKind.WallSlam)PresentWallBounce(hit.TargetId,hit.Position);else _audio?.Play(hit);
        }
        private void OnDisable(){EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnAbility);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);}
    }
}
