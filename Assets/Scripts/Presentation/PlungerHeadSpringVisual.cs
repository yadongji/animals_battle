using UnityEngine;
using ArenaAnimals.Config;
namespace ArenaAnimals.Presentation
{
    /// <summary>The cup follows the head rigidly. Only the cached handle pivot bends.</summary>
    public sealed class PlungerHeadSpringVisual:MonoBehaviour
    {
        private Transform _pivot;private Vector3 _previousVelocity;private Vector2 _angle,_speed;private bool _primed;
        public Vector2 HandleAngles=>_angle;
        public Transform HandlePivot=>_pivot;
        public void Initialize(){if(!_pivot)_pivot=transform.Find("HandleSpringPivot");}
        public void ResetSpring(){_previousVelocity=Vector3.zero;_angle=_speed=Vector2.zero;_primed=false;if(_pivot)_pivot.localRotation=Quaternion.identity;}
        internal void TickSpring(float dt,Vector3 worldVelocity)
        {
            if(!_pivot||dt<=0)return;dt=Mathf.Min(dt,.05f);var tuning=ChaosPropTuning.Current;
            worldVelocity.y=0;var acceleration=_primed?(worldVelocity-_previousVelocity)/dt:Vector3.zero;_previousVelocity=worldVelocity;_primed=true;
            var lag=transform.InverseTransformDirection(-worldVelocity*tuning.HandleVelocityGain-acceleration*tuning.HandleAccelerationGain);
            var target=Vector2.ClampMagnitude(new Vector2(lag.z,-lag.x),tuning.HandleMaxLean);
            float omega=2*Mathf.PI*tuning.HandleSpringFrequency;int steps=Mathf.Max(1,Mathf.CeilToInt(dt*120));float step=dt/steps;
            for(int i=0;i<steps;i++){_speed+=(omega*omega*(target-_angle)-2*tuning.HandleSpringDamping*omega*_speed)*step;_angle+=_speed*step;_angle=Vector2.ClampMagnitude(_angle,tuning.HandleMaxLean);}
            _pivot.localRotation=Quaternion.Euler(_angle.x,0,_angle.y);
        }
    }
}
