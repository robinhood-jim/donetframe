using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Frameset.Core.Common
{
    public static class CollectionUtil
    {


    }
    public static class DictionaryUtils
    {
        public static void RemoveIf<K, V>(this IDictionary<K, V> dict, V value) where K : notnull where V : notnull
        {
            if (!dict.IsNullOrEmpty())
            {

                foreach (var item in dict)
                {
                    if (item.Value.Equals(value))
                    {
                        dict.Remove(item.Key);
                    }
                }
            }
        }
        public static bool IsTypeDictionary(this Type classType)
        {
            if (classType.IsGenericType)
            {
                Type genericType = classType.GetGenericTypeDefinition();
                return genericType == typeof(IDictionary<,>) || genericType == typeof(Dictionary<,>);
            }
            return false;
        }
        /// <summary>
        /// Extend ConcurrentHashMap GetOrAdd
        /// </summary>
        /// <typeparam name="TKey"></typeparam>
        /// <typeparam name="TVal"></typeparam>
        /// <param name="dict"></param>
        /// <param name="key"></param>
        /// <param name="func"></param>
        /// <returns></returns>
        public static TVal GetOrAdd<TKey, TVal>(this IDictionary<TKey, TVal> dict, TKey key, Func<TKey, TVal> func)
        {
            if (!dict.TryGetValue(key, out TVal? value))
            {
                value = func.Invoke(key);
                Trace.Assert(value != null);
                dict.TryAdd(key, value);
            }
            return value!;
        }

    }
}
