using System;
using UnityEngine;
#if ENABLE_MIRROR
using Mirror;
using kcp2k;
#endif
namespace ArenaAnimals.Network
{
    /// <summary>Transport choice happens only while disconnected. KCP always exists for local automation.</summary>
    public sealed class ArenaTransportBootstrap:MonoBehaviour
    {
        public MonoBehaviour ExternalTransport;
        [Tooltip("Steam ready: use Steam friends P2P. Off: KCP LAN. Also accepts -arenaForceKcp.")]
        public bool PreferSteam = true;
        public ushort KcpPort=7777;
        [Tooltip("LAN IP, Steam room code or advertised address. Empty selects a local IPv4 address once.")]
        public string AdvertisedAddress="";
        private string _roomAddress;
        public string RoomAddress=>_roomAddress??"127.0.0.1:7777";
#if ENABLE_MIRROR
        private Transport _kcp;
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
        private Mirror.FizzySteam.FizzySteamworks _fizzy;
#endif
        internal Transport Install(GameObject root)
        {
            var kcp=root.AddComponent<KcpTransport>();kcp.port=KcpPort;kcp.NoDelay=true;kcp.DualMode=false;
            _kcp=kcp;
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"-arenaForceKcp")>=0 || Array.IndexOf(args,"-arenaOvernightNetHost")>=0 || Array.IndexOf(args,"-arenaOvernightNetClient")>=0 || Array.IndexOf(args,"-arenaLobbyNetHost")>=0 || Array.IndexOf(args,"-arenaLobbyNetClient")>=0)PreferSteam=false;
            string address=AdvertisedAddress;
            if(string.IsNullOrWhiteSpace(address))
            {
                address="127.0.0.1";
                try{foreach(var ip in System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()))if(ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork&&!System.Net.IPAddress.IsLoopback(ip)){address=ip.ToString();break;}}catch(System.Net.Sockets.SocketException){}
            }
            _roomAddress=address+":"+KcpPort;return kcp;
        }
        internal Transport Select(GameObject root, bool steam, SteamRuntimeContext runtime)
        {
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
            if(steam && runtime && runtime.IsInitialized)
            {
                if(!_fizzy){_fizzy=root.AddComponent<Mirror.FizzySteam.FizzySteamworks>();_fizzy.UseNextGenSteamNetworking=true;_fizzy.AllowSteamRelay=true;}
                _fizzy.enabled=true;_kcp.enabled=false;return _fizzy;
            }
            if(_fizzy)_fizzy.enabled=false;
#endif
            if(ExternalTransport is Transport custom && !steam){_kcp.enabled=false;return custom;}
            _kcp.enabled=true;return _kcp;
        }
        internal string ClientAddress(Transport transport,string address)
        {
            if(transport is not KcpTransport kcp)return address;
            // Preserve explicitly configured test ports when a host is joined by bare IP.
            if(Uri.TryCreate(address.Contains("://")?address:"kcp://"+address,UriKind.Absolute,out var uri))
            {if(uri.Port>0)kcp.port=(ushort)Mathf.Clamp(uri.Port,1,65535);return uri.Host;}
            return address;
        }
        internal string ServerAddress(Transport transport)
        {
            if(transport is KcpTransport kcp){int colon=_roomAddress.LastIndexOf(':');return (colon>=0?_roomAddress.Substring(0,colon):_roomAddress)+":"+kcp.port;}
            return RoomAddress;
        }
#endif
    }
}
