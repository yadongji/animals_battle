using System;
using System.IO;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
#if ENABLE_XLUA
using XLua;
#endif
namespace ArenaAnimals.Core
{
    public struct WardrobeChangedEvent{public int Balance,Reward;public byte HatId,CatSkinId;}
    [Serializable]public sealed class ArenaWardrobeSave
    {public int version=3,coins,ownedMask=2,catSkinOwnedMask;public int eyeOwnedMask=2,neckOwnedMask=2,backOwnedMask=2;public byte eyeId,neckId,backId;public byte hatId,catSkinId;public string[] receipts=Array.Empty<string>();}
    /// <summary>Local atomic persistence and event bridge. Prices/rewards live in UI_Wardrobe.lua.</summary>
    public sealed partial class ArenaWardrobeSystem:MonoBehaviour
    {
        public static ArenaWardrobeSystem Instance{get;private set;}
        public int Balance=>_save.coins;public int OwnedMask=>_save.ownedMask;public byte EquippedHat=>_save.hatId;
        public int EarnedThisMatch{get;private set;}public string PersistencePath{get;private set;}
        private ArenaWardrobeSave _save=new();private INetService _net;private string _temporary,_receipt;private bool _inMatch,_rewarded;private byte _lastSent=255;
#if ENABLE_XLUA
        private LuaFunction _price,_reward;
#endif
        public void Initialize()
        {
            Instance=this;_net=GameEntry.Instance.NetService;PersistencePath=Path.Combine(Application.persistentDataPath,"arena_wardrobe.json");
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-arenaWardrobeTestPath");int achievement=Array.IndexOf(args,"-arenaAchievementTestPath");
            if(at>=0&&at+1<args.Length)PersistencePath=Path.GetFullPath(args[at+1]);else if(achievement>=0&&achievement+1<args.Length)PersistencePath=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[achievement+1])),"arena_wardrobe.json");
            _temporary=PersistencePath+".writing-"+Guid.NewGuid().ToString("N");_receipt=Guid.NewGuid().ToString("N");Reload();
#if ENABLE_XLUA
            if(XLuaManager.Instance.IsLuaActive){var values=XLuaManager.Instance.Env.DoString("return require('UI.UI_Wardrobe')");using(var module=(LuaTable)values[0]){_price=module.Get<LuaFunction>("Price");_reward=module.Get<LuaFunction>("Reward");_catSkinPrice=module.Get<LuaFunction>("CatSkinPrice");_accessoryPrice=module.Get<LuaFunction>("AccessoryPrice");}}
