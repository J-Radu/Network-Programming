
using Common;

namespace Subscriber;

public class Program
{
    public static void Main()
    {
        Console.WriteLine("Subscriber");

        string topic;
        Console.Write("Enter topic: ");
        topic = Console.ReadLine().ToLower();
        
        var subscriberSocket = new SubscriberSocket(topic);
        subscriberSocket.Connect(Settings.BrokerIP, Settings.BrokerPort);

        Console.WriteLine("Press any key to exit...");
        Console.ReadLine();
    }
}