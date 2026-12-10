using UnityEngine;
using ArenaAnimals.Config;
namespace ArenaAnimals.Presentation
{
    /// <summary>Cached complete curled-cat sprite; only the visual is replaced while existing rest flags stay authoritative.</summary>
    public sealed class CatRestBallVisual:MonoBehaviour
    {
        private PaperBillboardVisual _paper;private LayeredPaperPartSet _parts;private PaperStandeeRenderer _standee;private ArenaAnimals.Combat.AnimalEntity _owner;private float _clock,_foot;
        public bool IsVisible=>_standee&&_standee.Renderer&&_standee.Renderer.enabled;
        public PaperStandeeRenderer Standee=>_standee;
        public float Width=>_standee?_standee.Width:0;
        public float Height=>_standee?_standee.Height:0;
        public void Configure(PaperBillboardVisual paper,LayeredPaperPartSet parts)
        {
            _paper=paper;if(_parts==parts&&_standee)return;_owner=paper.GetComponentInParent<ArenaAnimals.Combat.AnimalEntity>();_parts=parts;if(!parts||!parts.RestBallTexture){SetResting(false);return;}
            if(!_standee){var node=new GameObject("CatCurledRestBall_Pooled");node.transform.SetParent(paper.FlipRoot,false);_standee=node.AddComponent<PaperStandeeRenderer>();}
            _standee.PaperMaterial=paper.PaperMaterial;_standee.QuadMesh=paper.QuadMesh;_standee.Texture=parts.RestBallTexture;_standee.Width=parts.RestBallSize.x*paper.Width/parts.ReferenceSize.x;_standee.Height=parts.RestBallSize.y*paper.Height/parts.ReferenceSize.y;_standee.EnsureGeometry();_standee.SetLightingCeiling(parts.LightingCeiling);_standee.SetAppearance(parts.RestBallTexture,Color.white,0,Color.white);_standee.Renderer.enabled=false;_foot=_standee.Height*parts.RestBallBottomUV;
        }
        public void SetResting(bool resting)
        {
            if(!_standee)return;_standee.Renderer.enabled=resting&&_parts&&_parts.RestBallTexture;
            if(!resting){_clock=0;return;}
        }
        public void TickBreathing(float dt)
        {
            if(!IsVisible)return;_clock+=dt;var tuning=CatCombatTuning.Current;float breath=Mathf.Sin(_clock*tuning.RestBallBreathFrequency*Mathf.PI*2)*tuning.RestBallBreathAmount;
            _standee.transform.localScale=new Vector3(1-breath*.35f,1+breath,1);_standee.transform.localPosition=new Vector3(0,-_foot*(1+breath),-.018f);_standee.SetErasure(_owner&&_owner.Stains?_owner.Stains.EraseAmount:0);_standee.SetAppearance(_parts.RestBallTexture,_paper.CurrentBodyTint,_paper.CurrentFlash,_paper.HitFlashColor);
        }
    }
}
