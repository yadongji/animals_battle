using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    // Seven prewarmed lines per dog; no transient rings, materials, meshes or text.
    public sealed class ShibaPouncePresentation:MonoBehaviour
    {
        private AnimalEntity _owner;private readonly LineRenderer[] _lines=new LineRenderer[7];
        private byte _phase;private float _dust;private Vector3 _dustAt;
        public void Initialize(AnimalEntity owner)
        {
            _owner=owner;for(int i=0;i<_lines.Length;i++){_lines[i]=ArenaVisuals.Line("ShibaPounce_Reused_"+i,transform,new Color(1,.93f,.78f,.8f),i<3?.055f:.08f);_lines[i].positionCount=i<3?3:13;_lines[i].enabled=false;}
        }
        private void LateUpdate()=>TickPresentation(Time.deltaTime,Time.unscaledTime);
        internal void TickPresentation(float dt,float clock)
        {
            if(!_owner||!_owner.Beetle)return;var b=_owner.Beetle;byte phase=b.PouncePhase;
            if(phase!=_phase){if(phase==2||phase==3){_dust=.32f;_dustAt=_owner.transform.position;_dustAt.y=.035f;}_phase=phase;}
            _dust=Mathf.Max(0,_dust-dt);var forward=b.PounceDirection;var side=Vector3.Cross(Vector3.up,forward);
            for(int i=0;i<_lines.Length;i++)
            {
                var line=_lines[i];bool visible=i<3?phase==2:_dust>0;line.enabled=visible;if(!visible)continue;
                if(i<3){var start=_owner.transform.position+Vector3.up*(.05f+i*.19f)+side*((i-1)*.22f);for(int j=0;j<3;j++)line.SetPosition(j,start-forward*(j*.32f+Mathf.Repeat(clock*9+i*.2f,.3f)));}
                else{float age=1-_dust/.32f;line.startColor=line.endColor=new Color(1,.96f,.86f,(1-age)*.75f);float angle=(i-3)*Mathf.PI*.5f;var center=_dustAt+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(age*.65f+.15f);for(int j=0;j<13;j++){float a=j*Mathf.PI/6;line.SetPosition(j,center+new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.5f,0)*(.07f+age*.12f));}}
            }
        }
    }
}
