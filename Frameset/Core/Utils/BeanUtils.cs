using Frameset.Core.Common;
using Frameset.Core.Dao;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Frameset.Core.Utils
{
    public class BeanUtils
    {
        private static readonly WeakLruDictionary<Type, ClassContent> typeProperties = new(200);
        private const BindingFlags MemberFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        public static void CopyProperties(object source, object target, string[]? ignoreColumns = null)
        {
            Trace.Assert(source != null && target != null, "");
            bool issourceDict = source.GetType().IsAssignableFrom(typeof(Dictionary<string, object>));
            bool istargetDict = target.GetType().IsAssignableFrom(typeof(Dictionary<string, object>));
            List<string> ignoreColumnList = ignoreColumns != null && !ignoreColumns.IsNullOrEmpty() ? new(ignoreColumns) : [];
            if (!issourceDict && !istargetDict)
            {
                if (source.GetType().Equals(target.GetType()))
                {
                    CopySameType(source, target, ignoreColumnList);
                }
                else
                    SetProperties(source, target, ignoreColumnList);
            }
            else
            {
                NavigateAndAssign(issourceDict, source, istargetDict, target, ignoreColumnList);
            }
        }
        public static void CopyPropertiesWithMap(object source, object target, Dictionary<string, string> mappingDict, string[]? ignoreColumns = null)
        {
            bool issourceDict = source.GetType().IsAssignableFrom(typeof(Dictionary<string, object>));
            bool istargetDict = target.GetType().IsAssignableFrom(typeof(Dictionary<string, object>));
            List<string> ignoreColumnList = ignoreColumns != null && !ignoreColumns.IsNullOrEmpty() ? new(ignoreColumns) : [];
            if (!issourceDict && !istargetDict)
            {
                SetProperties(source, target, ignoreColumnList, mappingDict);
            }
            else
            {
                NavigateAndAssign(issourceDict, source, istargetDict, target, ignoreColumnList, mappingDict);
            }
        }

        private static void NavigateAndAssign(bool isDict, object source, bool isTargetDic, object target, List<string> ignoreColumns, Dictionary<string, string>? mappingDict = null)
        {
            if (isDict)
            {
                Dictionary<string, object>? sourceMap = source as Dictionary<string, object>;
                Trace.Assert(sourceMap != null);
                foreach (KeyValuePair<string, object> pair in sourceMap)
                {
                    if (!ignoreColumns.IsNullOrEmpty() && ignoreColumns.Contains(pair.Key))
                    {
                        continue;
                    }
                    AssignTarget(pair.Value, isTargetDic, target, pair.Key, mappingDict);
                }
            }
            else
            {
                ClassContent content = typeProperties.GetOrAdd(source.GetType(), GetTypeExpression);
                foreach (KeyValuePair<string, Func<object, object?>> pair in content.Getters)
                {
                    if (!ignoreColumns.IsNullOrEmpty() && ignoreColumns.Contains(pair.Key))
                    {
                        continue;
                    }
                    AssignTarget(pair.Value, isTargetDic, target, pair.Key, mappingDict);
                }
            }

        }
        private static void AssignTarget(object? input, bool isDict, object target, string propName, Dictionary<string, string>? mappingDict = null)
        {
            string? targetName = propName;
            mappingDict?.TryGetValue(propName, out targetName);
            if (isDict)
            {
                Dictionary<string, object>? map = target as Dictionary<string, object>;
                if (input != null)
                {
                    map?.TryAdd(targetName!, input);
                }
            }
            else
            {
                SetProperty(input, targetName!, target);
            }
        }

        private static void CopySameType(object source, object target, List<string> ignoreColumns)
        {
            ClassContent properties = typeProperties.GetOrAdd(source.GetType(), GetTypeExpression);

            foreach (KeyValuePair<string, Func<object, object?>> pair in properties.Getters)
            {
                if (!ignoreColumns.IsNullOrEmpty() && ignoreColumns.Contains(pair.Key))
                {
                    continue;
                }
                object? sourceVal = pair.Value(source);
                if (sourceVal != null && properties.Setters.TryGetValue(pair.Key, out Action<object, object?>? setter))
                {
                    setter(target, sourceVal);
                }
            }
        }
        private static void SetProperties(object input, object target, List<string> ignoreColumns, Dictionary<string, string>? mappingDict = null)
        {
            ClassContent propDict = typeProperties.GetOrAdd(input.GetType(), GetTypeExpression);
            if (!propDict.Getters.IsNullOrEmpty())
            {
                foreach (KeyValuePair<string, Func<object, object?>> pair in propDict.Getters)
                {
                    if (!ignoreColumns.IsNullOrEmpty() && ignoreColumns.Contains(pair.Key))
                    {
                        continue;
                    }
                    string? propName = pair.Key;
                    mappingDict?.TryGetValue(pair.Key, out propName);
                    SetProperty(pair.Value(input), propName!, target);
                }
            }
        }
        private static void SetProperty(object? input, string propertyName, object targetObj)
        {
            if (input != null)
            {
                ClassContent content = typeProperties.GetOrAdd(targetObj.GetType(), GetTypeExpression);
                List<string> keys = content.Getters.Keys.ToList();
                if (DaoUtils.HasColumn(keys, propertyName, out string? propName) && !string.IsNullOrWhiteSpace(propName) && content.Setters.TryGetValue(propName, out Action<object, object?>? setter) && content.MemberType.TryGetValue(propName, out Type? mType))
                {
                    setter(targetObj, ConvertUtil.ParseByType(mType, input));
                }
            }
        }

        private static ClassContent GetTypeExpression(Type taregetType)
        {
            List<MemberInfo> members = GetMember(taregetType);
            ClassContent content = new();
            foreach (MemberInfo member in members)
            {
                content.Getters.TryAdd(member.Name, CreateGetter(taregetType, member));
                content.Setters.TryAdd(member.Name, CreateSetter(taregetType, member));
                content.MemberType.TryAdd(member.Name, GetMemberType(member));
            }
            return content;
        }
        private static Func<object, object?> CreateGetter(Type selType, MemberInfo member)
        {

            ParameterExpression instanceParam = Expression.Parameter(typeof(object), "instance");
            UnaryExpression castInstance = Expression.Convert(instanceParam, selType);

            // Works for both PropertyInfo and FieldInfo
            MemberExpression memberAccess = Expression.MakeMemberAccess(castInstance, member);
            UnaryExpression castResult = Expression.Convert(memberAccess, typeof(object));

            return Expression.Lambda<Func<object, object?>>(castResult, instanceParam).Compile();
        }

        private static Action<object, object?> CreateSetter(Type selType, MemberInfo member)
        {
            Type memberType = GetMemberType(member);

            ParameterExpression instanceParam = Expression.Parameter(typeof(object), "instance");
            ParameterExpression valueParam = Expression.Parameter(typeof(object), "value");

            UnaryExpression castInstance = Expression.Convert(instanceParam, selType);
            UnaryExpression castValue = Expression.Convert(valueParam, memberType);

            MemberExpression memberAccess = Expression.MakeMemberAccess(castInstance, member);
            BinaryExpression assign = Expression.Assign(memberAccess, castValue);

            return Expression.Lambda<Action<object, object?>>(assign, instanceParam, valueParam).Compile();
        }
        private static List<MemberInfo> GetMember(Type type)
        {
            List<MemberInfo> members = [];

            PropertyInfo[] prop = type.GetProperties(MemberFlags);
            if (prop.Length > 0)
            {
                foreach (PropertyInfo info in prop)
                {
                    if (info.CanRead && info.CanWrite)
                    {
                        members.Add(info);
                    }
                }
            }
            FieldInfo[] fields = type.GetFields(MemberFlags);
            if (fields.Length > 0)
            {
                foreach (FieldInfo field in fields)
                {
                    if (!field.IsInitOnly && !field.IsLiteral)
                    {
                        members.Add(field);
                    }

                }
            }
            return members;
        }

        private static Type GetMemberType(MemberInfo member) => member switch
        {
            PropertyInfo p => p.PropertyType,
            FieldInfo f => f.FieldType,
            _ => throw new NotSupportedException()
        };
    }
    internal sealed class ClassContent
    {
        public Dictionary<string, Func<object, object?>> Getters
        {
            get; internal set;
        } = [];
        public Dictionary<string, Action<object, object?>> Setters
        {
            get; internal set;
        } = [];
        public Dictionary<string, Type> MemberType
        {
            get; internal set;
        } = [];
    }
}
