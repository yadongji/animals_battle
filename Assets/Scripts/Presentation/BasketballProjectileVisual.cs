using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
namespace ArenaAnimals.Presentation
{
    // One visual per prewarmed world slot. No materials, arrays or objects are rented per shot.
    public sealed class BasketballProjectileVisual:MonoBehaviour
    {
        private Transform _ball;private LineRenderer _trail;
        public void Initialize()
        {
            var node=GameObject.CreatePrimitive(PrimitiveType.Sphere);node.name="BasketballProjectile_VisualOnly";node.transform.SetParent(transform,false);ArenaSceneLayers.StampInteractable(node);
            var col=node.GetComponent<Collider>();col.enabled=false;Destroy(col);node.GetComponent<Renderer>().sharedMaterial=BasketballWeapon.GetBasketballMaterial();_ball=node.transform;
            _trail=ArenaVisuals.Line("Basketball_OrangeTrail",transform,new Color(1,.35f,.04f,.8f),.12f);ArenaSceneLayers.StampInteractable(_trail.gameObject);_trail.positionCount=6;_ball.gameObject.SetActive(false);_trail.gameObject.SetActive(false);
        }
        public void TickPresentation(ActivePropSnapshot s)
        {
            bool visible=s.Kind>=20&&s.Kind<=26;if(_ball.gameObject.activeSelf!=visible)_ball.gameObject.SetActive(visible);
            bool trail=visible;if(_trail.gameObject.activeSelf!=trail)_trail.gameObject.SetActive(trail);if(!visible)return;
            bool big=s.Kind>=21&&s.Kind<=25;float scale=big?.94f:.74f;
            _ball.position=s.Position;_ball.localScale=Vector3.one*scale;_ball.localRotation=Quaternion.Euler(s.Age*620,s.Age*170,0);
            if(!trail)return;var color=s.Kind==23?new Color(1,.83f,.12f,.95f):s.Kind==24||s.Kind==25||s.Kind==26?new Color(1,.62f,.14f,.85f):new Color(1,.28f,.03f,.78f);_trail.startColor=color;color.a=0;_trail.endColor=color;
            for(int i=0;i<6;i++)_trail.SetPosition(i,s.Position-s.Direction*(i*.22f)+Vector3.up*Mathf.Sin(s.Age*30-i)*.025f);
        }
    }
}
