using System.Net;
using System.Net.Sockets;
using Common;

namespace MessageBroker;

public class BrokerSocket
{
    private Socket _socket;
    private const int _connectionsLimit = 10;
    
    public BrokerSocket()
    {
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        _socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
    }

    public void Start(string ip, int port)
    {
        _socket.Bind(new IPEndPoint(IPAddress.Parse(ip), port));
        _socket.Listen(_connectionsLimit);
        Accept();
    }

    private void Accept()
    {
        _socket.BeginAccept(AcceptedCallback, null);
    }
    
    private void AcceptedCallback(IAsyncResult asyncResult)
    {
        ConnectionInfo connection = new ConnectionInfo();

        try
        {
            connection.Socket = _socket.EndAccept(asyncResult);
            connection.Address = connection.Socket.RemoteEndPoint.ToString();
            connection.Socket.BeginReceive(connection.Data, 0, connection.Data.Length, SocketFlags.None,
                ReceivedCallback, connection);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Cannot accept connection: {e.Message}");
            throw;
        }
        finally
        {
            Accept();
        }
    }

    private void ReceivedCallback(IAsyncResult asyncResult)
    {
        ConnectionInfo connection = asyncResult.AsyncState as ConnectionInfo;

        try
        {
            Socket senderSocket = connection.Socket;
            SocketError response;
            int buffSize = senderSocket.EndReceive(asyncResult, out response);

            if (response == SocketError.Success)
            {
                byte[] payload = new byte [buffSize];
                Array.Copy(connection.Data, payload, buffSize);
                
                PayloadHandler.Handle(payload, connection);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"Cannot receive data: {e.Message}");
        }
        finally
        {
            try
            {
                connection.Socket.BeginReceive(connection.Data, 0, connection.Data.Length, SocketFlags.None,
                    ReceivedCallback, connection);
            }
            catch (Exception e)
            {
                Console.WriteLine($"Cannot receive data: {e.Message}");
                var address = connection.Socket.RemoteEndPoint.ToString();
                
                connection.Socket.Close();
                ConnectionsStorage.Remove(address);
            }
        }
    }
}