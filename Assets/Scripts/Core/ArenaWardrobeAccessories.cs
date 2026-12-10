using System;
using System.IO;
using UnityEngine;
using ArenaAnimals.Network;
#if ENABLE_XLUA
using XLua;
#endif
namespace ArenaAnimals.Core
{
    public sealed partial class ArenaWardrobeSystem
    {
        private uint _lastCosmeticsSent=uint.MaxValue;
        public CosmeticLoadout EquippedCosmetics=>new(){HeadTopSlot=_save.hatId,FaceEyeSlot=_save.eyeId,NeckCollarSlot=_save.neckId,BackPropSlot=_save.backId};
#if ENABLE_XLUA
        private LuaFunction _accessoryPrice;
#endif
        public int AccessoryOwnedMask(ECosmeticSlot slot)=>slot switch{ECosmeticSlot.HeadTopSlot=>OwnedMask,ECosmeticSlot.FaceEyeSlot=>_save.eyeOwnedMask,ECosmeticSlot.NeckCollarSlot=>_save.neckOwnedMask,_=>_save.backOwnedMask};
        public bool OwnsAccessory(ECosmeticSlot slot,byte id)=>id==0||(id<=(slot==ECosmeticSlot.HeadTopSlot?4:2)&&(AccessoryOwnedMask(slot)&(1<<id))!=0);
        public int AccessoryPrice(ECosmeticSlot slot,byte id)
        {
            if(slot==ECosmeticSlot.HeadTopSlot)return Price(id);if(id>2)return int.MaxValue;if(id<=1)return 0;
#if ENABLE_XLUA
            if(_accessoryPrice!=null){var values=_accessoryPrice.Call((int)slot,(int)id);if(values.Length>0)return Mathf.Max(0,Convert.ToInt32(values[0]));}
#endif
            return slot==ECosmeticSlot.FaceEyeSlot?180:slot==ECosmeticSlot.NeckCollarSlot?160:220;
        }
        public bool TryPurchaseAndEquipAccessory(ECosmeticSlot slot,byte id)
        {
            if((int)slot>3||id>(slot==ECosmeticSlot.HeadTopSlot?4:2))return false;
            if(slot==ECosmeticSlot.HeadTopSlot)return TryPurchaseAndEquip(id);
            int price=AccessoryPrice(slot,id);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PersistencePath));using(var lease=new FileStream(PersistencePath+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                {
                    _save=ReadDisk();int mask=AccessoryOwnedMask(slot);if(!OwnsAccessory(slot,id)){if(_save.coins<price)return false;_save.coins-=price;mask|=1<<id;}
                    if(slot==ECosmeticSlot.FaceEyeSlot){_save.eyeId=id;_save.eyeOwnedMask=mask;}else if(slot==ECosmeticSlot.NeckCollarSlot){_save.neckId=id;_save.neckOwnedMask=mask;}else{_save.backId=id;_save.backOwnedMask=mask;}WriteDisk();
                }
            }
            catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){Reload();Debug.Log("[Wardrobe] Accessory purchase deferred: "+e.Message);return false;}
            _lastCosmeticsSent=uint.MaxValue;ApplySelection();Publish();return true;
        }
        private static void MigrateAccessories(ArenaWardrobeSave data)
        {
            data.version=3;data.eyeOwnedMask=(data.eyeOwnedMask&6)|2;data.neckOwnedMask=(data.neckOwnedMask&6)|2;data.backOwnedMask=(data.backOwnedMask&6)|2;
            if(data.eyeId>2||(data.eyeId>0&&(data.eyeOwnedMask&(1<<data.eyeId))==0))data.eyeId=0;
            if(data.neckId>2||(data.neckId>0&&(data.neckOwnedMask&(1<<data.neckId))==0))data.neckId=0;
            if(data.backId>2||(data.backId>0&&(data.backOwnedMask&(1<<data.backId))==0))data.backId=0;
        }
    }
}
