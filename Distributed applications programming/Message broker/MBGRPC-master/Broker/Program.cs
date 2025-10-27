using Broker.Services;
using Broker.Services.Interfaces;
using Common;
using Microsoft.AspNetCore;



public class Program
{
    static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddGrpc();
        builder.Services.AddSingleton<IMessageStorageService, MessageStorageService>();
        var app = builder.Build();

        // Configure the HTTP request pipeline.
        app.MapGrpcService<PublisherService>();
        app.MapGet("/", () => "Communication with gRPC endpoints must be made through a gRPC client. To learn how to create a client, visit: https://go.microsoft.com/fwlink/?linkid=2086909");




        // WebHost.CreateDefaultBuilder(args)
        //   .UseStartup<Startup>()
        // .UseUrls(EndpointsConstants.BrokerAddress)
        //.Build()
        // .Run(); 
        app.Urls.Add(EndpointsConstants.BrokerAddress);
        app.Run();
    }
}