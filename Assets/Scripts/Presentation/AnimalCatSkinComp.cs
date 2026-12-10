using UnityEngine;
using ArenaAnimals.Combat;
namespace ArenaAnimals.Presentation
{
    public sealed class AnimalCatSkinComp:MonoBehaviour
    {
        private AnimalEntity _owner;private PaperBillboardVisual _paper;private LayeredPaperPartSet _slim,_fat;
        public byte SkinId{get;private set;}
        public LayeredPaperPartSet Parts=>SkinId==1?_fat:_slim;
        public void Initialize(AnimalEntity owner){_owner=owner;_slim=Resources.Load<LayeredPaperPartSet>("CommercialCatParts");_fat=Resources.Load<LayeredPaperPartSet>("CommercialCatFatParts");Apply(0);}
        public void Apply(byte id){id=id==1&&_fat?(byte)1:(byte)0;if(id==SkinId&&_paper&&_paper.CatLayeredParts==Parts)return;SkinId=id;if(!_owner)return;if(!_paper)_paper=_owner.GetComponentInChildren<PaperBillboardVisual>();if(_paper)_paper.SetCatLayeredParts(Parts);_owner.VisualRig.RefreshAnchors();}
        private void LateUpdate(){if(_owner&&(!_paper||_paper.CatLayeredParts!=Parts))Apply(SkinId);}
    }
}
