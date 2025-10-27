using Common;
using Grpc.Net.Client;
using GrpcAgent;

namespace Senderr
{
    class Bu
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Publisher");
            AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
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