#if ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
// MIT, FizzySteamworks 6.0.1. Arena patch: main-thread timeout and allocation-free packet buffers.
#if !DISABLESTEAMWORKS
using Steamworks;
using System;
using UnityEngine;
namespace Mirror.FizzySteam
{
    public class NextClient : NextCommon, IClient
    {
        public bool Connected { get; private set; }
        public bool Error { get; private set; }
        private FizzySteamworks _transport;
        private Callback<SteamNetConnectionStatusChangedCallback_t> _connectionChanged;
        private HSteamNetConnection _connection;
        private float _deadline;
        private bool _closed;
        public static NextClient CreateClient(FizzySteamworks transport,string host)
        {
            var client=new NextClient{_transport=transport,_deadline=Time.unscaledTime+Mathf.Max(1,transport.Timeout)};
            client._connectionChanged=Callback<SteamNetConnectionStatusChangedCallback_t>.Create(client.OnConnectionChanged);
            var identity=new SteamNetworkingIdentity();identity.SetSteamID(new CSteamID(ulong.Parse(host)));
            client._connection=SteamNetworkingSockets.ConnectP2P(ref identity,0,0,Array.Empty<SteamNetworkingConfigValue_t>());
            if(client._connection.m_HSteamNetConnection==0){client.Error=true;client.Disconnect();}
            return client;
        }
        private void OnConnectionChanged(SteamNetConnectionStatusChangedCallback_t change)
        {
            if(_closed || change.m_hConn!=_connection)return;
            if(change.m_info.m_eState==ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected)
            {Connected=true;_transport.OnClientConnected?.Invoke();}
            else if(change.m_info.m_eState==ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer || change.m_info.m_eState==ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally)
                Disconnect();
        }
        public void ReceiveData()
        {
            if(_closed)return;
            if(!Connected){if(Time.unscaledTime>=_deadline){Error=true;Disconnect();}return;}
            int count=SteamNetworkingSockets.ReceiveMessagesOnConnection(_connection,MessagePointers,MAX_MESSAGES);
            for(int i=0;i<count;i++)
            {
                var (data,channel)=ProcessMessage(MessagePointers[i]);
                if(channel>=0&&!_closed)_transport.OnClientDataReceived?.Invoke(data,channel);
            }
        }
        public void Send(byte[] data,int channelId)=>Send(new ArraySegment<byte>(data),channelId);
        public void Send(ArraySegment<byte> data,int channelId)
        {
            if(_closed)return;
            var result=SendSocket(_connection,data,channelId);
            if(result==EResult.k_EResultNoConnection || result==EResult.k_EResultInvalidParam){Error=true;Disconnect();}
        }
        public void FlushData(){if(!_closed&&Connected)SteamNetworkingSockets.FlushMessagesOnConnection(_connection);}
        public void Disconnect()
        {
            if(_closed)return;
            _closed=true;Connected=false;_connectionChanged?.Dispose();_connectionChanged=null;
            if(_connection.m_HSteamNetConnection!=0)SteamNetworkingSockets.CloseConnection(_connection,0,"Graceful disconnect",false);
            _connection=default;DisposeBuffers();_transport.OnClientDisconnected?.Invoke();
        }
    }
}
#endif

#endif
