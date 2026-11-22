using Frameset.Core.Annotation;
using Frameset.Core.Exceptions;
using Frameset.Core.Repo;
using Frameset.Core.Service;
using Frameset.Core.Utils;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Frameset.Core.Context
{
    /// <summary>
    /// Register Service Context
    /// </summary>
    public static class RegServiceContext
    {
        //Interface Type object pool
        private static readonly Dictionary<Type, object> registerMap = [];
        //Implement Type Object Pool
        private static readonly Dictionary<Type, object> targetTypeMap = [];
        //LifeTime cycle
        private static readonly Dictionary<Type, ServiceLifetime> lifeTimeMap = [];
        //Inteface attach Target Type 
        private static readonly Dictionary<Type, Type> interfaceTargetMap = [];
        //Auto Wired Type Exists
        private static readonly Dictionary<Type, int> wiredTypeMap = [];
        private static IServiceProvider _provider = null!;
        private static IServiceCollection? _collections = null;
        private static readonly MethodInfo GetRequiredServiceMethod = typeof(ServiceProviderServiceExtensions).GetMethod(
           nameof(ServiceProviderServiceExtensions.GetRequiredService), new[] { typeof(IServiceProvider), typeof(Type) })!;

        public static void SetCollections(IServiceCollection collections)
        {
            _collections = collections;
        }
        public static void SetContext(IServiceProvider provider)
        {
            _provider = provider;
        }

        /// <summary>
        /// Register Transient Type
        /// </summary>
        /// <param name="baseInterface"></param>
        /// <param name="subType"></param>
        /// <exception cref="OperationFailedException"></exception>
        public static void Register(Type baseInterface, Type subType)
        {
            if (!interfaceTargetMap.TryGetValue(baseInterface, out Type? _))
            {
                interfaceTargetMap.TryAdd(baseInterface, subType);
                lifeTimeMap.TryAdd(subType, ServiceLifetime.Scoped);
                _collections?.AddSingleton(baseInterface, subType);
            }
            else
            {
                throw new OperationFailedException("type already register!");
            }
        }
        /// <summary>
        /// Register Type with Object
        /// </summary>
        /// <param name="baseInterface"></param>
        /// <param name="valueObj"></param>
        /// <param name="lifetime"></param>
        public static void RegisterObject(Type baseInterface, object valueObj, ServiceLifetime lifetime = ServiceLifetime.Singleton)
        {
            if (!registerMap.TryGetValue(baseInterface, out object? _) && lifetime == ServiceLifetime.Singleton)
            {
                registerMap.TryAdd(baseInterface, valueObj);
                targetTypeMap.TryAdd(valueObj.GetType(), valueObj);
                if (lifetime == ServiceLifetime.Singleton)
                {
                    _collections?.AddSingleton(baseInterface, valueObj);
                }
            }
            lifeTimeMap.TryAdd(baseInterface, lifetime);
        }
        /// <summary>
        /// GetRequired
        /// </summary>
        /// <param name="interfaceType"></param>
        /// <returns></returns>
        /// <exception cref="OperationFailedException"></exception>
        public static object? GetBean(Type interfaceType)
        {
            object? retObj;

            if (!registerMap.TryGetValue(interfaceType, out retObj))
            {
                if (interfaceTargetMap.TryGetValue(interfaceType, out Type? subType))
                {
                    lifeTimeMap.TryGetValue(subType, out ServiceLifetime lifeTime);
                    if (!targetTypeMap.TryGetValue(subType, out retObj))
                    {
                        retObj = GetServiceRequired(interfaceType, subType, lifeTime, []);
                        if (lifeTime.Equals(ServiceLifetime.Singleton))
                        {
                            registerMap.TryAdd(interfaceType, retObj);
                            targetTypeMap.TryAdd(subType, retObj);
                        }
                    }
                }
                else
                {
                    Type? targetType = GetParameterType(interfaceType);
                    if (targetType != null)
                    {
                        retObj = GetServiceRequired(interfaceType, targetType, ServiceLifetime.Singleton, []);
                        registerMap.TryAdd(interfaceType, retObj);
                        targetTypeMap.TryAdd(targetType, retObj);
                    }

                }
            }
            if (retObj == null)
            {
                if (_provider != null)
                {
                    retObj = _provider.GetService(interfaceType);
                }

            }

            if (retObj != null)
            {
                if (interfaceType.IsAssignableFrom(retObj.GetType()))
                {
                    return retObj;
                }
                throw new OperationFailedException("type is not subType!");
            }

            return retObj;
        }
        /// <summary>
        /// GetRequired
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        /// <exception cref="OperationFailedException"></exception>
        public static T GetBean<T>()
        {
            object? obj = GetBean(typeof(T));
            if (obj != null)
            {
                return (T)obj;
            }
            throw new ConfigIncorrectException($"bean not defined!");
        }

        public static List<Type> ScanAndReloadService(Type type)
        {
            List<Type> types = type.ScanTypesWithAttribute();
            //Add interface and implement by assembly
            types.ForEach(impl =>
            {
                Type[] interfaces = impl.GetInterfaces();
                foreach (Type interfaceType in interfaces)
                {
                    interfaceTargetMap.TryAdd(interfaceType, impl);
                }
            });
            return types;
        }
        /// <summary>
        /// Customer IOC(Dependency Injection) Scanner
        /// </summary>
        /// <param name="type">Attribute Type</param>
        /// <param name="action">User Defined Action</param>
        public static void ScanServices(Type type, Action<Type, Type>? action = null)
        {
            Trace.Assert(type.IsSubclassOf(typeof(Attribute)), "");
            List<Type> types = ScanAndReloadService(type);
            types.ForEach(impl =>
            {
                //获取该类所继承的所有接口
                Type[] interfaces = impl.GetInterfaces();
                //获取该类注入的生命周期
                Attribute? attribute = impl.GetCustomAttribute(type, false);
                Trace.Assert(attribute != null, "");
                if (interfaces.Length > 0)
                {
                    interfaces.ToList().ForEach(i =>
                    {
                        if (type.Equals(typeof(ServiceAttribute)))
                        {
                            ScanService(attribute, i, impl);
                        }
                        else if (action != null)
                        {
                            action.Invoke(i, impl);
                        }
                        else
                        {
                            GetServiceRequired(i, impl, ServiceLifetime.Singleton, []);
                        }
                    });
                }
                else
                {
                    ScanService(attribute, impl, impl);
                }
            });
            Log.Information("successful load IOC Frame with {Num} Beans", targetTypeMap.Count);
        }
        private static void ScanService(Attribute attribute, Type interfaceType, Type impl)
        {
            ServiceAttribute? attribute1 = attribute as ServiceAttribute;
            Trace.Assert(attribute1 != null);
            ServiceLifetime lifetime = attribute1.LifeTime;
            switch (lifetime)
            {
                case ServiceLifetime.Singleton:
                    GetServiceRequired(interfaceType, impl, lifetime, []);
                    break;
                case ServiceLifetime.Transient:
                case ServiceLifetime.Scoped:
                    RegisterObject(interfaceType, impl, lifetime);
                    break;
                default:
                    break;
            }
        }

        private static object GetServiceRequired(Type baseType, Type wireType, ServiceLifetime lifeTime, Dictionary<Type, int> scannedTypes)
        {
            if (scannedTypes.TryGetValue(wireType, out int _))
            {
                throw new OperationFailedException("dependency cycle exists");
            }
            object? obj = _provider != null ? _provider.GetService(baseType) : null;
            if (obj != null)
            {
                return obj;
            }
            if (registerMap.TryGetValue(baseType, out object? retObj))
            {
                return retObj;
            }
            if (IsClassNoParamConstruct(wireType))
            {
                if (!targetTypeMap.TryGetValue(wireType, out retObj))
                {
                    retObj = Activator.CreateInstance(wireType);
                }
                Trace.Assert(retObj != null);
                //Get Resource Annotation
                AutoWireInject(retObj, wireType, lifeTime, scannedTypes);
            }
            else
            {
                retObj = ConstructInject(wireType, lifeTime, scannedTypes);
            }
            if (retObj != null)
            {
                RegisterObject(baseType, retObj, lifeTime);
            }
            Trace.Assert(retObj != null);
            return retObj;
        }
        private static object? ConstructInject(Type implementType, ServiceLifetime lifeTime, Dictionary<Type, int> scannnedTypes)
        {
            ConstructorInfo[] constructorInfos = implementType.GetConstructors();
            object? retObj = null;
            foreach (ConstructorInfo constructorInfo in constructorInfos)
            {
                if (!constructorInfo.IsAbstract && constructorInfo.IsPublic)
                {
                    ParameterInfo[] parameterInfos = constructorInfo.GetParameters();
                    object[] paramObj = new object[parameterInfos.Length];
                    for (int i = 0; i < parameterInfos.Length; i++)
                    {
                        ParameterInfo parameter = parameterInfos[i];
                        Type? tagetType = GetParameterType(parameter.ParameterType);
                        if (tagetType != null)
                        {
                            paramObj[i] = GetServiceRequired(parameter.ParameterType, tagetType, lifeTime, scannnedTypes);
                            scannnedTypes.TryAdd(parameter.ParameterType, 1);
                        }
                        else if (parameter.DefaultValue != null)
                        {
                            paramObj[i] = parameter.DefaultValue;
                        }

                    }
                    retObj = constructorInfo.Invoke(paramObj);
                    break;
                }
            }
            return retObj;
        }
        private static void AutoWireInject(object originObj, Type wiredType, ServiceLifetime lifeTime, Dictionary<Type, int> scannedTypes)
        {
            if (wiredTypeMap.TryGetValue(wiredType, out _))
            {
                return;
            }
            var fields = wiredType.GetTypeInfo().DeclaredFields.Where(field => Attribute.IsDefined(field, typeof(AutoInjectAttribute))).GetEnumerator();
            using var unknown = fields as IDisposable;
            while (fields.MoveNext())
            {
                FieldInfo info = fields.Current;
                AutoInjectAttribute? attribute = info.GetCustomAttribute(typeof(AutoInjectAttribute)) as AutoInjectAttribute;
                Trace.Assert(attribute != null);
                if (info.GetValue(originObj) == null)
                {
                    Type? implementType = GetParameterType(info.FieldType);
                    object? constructObj = null;
                    if (implementType == null)
                    {
                        implementType = info.FieldType;
                    }

                    if (implementType == typeof(DbContext) || (implementType != null && implementType.IsSubclassOf(typeof(DbContext))))
                    {
                        string contextName = attribute.ResourceName ?? DbContextFactory.CONTEXTDEFAULTNAME;
                        constructObj = DbContextFactory.GetContext(contextName);
                    }
                    else
                    {
                        Trace.Assert(implementType != null);
                        constructObj = GetServiceRequired(info.FieldType, implementType, lifeTime, scannedTypes);
                    }
                    scannedTypes.TryAdd(info.FieldType, 1);
                    info.SetValue(originObj, constructObj);
                }
            }
            wiredTypeMap.TryAdd(wiredType, 1);
        }
        private static Type? GetParameterType(Type baseType)
        {
            if (!interfaceTargetMap.TryGetValue(baseType, out Type? implementType))
            {
                if (baseType.IsGenericType)
                {
                    string? fullName = baseType.FullName;
                    Trace.Assert(!string.IsNullOrWhiteSpace(fullName));
                    if (fullName.StartsWith("Frameset.Core.Repo.IBaseRepository"))
                    {
                        Type type = typeof(BaseRepository<,>);
                        Type[] types = baseType.GetGenericArguments();
                        Type constructType = type.MakeGenericType(types[0], types[1]);
                        implementType = constructType;
                    }
                    else if (fullName.StartsWith("Frameset.Core.Service.IService"))
                    {
                        Type type = typeof(ServiceImpl<,>);
                        Type[] types = baseType.GetGenericArguments();
                        Type constructType = type.MakeGenericType(types[0], types[1]);
                        implementType = constructType;
                    }
                }
            }
            return implementType;
        }

        public static bool IsClassNoParamConstruct(Type implementType)
        {
            ConstructorInfo[] constructorInfos = implementType.GetConstructors();
            bool isNoParam = false;
            foreach (ConstructorInfo constructorInfo in constructorInfos)
            {
                if (!constructorInfo.IsAbstract && constructorInfo.IsPublic && constructorInfo.GetParameters().Length == 0)
                {
                    isNoParam = true;
                    break;
                }
            }
            return isNoParam;
        }
        public static void DoDispose()
        {
            foreach (var pair in targetTypeMap)
            {

                if (pair.Value is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }
        public static async ValueTask DoDisposeAsyn()
        {
            foreach (var pair in targetTypeMap)
            {
                if (pair.Value is IAsyncDisposable asyncDisposable)
                {
                    await asyncDisposable.DisposeAsync();
                }
                if (pair.Value is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }
        public static bool IsRegistered(Type serviceType)
        {
            return targetTypeMap.TryGetValue(serviceType, out _) || registerMap.TryGetValue(serviceType, out _);
        }
        public static Dictionary<Type, object> GetTragetType()
        {
            return targetTypeMap;
        }
        public static void InjectMembers(object instance)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var type = instance.GetType();

            foreach (var prop in type.GetProperties(flags).Where(p => p.CanWrite && p.IsDefined(typeof(AutoInjectAttribute), true)))
            {
                Type[] interfaces = prop.PropertyType.GetInterfaces();
                Type interfactType = prop.PropertyType;
                if (interfaces.Length > 0)
                {
                    interfactType = interfaces[0];
                }
                var dep = GetServiceRequired(interfactType, prop.PropertyType, ServiceLifetime.Singleton, []);
                prop.SetValue(instance, dep);
            }

            foreach (var field in type.GetFields(flags).Where(f => f.IsDefined(typeof(AutoInjectAttribute), true)))
            {
                Type[] interfaces = field.FieldType.GetInterfaces();
                Type interfactType = field.FieldType;
                if (interfaces.Length > 0)
                {
                    interfactType = interfaces[0];
                }
                var dep = GetServiceRequired(interfactType, field.FieldType, ServiceLifetime.Singleton, []);
                field.SetValue(instance, dep);
            }
        }


    }
}
