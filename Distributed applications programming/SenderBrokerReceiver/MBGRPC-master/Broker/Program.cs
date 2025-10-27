using Broker.Services;
using Broker.Services.Interfaces;
using Common;
using Grpc.AspNetCore.Web;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;

namespace Broker;

public class Program
{
    static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configurăm Kestrel pentru HTTPS și HTTP/2
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ListenAnyIP(5001, listenOptions =>
            {
                listenOptions.UseHttps("C:\\certificate.pfx", "1234");
                listenOptions.Protocols = HttpProtocols.Http2;
            });
            options.ConfigureHttpsDefaults(listenoptions =>
            {
                listenoptions.ClientCertificateMode = ClientCertificateMode.AllowCertificate;
            });
        });

        // Adăugăm serviciile gRPC și CORS
        builder.Services.AddGrpc();
        // builder.Services.AddCors(o => o.AddPolicy("AllowAll", policy =>
        // {
        //     policy.AllowAnyOrigin()
        //         .AllowAnyMethod()
        //         .AllowAnyHeader()
        //         .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
        // }));

        builder.Services.AddSingleton<IMessageStorageService, MessageStorageService>();

        var app = builder.Build();

        // Configurare middleware pentru gRPC-Web și CORS
        app.UseRouting();
        //app.UseCors("AllowAll");
        app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });

        // Mapează serviciul gRPC
        app.MapGrpcService<PublisherService>()
            //.RequireCors("AllowAll")
            .EnableGrpcWeb();

        app.MapGet("/", () =>
            "Communication with gRPC endpoints must be made through a gRPC client.");

        // Rulează aplicația
        app.Run();
    }
}