#endif
            EventBus.Instance.Subscribe<HudSnapshot>(OnHud);EventBus.Instance.Subscribe<ArenaMatchLifecycleEvent>(OnMatch);
            _net.OnLocalSlotAssigned+=OnSlot;_net.OnLobbyStateChanged+=OnLobby;_net.OnDisconnected+=OnDisconnected;ApplySelection();
        }
        public bool Owns(byte id)=>id==0||(id<=4&&(_save.ownedMask&(1<<id))!=0);
        public int Price(byte id)
        {
            if(id>4)return int.MaxValue;
#if ENABLE_XLUA
            if(_price!=null){var values=_price.Call((int)id);if(values.Length>0)return Mathf.Max(0,Convert.ToInt32(values[0]));}
#endif
            return id switch{2=>120,3=>150,4=>200,_=>0};
        }
        private int Reward(bool champion,int awards)
        {
            awards=Mathf.Clamp(awards,0,11);
#if ENABLE_XLUA
            if(_reward!=null){var values=_reward.Call(champion,awards);if(values.Length>0)return Mathf.Clamp(Convert.ToInt32(values[0]),0,10000);}
#endif
            return (champion?100:50)+awards*30;
        }
        private ArenaWardrobeSave ReadDisk()
        {
            if(!File.Exists(PersistencePath))return new ArenaWardrobeSave();
            try{var data=JsonUtility.FromJson<ArenaWardrobeSave>(File.ReadAllText(PersistencePath))??new ArenaWardrobeSave();MigrateAccessories(data);data.catSkinOwnedMask&=2;if(data.catSkinId>1||(data.catSkinId==1&&(data.catSkinOwnedMask&2)==0))data.catSkinId=0;data.coins=Mathf.Max(0,data.coins);data.ownedMask=(data.ownedMask&30)|2;if(data.hatId>4||(data.hatId>0&&(data.ownedMask&(1<<data.hatId))==0))data.hatId=0;data.receipts??=Array.Empty<string>();return data;}
            catch(Exception e)when(e is IOException||e is ArgumentException){Debug.Log("[Wardrobe] Unreadable local save; free cosmetics remain available: "+e.Message);return new ArenaWardrobeSave();}
        }
        public void Reload(){_save=ReadDisk();}
        private bool WriteDisk()
        {
            File.WriteAllText(_temporary,JsonUtility.ToJson(_save,true));if(File.Exists(PersistencePath))File.Replace(_temporary,PersistencePath,PersistencePath+".bak");else File.Move(_temporary,PersistencePath);return true;
        }
        public bool TryPurchaseAndEquip(byte id)
        {
            if(id>4)return false;int price=Price(id);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PersistencePath));using(var lease=new FileStream(PersistencePath+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                {_save=ReadDisk();if(!Owns(id)){if(_save.coins<price)return false;_save.coins-=price;_save.ownedMask|=1<<id;}_save.hatId=id;WriteDisk();}
            }
            catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){Reload();Debug.Log("[Wardrobe] Purchase was deferred: "+e.Message);return false;}
            _lastSent=255;_lastSkinSent=255;ApplySelection();Publish();return true;
        }
        public bool AwardMatch(string receipt,bool champion,int awards)
        {
            if(string.IsNullOrWhiteSpace(receipt)||receipt.Length>128)return false;int amount=Reward(champion,awards);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PersistencePath));using(var lease=new FileStream(PersistencePath+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                {_save=ReadDisk();if(Array.IndexOf(_save.receipts,receipt)>=0)return false;int length=Mathf.Min(15,_save.receipts.Length);var receipts=new string[length+1];if(length>0)Array.Copy(_save.receipts,_save.receipts.Length-length,receipts,0,length);receipts[length]=receipt;_save.receipts=receipts;_save.coins=(int)Math.Min(int.MaxValue,(long)_save.coins+amount);WriteDisk();}
            }
            catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){Reload();Debug.Log("[Wardrobe] Reward was deferred: "+e.Message);return false;}
            EarnedThisMatch=amount;Publish();return true;
        }
        private void Publish()=>EventBus.Instance.Publish(new WardrobeChangedEvent{Balance=Balance,Reward=EarnedThisMatch,HatId=EquippedHat,CatSkinId=EquippedCatSkin});
        private void BeginMatch(){_receipt=Guid.NewGuid().ToString("N");_inMatch=true;_rewarded=false;EarnedThisMatch=0;Publish();}
        private void OnMatch(ArenaMatchLifecycleEvent e){if(e.Starting)BeginMatch();}
        private void OnHud(HudSnapshot h)
        {
            if(ArenaAnimals.Presentation.ComedyLabController.IsActive)return;
            if(!_inMatch&&h.Round==1&&(h.Phase==(int)EMatchPhase.CardDraft||h.Phase==(int)EMatchPhase.Combat))BeginMatch();
            if(h.Phase!=(int)EMatchPhase.MatchSummary||h.Round<3||_rewarded)return;
            int id=_net.LocalEntityId;if(id<1||id>5)return;var scores=GameEntry.Instance.Match.Scores;bool champion=true;for(int other=1;other<=5;other++)if(scores[other]>scores[id])champion=false;
            var achievements=ArenaAchievementSystem.Instance;int awards=achievements?Mathf.Max(achievements.NewThisMatch.Count,achievements.AwardIndex(id)>=0?1:0):0;
            if(AwardMatch(_receipt,champion,awards)){_rewarded=true;_inMatch=false;}
        }
        private void OnSlot(int id){_lastCosmeticsSent=uint.MaxValue;_lastSent=255;_lastSkinSent=255;ApplySelection();}
        private void OnLobby(LobbyState state){if(_net.IsMultiplayerSession&&_net.IsConnected&&state.GetSlot(_net.LocalEntityId).IsHuman)ApplySelection();}
        private void OnDisconnected(string reason){_lastCosmeticsSent=uint.MaxValue;_lastSent=255;_lastSkinSent=255;}
        private void ApplySelection()
        {ApplyCatSkinSelection();
            if(_net.IsMultiplayerSession){if(_net.IsConnected&&(_lastCosmeticsSent!=EquippedCosmetics.Packed||_lastSent!=EquippedHat)&&_net is IWardrobeNetService cosmetics){_lastCosmeticsSent=EquippedCosmetics.Packed;_lastSent=EquippedHat;cosmetics.PickLobbyCosmetics(EquippedCosmetics);}return;}
            var actor=ArenaWorld.Instance?ArenaWorld.Instance.LocalPlayer:null;if(actor&&actor.Hat)actor.Hat.EquipSelection(EquippedCosmetics);
        }
        public void ReleaseLua()
        {
#if ENABLE_XLUA
            _accessoryPrice?.Dispose();_accessoryPrice=null;_catSkinPrice?.Dispose();_catSkinPrice=null;_price?.Dispose();_price=null;_reward?.Dispose();_reward=null;
#endif
        }
        private void OnDestroy(){ReleaseLua();if(_net!=null){_net.OnLocalSlotAssigned-=OnSlot;_net.OnLobbyStateChanged-=OnLobby;_net.OnDisconnected-=OnDisconnected;}EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);EventBus.Instance.Unsubscribe<ArenaMatchLifecycleEvent>(OnMatch);if(Instance==this)Instance=null;}
    }
}
