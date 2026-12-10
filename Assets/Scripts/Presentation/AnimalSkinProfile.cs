using System;
using System.Collections.Generic;
using UnityEngine;
namespace ArenaAnimals.Presentation
{
    [Serializable]public sealed class SlotOverride
    {
        public EComedyVfxSlot Slot;
        public VfxCandidate Candidate=new();
    }
    [CreateAssetMenu(menuName="ArenaAnimals/Animal Skin Profile")]
    public sealed class AnimalSkinProfile:ScriptableObject
    {
        public string SkinId="default",DisplayName="默认皮肤";
        public int AnimalConfigId=1001;
        public Texture2D OverrideBodyTex;
        public FaceExpressionSet OverrideFaces;
        public GameObject Override3DModelPrefab;
        public LayeredPaperPartSet LayeredParts;
        [Min(0)]public float WalkBounceScale=1,SquashScale=1;
        public List<SlotOverride> SlotOverrides=new();
        public VfxCandidate FindOverride(EComedyVfxSlot slot)
        {for(int i=0;i<SlotOverrides.Count;i++)if(SlotOverrides[i]!=null&&SlotOverrides[i].Slot==slot)return SlotOverrides[i].Candidate;return null;}
    }
}
