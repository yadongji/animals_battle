using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public sealed class DeskHairdryerVent:MonoBehaviour
    {
        private readonly LineRenderer[] _wind=new LineRenderer[3];private readonly Vector3[][] _points={new Vector3[33],new Vector3[33],new Vector3[33]};
        public int LiftedCount{get;private set;}
        public void Build()
        {
            ArenaVisuals.Primitive("RetroDryerBody",PrimitiveType.Cylinder,transform,new Vector3(0,.27f,0),new Vector3(2.2f,.27f,2.2f),new Color(.82f,.44f,.24f));
            ArenaVisuals.Primitive("UpwardNozzle",PrimitiveType.Cylinder,transform,new Vector3(0,.57f,0),new Vector3(1.4f,.15f,1.4f),new Color(.2f,.3f,.38f));
            ArenaVisuals.Primitive("DryerHandle",PrimitiveType.Cube,transform,new Vector3(1.05f,.15f,0),new Vector3(1.2f,.25f,.4f),new Color(.88f,.7f,.48f));
            for(int i=0;i<3;i++){_wind[i]=ArenaVisuals.Line("ComicUpdraft",transform,new Color(.86f,.97f,1,.5f),.055f);_wind[i].positionCount=33;}
        }
        public float HoverHeight(AnimalEntity actor)=>StudyDeskTuning.Current.VentHeight/Mathf.Sqrt(Mathf.Max(.5f,actor.Mass))*(actor.HasStatus(EAnimalStatus.Crushed)?StudyDeskTuning.Current.VentPancakeMultiplier:1);
        public void TickPhysics(float dt)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat)return;var t=StudyDeskTuning.Current;LiftedCount=0;
            foreach(var actor in ArenaWorld.Instance.Animals)
            {
                if(!actor||!actor.IsAlive||actor.IsCarried)continue;var offset=actor.Body.position-transform.position;
                if(offset.x*offset.x+offset.z*offset.z>t.VentRadius*t.VentRadius)continue;
                float height=HoverHeight(actor);if(offset.y>height+2.5f)continue;
                var velocity=actor.Body.linearVelocity;float speed=t.VentUpSpeed/Mathf.Sqrt(Mathf.Max(.5f,actor.Mass))*(actor.HasStatus(EAnimalStatus.Crushed)?t.VentPancakeMultiplier:1);
                float desired=Mathf.Clamp((height-offset.y)*4,-2,speed);velocity.y=Mathf.MoveTowards(velocity.y,desired,t.VentAcceleration*dt);
                float swirl=actor.HasStatus(EAnimalStatus.Crushed)?.7f:.2f;velocity.x+=Mathf.Sin(Time.time*2+actor.EntityId)*swirl*dt;velocity.z+=Mathf.Cos(Time.time*2+actor.EntityId)*swirl*dt;
                actor.Body.linearVelocity=velocity;LiftedCount++;
            }
        }
        public void TickPresentation(float clock)
        {
            for(int i=0;i<3;i++){if(!_wind[i])continue;for(int n=0;n<33;n++){float h=n/32f,angle=h*Mathf.PI*5-clock*3+i*Mathf.PI*2/3;float r=.5f+h*.65f;_points[i][n]=transform.position+new Vector3(Mathf.Cos(angle)*r,.65f+h*5,Mathf.Sin(angle)*r);}_wind[i].SetPositions(_points[i]);}
        }
        private void FixedUpdate()=>TickPhysics(Time.fixedDeltaTime);
        private void Update()=>TickPresentation(ArenaAnimals.Presentation.ComedyLabController.PreviewTime);
    }
}
