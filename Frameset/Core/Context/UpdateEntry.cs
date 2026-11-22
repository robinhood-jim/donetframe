using Frameset.Core.Model;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Frameset.Core.Context
{
    public class UpdateEntry : IDisposable
    {
        public List<EffectEntry> EffectEntrys
        {
            get; set;
        } = [];
        public long LastUpdateTs
        {
            get; set;
        }

        public void Insert(BaseEntity entity)
        {
            EffectEntry effect = new EffectEntry(EFFECTTYPE.Insert);
            effect.Entity = entity;
            EffectEntrys.Add(effect);
            RecordTime();
        }
        public void Update(BaseEntity origin, BaseEntity update)
        {
            EffectEntry effect = new EffectEntry(EFFECTTYPE.Update);
            effect.Entity = update;
            effect.OriginEntity = origin;
            EffectEntrys.Add(effect);
            RecordTime();
        }
        public void Delete<V, P>(List<P> pkList) where V : BaseEntity
        {
            EffectEntry effect = new EffectEntry(EFFECTTYPE.Delete);
            effect.PkList = pkList.Cast<object>().ToList();
            EffectEntrys.Add(effect);
            RecordTime();
        }

        public void DeleteLogic<V, P>(List<P> pkList, string logicColumn, int status) where V : BaseEntity
        {
            EffectEntry effect = new EffectEntry(EFFECTTYPE.DeleteLogic);
            effect.PkList = pkList.Cast<object>().ToList();
            effect.UpdateStatus = status;
            effect.LogicColumn = logicColumn;
            EffectEntrys.Add(effect);
            RecordTime();
        }
        private void RecordTime()
        {
            LastUpdateTs = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public void Dispose()
        {
            EffectEntrys.Clear();
            GC.SuppressFinalize(this);
        }
    }
    public enum EFFECTTYPE
    {
        Insert,
        Update,
        Delete,
        DeleteLogic
    }
    public class EffectEntry
    {
        public EffectEntry(EFFECTTYPE effectType)
        {
            EffectType = effectType;
        }
        public EFFECTTYPE EffectType
        {
            get; set;
        }
        public BaseEntity Entity
        {
            get; set;
        } = null!;
        public BaseEntity OriginEntity
        {
            get; set;
        } = null!;
        public List<object> PkList
        {
            get; set;
        } = null!;
        public string LogicColumn
        {
            get; set;
        } = string.Empty;
        public int UpdateStatus
        {
            get; set;
        }

    }
}
