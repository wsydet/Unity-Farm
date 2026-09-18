using System.Collections.Generic;

namespace Game.Farm
{
    /// <summary>实例所有的注册表；重复注册不覆盖，快照保持 ID 的 Ordinal 顺序。</summary>
    public sealed class FarmObjectRegistry<T> where T : class
    {
        #region 内部参数
        private readonly Dictionary<FarmId, T> _objects = new Dictionary<FarmId, T>();
        public int Count => _objects.Count;
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        public FarmOperationResult Register(FarmId id, T value)
        {
            if (!id.IsValid) return new FarmOperationResult(FarmResultCode.InvalidId);
            if (value == null) return new FarmOperationResult(FarmResultCode.InvalidArgument);
            if (_objects.ContainsKey(id)) return new FarmOperationResult(FarmResultCode.DuplicateId);
            _objects.Add(id, value);
            return new FarmOperationResult(FarmResultCode.Success);
        }

        public bool TryGet(FarmId id, out T value) => _objects.TryGetValue(id, out value);

        public FarmOperationResult Unregister(FarmId id)
        {
            if (!id.IsValid) return new FarmOperationResult(FarmResultCode.InvalidId);
            return new FarmOperationResult(_objects.Remove(id) ? FarmResultCode.Success : FarmResultCode.TargetNotFound);
        }

        public IReadOnlyList<FarmId> GetIds()
        {
            var ids = new List<FarmId>(_objects.Keys);
            ids.Sort();
            return ids.AsReadOnly();
        }

        internal void Replace(FarmId id, T value) { _objects[id] = value; }
        #endregion
    }
}
