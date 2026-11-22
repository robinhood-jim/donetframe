using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.Linq;
using Frameset.Core.Service;
using Frameset.Web.Model.Org;
using Frameset.Web.Model.User;
using Frameset.Web.Utils;
using Frameset.WebMvc.Common;
using Frameset.WebMvc.Dto;
using Frameset.WebMvc.QueryDto;
using Frameset.WebMvc.Vo;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics;

namespace Frameset.WebMvc.Services.Org.Impl
{
    [Service]
    public class SysOrgServiceImpl : ServiceImpl<SysOrg, long>, ISysOrgService
    {
        [AutoInject]
        private IRegionService regionService = null!;
        [AutoInject]
        private ISecurityUtils securityUtils = null!;

        public List<SysOrgVO> QueryOrg(SysOrgDto dto)
        {
            CheckPermission();
            Dictionary<long, List<SysOrgVO>> pidDict = GetSubDict();
            if (pidDict.TryGetValue(0, out List<SysOrgVO>? topList))
            {
                foreach (SysOrgVO vo in topList)
                {
                    RecursiveDown(pidDict, vo);
                }
                return topList;
            }
            throw new WebException("you have not any org tree");
        }
        private void RecursiveDown(Dictionary<long, List<SysOrgVO>> dict, SysOrgVO current)
        {
            if (dict.TryGetValue(current.Id, out List<SysOrgVO> childrens))
            {
                foreach (SysOrgVO vo in childrens)
                {
                    current.Children.Add(vo);
                    RecursiveDown(dict, vo);
                }
            }
        }
        public WebPageDto<SysOrgUserVO> QueryOrgUsers(SysOrgUserDto dto)
        {
            CheckPermission();
            Trace.Assert(dto != null, "");
            Dictionary<long, List<SysOrgVO>> pidDict = GetSubDict();
            List<long> pids = [];
            GetSubIds(pidDict, dto.Pid, pids);
            IQueryable<Employee> employees = dbContext.Query<Employee>();
            IQueryable<SysOrgEmployee> orgEmployees = dbContext.Query<SysOrgEmployee>();
            IQueryable<SysOrgUserVO>? queryable = null;
            if (string.Equals(dto.SelType, Constants.VALID, StringComparison.OrdinalIgnoreCase))
            {
                queryable = employees.Join(orgEmployees, e => e.Id, em => em.EmpId, (employees, orgEmployees) => new { employees, orgEmployees })
                    .Where(joined => pids.Contains(joined.orgEmployees.OrgId) && joined.employees.Status.Equals(Constants.VALID))
                    .Select(joined => new SysOrgUserVO
                    {
                        Id = joined.employees.Id,
                        Name = joined.employees.Name,
                        Address = joined.employees.Address,
                        BrithDay = joined.employees.BrithDay,
                        ContactPhone = joined.employees.ContactPhone,
                        CreditNo = joined.employees.CreditNo,
                        District = joined.employees.District,
                        Gender = joined.employees.Gender
                    }).Skip(Convert.ToInt32(dto.PageSize * (dto.CurrentPage - 1))).Take(Convert.ToInt32(dto.PageSize));
            }
            else
            {
                queryable = employees.Where(emp => !orgEmployees.Any(orgemp => orgemp.EmpId == emp.Id && pids.Contains(orgemp.OrgId)))
                    .Select(emp => new SysOrgUserVO
                    {
                        Id = emp.Id,
                        Name = emp.Name,
                        Address = emp.Address,
                        BrithDay = emp.BrithDay,
                        ContactPhone = emp.ContactPhone,
                        CreditNo = emp.CreditNo,
                        District = emp.District,
                        Gender = emp.Gender
                    })
                    .Skip(Convert.ToInt32(dto.PageSize * (dto.CurrentPage - 1))).Take(Convert.ToInt32(dto.PageSize));
            }
            var users = queryable?.ToList().Select(x =>
            {
                List<string> regionNames = regionService.GetRegionNames(x.District);
                if (!regionNames.IsNullOrEmpty())
                {
                    x.Province = regionNames[0];
                    x.City = regionNames[1];
                    x.District = regionNames[2];
                }
                return x;
            }).ToList();

            return new WebPageDto<SysOrgUserVO>
            {
                Total = (queryable.Provider as CustomQueryProvider).QueryCount,
                PageSize = dto.PageSize,
                CurrentPage = dto.CurrentPage,
                Records = users
            };

        }
        private void GetSubIds(Dictionary<long, List<SysOrgVO>> pidDict, long pid, List<long> ids)
        {
            if (!ids.Contains(pid))
            {
                ids.Add(pid);
            }

            if (pidDict.TryGetValue(pid, out List<SysOrgVO> orgs))
            {
                if (!orgs.IsNullOrEmpty())
                {
                    foreach (SysOrgVO vo in orgs)
                    {
                        GetSubIds(pidDict, vo.Id, ids);
                    }
                }
            }
        }
        private Dictionary<long, List<SysOrgVO>> GetSubDict()
        {
            if (!securityUtils.IsLoginUserOrgAdmin() && !securityUtils.IsLoginUserSysAdmin())
            {
                throw new WebException("login user is not admin!");
            }
            long? tenantId = securityUtils.GetLoginTenant();
            List<SysOrg> orgs = Query().Where(o => o.Status.Equals(Constants.VALID)).WhereIf(tenantId != null && tenantId != 0, o => o.TenantId == tenantId).ToList();
            List<SysOrgVO> sysOrgs = orgs.Select(x => SysOrgVO.FromEntity(x)).ToList();
            return sysOrgs.GroupBy(x => x.Pid).ToDictionary(x => x.Key, x => x.ToList());
        }

