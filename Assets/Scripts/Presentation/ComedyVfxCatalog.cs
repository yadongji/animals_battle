using System;
using System.Collections.Generic;
using UnityEngine;
namespace ArenaAnimals.Presentation
{
    public enum EComedyVfxSlot { StinkStun,SmellGoodHeal,FlattenSlam,BurpWave,SleepBubble,CatHissSpike,WallBounceSpark,IronStomachGlow,CatBuryLitter,DurianStinkCloud,DurianPullPop }
    public enum EVfxAttachPoint { Head,Mouth,Center,Feet,Back }
    [Serializable] public sealed class VfxCandidate
    {
        public string Name="Paper A";
        public GameObject CustomPrefab;
        public EVfxAttachPoint AttachPoint=EVfxAttachPoint.Head;
        public Vector3 LocalOffset;
        [Min(.05f)]public float Scale=1;
        [Min(.05f)]public float Duration=.8f;
        public Color PaperTint=Color.white;
        [Range(0,1)]public float PaperTintStrength;
    }
    [Serializable] public sealed class ComedyVfxEntry
    {
        public EComedyVfxSlot Slot;
        public List<VfxCandidate> Candidates=new();
        public int ActiveIndex;
    }
    [CreateAssetMenu(menuName="ArenaAnimals/Comedy VFX Catalog")]
    public sealed class ComedyVfxCatalog:ScriptableObject
    {
        public List<ComedyVfxEntry> Slots=new();
        public Material PaperMaterial;
        public Mesh QuadMesh;
        public const int SlotCount=11;
        public Material RainbowMaterial;
        public int RainbowVersion;
        public Texture2D[] FallbackTextures=new Texture2D[SlotCount*3];
        public Texture2D CatLitterMoundTexture;
        public Texture2D BurpBubblesTexture,StinkVomitTexture;
        public int VisualPolishVersion;
        public Material PolishPaperMaterial;
        private static ComedyVfxCatalog _current;
        public static ComedyVfxCatalog Current
        {get{if(!_current){_current=Resources.Load<ComedyVfxCatalog>("ComedyVfxCatalog");if(!_current){_current=CreateInstance<ComedyVfxCatalog>();_current.EnsureDefaults();}}return _current;}}
        public ComedyVfxEntry Find(EComedyVfxSlot slot){for(int i=0;i<Slots.Count;i++)if(Slots[i]!=null&&Slots[i].Slot==slot)return Slots[i];return null;}
        public VfxCandidate Resolve(EComedyVfxSlot slot,int index=-1)
        {var entry=Find(slot);if(entry==null||entry.Candidates.Count==0)return null;return entry.Candidates[Mathf.Clamp(index<0?entry.ActiveIndex:index,0,entry.Candidates.Count-1)];}
        public void EnsureDefaults()
        {
            for(int s=0;s<SlotCount;s++)
            {
                var slot=(EComedyVfxSlot)s;var entry=Find(slot);if(entry!=null)continue;
                entry=new ComedyVfxEntry{Slot=slot};Slots.Add(entry);
                for(int c=0;c<3;c++)entry.Candidates.Add(new VfxCandidate{
                    Name=c==0?"A · 经典漫画":c==1?"B · 夸张膨胀":"C · 抽帧弹跳",
                    AttachPoint=slot==EComedyVfxSlot.FlattenSlam||slot==EComedyVfxSlot.CatBuryLitter||slot==EComedyVfxSlot.DurianStinkCloud?EVfxAttachPoint.Feet:slot==EComedyVfxSlot.BurpWave||slot==EComedyVfxSlot.SleepBubble?EVfxAttachPoint.Mouth:slot==EComedyVfxSlot.IronStomachGlow?EVfxAttachPoint.Center:EVfxAttachPoint.Head,
                    Scale=c==1?1.3f:c==2?.9f:1,Duration=slot==EComedyVfxSlot.DurianStinkCloud?4:slot==EComedyVfxSlot.SleepBubble?2:slot==EComedyVfxSlot.StinkStun?1.2f:slot==EComedyVfxSlot.CatBuryLitter?1.5f:.75f,
                    PaperTint=slot==EComedyVfxSlot.StinkStun?new Color(.42f,.9f,.13f):slot==EComedyVfxSlot.SmellGoodHeal?new Color(1,.65f,.8f):Color.white,
                    PaperTintStrength=slot==EComedyVfxSlot.StinkStun?.72f:slot==EComedyVfxSlot.CatHissSpike?.18f:0});
            }
        }
    }
}
