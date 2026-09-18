using System;
using System.Collections.Generic;

namespace Game.Farm
{
    /// <summary>无参数有限顺序定义。身份独立于名称；运行时复制整份定义。</summary>
    public sealed class FarmJobDefinition
    {
        #region 内部参数
        public string Id { get; }
        public string Name { get; }
        public long Version { get; }
        public IReadOnlyList<FarmInstruction> Body { get; }
        #endregion
        // --------------------------------------------------------
        #region 外部方法
        public FarmJobDefinition(string id, string name, long version, IEnumerable<FarmInstruction> body)
        {
            Id = id; Name = name; Version = version;
            var rows = new List<FarmInstruction>();
            if (body == null) throw new ArgumentNullException(nameof(body));
            foreach (var row in body) rows.Add(row?.Copy());
            rows.Sort((a, b) => a == null ? (b == null ? 0 : 1) : b == null ? -1 : a.Order.CompareTo(b.Order));
            Body = rows.AsReadOnly();
        }

        internal FarmJobDefinition Copy() => new FarmJobDefinition(Id, Name, Version, Body);
        #endregion
    }
}
