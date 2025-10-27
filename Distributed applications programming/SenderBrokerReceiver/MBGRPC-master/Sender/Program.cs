using Common;
using Grpc.Core;
using Grpc.Net.Client;
using GrpcAgent;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Text.Json;
using System.Xml.Serialization;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("Publisher");

        var channel = GrpcChannel.ForAddress($"http://{EndpointsConstants.NgrokTcpAddress}", new GrpcChannelOptions
        {
            Credentials = ChannelCredentials.Insecure,
            HttpHandler = new SocketsHttpHandler
            {
                EnableMultipleHttp2Connections = true,
                KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
                PooledConnectionIdleTimeout = Timeout.InfiniteTimeSpan
            }
        });

        var client = new Publisher.PublisherClient(channel);

        while (true)
        {
            Console.Write("Enter topic: ");
            var topic = Console.ReadLine().ToLower();
            Console.Write("Enter message: ");
            var content = Console.ReadLine();
            Console.Write("Choose format (json/xml/text): ");
            var format = Console.ReadLine().ToLower();

            var publishRequest = new PublishRequest
            {
                Topic = topic,
                Content = content
            };

            string? serializedRequest;

            switch(format)
            {
                case "json":
                    {
                        serializedRequest = JsonSerializer.Serialize(publishRequest);
                        try
                        {
                            // Trimitem obiectul serializat complet la server
                            var reply = await client.PublishMessageAsync(new PublishRequest
                            {
                                Topic = "grpc-JSON",
                                Content = serializedRequest
                            });

                            Console.WriteLine("Message sent successfully");
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine($"Error: {e.Message}");
                        }
                        break;
                    }
                case "xml":
                    {
                        var serializer = new XmlSerializer(typeof(PublishRequest));
                        using (var writer = new StringWriter())
                        {
                            serializer.Serialize(writer, publishRequest);
                            serializedRequest = writer.ToString();
                        }
                        try
                        {
                            // Trimitem obiectul serializat complet la server
                            var reply = await client.PublishMessageAsync(new PublishRequest
                            {
                                Topic = "grpc-XML",
                                Content = serializedRequest
                            });

                            Console.WriteLine("Message sent successfully");
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine($"Error: {e.Message}");
                        }
                        break;
                    }
                case "text":
                    {
                        serializedRequest = content;
                        try
                        {
                            // Trimitem obiectul serializat complet la server
                            var reply = await client.PublishMessageAsync(new PublishRequest
                            {
                                Topic = "grpc-TEXT",
                                Content = serializedRequest
                            });

                            Console.WriteLine("Message sent successfully");
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine($"Error: {e.Message}");
                        }
                        break;
                    }
                default:
                    {
                        Console.WriteLine("Invalid format. Please choose 'json', 'xml' or text.");
                        break;
                    }
            }
        }
    }
}