using System;
using System.Runtime.InteropServices;
namespace ArenaAnimals.Network
{
    public enum ECosmeticSlot:byte {HeadTopSlot,FaceEyeSlot,NeckCollarSlot,BackPropSlot}
    /// <summary>Exactly four wire bytes. Low six bits select art; upper two bits retain round damage.</summary>
    [Serializable,StructLayout(LayoutKind.Sequential,Pack=1)]
    public struct CosmeticLoadout:IEquatable<CosmeticLoadout>
    {
        public byte HeadTopSlot,FaceEyeSlot,NeckCollarSlot,BackPropSlot;
        public byte Get(ECosmeticSlot slot)=>slot switch{ECosmeticSlot.HeadTopSlot=>HeadTopSlot,ECosmeticSlot.FaceEyeSlot=>FaceEyeSlot,ECosmeticSlot.NeckCollarSlot=>NeckCollarSlot,_=>BackPropSlot};
        public void Set(ECosmeticSlot slot,byte value){switch(slot){case ECosmeticSlot.HeadTopSlot:HeadTopSlot=value;break;case ECosmeticSlot.FaceEyeSlot:FaceEyeSlot=value;break;case ECosmeticSlot.NeckCollarSlot:NeckCollarSlot=value;break;default:BackPropSlot=value;break;}}
        public static byte Id(byte value)=>(byte)(value&63);
        public static byte Damage(byte value)=>(byte)(value>>6);
        public CosmeticLoadout Selection=>new(){HeadTopSlot=Id(HeadTopSlot),FaceEyeSlot=Id(FaceEyeSlot),NeckCollarSlot=Id(NeckCollarSlot),BackPropSlot=Id(BackPropSlot)};
        public bool IsValidSelection=>HeadTopSlot<=4&&FaceEyeSlot<=2&&NeckCollarSlot<=2&&BackPropSlot<=2;
        public uint Packed=>(uint)(HeadTopSlot|FaceEyeSlot<<8|NeckCollarSlot<<16|BackPropSlot<<24);
        public static CosmeticLoadout FromPacked(uint value)=>new(){HeadTopSlot=(byte)value,FaceEyeSlot=(byte)(value>>8),NeckCollarSlot=(byte)(value>>16),BackPropSlot=(byte)(value>>24)};
        public bool Equals(CosmeticLoadout other)=>Packed==other.Packed;
        public override bool Equals(object other)=>other is CosmeticLoadout value&&Equals(value);
        public override int GetHashCode()=>unchecked((int)Packed);
    }
}
