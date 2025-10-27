
using Common;

namespace MessageBroker
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Broker");
            
            BrokerSocket brokerSocket = new BrokerSocket();
            brokerSocket.Start(Settings.BrokerIP, Settings.BrokerPort);
            
            var worker = new Worker();
            Task.Factory.StartNew(worker.DoSendMessageWork, TaskCreationOptions.LongRunning);
            
            Console.ReadLine();
        }
    }
}