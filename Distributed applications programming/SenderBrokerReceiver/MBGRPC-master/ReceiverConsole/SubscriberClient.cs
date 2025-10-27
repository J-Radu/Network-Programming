using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Net.Client;
using GrpcAgent;  // Namespace-ul generat din proto.
using static GrpcAgent.Publisher; // Stub-ul gRPC pentru client.

public class SubscriberClient : IDisposable
{
    private readonly PublisherClient _stub;
    private readonly GrpcChannel _channel;
    private List<string> _stack = new List<string>();

    public SubscriberClient(GrpcChannel channel)
    {
        _channel = channel;
        _stub = new PublisherClient(channel);
    }

    public async Task GreetAsync(string topic, CancellationToken cancellationToken)
    {
        using var call = _stub.ListenMessage(cancellationToken: cancellationToken);
        await call.RequestStream.WriteAsync(new PublishRequest { Topic = topic });
        await call.RequestStream.CompleteAsync();

        var tempStack = new List<string>();

        while (await call.ResponseStream.MoveNext(cancellationToken))
        {
            var response = call.ResponseStream.Current;
            tempStack.Add(response.Content);
        }

        if (!AreStacksEqual(_stack, tempStack))
        {
            var newValues = tempStack.Skip(_stack.Count).ToList();
            foreach (var value in newValues)
            {
                Console.WriteLine($"Content: {value}");
                _stack.Add(value);
            }
        }
    }

    private static bool AreStacksEqual(List<string> stack1, List<string> stack2)
    {
        return stack1.SequenceEqual(stack2);
    }

    public void Dispose()
    {
        _channel.Dispose();
    }
}