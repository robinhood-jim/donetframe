using Frameset.Core.Context;
using Frameset.Core.Utils;
using Frameset.Web.Annotation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;
using System.Text;

namespace Frameset.Web.Utils
{
    public class RepeatedSubmitCache
    {
        public static readonly string LASTACCESSTS = "__lastTs";
        public static readonly string FIRSTACCESSTS = "__firstTs";
        public static readonly string NUMBER = "__number";
        public static readonly string BANNIPS = "banIps";
        private readonly IDatabase _redisDb;
        private int bannedHours = 1;
        public RepeatedSubmitCache(int dbNum = 1)
        {
            IConnectionMultiplexer redis = RegServiceContext.GetBean<IConnectionMultiplexer>();
            _redisDb = redis.GetDatabase(dbNum);
            IConfiguration configuration = RegServiceContext.GetBean<IConfiguration>();
            string? bannedHourStr = configuration["BannedTimeOut"];
            if (!string.IsNullOrWhiteSpace(bannedHourStr))
            {
                bannedHours = Convert.ToInt32(bannedHourStr);
            }
        }
        public async Task<(bool, string)> DoRequestPermitAsync(HttpRequest request, RepeatSubmitAttribute attribute)
        {
            string requestPath = request.Path;
            string method = request.Method;
            string? ip = request.GetClientIpAddress(true);
            string message = string.Empty;
            if (string.IsNullOrWhiteSpace(ip))
            {
                return (false, "you hidden ip address!");
            }
            if (IsIpBanned(ip))
            {
                message = "you ip was temporary banned for access this url too frequently!";
                return (false, message);
            }
            StringBuilder builder = new StringBuilder(requestPath);
            builder.Append('|').Append(ip).Append('|').Append(method);
            HashEntry[] entries = _redisDb.HashGetAll(builder.ToString());
            long currentTs = DateTimeUtils.GetCurrentTimestamp();
            if (!IsRepeated(entries, attribute, currentTs))
            {
                HashEntry[] entries1 = new HashEntry[3];
                if (entries.Length == 0)
                {
                    entries1[0] = new HashEntry(FIRSTACCESSTS, currentTs);
                    entries1[1] = new HashEntry(LASTACCESSTS, currentTs);
                    entries1[2] = new HashEntry(NUMBER, 1);
                }
                else
                {
                    List<HashEntry> list = new(entries);
                    HashEntry firstAccess = list.Where(x => x.Name.Equals(FIRSTACCESSTS)).FirstOrDefault();
                    HashEntry accessNum = list.Where(x => x.Name.Equals(NUMBER)).FirstOrDefault();
                    int accessNumber = (int)accessNum.Value + 1;
                    entries1[0] = firstAccess;
                    entries1[1] = new HashEntry(LASTACCESSTS, currentTs);
                    entries1[2] = new HashEntry(NUMBER, accessNumber);
                }
                await _redisDb.HashSetAsync(builder.ToString(), entries1);
                await _redisDb.KeyExpireAsync(builder.ToString(), TimeSpan.FromMilliseconds(attribute.AllowInterval));
                return (true, string.Empty);
            }
            if (attribute.AllowAccessNum > 0 && attribute.BannIp)
            {
                LogUtils.Warn($"ban ip {ip} for one hour!");
                await _redisDb.StringSetAsync(BANNIPS + '_' + ip, 1);
                await _redisDb.KeyExpireAsync(BANNIPS + '_' + ip, TimeSpan.FromHours(bannedHours));
            }
            return (false, "you access this url too frequently,please try again later!");
        }
        private bool IsRepeated(HashEntry[] entries, RepeatSubmitAttribute attribute, long currentTs)
        {
            if (entries.Length > 0)
            {
                bool repeated = false;
                List<HashEntry> list = new(entries);
                HashEntry lastAccess = list.Where(x => x.Name.Equals(LASTACCESSTS)).FirstOrDefault();
                HashEntry fristAccess = list.Where(x => x.Name.Equals(FIRSTACCESSTS)).FirstOrDefault();
                HashEntry accessNum = list.Where(x => x.Name.Equals(NUMBER)).FirstOrDefault();
                if (attribute.AllowAccessNum > 0)
                {
                    repeated = CompareVisitNumber(fristAccess, currentTs, attribute.AllowInterval, accessNum, attribute.AllowAccessNum);
                }
                else
                {
                    repeated = CompareTime(lastAccess, currentTs, attribute.AllowInterval);
                }
                return repeated;
            }
            return false;
        }
        private bool CompareVisitNumber(HashEntry firstAccess, long currentTs, long allowInterval, HashEntry currentNum, int allowNum)
        {
            long firstTs = (long)firstAccess.Value;
            int curNum = (int)currentNum.Value;
            if (currentTs - firstTs <= allowInterval)
            {
                return curNum + 1 > allowNum;
            }
            return false;
        }
        private bool CompareTime(HashEntry lastAccess, long currentTs, long allowInterval)
        {
            return currentTs - (long)lastAccess.Value < allowInterval;
        }
        private bool IsIpBanned(string ip)
        {
            return _redisDb.KeyExists(BANNIPS + '_' + ip);
        }
    }
}
