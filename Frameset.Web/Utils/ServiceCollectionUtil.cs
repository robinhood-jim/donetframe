using Frameset.Core.Annotation;
using Frameset.Core.Configuration;
using Frameset.Core.Context;
using Frameset.Core.Dao.Meta;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System.Reflection;

namespace Frameset.Web.Utils
{
    public static class ServiceCollectionUtil
    {

        public static void AddBussiness(this IServiceCollection services)
        {
            //AppDomain.CurrentDomain.GetAssemblies().SelectMany(x => x.GetTypes())
            List<Type> types = RegServiceContext.ScanAndReloadService(typeof(ServiceAttribute));
            RegServiceContext.SetCollections(services);
            types.ForEach(impl =>
            {
                //获取该类所继承的所有接口
                Type[] interfaces = impl.GetInterfaces();
                //获取该类注入的生命周期
                ServiceAttribute? attribute = impl.GetCustomAttribute<ServiceAttribute>();
                if (attribute != null)
                {
                    ServiceLifetime lifetime = attribute.LifeTime;
                    interfaces.ToList().ForEach(i =>
                    {
                        switch (lifetime)
                        {
                            case ServiceLifetime.Singleton:
                                object? targetObject = RegServiceContext.GetBean(i);

                                if (targetObject != null)
                                {
                                    services.AddSingleton(i, targetObject);
                                }
                                break;
                            case ServiceLifetime.Scoped:
                                services.AddScoped(i, impl);
                                break;
                            case ServiceLifetime.Transient:
                                services.AddTransient(i, impl);
                                break;

                        }
                    });
                }
            });
            Log.Information("successful load IOC Frame with {Num} Beans", RegServiceContext.GetTragetType().Count);
        }

        /// <summary>
        /// Using yaml as System Configuration file  auto scan dataSource FileSystem
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configYaml"></param>
        public static ProjectConfiguration UsingConfiguration(this IServiceCollection services, string configYaml = "classpath:config.yml")
        {
            ProjectConfiguration configuration = new(configYaml);
            configuration.DoInit();
            services.AddSingleton(typeof(ProjectConfiguration), configuration);
            return configuration;
        }

        public static ProjectConfiguration UsingConfiguration(this IServiceCollection services, string configYaml,
            Func<string, AbstractSqlDialect> proxyFunc)
        {
            ProjectConfiguration configuration = new(configYaml, proxyFunc);
            configuration.DoInit();
            services.AddSingleton(typeof(ProjectConfiguration), configuration);
            return configuration;
        }
    }
}
