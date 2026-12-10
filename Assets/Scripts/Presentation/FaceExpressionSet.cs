using UnityEngine;

namespace ArenaAnimals.Presentation
{
    public enum EFaceExpression { Normal, DriftPanic, AttackOrSmug, ScaredOrLifted, StunOrHurt, Sleep, BuryLitter, Hiss, Burp, Retch, CrushedPeek, HeadacheSquint,WeakStink,Exhausted,LaserHypnosis }
    [CreateAssetMenu(menuName = "ArenaAnimals/Face Expression Set")]
    public sealed class FaceExpressionSet : ScriptableObject
    {
        public Texture2D Normal, DriftPanic, AttackOrSmug, ScaredOrLifted, StunOrHurt, Sleep, BuryLitter;
        public Texture2D Hiss,Burp,Retch,CrushedPeek;
        public Texture2D WeakStink;
        public Texture2D Resolve(EFaceExpression expression)
        {
            var texture = expression switch {
                EFaceExpression.DriftPanic => DriftPanic, EFaceExpression.AttackOrSmug => AttackOrSmug,
                EFaceExpression.ScaredOrLifted => ScaredOrLifted, EFaceExpression.StunOrHurt => StunOrHurt,
                EFaceExpression.Sleep => Sleep, EFaceExpression.BuryLitter=>BuryLitter,EFaceExpression.Hiss=>Hiss,EFaceExpression.Burp=>Burp,EFaceExpression.Retch=>Retch,EFaceExpression.CrushedPeek=>CrushedPeek, _ => Normal };
            if(expression==EFaceExpression.WeakStink)return WeakStink?WeakStink:(StudyDeskPresentationResources.Current?StudyDeskPresentationResources.Current.WeakFace:Normal);
            return texture ? texture : Normal;
        }
    }
}
