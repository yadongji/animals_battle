#if ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
// MIT, FizzySteamworks 6.0.1. Arena patch: reusable synchronous send/receive buffers.
#if !DISABLESTEAMWORKS
using Steamworks;
using System;
using System.Runtime.InteropServices;
namespace Mirror.FizzySteam
{
    public abstract class NextCommon
    {
        protected const int MAX_MESSAGES = 256;
        protected readonly IntPtr[] MessagePointers = new IntPtr[MAX_MESSAGES];
        private readonly byte[] _sendBuffer = new byte[Constants.k_cbMaxSteamNetworkingSocketsMessageSizeSend];
        private readonly byte[] _receiveBuffer = new byte[Constants.k_cbMaxSteamNetworkingSocketsMessageSizeSend];
        private GCHandle _pinnedSend;
        protected NextCommon() { _pinnedSend=GCHandle.Alloc(_sendBuffer,GCHandleType.Pinned); }
        protected EResult SendSocket(HSteamNetConnection conn, ArraySegment<byte> data, int channelId)
        {
            if(data.Count>=_sendBuffer.Length || !_pinnedSend.IsAllocated)return EResult.k_EResultInvalidParam;
            Buffer.BlockCopy(data.Array,data.Offset,_sendBuffer,0,data.Count);
            _sendBuffer[data.Count]=(byte)channelId;
            int flag=channelId==Channels.Unreliable ? Constants.k_nSteamNetworkingSend_UnreliableNoDelay : Constants.k_nSteamNetworkingSend_Reliable;
#if UNITY_SERVER
            return SteamGameServerNetworkingSockets.SendMessageToConnection(conn,_pinnedSend.AddrOfPinnedObject(),(uint)(data.Count+1),flag,out _);
#else
            return SteamNetworkingSockets.SendMessageToConnection(conn,_pinnedSend.AddrOfPinnedObject(),(uint)(data.Count+1),flag,out _);
#endif
        }
        protected (ArraySegment<byte>, int) ProcessMessage(IntPtr pointer)
        {
            // Read only the first native fields; no PtrToStructure boxing/marshalling.
            IntPtr payload=Marshal.ReadIntPtr(pointer);
            int length=Marshal.ReadInt32(pointer,IntPtr.Size);
            try
            {
                if(length<1 || length>_receiveBuffer.Length)return (default,-1);
                Marshal.Copy(payload,_receiveBuffer,0,length);
                int channel=_receiveBuffer[length-1];
                if(channel!=Channels.Reliable&&channel!=Channels.Unreliable)return (default,-1);
                return (new ArraySegment<byte>(_receiveBuffer,0,length-1),channel);
            }
            finally { SteamNetworkingMessage_t.Release(pointer); }
        }
        protected void DisposeBuffers() { if(_pinnedSend.IsAllocated)_pinnedSend.Free(); }
    }
}
#endif

#endif
