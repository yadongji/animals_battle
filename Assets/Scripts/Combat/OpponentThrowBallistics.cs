using UnityEngine;
using ArenaAnimals.Config;

namespace ArenaAnimals.Combat
{
    public struct OpponentThrowSolution
    {
        public Vector3 Origin, Velocity, LandingPoint;
        public float Distance, FlightDuration;
        public Vector3 PositionAt(float time) => Origin + Velocity * time + .5f * Physics.gravity * time * time;
    }

    public static class OpponentThrowBallistics
    {
        public static float Distance(float throwPower, float targetMass)
        {
            var tuning = ConfigTables.Tuning;
            return Mathf.Clamp(throwPower / Mathf.Max(.5f, targetMass), tuning.MinThrowDist, tuning.MaxThrowDist);
        }

        public static OpponentThrowSolution Solve(AnimalEntity thrower, AnimalEntity target, Vector3 origin, Vector3 direction)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (direction.sqrMagnitude < .001f) direction = thrower.transform.forward;
            float distance = DistanceFor(thrower,target);
            float lift = ConfigTables.Tuning.OpponentThrowLift;
            float gravity = Mathf.Max(.01f, -Physics.gravity.y);
            float landingHeight = target.StandingHeight;
            float flight = (lift + Mathf.Sqrt(Mathf.Max(.01f, lift * lift + 2f * gravity * (origin.y - landingHeight)))) / gravity;
            flight = Mathf.Max(.05f, flight);
            return new OpponentThrowSolution {
                Origin = origin, Velocity = direction * (distance / flight) + Vector3.up * lift,
                Distance = distance, FlightDuration = flight,
                LandingPoint = new Vector3(origin.x + direction.x * distance, landingHeight, origin.z + direction.z * distance)
            };
        }
        public static float DistanceFor(AnimalEntity thrower,AnimalEntity target)=>thrower.Roguelike&&thrower.Roguelike.ThrowDistanceOverride>0
            ?Mathf.Clamp(thrower.Roguelike.ThrowDistanceOverride,ConfigTables.Tuning.MinThrowDist,ConfigTables.Tuning.MaxThrowDist):Distance(thrower.ThrowPower,target.Mass);
    }
}
