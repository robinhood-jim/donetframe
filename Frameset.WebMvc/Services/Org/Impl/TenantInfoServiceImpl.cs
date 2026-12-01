using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Exceptions;
using Frameset.Core.Service;
using Frameset.Web.Model.Org;
using Frameset.Web.Model.User;
using Frameset.WebMvc.Common;
using Frameset.WebMvc.Services.User;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics;

namespace Frameset.WebMvc.Services.Org.Impl
{
    [Service]
    public class TenantInfoServiceImpl : ServiceImpl<TenantInfo, long>, ITenantInfoService
    {
        [AutoInject]
        private ISysUserService userService = null!;

        public bool ActivateEnterprise(long tenantId)
        {
            TenantInfo info = GetById(tenantId);
            Trace.Assert(info != null, "");
            Enterprise enterprise = dbContext.GetById<Enterprise, long>(info.EntId);
            Employer employer = dbContext.GetById<Employer, long>(enterprise.OwnerId);
            Trace.Assert(employer != null, "");

            //List<SysUser> users = dbContext.QueryByCondition<SysUser>(build.Build());
            List<SysUser> users = dbContext.Query<SysUser>().Where(u => u.EmployeeId == enterprise.OwnerId && u.AccountType.Equals(WebConstants.ACCOUNT_TYPE.EMPLOYER)).ToList();
            //get enterprise employer 
            if (!users.IsNullOrEmpty())
            {
                SysUser employerUser = users[0];
                TenantUser user = new TenantUser
                {
                    UserId = employerUser.Id,
                    TenantId = tenantId,
                    Type = (int)WebConstants.ACCOUNT_TYPE.ORGADMIN,
                };
                return dbContext.SaveEntity<TenantUser>(user);
            }
            else
            {
                throw new ConfigMissingException("employer does't have any valid account!");
            }
        }

        public List<Dictionary<string, object>> GetUserTenants(long userId)
        {
            SysUser user = userService.GetById(userId);
            if (user == null || !Constants.VALID.Equals(user.Status))
            {
                throw new ConfigMissingException("user doesn't exists or is forzen!");
            }
            if (WebConstants.ACCOUNT_TYPE.SYSADMIN.Equals(user.AccountType))
            {
                return [];
            }
            else
            {
                Dictionary<string, object> queryDict = [];
                queryDict.TryAdd("status", Constants.VALID);
                queryDict.TryAdd("userId", userId);
                List<Dictionary<string, object>>? tenants = QueryMapper("Frameset.Core.Query.Sys", "getUserTenants", queryDict).Cast<Dictionary<string, object>>().ToList();
                if (WebConstants.ACCOUNT_TYPE.ORGADMIN.Equals(user.AccountType) && tenants.IsNullOrEmpty())
                {
                    throw new ConfigMissingException($"ORGADMIN {user.UserName} doen't manage any orgranization");
                }
                else if (tenants.IsNullOrEmpty())
                {
                    throw new ConfigMissingException($"{user.UserName} doen't belong to any orgranization");
                }
                return tenants;
            }

        }

        public bool Invite(long tenantId, List<long> empIds)
        {
            throw new NotImplementedException();
        }
    }
}
