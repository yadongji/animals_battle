using UnityEngine;
#if ENABLE_MIRROR
using Mirror;
#endif
namespace ArenaAnimals.Network
{
    [System.Serializable]public struct ActivePropSnapshot
    {
        public int RuntimeId,ItemId,OwnerId;public byte Kind;
        public Vector3 Position,Direction;public Quaternion Rotation;public float Remaining,Age;
    }
    // Bounded value storage: no new arrays per snapshot. The compact Mirror codec
    // sends only Count live entries, never the unused slots.
    [System.Serializable]public struct ActivePropSet
    {
        public byte Count;
        public ActivePropSnapshot S0,S1,S2,S3,S4,S5,S6,S7,S8,S9,S10,S11,S12,S13,S14,S15,S16,S17,S18,S19,S20,S21,S22,S23,S24,S25,S26,S27,S28,S29,S30,S31;
        public ActivePropSnapshot Get(int index)=>index switch{0=>S0,1=>S1,2=>S2,3=>S3,4=>S4,5=>S5,6=>S6,7=>S7,8=>S8,9=>S9,10=>S10,11=>S11,12=>S12,13=>S13,14=>S14,15=>S15,16=>S16,17=>S17,18=>S18,19=>S19,20=>S20,21=>S21,22=>S22,23=>S23,24=>S24,25=>S25,26=>S26,27=>S27,28=>S28,29=>S29,30=>S30,31=>S31,_=>default};
        public void Set(int index,ActivePropSnapshot s){switch(index){case 0:S0=s;break;case 1:S1=s;break;case 2:S2=s;break;case 3:S3=s;break;case 4:S4=s;break;case 5:S5=s;break;case 6:S6=s;break;case 7:S7=s;break;case 8:S8=s;break;case 9:S9=s;break;case 10:S10=s;break;case 11:S11=s;break;case 12:S12=s;break;case 13:S13=s;break;case 14:S14=s;break;case 15:S15=s;break;case 16:S16=s;break;case 17:S17=s;break;case 18:S18=s;break;case 19:S19=s;break;case 20:S20=s;break;case 21:S21=s;break;case 22:S22=s;break;case 23:S23=s;break;case 24:S24=s;break;case 25:S25=s;break;case 26:S26=s;break;case 27:S27=s;break;case 28:S28=s;break;case 29:S29=s;break;case 30:S30=s;break;case 31:S31=s;break;}}
    }
#if ENABLE_MIRROR
    public static class ActivePropSnapshotCodec
    {
        public static void WriteActivePropSet(this Mirror.NetworkWriter w,ActivePropSet set)
        {w.WriteByte(set.Count);for(int i=0;i<set.Count;i++){var s=set.Get(i);w.WriteInt(s.RuntimeId);w.WriteInt(s.ItemId);w.WriteInt(s.OwnerId);w.WriteByte(s.Kind);w.WriteVector3(s.Position);w.WriteVector3(s.Direction);w.WriteQuaternion(s.Rotation);w.WriteFloat(s.Remaining);w.WriteFloat(s.Age);}}
        public static ActivePropSet ReadActivePropSet(this Mirror.NetworkReader r)
        {var set=new ActivePropSet{Count=r.ReadByte()};if(set.Count>32)throw new System.IO.InvalidDataException("Invalid active prop count");for(int i=0;i<set.Count;i++)set.Set(i,new ActivePropSnapshot{RuntimeId=r.ReadInt(),ItemId=r.ReadInt(),OwnerId=r.ReadInt(),Kind=r.ReadByte(),Position=r.ReadVector3(),Direction=r.ReadVector3(),Rotation=r.ReadQuaternion(),Remaining=r.ReadFloat(),Age=r.ReadFloat()});return set;}
    }
#endif
}
