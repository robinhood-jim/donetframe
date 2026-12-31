using System;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;

namespace Frameset.Core.Reflect
{
    public static class ReflectionUtils
    {
        private static readonly ConcurrentDictionary<(Type, string), Func<object, object?>> _getters = new();
        private static readonly ConcurrentDictionary<(Type, string), Action<object, object?>> _setters = new();
        private static readonly ConcurrentDictionary<(Type, string, Type), Func<object, object, object?>> _oneParamMethods = [];
        private static readonly ConcurrentDictionary<(Type, string, Type, Type), Func<object, object, object?>> _oneParamGenericMethods = [];
        private static readonly ConcurrentDictionary<(Type, string, Type, Type), Func<object, object, object, object?>> _twoParamMethods = [];
        private static readonly ConcurrentDictionary<Type, Func<object>> _creator = [];
        private const BindingFlags MemberFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        public static Func<object, object?> GetGetter(Type selType, string propName)
        {
            return _getters.GetOrAdd((selType, propName), CreateGetter);
        }
        public static Action<object, object?> GetSetter(Type selType, string propName)
        {
            return _setters.GetOrAdd((selType, propName), CreateSetter);
        }
        public static Func<object, object, object?> GetOneParamMethod(Type selType, string methodName, Type paramType)
        {
            return _oneParamMethods.GetOrAdd((selType, methodName, paramType), CreateOneParamMethod);
        }
        public static Func<object, object, object?> GetOneParamGenericMethod(Type selType, string methodName, Type methodGenericType, Type paramType)
        {
            return _oneParamGenericMethods.GetOrAdd((selType, methodName, methodGenericType, paramType), CreateOneParamGenericMethod);
        }
        public static Func<object, object, object, object?> GetTwoParamMethod(Type selType, string methodName, Type firstParamType, Type secondParamType)
        {
            return _twoParamMethods.GetOrAdd((selType, methodName, firstParamType, secondParamType), CreateTwoParamMethod);
        }
        public static Func<object> GetNoParamCreator(Type selType)
        {
            return _creator.GetOrAdd(selType, CreateNoParamConstruct);
        }
        private static Func<object> CreateNoParamConstruct(Type selType)
        {
            NewExpression constructExpression = Expression.New(selType);
            Expression<Func<object>> lamadaExpression = Expression.Lambda<Func<object>>(constructExpression);
            return lamadaExpression.Compile();
        }
        private static Func<object, object?> CreateGetter((Type selType, string Name) key)
        {
            MemberInfo member = GetMember(key.selType, key.Name);

            ParameterExpression instanceParam = Expression.Parameter(typeof(object), "instance");
            UnaryExpression castInstance = Expression.Convert(instanceParam, key.selType);

            // Works for both PropertyInfo and FieldInfo
            MemberExpression memberAccess = Expression.MakeMemberAccess(castInstance, member);
            UnaryExpression castResult = Expression.Convert(memberAccess, typeof(object));

            return Expression.Lambda<Func<object, object?>>(castResult, instanceParam).Compile();
        }