        public int JoinOrg(HttpContext context, long orgId, List<long> employeeIds)
        {
            CheckPermission(context, orgId);
            List<SysUser> users = dbContext.Query<SysUser>().Where(u => employeeIds.Contains(u.EmployeeId) && u.Status.Equals(Constants.VALID)).ToList();
            Trace.Assert(!employeeIds.IsNullOrEmpty() && employeeIds.Count == users.Count, "");
            List<long> uids = users.Select(x => x.Id).ToList();
            List<SysUserOrg> userOrgs = [];
            List<SysOrgEmployee> sysOrgEmployees = [];
            try
            {
                dbContext.SetAutoCommit(false);
                for (int i = 0; i < uids.Count; i++)
                {
                    SysUserOrg sysUserOrg = new SysUserOrg()
                    {
                        OrgId = orgId,
                        UserId = uids[i]
                    };
                    userOrgs.Add(sysUserOrg);
                }
                dbContext.SaveEntities(userOrgs);
                for (int i = 0; i < employeeIds.Count; i++)
                {
                    SysOrgEmployee sysOrgEmployee = new()
                    {
                        OrgId = orgId,
                        EmpId = employeeIds[i]
                    };
                    sysOrgEmployees.Add(sysOrgEmployee);
                }
                dbContext.SaveEntities<SysOrgEmployee>(sysOrgEmployees);
                dbContext.SaveChanges();
                return 1;
            }
            catch (Exception ex)
            {
                throw new ServiceException(ex.Message, ex);
            }
            finally
            {
                dbContext.ResetCommitStatus();
            }
        }
        public int RemoveFromOrg(HttpContext context, long orgId, List<long> employeeIds)
        {
            CheckPermission(context, orgId);
            List<SysUser> users = dbContext.Query<SysUser>().Where(u => employeeIds.Contains(u.EmployeeId) && u.Status.Equals(Constants.VALID)).ToList();
            Trace.Assert(!employeeIds.IsNullOrEmpty() && employeeIds.Count == users.Count, "");
            TenantInfo info = GetTenantInfoByOrg(orgId);
            List<long> userIds = users.Select(x => x.Id).ToList();
            try
            {
                dbContext.SetAutoCommit(false);
                dbContext.Update<SysUserOrg>(u => userIds.Contains(u.UserId) && u.OrgId == orgId && u.Status.Equals(Constants.VALID), () => new SysUserOrg { Status = Constants.INVALID });
                dbContext.Update<SysOrgEmployee>(u => employeeIds.Contains(u.EmpId) && u.Status.Equals(Constants.VALID), () => new SysOrgEmployee { Status = Constants.INVALID });
                dbContext.SaveChanges();
                return 1;
            }
            catch (Exception ex)
            {
                throw new ServiceException(ex.Message, ex);
            }
            finally
            {
                dbContext.ResetCommitStatus();
            }
        }
        public bool AssignAdmin(long orgId, long adminUserId)
        {
            return true;
        }
        public void CheckPermission(HttpContext context, long orgId)
        {
            if (!IsLoginUserOrgAdmin(context, orgId) && !securityUtils.IsLoginUserSysAdmin() && !IsLoginUserOrgOwner(context, orgId))
            {
                throw new OperationNotAllowedException("you have no right to access");
            }
        }
        public void CheckPermission()
        {
            if (!securityUtils.IsLoginUserOrgAdmin() && !securityUtils.IsLoginUserSysAdmin())
            {
                throw new OperationNotAllowedException("you have no right to access");
            }
        }
        public bool IsLoginUserOrgAdmin(HttpContext context, long orgId)
        {
            if (securityUtils.IsLoginUserOrgAdmin())
            {
                string? userId = securityUtils.GetLoginUser();
                Trace.Assert(!string.IsNullOrWhiteSpace(userId), "");
                TenantInfo info = GetTenantInfoByOrg(orgId);
                SingleFilterConditionBuilder builder = SingleFilterConditionBuilder.NewBuilder<TenantUser>();
                builder.AddEq(nameof(TenantUser.TenantId), info.Id).AddEq(nameof(TenantUser.UserId), Convert.ToInt64(userId));
                List<TenantUser> tenantUsers = dbContext.QueryByCondition<TenantUser>(builder.Build());
                if (!tenantUsers.IsNullOrEmpty() && tenantUsers[0].Type == (int)WebConstants.TENANT_TYPE.ORGADMIN)
                {
                    return true;
                }
            }
            return false;
        }
        public bool IsLoginUserOrgOwner(HttpContext context, long orgId)
        {
            string? userId = securityUtils.GetLoginUser();
            Trace.Assert(!string.IsNullOrWhiteSpace(userId), "");
            SysUser user = dbContext.GetById<SysUser, long>(Convert.ToInt64(userId));
            if (user.EmployerId > 0)
            {
                Employer employer = dbContext.GetById<Employer, long>(user.EmployerId);
                Trace.Assert(employer != null, "");
                Dictionary<string, object> queryDict = [];
                queryDict.TryAdd("employerId", employer.Id);
                queryDict.TryAdd("orgId", orgId);
                int count = dbContext.ExecuteMapper("Frameset.Core.Query.Sys", "isOwnerOfOrg", queryDict);
                return count == 1;
            }
            return false;
        }
        private TenantInfo GetTenantInfoByOrg(long orgId)
        {
            List<TenantInfo> tenants = dbContext.QueryModelsByField<TenantInfo>(nameof(TenantInfo.OrgId), Constants.SqlOperator.EQ, [orgId]);
            Trace.Assert(!tenants.IsNullOrEmpty() && tenants.Count == 1, "org tenant not exist or not unique!");
            return tenants[0];
        }
    }
}
