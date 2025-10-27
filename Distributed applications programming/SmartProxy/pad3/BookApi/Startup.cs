using BookApi.Repositories;
using BookApi.Services;
using BookApi.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Util.Models;

namespace BookApi
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.Configure<DbSettings>(Configuration.GetSection("DbSettings"));
            services.Configure<DbSettings2>(Configuration.GetSection("DbSettings2"));
            services.Configure<SyncServiceSettings>(Configuration.GetSection("SyncServiceSettings"));
            services.AddSingleton<IDbSettings>(provider => provider.GetRequiredService<IOptions<DbSettings>>().Value);
            services.AddSingleton<IDbSettings2>(provider => provider.GetRequiredService<IOptions<DbSettings2>>().Value);

            services.AddSingleton<ISyncServiceSettings>(provider => provider.GetRequiredService<IOptions<SyncServiceSettings>>().Value);
            //services.AddScoped<IDbRepository<Book>, DbRepository<Book>>();
            services.AddScoped<ISyncService<Book>, SyncService<Book>>();
            services.AddControllers().AddNewtonsoftJson(options =>
                options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore
            );
            services.AddMemoryCache();
            services.AddScoped(typeof(IDbRepository<>), typeof(DbRepository<>));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}
