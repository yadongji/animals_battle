using System;
using System.IO;
using UnityEngine;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
#if ENABLE_XLUA
using XLua;
#endif
namespace ArenaAnimals.Core
{
    public sealed partial class ArenaWardrobeSystem
    {
#if ENABLE_XLUA
        private LuaFunction _catSkinPrice;
#endif
        private byte _lastSkinSent=255;
        public byte EquippedCatSkin=>_save.catSkinId;public int OwnedCatSkinMask=>_save.catSkinOwnedMask;
        public bool OwnsCatSkin(byte id)=>id==0||(id==1&&(_save.catSkinOwnedMask&2)!=0);
        public int CatSkinPrice(byte id)
        {
            if(id==0)return 0;if(id!=1)return int.MaxValue;
#if ENABLE_XLUA
            if(_catSkinPrice!=null){var values=_catSkinPrice.Call((int)id);if(values.Length>0)return Mathf.Max(0,Convert.ToInt32(values[0]));}
#endif
            return 180;
        }
        public bool TryPurchaseAndEquipCatSkin(byte id)
        {
            if(id>1)return false;int price=CatSkinPrice(id);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PersistencePath));using(var lease=new FileStream(PersistencePath+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                {_save=ReadDisk();if(!OwnsCatSkin(id)){if(_save.coins<price)return false;_save.coins-=price;_save.catSkinOwnedMask|=1<<id;}_save.catSkinId=id;WriteDisk();}
            }
            catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){Reload();Debug.Log("[Wardrobe] Cat skin save deferred: "+e.Message);return false;}
            _lastSkinSent=255;ApplySelection();Publish();return true;
        }
        private void ApplyCatSkinSelection()
        {
            if(_net.IsMultiplayerSession){if(_net.IsConnected&&_lastSkinSent!=EquippedCatSkin&&_net is ICatSkinNetService skins){_lastSkinSent=EquippedCatSkin;skins.PickLobbyCatSkin(EquippedCatSkin);}return;}
            var actor=ArenaWorld.Instance?ArenaWorld.Instance.LocalPlayer:null;if(actor)actor.SetCatSkin(EquippedCatSkin);
        }
    }
}