        private static Action<object, object?> CreateSetter((Type selType, string Name) key)
        {
            MemberInfo member = GetMember(key.selType, key.Name);
            Type memberType = GetMemberType(member);

            ParameterExpression instanceParam = Expression.Parameter(typeof(object), "instance");
            ParameterExpression valueParam = Expression.Parameter(typeof(object), "value");

            UnaryExpression castInstance = Expression.Convert(instanceParam, key.selType);
            UnaryExpression castValue = Expression.Convert(valueParam, memberType);

            MemberExpression memberAccess = Expression.MakeMemberAccess(castInstance, member);
            BinaryExpression assign = Expression.Assign(memberAccess, castValue);

            return Expression.Lambda<Action<object, object?>>(assign, instanceParam, valueParam).Compile();
        }
        private static Func<object, object, object?> CreateOneParamMethod((Type selType, string methodName, Type paramType) key)
        {
            MethodInfo? methodInfo = key.selType.GetMethod(key.methodName, BindingFlags.Public | BindingFlags.Instance,
                binder: null,
                types: [key.paramType],
                modifiers: null);
            if (methodInfo != null)
            {
                ParameterExpression instanceParam = Expression.Parameter(typeof(object), "instance");
                ParameterExpression argParam = Expression.Parameter(typeof(object), "arg");
                UnaryExpression typedInstance = Expression.Convert(instanceParam, key.selType);
                UnaryExpression typedArg = Expression.Convert(argParam, key.paramType);

                MethodCallExpression call = Expression.Call(typedInstance, methodInfo, typedArg);
                Expression body = methodInfo.ReturnType == typeof(void)
                   ? Expression.Block(call, Expression.Constant(null, typeof(object)))
                   : Expression.Convert(call, typeof(object));
                return Expression.Lambda<Func<object, object, object?>>(body, instanceParam, argParam).Compile();
            }
            throw new NotSupportedException($"method {key.methodName} not found in class");

        }
        private static Func<object, object, object?> CreateOneParamGenericMethod((Type selType, string methodName, Type methodGenericType, Type paramType) key)
        {
            MethodInfo? methodInfo = key.selType.GetMethod(key.methodName, BindingFlags.Public | BindingFlags.Instance,
                binder: null,
                types: [key.paramType],
                modifiers: null);
            if (methodInfo != null)
            {
                var genericMethod = methodInfo.MakeGenericMethod(key.methodGenericType);

                ParameterExpression instanceParam = Expression.Parameter(typeof(object), "instance");
                ParameterExpression argParam = Expression.Parameter(typeof(object), "arg");
                UnaryExpression typedInstance = Expression.Convert(instanceParam, key.selType);
                UnaryExpression typedArg = Expression.Convert(argParam, key.paramType);

                MethodCallExpression call = Expression.Call(typedInstance, genericMethod, typedArg);
                Expression body = methodInfo.ReturnType == typeof(void)
                   ? Expression.Block(call, Expression.Constant(null, typeof(object)))
                   : Expression.Convert(call, typeof(object));
                return Expression.Lambda<Func<object, object, object?>>(body, instanceParam, argParam).Compile();
            }
            throw new NotSupportedException($"method {key.methodName} not found in class");

        }
        private static Func<object, object, object, object?> CreateTwoParamMethod((Type selType, string methodName, Type firstParamType, Type secondParamType) key)
        {
            MethodInfo? methodInfo = key.selType.GetMethod(key.methodName, BindingFlags.Public | BindingFlags.Instance,
                binder: null,
                types: [key.firstParamType, key.secondParamType],
                modifiers: null);
            if (methodInfo == null)
            {
                throw new NotSupportedException($"method {key.methodName} not found in class");
            }
            ParameterExpression instanceParam = Expression.Parameter(typeof(object), "instance");
            ParameterExpression argParam1 = Expression.Parameter(typeof(object), "arg1");
            ParameterExpression argParam2 = Expression.Parameter(typeof(object), "arg1");
            UnaryExpression typedInstance = Expression.Convert(instanceParam, key.selType);
            UnaryExpression typedArg1 = Expression.Convert(argParam1, key.firstParamType);
            UnaryExpression typedArg2 = Expression.Convert(argParam2, key.secondParamType);

            MethodCallExpression call = Expression.Call(typedInstance, methodInfo, typedArg1, typedArg2);
            Expression body = methodInfo.ReturnType == typeof(void)
               ? Expression.Block(call, Expression.Constant(null, typeof(object)))
               : Expression.Convert(call, typeof(object));
            return Expression.Lambda<Func<object, object, object, object?>>(body, instanceParam, argParam1, argParam2).Compile();

        }
        private static MemberInfo GetMember(Type type, string name)
        {
            // Search properties first, then fields
            PropertyInfo? prop = type.GetProperty(name, MemberFlags);
            if (prop != null)
            {
                if (prop is { CanRead: false, CanWrite: false })
                    throw new InvalidOperationException($"Property '{name}' is inaccessible.");
                return prop;
            }

            FieldInfo? field = type.GetField(name, MemberFlags);
            if (field != null)
            {
                if (field.IsInitOnly || field.IsLiteral)
                    throw new InvalidOperationException($"Field '{name}' is readonly or const.");
                return field;
            }

            throw new ArgumentException($"Property or field '{name}' not found on {type.Name}.");
        }

        private static Type GetMemberType(MemberInfo member) => member switch
        {
            PropertyInfo p => p.PropertyType,
            FieldInfo f => f.FieldType,
            _ => throw new NotSupportedException()
        };
    }
}
