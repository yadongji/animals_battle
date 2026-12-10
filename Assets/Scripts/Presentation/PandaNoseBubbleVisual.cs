using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    /// <summary>Reads replicated sleep/rest state. All quads are built once; waking only reuses four droplets.</summary>
    [DisallowMultipleComponent]
    public sealed class PandaNoseBubbleVisual : MonoBehaviour
    {
        public Vector2 NoseUV=new(.47f,.40f);
        [Min(.01f)]public float BubbleWidth=.33f,BubbleHeight=.40f,BreathFrequency=.55f,PopDuration=.24f;
        private AnimalEntity _owner;private PaperStandeeRenderer _bubble;private Vector2 _headSize;private Vector3 _nose;
        private readonly PaperStandeeRenderer[] _drops=new PaperStandeeRenderer[4];
        private bool _breathing;private float _popAge=10,_previewRemaining,_suppressedRemaining;
        public bool IsBreathing=>_breathing;public bool IsPopping=>_popAge<PopDuration;
        public int ActiveDropletCount=>IsPopping?4:0;
        public PaperStandeeRenderer Bubble=>_bubble;
        public float BreathScale{get;private set;}
        public void Configure(AnimalEntity owner,Vector2 headSize,Mesh mesh)
        {
            _owner=owner;_headSize=headSize;_nose=new Vector3((NoseUV.x-.5f)*headSize.x,NoseUV.y*headSize.y,-.011f);
            _bubble=Make("PandaNoseBubble",PandaComicTextures.NoseBubble,mesh,BubbleWidth,BubbleHeight);
            for(int i=0;i<4;i++)_drops[i]=Make("NoseBubbleDrop_"+i,PandaComicTextures.BubbleDrop,mesh,.045f,.065f);
            Cancel();
        }
        private PaperStandeeRenderer Make(string name,Texture2D texture,Mesh mesh,float width,float height)
        {
            var node=transform.Find(name);if(!node){node=new GameObject(name).transform;node.SetParent(transform,false);}
            var paper=node.GetComponent<PaperStandeeRenderer>();if(!paper)paper=node.gameObject.AddComponent<PaperStandeeRenderer>();
            paper.PaperMaterial=PandaComicTextures.NotesMaterial;paper.QuadMesh=mesh;paper.Texture=texture;paper.Width=width;paper.Height=height;paper.EnsureGeometry();
            paper.Renderer.shadowCastingMode=ShadowCastingMode.Off;paper.Renderer.receiveShadows=false;return paper;
        }
        private bool Resting=>_owner&&_owner.AnimalConfigId==1001&&_owner.IsAlive&&!_owner.IsCarried&&!_owner.IsRestingSpectator&&(_owner.HasStatus(EAnimalStatus.Sleep)||_owner.IsRestingAtChair);
        internal void Preview(float duration){if(!Resting)_previewRemaining=Mathf.Max(_previewRemaining,duration);}
        internal void ClearPreview(){bool preview=_previewRemaining>0||_suppressedRemaining>0;_previewRemaining=0;_suppressedRemaining=0;if(preview&&!Resting)Cancel();}
        internal void Suppress(float duration){_suppressedRemaining=Mathf.Max(_suppressedRemaining,duration);Cancel();}
        public void TickPresentation(float dt,float clock,Color tint,float flash,Color flashColor)
        {
            if(!_bubble)return;
            _nose=new Vector3((NoseUV.x-.5f)*_headSize.x,NoseUV.y*_headSize.y,-.011f);
            _previewRemaining=Mathf.Max(0,_previewRemaining-dt);_suppressedRemaining=Mathf.Max(0,_suppressedRemaining-dt);
            bool resting=Resting;if(resting)_previewRemaining=0;
            bool show=_suppressedRemaining<=0&&(resting||_previewRemaining>0);
            if(_breathing&&!show&&_suppressedRemaining<=0)
            {
                _popAge=0;var audio=GameEntry.Instance?GameEntry.Instance.GetComponent<ArenaCombatAudio>():null;audio?.PlayPandaDetail(transform.TransformPoint(_nose),true);
            }
            _breathing=show;_bubble.Renderer.enabled=show;
            if(show)
            {
                _popAge=PopDuration;BreathScale=.70f+(1-Mathf.Cos(clock*BreathFrequency*Mathf.PI*2))*.36f;
                _bubble.transform.localPosition=_nose;_bubble.transform.localRotation=Quaternion.Euler(0,0,140);_bubble.transform.localScale=new Vector3(BreathScale,1/BreathScale*.20f+BreathScale*.8f,1);
                _bubble.SetAppearance(_bubble.Texture,Color.white,flash,flashColor);
            }
            else _popAge+=dt;
            for(int i=0;i<4;i++)
            {
                var drop=_drops[i];bool active=!show&&_popAge<PopDuration;drop.Renderer.enabled=active;if(!active)continue;
                float t=_popAge/Mathf.Max(.01f,PopDuration),angle=(35+i*92)*Mathf.Deg2Rad;
                var offset=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*(.035f+t*.20f)+Vector3.down*(t*t*.09f);
                drop.transform.localPosition=_nose+offset;drop.transform.localRotation=Quaternion.Euler(0,0,35+i*92);drop.transform.localScale=Vector3.one*(1-t*.6f);
                var color=Color.white;color.a=1-t;drop.SetAppearance(drop.Texture,color,0,Color.white);
            }
        }
        private void Cancel(){_breathing=false;_popAge=10;if(_bubble)_bubble.Renderer.enabled=false;for(int i=0;i<4;i++)if(_drops[i])_drops[i].Renderer.enabled=false;}
        private void OnDisable()=>Cancel();
    }
}
