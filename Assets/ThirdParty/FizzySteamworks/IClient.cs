#if ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
namespace Mirror.FizzySteam
{
    public interface IClient
    {
        bool Connected { get; }
        bool Error { get; }


        void ReceiveData();
        void Disconnect();
        void FlushData();
        void Send(byte[] data, int channelId);
    }
}
#endif
