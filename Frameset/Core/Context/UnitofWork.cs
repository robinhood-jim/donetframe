using Frameset.Core.Dao;
using Frameset.Core.Exceptions;
using Frameset.Core.Utils;
using System;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Threading;

namespace Frameset.Core.Context
{
    public class UnitofWork : IUnitofWork
    {
        private IAdoDao? dao;
        private DbTransaction? transaction;
        private DbConnection? connection;
        int _disposeCounter;
        private string dsName = null!;
        public DbTransaction? CurrentTransaction() => transaction;
        public UnitofWork()
        {

        }
        public UnitofWork(IAdoDao dao)
        {
            this.dao = dao;
        }
        public void SetDsName(string dsName = "core")
        {
            dao = DAOFactory.GetAdoDao(dsName);
            this.dsName = dsName;
        }
        public void SetAdoDao(IAdoDao dao)
        {
            if (this.dao == null)
            {
                this.dao = dao;
            }
        }
        public void TurnOffAutoCommit()
        {
            DbContextFactory.GetContext(dsName).SetAutoCommit(false);
        }
        public void ResetAutoCommit()
        {
            DbContextFactory.GetContext(dsName).ResetCommitStatus();
        }

        public void Commit()
        {
            try
            {
                if (transaction != null)
                {
                    transaction.Commit();
                }
            }
            catch (Exception ex)
            {
                LogUtils.Error($"encounter error {ex.Message}");
                throw new BaseSqlException(ex.Message, ex);
            }
            finally
            {
                DoClear();
            }
        }

        public DbTransaction BeginTransaction()
        {
            Trace.Assert(dao != null);
            if (transaction != null)
            {
                return transaction;
            }
            try
            {
                if (connection == null)
                {
                    connection = dao.GetDialect().GetDbConnection(dao.GetConnectString());
                }
                CheckOpen();
                transaction = connection.BeginTransaction();
                return transaction;
            }
            catch (Exception ex)
            {
                throw new BaseSqlException(ex.Message, ex);
            }
        }

        public DbConnection GetConnection()
        {
            Trace.Assert(dao != null);
            if (connection != null)
            {
                return connection;
            }
            try
            {
                connection = dao.GetDialect().GetDbConnection(dao.GetConnectString());
                return connection;
            }
            catch (Exception ex)
            {
                throw new BaseSqlException(ex.Message, ex);
            }
        }
        public void Rollback()
        {
            try
            {
                if (transaction != null)
                {
                    transaction.Rollback();
                }
            }
            catch (Exception ex)
            {
                LogUtils.Error($"encounter error {ex.Message}");
            }
            finally
            {
                DoClear();
            }

        }
        internal void DoClear()
        {
            dao = null;
            transaction?.Dispose();
            transaction = null;
            if (connection != null)
            {
                if (connection.State == ConnectionState.Open)
                {
                    connection.Close();
                }
                connection.Dispose();
                connection = null;
            }

        }
        ~UnitofWork() => this.Dispose();

        public void Dispose()
        {
            if (Interlocked.Increment(ref _disposeCounter) != 1) return;
            try
            {
                this.Rollback();
            }
            finally
            {
                GC.SuppressFinalize(this);
            }

        }
        protected void CheckOpen()
        {
            if (connection != null && connection.State != ConnectionState.Open)
            {
                connection.Open();
            }
        }
    }
}
