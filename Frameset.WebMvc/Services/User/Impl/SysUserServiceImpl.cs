using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.Service;
using Frameset.Core.Utils;
using Frameset.Web.Model.Org;
using Frameset.Web.Model.User;
using Frameset.Web.Services;
using Frameset.Web.Utils;
using Frameset.WebMvc.Common;
using Frameset.WebMvc.Dto;
using Frameset.WebMvc.QueryDto;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics;

namespace Frameset.WebMvc.Services.User.Impl
{
    [Service]
    public class SysUserServiceImpl : ServiceImpl<SysUser, long>, ISysUserService
    {
        [AutoInject]
        private IPasswordEncoder passwordEncoder = null!;
        [AutoInject]
        private ISecurityUtils securityUtils = null!;
        public void Search(UserQuery query, out List<SysUser> user, out List<SysRole> roles, out Dictionary<long, RoleDto> roleDict)
        {
            Dictionary<string, object> queryParameter = query.Parameters;

            SingleFilterConditionBuilder builder = SingleFilterConditionBuilder.NewBuilder<SysUser>();
            builder.AddEq(true, nameof(SysUser.Status), query.Status ? Constants.VALID : Constants.INVALID)
                .AddFilter(!string.IsNullOrWhiteSpace(query.Phone), nameof(SysUser.PhoneNum), Constants.SqlOperator.LIKE, [query.Phone])
                .AddEq(!string.IsNullOrWhiteSpace(query.AccountType), nameof(SysUser.AccountType), query.AccountType)
                .AddAnd(!string.IsNullOrWhiteSpace(query.Name), x =>
                {
                    FilterCondition cond1 = builder.Like(nameof(SysUser.UserName), query.Name);
                    FilterCondition cond2 = builder.Like(nameof(SysUser.NickName), query.Name);
                    x.Conditions.Add(builder.Or([cond1, cond2]));
                });
            user = QueryByCondition(builder.Build(), query);
            IQueryable<SysRole> roleQuery = GetDao().Query<SysRole>();
            roles = roleQuery.Where(r => r.Status.Equals(Constants.VALID)).ToList();
            roleDict = roles.Select(r => new RoleDto { Id = r.Id, RoleName = r.RoleName, RoleCode = r.RoleCode }).ToDictionary(x => x.Id, x => x);

        }

