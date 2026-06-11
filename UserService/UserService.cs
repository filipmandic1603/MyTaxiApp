using System;
using System.Collections.Generic;
using System.Fabric;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.ServiceFabric.Services.Communication.AspNetCore;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.ServiceFabric.Services.Runtime;
using Microsoft.ServiceFabric.Data;
using Microsoft.EntityFrameworkCore;
using UserService.Data;

namespace UserService
{
    /// <summary>
    /// The FabricRuntime creates an instance of this class for each service type instance.
    /// </summary>
    internal sealed class UserService : StatefulService
    {
        public UserService(StatefulServiceContext context)
            : base(context)
        { }

        /// <summary>
        /// Optional override to create listeners (like tcp, http) for this service instance.
        /// </summary>
        /// <returns>The collection of listeners.</returns>
        protected override IEnumerable<ServiceReplicaListener> CreateServiceReplicaListeners()
        {
            return new ServiceReplicaListener[]
            {
        new ServiceReplicaListener(serviceContext =>
            new KestrelCommunicationListener(serviceContext, (url, listener) =>
            {
                var endpoint = serviceContext.CodePackageActivationContext.GetEndpoint("ServiceEndpoint");
                var actualUrl = $"{endpoint.Protocol.ToString().ToLower()}://{FabricRuntime.GetNodeContext().IPAddressOrFQDN}:{endpoint.Port}";

                ServiceEventSource.Current.ServiceMessage(serviceContext, $"Starting Kestrel on {actualUrl}");

                var builder = WebApplication.CreateBuilder();

                builder.Services
                        .AddSingleton<StatefulServiceContext>(serviceContext)
                        .AddSingleton<IReliableStateManager>(this.StateManager);

                var connectionString = builder.Configuration.GetConnectionString("MySqlConnection");
                builder.Services.AddDbContext<UserDbContext>(options =>
                {
                    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
                });

                builder.WebHost
                        .UseKestrel()
                        .UseContentRoot(Directory.GetCurrentDirectory())
                        .UseServiceFabricIntegration(listener, ServiceFabricIntegrationOptions.UseUniqueServiceUrl)
                        .UseUrls(actualUrl);
                builder.Services.AddCors(options =>
                            {
                                options.AddPolicy("AllowReactApp",
                                    builder =>
                                    {
                                        builder.WithOrigins("http://localhost:5173")
                                               .AllowAnyHeader()
                                               .AllowAnyMethod();
                                    });
                            });
                builder.Services.AddControllers();
                builder.Services.AddEndpointsApiExplorer();
                builder.Services.AddSwaggerGen();

                var app = builder.Build();

                if (app.Environment.IsDevelopment())
                {
                    app.UseSwagger();
                    app.UseSwaggerUI();
                }
                app.UseCors("AllowReactApp");
                app.UseAuthorization();
                app.MapControllers();

                return app;
            }))
            };
        }



    }
}
