using Frameset.Core.Dao;
using System;
using System.Data.Common;

namespace Frameset.Core.Context
{
    public interface IUnitofWork : IDisposable
    {
        DbTransaction BeginTransaction();
        void Commit();
        void Rollback();
        DbConnection GetConnection();
        void SetAdoDao(IAdoDao dao);
        DbTransaction? CurrentTransaction();
        void SetDsName(string dsName = "core");
        void TurnOffAutoCommit();
        void ResetAutoCommit();
    }
}
