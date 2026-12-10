using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
namespace ArenaAnimals.Presentation
{
    /// <summary>Four real two-bone limbs. Joint origins stay at the body; the elbow/knee is solved analytically in paper space.</summary>
    public sealed class ArticulatedCatRig:MonoBehaviour
    {
        private LayeredPaperRig _rig;private PaperBillboardVisual _paper;private AnimalEntity _owner;private LayeredPaperPartSet _set;
        private readonly Transform[] _upper=new Transform[4],_lower=new Transform[4];
        private readonly PaperStandeeRenderer[] _lowerArt=new PaperStandeeRenderer[4];
        private readonly float[] _lengthA=new float[4],_lengthB=new float[4];
        private readonly Vector3[] _joints=new Vector3[4],_feet=new Vector3[4];
        private Vector2 _factor,_spine,_spineVelocity;private float _phase,_clock;private bool _configured;
        public bool IsActive=>_configured&&_set&&_set.UseArticulatedCat&&_rig&&_rig.IsActive;
        public float UprightBlend{get;private set;}
        public float TorsoAngle=>UprightBlend*(_set?_set.UprightTorsoAngle:0);
        public Vector3 ShoulderWorld(bool right)=>_rig.Root.TransformPoint(_joints[right?1:0]);
        public Vector3 FootWorld(int index)=>_rig.Root.TransformPoint(_feet[Mathf.Clamp(index,0,3)]);
        public Transform UpperJoint(int index)=>_upper[Mathf.Clamp(index,0,3)];
        public Transform LowerJoint(int index)=>_lower[Mathf.Clamp(index,0,3)];
        public PaperStandeeRenderer LowerRenderer(int index)=>_lowerArt[Mathf.Clamp(index,0,3)];
        private Vector3 Fit(Vector3 p)=>new(p.x*_factor.x,p.y*_factor.y,p.z);
        private LayeredPaperPart Segment(int limb,bool lower)=>limb<2?(lower?_set.CatFrontLower:_set.CatFrontUpper):(lower?_set.CatHindShin:_set.CatHindThigh);
        public void Configure(LayeredPaperRig rig,PaperBillboardVisual paper,LayeredPaperPartSet set)
        {
            _rig=rig;_paper=paper;_set=set;_owner=paper.GetComponentInParent<AnimalEntity>();_configured=set&&set.UseArticulatedCat;
            for(int i=0;i<4;i++)if(_lower[i])_lower[i].gameObject.SetActive(_configured);
            if(!_configured)return;_factor=new Vector2(paper.Width/set.ReferenceSize.x,paper.Height/set.ReferenceSize.y);
            for(int i=0;i<4;i++)
            {
                _upper[i]=i<2?(i==0?rig.ArmL:rig.ArmR):(i==2?rig.LegL:rig.LegR);
                if(!_lower[i]){_lower[i]=new GameObject(i switch{0=>"NearFrontLower",1=>"FarFrontLower",2=>"NearHindShin",_=>"FarHindShin"}).transform;_lower[i].SetParent(_upper[i],false);_lowerArt[i]=new GameObject("Art").AddComponent<PaperStandeeRenderer>();_lowerArt[i].transform.SetParent(_lower[i],false);}
                _lower[i].gameObject.SetActive(true);
                _lengthA[i]=ConfigureSegment(rig.PartRenderer(i+2),Segment(i,false));_lengthB[i]=ConfigureSegment(_lowerArt[i],Segment(i,true),Segment(i,true).Position.z-Segment(i,false).Position.z);
            }
            rig.PartRenderer(1).transform.localPosition=Fit(set.TorsoArtOffset);UprightBlend=0;_spine=_spineVelocity=Vector2.zero;
        }
        private float ConfigureSegment(PaperStandeeRenderer art,LayeredPaperPart part,float depthOffset=0)
        {
            var size=Vector2.Scale(part.Size,_factor);var direction=Vector2.Scale(part.GripUV-part.ShoulderUV,size);var rotation=Quaternion.FromToRotation(new Vector3(direction.x,direction.y,0),Vector3.down);
            art.PaperMaterial=_paper.PaperMaterial;art.QuadMesh=_paper.QuadMesh;art.Texture=part.ResolvedTexture;art.Width=size.x;art.Height=size.y;art.EnsureGeometry();art.transform.localRotation=rotation;
            art.transform.localPosition=rotation*new Vector3((.5f-part.ShoulderUV.x)*size.x,-part.ShoulderUV.y*size.y,0)+Vector3.forward*depthOffset;art.transform.localScale=Vector3.one;
            return Mathf.Max(.05f,direction.magnitude);
        }
        private void Solve(int i,Vector3 shoulder,Vector3 target,float bend)
        {
            _joints[i]=shoulder;var dir=new Vector2(target.x-shoulder.x,target.y-shoulder.y);float a=_lengthA[i],b=_lengthB[i],distance=Mathf.Clamp(dir.magnitude,Mathf.Abs(a-b)+.01f,(a+b)*.985f);dir=dir.sqrMagnitude>.00001f?dir.normalized:Vector2.down;
            float along=(a*a-b*b+distance*distance)/(2*distance),rise=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));var elbow=new Vector2(shoulder.x,shoulder.y)+dir*along+new Vector2(-dir.y,dir.x)*rise*bend;var endpoint=new Vector2(shoulder.x,shoulder.y)+dir*distance;
            Vector3 first=new(elbow.x-shoulder.x,elbow.y-shoulder.y,0),second=new(endpoint.x-elbow.x,endpoint.y-elbow.y,0);
            _upper[i].localPosition=shoulder;_upper[i].localScale=Vector3.one;_upper[i].localRotation=Quaternion.FromToRotation(Vector3.down,first);
            _lower[i].localPosition=Vector3.down*a;_lower[i].localRotation=Quaternion.Inverse(_upper[i].localRotation)*Quaternion.FromToRotation(Vector3.down,second);_lower[i].localScale=Vector3.one;
            _feet[i]=new Vector3(endpoint.x,endpoint.y,shoulder.z);
        }
        internal void TickRig(float dt,float walkPhase,float movement)
        {
            if(!IsActive)return;_clock+=dt;var cat=_owner?_owner.Cat:null;var props=_owner?_owner.ComedyProps:null;
            bool holding=(_owner&&(_owner.HeldItem!=null||_owner.CarriedOpponent))||(props&&(props.PawPose==EPawPose.HeldItem||props.PawPose==EPawPose.Opponent));bool resting=_paper.IsCatRestBallVisible;bool flat=_owner&&_owner.HasStatus(EAnimalStatus.Crushed);
            bool overloaded=cat&&cat.IsOverloaded;
            UprightBlend=Mathf.MoveTowards(UprightBlend,holding&&!resting&&!flat&&!overloaded?1:0,dt*8);bool fast=_rig.SprintLegsVisible;var tuning=CatCombatTuning.Current;
            if(fast){movement=Mathf.Max(movement,.85f);_phase+=dt*8*tuning.SprintLegFrequency;}else _phase=walkPhase*.65f;
            bool weak=_owner&&_owner.StudyStatus&&_owner.StudyStatus.IsWeak;if(weak)movement*=.45f;
            var target=new Vector2(Mathf.Sin(_phase*2)*movement*(fast?.065f:.015f),Mathf.Cos(_phase*2)*movement*(fast?.022f:.008f));
            float step=Mathf.Min(dt,.04f),omega=24;int count=Mathf.Max(1,Mathf.CeilToInt(step*120));float h=step/count;for(int n=0;n<count;n++){_spineVelocity+=(omega*omega*(target-_spine)-2*.55f*omega*_spineVelocity)*h;_spine+=_spineVelocity*h;}
            _rig.Belly.localPosition=Vector3.Lerp(Fit(_set.Belly.Position),Fit(_set.UprightBellyPosition),UprightBlend)+new Vector3(0,_spine.y-(fast?.025f:0)*(1-UprightBlend),0);
            _rig.Belly.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(fast?-4:0,_set.UprightTorsoAngle,UprightBlend));
            float digestion=_paper.IsDigestingVisual?.16f:0;_rig.Belly.localScale=new Vector3(1+_spine.x+digestion,1-_spine.x*.45f+digestion*.7f,1);
            _rig.Head.localPosition=Vector3.Lerp(Fit(_set.Head.Position),Fit(_set.UprightHeadPosition),UprightBlend)+new Vector3(0,_spine.y*.5f-(weak?.06f:0),0);_rig.Head.localRotation=Quaternion.Euler(0,0,weak?-8:Mathf.Sin(_phase)*movement*1.5f);
            _rig.Tail.localPosition=Vector3.Lerp(Fit(_set.Tail.Position),Fit(_set.UprightTailPosition),UprightBlend);_rig.Tail.localScale=Vector3.Lerp(Vector3.one,new Vector3(_set.UprightTailScale.x,_set.UprightTailScale.y,1),UprightBlend);
            float tailSpeed=cat&&cat.IsTrickSmug?17:fast?10:2.3f;_rig.Tail.localRotation=Quaternion.Euler(0,Mathf.Sin(_clock*tailSpeed*.7f)*20*UprightBlend,Mathf.Sin(_clock*tailSpeed)*(UprightBlend>.1f?25:10)*(movement+.25f));
            if(weak)_rig.Belly.localScale=Vector3.Scale(_rig.Belly.localScale,new Vector3(1,.92f,1));
            if(overloaded){_rig.Belly.localPosition=Fit(_set.Belly.Position)+Vector3.down*.14f*_factor.y;_rig.Belly.localRotation=Quaternion.identity;_rig.Belly.localScale=new Vector3(1.15f,.62f,1);_rig.Head.localPosition=Fit(_set.Head.Position)+Vector3.down*.13f*_factor.y;_rig.Tail.localPosition+=Vector3.down*.10f*_factor.y;}
            for(int i=0;i<4;i++)
            {
                var rest=i switch{0=>_set.CatFrontShoulder,1=>_set.CatFarFrontShoulder,2=>_set.CatHindHip,_=>_set.CatFarHindHip};var upright=i switch{0=>_set.UprightShoulderL,1=>_set.UprightShoulderR,2=>_set.UprightLegLPosition,_=>_set.UprightLegRPosition};var shoulder=Vector3.Lerp(Fit(rest),Fit(upright),UprightBlend)+Vector3.up*_spine.y*.5f;
                if(overloaded)shoulder=new Vector3(rest.x*_factor.x,rest.y*_factor.y*.62f,rest.z);
                float wave=Mathf.Sin(_phase+((i==0||i==3)?0:Mathf.PI));float stride=(fast?.38f:.14f)*movement*(i<2?1:1.10f),lift=(fast?.14f:.055f)*movement;float footX=_set.CatFootRestX[i];
                var foot=Fit(new Vector3(Mathf.Lerp(footX,i%2==0?-.18f:.18f,UprightBlend)+wave*stride*(1-UprightBlend*.75f),.018f+Mathf.Max(0,wave)*lift,shoulder.z));foot.z=shoulder.z;
                if(cat&&(cat.IsRunSkidding||cat.IsLaserSkidding))foot.x+=i<2?.18f:-.10f;
                if(cat&&cat.IsOverloaded){foot.x=Fit(rest).x+(i<2?.26f:-.24f);foot.y=.025f*_factor.y;}
                if(cat&&cat.IsKicking&&i>=2){foot=shoulder+new Vector3(.42f,.12f,0);}
                if(_paper.IsBuryLitterPerforming&&i<2)foot=new Vector3(shoulder.x+.12f+Mathf.Sin(_clock*40+i*Mathf.PI)*.15f,(.025f+Mathf.Max(0,Mathf.Cos(_clock*40+i*Mathf.PI))*.06f)*_factor.y,shoulder.z);
                if(i<2&&props&&props.PawPose!=EPawPose.Idle&&props.PawPose!=EPawPose.Hidden)
                {bool reversed=Mathf.Abs(_paper.FlipAngle)>90;var grip=(i==0)^reversed?props.LeftPawWorldPosition:props.RightPawWorldPosition;foot=_rig.Root.InverseTransformPoint(grip);foot.z=shoulder.z;}
                else if(i<2&&_paper.EmptyAttackPoseAge<tuning.SlapPoseDuration&&!holding)
                {int slap=_paper.CatSlapSide<0?0:1;if(i==slap){float t=_paper.EmptyAttackPoseAge/tuning.SlapPoseDuration;foot=shoulder+new Vector3(.35f,t<.3f?Mathf.Lerp(.15f,.60f,t/.3f):Mathf.Lerp(.6f,-.4f,(t-.3f)/.7f),0);}}
                Solve(i,shoulder,foot,i<2?-1:1);
                bool specialFront=i<2&&((props&&props.PawPose!=EPawPose.Idle)||_paper.EmptyAttackPoseAge<tuning.SlapPoseDuration||_paper.IsBuryLitterPerforming);
                if(!specialFront&&!(cat&&cat.IsKicking))
                {
                    // Plant the opaque paw silhouette, never the transparent rotated quad corner.
                    var hull=Segment(i,true).ContactHull;if(hull!=null&&hull.Length>0)
                    {
                        float floor=(.008f+Mathf.Max(0,wave)*lift)*_factor.y;
                        for(int iteration=0;iteration<3;iteration++){var matrix=_rig.Root.worldToLocalMatrix*_lowerArt[i].Renderer.transform.localToWorldMatrix;float min=float.PositiveInfinity;for(int p=0;p<hull.Length;p++)min=Mathf.Min(min,matrix.MultiplyPoint3x4(new Vector3(hull[p].x-.5f,hull[p].y,0)).y);float correction=floor-min;if(Mathf.Abs(correction)<.0005f)break;foot.y+=correction;Solve(i,shoulder,foot,i<2?-1:1);}
                    }
                }
            }
        }
        internal void ApplyAppearance(Color tint,float flash,Color flashColor,float erasure)
        {
            if(!IsActive)return;bool visible=!_paper.IsCatRestBallVisible;
            for(int i=0;i<4;i++){var c=tint;if((i&1)!=0){c.r*=_set.FarLegTint;c.g*=_set.FarLegTint;c.b*=_set.FarLegTint;}var upper=_rig.PartRenderer(i+2);upper.Renderer.enabled=visible;upper.SetLightingCeiling(_set.LightingCeiling);upper.SetAppearance(Segment(i,false).ResolvedTexture,c,flash,flashColor);_lowerArt[i].Renderer.enabled=visible;_lowerArt[i].SetLightingCeiling(_set.LightingCeiling);_lowerArt[i].SetErasure(erasure);_lowerArt[i].SetAppearance(Segment(i,true).ResolvedTexture,c,flash,flashColor);}
        }
        internal void CreateFrozen(Transform parent,Color tint,float erasure)
        {
            if(!IsActive)return;for(int i=0;i<4;i++){var upper=parent.Find(i switch{0=>"ArmL",1=>"ArmR",2=>"LegL",_=>"LegR"});if(!upper)continue;var bone=new GameObject(_lower[i].name).transform;bone.SetParent(upper,false);bone.localPosition=_lower[i].localPosition;bone.localRotation=_lower[i].localRotation;var source=_lowerArt[i];var art=new GameObject("PreservedArt").AddComponent<PaperStandeeRenderer>();art.transform.SetParent(bone,false);art.transform.localPosition=source.transform.localPosition;art.transform.localRotation=source.transform.localRotation;art.PaperMaterial=source.PaperMaterial;art.QuadMesh=source.QuadMesh;art.Width=source.Width;art.Height=source.Height;art.Texture=source.CurrentTexture;art.EnsureGeometry();art.SetLightingCeiling(_set.LightingCeiling);var c=tint;if((i&1)!=0){c.r*=_set.FarLegTint;c.g*=_set.FarLegTint;c.b*=_set.FarLegTint;}art.SetAppearance(source.CurrentTexture,c,0,Color.white);art.SetErasure(erasure);}
        }
        internal static void RelaxFrozenForelimbs(Transform pose,LayeredPaperPartSet set,Vector2 factor)
        {
            var torso=pose.Find("Belly");bool upright=torso&&Mathf.Abs(Mathf.DeltaAngle(0,torso.localEulerAngles.z))>40;
            for(int i=0;i<2;i++){var arm=pose.Find(i==0?"ArmL":"ArmR");if(!arm)continue;var p=upright?(i==0?set.UprightShoulderL:set.UprightShoulderR):(i==0?set.CatFrontShoulder:set.CatFarFrontShoulder);arm.localPosition=new Vector3(p.x*factor.x,p.y*factor.y,p.z);arm.localRotation=Quaternion.Euler(0,0,i==0?-12:14);arm.localScale=Vector3.one;var lower=arm.Find(i==0?"NearFrontLower":"FarFrontLower");if(lower){float length=Vector2.Scale(set.CatFrontUpper.GripUV-set.CatFrontUpper.ShoulderUV,Vector2.Scale(set.CatFrontUpper.Size,factor)).magnitude;lower.localPosition=Vector3.down*length;lower.localRotation=Quaternion.Euler(0,0,-20);}}
        }
    }
}