        public bool SaveUserInfo(SysUserDto dto, string password)
        {
            int count = dbContext.Count<SysUser>(u => u.PhoneNum.Equals(dto.PhoneNum) && u.AccountType == dto.AccountType && u.Status.Equals(Constants.VALID));
            if (count > 0)
            {
                throw new ServiceException($"user with phone {dto.PhoneNum} and accountType {dto.AccountType} exists!");
            }
            SysUser user = new();
            BeanUtils.CopyProperties(dto, user);
            user.Status = dto.Status ? Constants.VALID : Constants.INVALID;
            user.UserPassword = passwordEncoder.EncodeOrigin(password);
            user.UserStatus = Convert.ToInt32(WebConstants.AUDIT_TYPE.VERIFYIED);
            try
            {
                dbContext.SaveEntity(user);
                long userId = user.Id;
                List<SysUserRole> userRoles = [];
                foreach (long roleId in dto.Roles)
                {
                    userRoles.Add(new SysUserRole { RoleId = roleId, UserId = userId });
                }
                dbContext.SaveEntities(userRoles);
                return true;
            }
            catch (Exception ex)
            {
                throw new BaseSqlException(ex.Message, ex);
            }
        }
        public bool UpdateUserInfo(SysUserDto dto)
        {
            int count = dbContext.Count<SysUser>(u => u.PhoneNum.Equals(dto.PhoneNum) && u.Id != dto.Id && u.AccountType == dto.AccountType && u.Status.Equals(Constants.VALID));
            if (count > 0)
            {
                throw new ServiceException($"user with phone {dto.PhoneNum} and accountType {dto.AccountType} exists!");
            }
            SysUser user = new();
            BeanUtils.CopyProperties(dto, user);
            user.Status = dto.Status ? Constants.VALID : Constants.INVALID;
            SysUser origin = GetById(user.Id);
            List<long> originRoles = origin.UserRoles.Select(x => x.RoleId).ToList();
            List<long> diffs = originRoles.Except(dto.Roles).ToList();
            bool updateable = false;
            try
            {
                if (dbContext.UpdateEntity<SysUser, long>(user))
                {
                    updateable = true;
                }
                if (updateable && !diffs.IsNullOrEmpty() && !dto.Roles.IsNullOrEmpty())
                {
                    updateable = false;
                    updateable = DeleteAndAddByUpdate(originRoles, dto.Roles, (ids) => dbContext.Update<SysUserRole>(u => ids.Contains(u.RoleId) && u.UserId == user.Id && u.Status.Equals(Constants.VALID), u => new SysUserRole { Status = Constants.INVALID }) > 0,
                       (id) => new SysUserRole { UserId = user.Id, RoleId = id });

                }
            }
            catch (Exception ex)
            {
                throw new ServiceException(ex.Message, ex);
            }
            return updateable;
        }
        public bool Register(SysUserDto dto)
        {
            Trace.Assert(!string.IsNullOrWhiteSpace(dto.PhoneNum), "");
            int count = dbContext.Count<SysUser>(u => u.PhoneNum.Equals(dto.PhoneNum) && u.Status.Equals(Constants.VALID));
            if (count > 0)
            {
                throw new DuplicatedException($"phoneNum {dto.PhoneNum} already register!");
            }
            SysUser sysUser = new();
            BeanUtils.CopyProperties(dto, sysUser);
            sysUser.UserStatus = Convert.ToInt32(WebConstants.AUDIT_TYPE.DRAFT);
            dbContext.SaveEntity(sysUser);
            return true;
        }
        public bool CreateEmployeeAndUser(UserApply apply)
        {
            if (apply.ApplyType != Convert.ToInt32(WebConstants.ACCOUNT_TYPE.EMPLOYEE))
            {
                throw new ServiceException("apply not employee");
            }
            int count = dbContext.Count<SysUser>(u => u.PhoneNum.Equals(apply.ContactPhone) && u.Status.Equals(Constants.VALID) && u.AccountType.Equals(Convert.ToInt32(WebConstants.ACCOUNT_TYPE.EMPLOYEE).ToString()));
            if (count > 0)
            {
                throw new ServiceException($"employee with phone {apply.ContactPhone} already registered!");
            }
            Employee employee = new();
            BeanUtils.CopyProperties(apply, employee, ["Id"]);
            dbContext.SaveEntity(employee);

            SysUser user = new();
            BeanUtils.CopyProperties(apply, user);
            user.PhoneNum = apply.ContactPhone;
            user.EmployeeId = employee.Id;
            SaveEntity(user);

            return true;
        }
        public bool CreateEmployerAndUser(UserApply apply)
        {
            if (apply.ApplyType != Convert.ToInt32(WebConstants.ACCOUNT_TYPE.EMPLOYER))
            {
                throw new ServiceException("apply not employer");
            }
            int count = dbContext.Count<SysUser>(u => u.PhoneNum.Equals(apply.ContactPhone) && u.Status.Equals(Constants.VALID) && u.AccountType.Equals(Convert.ToInt32(WebConstants.ACCOUNT_TYPE.EMPLOYER).ToString()));
            if (count > 0)
            {
                throw new ServiceException($"employee with phone {apply.ContactPhone} already registered!");
            }
            Employer employer = new();
            BeanUtils.CopyProperties(apply, employer, ["Id"]);
            dbContext.SaveEntity(employer);
            SysUser user = new();
            BeanUtils.CopyProperties(apply, user);
            user.PhoneNum = apply.ContactPhone;
            user.EmployerId = employer.Id;
            SaveEntity(user);
            //
            Enterprise enterprise = new();
            BeanUtils.CopyProperties(apply, enterprise, ["Id"]);
            enterprise.Name = apply.EnterpriseName;
            enterprise.OwnerId = employer.Id;
            dbContext.SaveEntity(enterprise);
            //
            SysOrg topOrg = new();
            BeanUtils.CopyProperties(enterprise, topOrg, ["Id"]);
            topOrg.EntId = enterprise.Id;
            topOrg.Level = 1;
            dbContext.SaveEntity(topOrg);

            return true;
        }
    }
}
