using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Cache.CacheManager;

namespace Proxy
{
    public class Startup
    {
        public void ConfigureServices(IServiceCollection services)
        {
            // Adăugăm memorie cache pentru repository
            services.AddMemoryCache();
            
            // Configurăm Ocelot cu CacheManager pentru gateway caching
            services.AddOcelot().AddCacheManager(x =>
            {
                x.WithDictionaryHandle();
            });
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseRouting();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapGet("/", async context =>
                {
                    await context.Response.WriteAsync("Smart Proxy");
                });
            });

            app.UseOcelot().Wait();
        }
    }
}