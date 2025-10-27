using System.Text;
using Newtonsoft.Json;

namespace MessageBroker;

public class Worker
{
    private const int TimeToSleep = 500;
    
    public void DoSendMessageWork()
    {
        while (true)
        {
            while (!PayloadStorage.IsEmpty())
            {
                var payload = PayloadStorage.GetNext();
                
                if(payload != null)
                {
                    var connections = ConnectionsStorage.GetConnectionsByTopic(payload.Topic);

                    foreach (var connection in connections)
                    {
                        var payloadString = JsonConvert.SerializeObject(payload);
                        byte[] data = Encoding.UTF8.GetBytes(payloadString);

                        connection.Socket.Send(data);
                    }
                }
            }
            
            Thread.Sleep(TimeToSleep);
        }
    }
}