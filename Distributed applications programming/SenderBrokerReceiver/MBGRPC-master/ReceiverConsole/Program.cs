using System;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Net.Client;

class Program
{
    static async Task Main(string[] args)
    {
        using var channel = GrpcChannel.ForAddress("http://2.tcp.eu.ngrok.io:15706");
        var client = new SubscriberClient(channel);
        var cancellationTokenSource = new CancellationTokenSource();
        string currentTopic = "";

        // Task pentru schimbarea topicului o dată la 10 secunde.
        _ = Task.Run(async () =>
        {
            while (!cancellationTokenSource.Token.IsCancellationRequested)
            {
                Console.Write("Enter a new topic: ");
                var newTopic = Console.ReadLine();
                if (!string.IsNullOrEmpty(newTopic))
                {
                    currentTopic = newTopic;
                }
                await Task.Delay(30000, cancellationTokenSource.Token);
            }
        });

        try
        {
            while (!cancellationTokenSource.Token.IsCancellationRequested)
            {
                if (!string.IsNullOrEmpty(currentTopic))
                {
                    await client.GreetAsync(currentTopic, cancellationTokenSource.Token);
                }
                await Task.Delay(5000, cancellationTokenSource.Token);
            }
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine("Task canceled.");
        }
        finally
        {
            client.Dispose();
        }
    }
}