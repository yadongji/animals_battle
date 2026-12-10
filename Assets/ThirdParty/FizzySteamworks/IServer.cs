#if ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
namespace Mirror.FizzySteam
{
    public interface IServer
    {
        void ReceiveData();
        void Send(int connectionId, byte[] data, int channelId);
        void Disconnect(int connectionId);
        void FlushData();
        string ServerGetClientAddress(int connectionId);
        void Shutdown();
    }
}
#endif
