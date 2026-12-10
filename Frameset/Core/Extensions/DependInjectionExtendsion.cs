using Castle.DynamicProxy;
using Frameset.Core.Interceptor;
using Microsoft.Extensions.DependencyInjection;

namespace Frameset.Core.Extensions
{
    public static class DependInjectionExtendsion
    {
        private static readonly ProxyGenerator generator = new ProxyGenerator();
        public static void AddParameterInject<TInterface, TImplementation>(this IServiceCollection services) where TInterface : class
            where TImplementation : class, TInterface
        {
            services.AddSingleton<TImplementation>();
            services.AddSingleton<TInterface>(sp =>
            {
                var target = sp.GetRequiredService<TImplementation>();
                var interceptor = new ParameterInjectionInterceptor();
                return generator.CreateInterfaceProxyWithTarget<TInterface>(target, interceptor);
            });
        }
    }
}
