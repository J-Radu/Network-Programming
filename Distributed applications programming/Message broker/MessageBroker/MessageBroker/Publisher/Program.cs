

using System.Text;
using Common;
using Newtonsoft.Json;

namespace Publisher;

public class Program
{
    public static void Main()
    {
        Console.WriteLine("Publisher");

        var publisherSocket = new PublisherSocket();
        publisherSocket.Connect(Settings.BrokerIP, Settings.BrokerPort);

        if (publisherSocket.IsConnected)
        {
            while (true)
            {
                var payload = new Payload();

                Console.Write("Enter topic: ");
                payload.Topic = Console.ReadLine().ToLower();

                Console.Write("Enter message: ");
                payload.Message = Console.ReadLine();
                
                var payloadString = JsonConvert.SerializeObject(payload);
                byte[] data = Encoding.UTF8.GetBytes(payloadString);
                
                publisherSocket.Send(data);
            }
        }
        
        Console.ReadLine();
    }
}