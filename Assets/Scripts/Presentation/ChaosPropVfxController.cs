using UnityEngine;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    public sealed class ChaosPropVfxController:MonoBehaviour
    {
        private sealed class Cloud{public Transform Root;public readonly Transform[] Puffs=new Transform[8];public Vector3 Position;public float Age=2;}
        private readonly Cloud[] _clouds=new Cloud[4];private int _next;
        public int ExplosionCount{get;private set;}
        private void Awake(){for(int c=0;c<_clouds.Length;c++){var cloud=new Cloud{Root=new GameObject("BalloonComicBlastPool_"+c).transform};cloud.Root.SetParent(transform,false);for(int p=0;p<8;p++)cloud.Puffs[p]=ChaosPropGeometry.Ellipsoid("CloudPuff",cloud.Root,Vector3.zero,Vector3.one,p%2==0?Color.white:new Color(1,.8f,.25f));cloud.Root.gameObject.SetActive(false);_clouds[c]=cloud;}}
        private void OnEnable()=>EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        private void OnDisable()=>EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);
        private void OnCue(AnimalAbilityCue e)
        {if(e.Kind!=40)return;var c=_clouds[_next++%_clouds.Length];c.Position=e.Position;c.Age=0;c.Root.gameObject.SetActive(true);c.Root.position=e.Position;ExplosionCount++;EventBus.Instance.Publish(new PaperImpactEvent{EntityId=e.EntityId,Position=e.Position,Duration=.13f,Amplitude=.16f});}
        private void Update()=>TickPresentation(Time.deltaTime);
        internal void TickPresentation(float dt)
        {
            for(int i=0;i<_clouds.Length;i++){var c=_clouds[i];if(c.Age>=.65f)continue;c.Age+=dt;if(c.Age>=.65f){c.Root.gameObject.SetActive(false);continue;}
                float t=c.Age/.65f;for(int p=0;p<8;p++){float a=p*Mathf.PI*.25f;var node=c.Puffs[p];node.localPosition=new Vector3(Mathf.Cos(a),.3f+Mathf.Sin(t*Mathf.PI)*.6f,Mathf.Sin(a))*(.3f+t*2.4f);node.localScale=Vector3.one*(.2f+Mathf.Sin(t*Mathf.PI)*.9f)*(1-t*.4f);}}
        }
    }
}
