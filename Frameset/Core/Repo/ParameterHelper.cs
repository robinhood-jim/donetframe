using Frameset.Core.Common;
using Frameset.Core.Dao;
using Frameset.Core.Dao.Utils;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Frameset.Core.Repo
{
    public static class ParameterHelper
    {
        public static List<DbParameter> AddQueryParam(IAdoDao dao, FieldContent content, StringBuilder whereBuilder, int paramStartPos, out int parameterSize, Constants.SqlOperator oper, object[] values)
        {
            char perfix = SqlUtils.GetParameterPrefix(dao);
            List<DbParameter> parameters = new List<DbParameter>();
            Trace.Assert(values.Length > 0, "");
            parameterSize = 0;
            switch (oper)
            {
                case Constants.SqlOperator.EQ:
                case Constants.SqlOperator.NE:
                case Constants.SqlOperator.GT:
                case Constants.SqlOperator.LT:
                case Constants.SqlOperator.GE:
                case Constants.SqlOperator.LE:
                    whereBuilder.Append(content.FieldName).Append(GetOperator(oper)).Append(perfix).Append(Convert.ToString(paramStartPos));
                    parameters.Add(dao.GetDialect().WrapParameter(paramStartPos, values[0]));
                    parameterSize = 1;
                    break;
                case Constants.SqlOperator.BT:
                    Trace.Assert(values.Length >= 2, "");
                    whereBuilder.Append(content.FieldName).Append(GetOperator(oper)).Append(perfix).Append(Convert.ToString(paramStartPos)).Append(" AND ").Append(perfix).Append(Convert.ToString(paramStartPos + 1));
                    parameters.Add(dao.GetDialect().WrapParameter(paramStartPos, values[0]));
                    parameters.Add(dao.GetDialect().WrapParameter(paramStartPos + 1, values[1]));
                    parameterSize = 2;
                    break;
                case Constants.SqlOperator.LIKE:
                case Constants.SqlOperator.RLIKE:
                case Constants.SqlOperator.LLIKE:
                    whereBuilder.Append(content.FieldName).Append(GetOperator(oper));
                    string likeValue = Constants.CHAR_PERCENT + values[0].ToString() + Constants.CHAR_PERCENT;
                    if (oper != Constants.SqlOperator.LIKE)
                    {
                        likeValue = Constants.SqlOperator.LLIKE.Equals(oper) ? Constants.CHAR_PERCENT + values[0].ToString() : values[0].ToString() + Constants.CHAR_PERCENT;
                    }
                    parameters.Add(dao.GetDialect().WrapParameter(paramStartPos, likeValue));
                    whereBuilder.Append(perfix).Append(paramStartPos);
                    parameterSize = 1;
                    break;
                case Constants.SqlOperator.IN:
                    whereBuilder.Append(content.FieldName).Append(GetOperator(oper)).Append(Constants.CHAR_LEFTCLAUSE);
                    parameterSize = values.Length;
                    string? str = values[0].ToString();
                    Trace.Assert(!string.IsNullOrWhiteSpace(str));
                    List<object> inValues = str.Split(',').AsEnumerable<string>().Select(input => ConvertUtil.ParseByType(content.ParamType, input)).ToList();
                    inValues.ForEach(o =>
                    {
                        paramStartPos++;
                        parameters.Add(dao.GetDialect().WrapParameter(paramStartPos, o));
                        whereBuilder.Append(perfix).Append(paramStartPos).Append(',');
                    });
                    whereBuilder.Remove(whereBuilder.Length - 1, 1);
                    whereBuilder.Append(Constants.CHAR_RIHGTCLAUSE);
                    parameterSize = inValues.Count;
                    break;

            }
            return parameters;
        }
        public static string GetOperator(Constants.SqlOperator oper)
        {
            string? retOper = null;
            switch (oper)
            {
                case Constants.SqlOperator.EQ:
                    retOper = "=";
                    break;
                case Constants.SqlOperator.NE:
                    retOper = "!=";
                    break;
                case Constants.SqlOperator.GT:
                    retOper = ">";
                    break;
                case Constants.SqlOperator.LT:
                    retOper = "<";
                    break;
                case Constants.SqlOperator.GE:
                    retOper = ">=";
                    break;
                case Constants.SqlOperator.LE:
                    retOper = "<=";
                    break;
                case Constants.SqlOperator.BT:
                    retOper = " BETWEEN ";
                    break;
                case Constants.SqlOperator.LIKE:
                case Constants.SqlOperator.LLIKE:
                case Constants.SqlOperator.RLIKE:
                    retOper = " LIKE ";
                    break;
                case Constants.SqlOperator.IN:
                    retOper = " IN ";
                    break;
                case Constants.SqlOperator.NOTIN:
                    retOper = " NOT IN ";
                    break;
                default:
                    retOper = "=";
                    break;
            }
            return retOper;

        }
    }
}
