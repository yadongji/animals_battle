using ArenaAnimals.Core;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Combat;
using UnityEngine;
namespace ArenaAnimals.GameMode
{
    /// <summary>Scene/match lifecycle adapter. No transport-specific API or combat rules live here.</summary>
    public sealed class MultiplayerSessionController:MonoBehaviour
    {
        private INetService _net;private bool _presentingLobby;
        public void Initialize(INetService net)
        {
            _net=net;net.OnLobbyStateChanged+=OnState;net.OnLobbyMatchStarted+=OnStart;net.OnLobbyReturned+=OnReturn;net.OnDisconnected+=OnDisconnected;
        }
        private void OnState(LobbyState state){if(_net.IsMultiplayerSession&&state.InLobby&&!_presentingLobby)EnterLobby();}
        private void OnReturn(LobbyState state){if(!_presentingLobby)EnterLobby();}
        private void EnterLobby()
        {
            _presentingLobby=true;MatchPodiumPresenter.Instance?.Clear();
            GameEntry.Instance.Match.EnterLobby();ArenaWorld.Instance.ClearForRemoteClient();GameEntry.Instance.Replicator.ClearAll();
            XLuaManager.Instance.ResetRound();
            EventBus.Instance.Publish(new WorldPresentationResetEvent{RoundId=GameEntry.Instance.Match.DraftId});
            EventBus.Instance.Publish(new HudSnapshot{Phase=(int)EMatchPhase.Lobby,AnimalConfigId=1001,Total=5,TotalRounds=3});
        }
        private void OnStart(LobbyState state)
        {
            _presentingLobby=false;MatchPodiumPresenter.Instance?.Clear();GameEntry.Instance.Replicator.ClearAll();
            if(_net.IsHost)
            {
                ArenaWorld.Instance.ConfigureLobbyRoster(state);
                ArenaMapManager.Instance.SelectMap(state.SelectedMapId-1,false);
                GameEntry.Instance.Match.StartNewMatch(false);
            }
            else
            {
                ArenaWorld.Instance.ClearForRemoteClient();
                ArenaMapManager.Instance.ApplyRemote(state.SelectedMapId-1,new StudyDeskSnapshot{AgeA=-1,AgeB=-1});
            }
        }
        private void OnDisconnected(string reason)
        {
            EnterLobby();_net.StartSoloHost();
            // 房主赛后解散房间时，客机也干净回到模式大厅继续等下一局（不拦截自动化冒烟测试）。
            if(ArenaWorld.IsHumanPlaySession&&ArenaAnimals.UI.GameModeHubView.Instance)
                ArenaAnimals.UI.GameModeHubView.Instance.Open();
        }
        public void LeaveNetworkLobby(){_presentingLobby=false;MatchPodiumPresenter.Instance?.Clear();}
        private void OnDestroy()
        {
            if(_net==null)return;_net.OnLobbyStateChanged-=OnState;_net.OnLobbyMatchStarted-=OnStart;_net.OnLobbyReturned-=OnReturn;_net.OnDisconnected-=OnDisconnected;
        }
    }
}
