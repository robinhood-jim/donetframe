using Frameset.Core.Annotation;
using Frameset.Core.Model;

namespace Frameset.Web.Model.User
{
    [MappingEntity("t_user_apply")]
    public class UserApply : BaseEntity
    {
        [MappingField(IfPrimary = true, IfIncrement = true)]
        public long Id
        {
            get; set;
        }
        public string ContactPhone
        {
            get; set;
        } = string.Empty;
        public string Name
        {
            get; set;
        } = string.Empty;
        public string CreditNo
        {
            get; set;
        } = string.Empty;
        public string CreditIdentifier
        {
            get; set;
        } = string.Empty;
        public string EnterpriseName
        {
            get; set;
        } = string.Empty;
        public string Industry
        {
            get; set;
        } = string.Empty;
        public int ApplyType
        {
            get; set;
        }
        public int AuditState
        {
            get; set;
        }
        public string District
        {
            get; set;
        } = string.Empty;
        public string Address
        {
            get; set;
        } = string.Empty;
        public string AuditMessage
        {
            get; set;
        } = string.Empty;
        public DateTime ApplyTime
        {
            get; set;
        } = DateTime.Now;
        public int Gender
        {
            get; set;
        }
        public DateTime? BirthDay
        {
            get; set;
        }
    }
}
