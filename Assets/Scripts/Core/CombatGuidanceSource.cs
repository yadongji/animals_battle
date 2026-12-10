using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Core
{
    public struct CombatGuidanceSnapshot{public byte Hint;public bool Visible,Frenzy;}
    /// <summary>Presentation context reads replicated state; UGUI never reaches into the actor.</summary>
    public sealed class CombatGuidanceSource:MonoBehaviour
    {
        private CombatGuidanceSnapshot _last;private bool _published;
        private ArenaAnimals.Network.INetService _net;
        private void OnEnable(){EventBus.Instance.Subscribe<HudSnapshot>(OnHud);EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);_net=GameEntry.Instance?GameEntry.Instance.NetService:null;if(_net!=null){_net.OnLobbyStateChanged+=OnLobby;_net.OnDisconnected+=OnDisconnected;}}
        private void OnDisable(){EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);if(_net!=null){_net.OnLobbyStateChanged-=OnLobby;_net.OnDisconnected-=OnDisconnected;}}
        private void Clear(){_published=false;_last=default;EventBus.Instance.Publish(default(CombatGuidanceSnapshot));}
        private void OnReset(WorldPresentationResetEvent e)=>Clear();
        private void OnLobby(ArenaAnimals.Network.LobbyState state){if(state.InLobby)Clear();}
        private void OnDisconnected(string reason)=>Clear();
        public static bool IsFrenzy(EMatchPhase phase,float remaining)=>phase==EMatchPhase.Combat&&remaining>0&&remaining<=ArenaPaceTuning.Current.FrenzyLastSeconds;
        public static float SpawnMultiplier=>GameEntry.Instance&&GameEntry.Instance.Match&&IsFrenzy(GameEntry.Instance.Match.CurrentPhase,GameEntry.Instance.Match.PhaseTimer)?Mathf.Max(1,ArenaPaceTuning.Current.FrenzySpawnMultiplier):1;
        internal void OnHud(HudSnapshot h)
        {
            bool combat=h.Phase==(int)EMatchPhase.Combat&&!ArenaAnimals.Presentation.ComedyLabController.IsActive;
            bool visible=combat&&h.Round==1&&h.Status!=10&&ConfigTables.Tuning.RoundDuration-h.Remaining<ArenaPaceTuning.Current.NewPlayerHintDuration;
            var state=new CombatGuidanceSnapshot{Visible=visible,Frenzy=combat&&IsFrenzy((EMatchPhase)h.Phase,h.Remaining),Hint=visible?ResolveHint(h):(byte)0};
            if(_published&&state.Visible==_last.Visible&&state.Hint==_last.Hint&&state.Frenzy==_last.Frenzy)return;
            _published=true;_last=state;EventBus.Instance.Publish(state);
        }
        internal static byte ResolveHint(HudSnapshot h)
        {
            if(h.IsCarrying)return 5;
            if(h.Status!=0||h.LocalLifted)return 6;
            if(h.AnimalConfigId==1005&&(h.HeldItemId==0||h.HeldItemId==2005))return 7;
            if(h.HeldItemId!=0)return FoodItemBase.IsFoodId(h.HeldItemId)?(byte)4:(byte)3;
            var world=ArenaWorld.Instance;var net=GameEntry.Instance?GameEntry.Instance.NetService:null;
            if(net!=null)for(int id=1;id<=5;id++)
            {
                AnimalEntity actor=null;if(net.IsHost){if(world)foreach(var a in world.Animals)if(a.EntityId==id){actor=a;break;}}else if(GameEntry.Instance.Replicator)actor=GameEntry.Instance.Replicator.GetProxy(id);
                if(actor&&id!=net.LocalEntityId&&actor.CanBeLifted&&(actor.transform.position-h.LocalPosition).sqrMagnitude<=6.25f)return 2;
            }
            return h.AnimalConfigId==1005?(byte)7:(byte)1;
        }
    }
}
