using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.FileSystem;
using Frameset.Core.Query;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text;
using System.Threading;

namespace Frameset.Core.Dao.Meta;

public interface ISqlDialect
{
    DbConnection GetDbConnection(string connectStr);
    DbCommand GetDbCommand(DbConnection connection, string sql);
    DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction);
    DbCommand GetDbCommand(DbConnection connection);
    DbParameter WrapParameter(int pos, object value);
    DbParameter WrapParameter(string column, object value);
    DbParameter WrapParameterDefine(string column, DbType type);
    DbParameter? WrapProcedureCursor(string column);
    bool SupportAutoIncrement();
    bool SupportSequence();
    long QueryIdentityByTable(IAdoDao dao, DbConnection connection, string schema, string tableName);
    long QuerySequenceValue(IAdoDao dao, DbConnection connection, string sequenceName);
    string GetDecimalScript(int scale, int precise);
    string GetDecimalScript(FieldContent content);
    string GenerateSequenceFunc(string sequenceName);
    string GetSqlCurrentSequenceValue(string sequenceName);
    string GetSqlNextSequenceValue(string sequenceName);
    string GenerateFieldDefine(FieldContent content);
    string GenerateCountSql(string inputSql);
    string GeneratePageSql(string baseSql, PageQuery query);
    string GetVarcharFormat(FieldContent content);
    string GetCharFormat(FieldContent content);
    string GetTimestampFormat(FieldContent content);
    long BatchInsert<V>(IAdoDao dao, DbConnection connection, IEnumerable<V> models, CancellationToken token, int batchSize = 10000) where V : notnull;
    long BatchInsert(IAdoDao dao, DbConnection connection, string schema, string tableName,
        List<DataSetColumnMeta> metas, IEnumerable<Dictionary<string, object>> models, CancellationToken token,
        int batchSize = 10000);
    string GetIntegerFormat(FieldContent content);
    string GetShortFormat(FieldContent content);
    string GetLongFormat(FieldContent content);
    string GetFloatFormat(FieldContent content);
    string GetDoubleFormat(FieldContent content);
    string GetDateFormat(FieldContent content);
    string GetBlobFormat(FieldContent content);
    string GetNumericFormat(FieldContent content);
    string GetClobFormat(FieldContent content);
    string AppendKeyHolder();
    string AppendSequence(string sequenceName);
    string AppendAutoIncrement();
    string GetFieldDefineScript(FieldContent content);
    void AppendAdditionalScript(StringBuilder buidler, Dictionary<string, object> paramMap);
    void ExecuteNoQuery(DbConnection connection, string sql);
    Constants.DbType GetDbType();
    string GetTruncateTableStatement(string tableName);
    int BatchInsert<T>(IAdoDao dao, DbConnection dbConnection, List<T> entitys, int batchSize = 1000);
    DbConnectInfo GetConnectInfo(string schema, Dictionary<string, object> dict);
    string GetConnectionString(DbConnectInfo connectInfo);
    List<ColumnMeta> GetMeta(DataTable table);
    Constants.SqlType GetSqlType(string dbColumnType);
    string GetDefaultScheam();
}