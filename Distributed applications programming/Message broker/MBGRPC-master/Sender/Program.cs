
using Common;
using Grpc.Net.Client;
using GrpcAgent;

namespace Sender
{
    class Program
    {
        static async Task Main(string[] args)
        {
           Console.WriteLine("Publisher");
          //  AppContext.SetSwitch("") merge si fara min 46 primul video
            var channel = GrpcChannel.ForAddress(EndpointsConstants.BrokerAddress);
            var client = new Publisher.PublisherClient(channel);

            while (true)
            {
                Console.WriteLine("Enter topic:");
                var topic = Console.ReadLine().ToLower();

                Console.WriteLine("Enter message:");
                var content = Console.ReadLine();

               var request = new PublishRequest
               {
                   Topic = topic,
                   Content = content
               };

                try
                {
                   var reply = client.PublishMessageAsync(request);
                    Console.WriteLine("Message sent successfully");
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.Message);
                }
            }
        }
    }
}