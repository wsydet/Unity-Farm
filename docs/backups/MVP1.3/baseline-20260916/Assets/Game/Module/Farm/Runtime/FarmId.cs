using System;

namespace Game.Farm
{
    /// <summary>稳定 ID 保留原文，按 Ordinal、大小写敏感比较；不做 Trim 或大小写转换。</summary>
    public readonly struct FarmId : IEquatable<FarmId>, IComparable<FarmId>
    {
        #region 内部参数
        public string Value { get; }
        public bool IsValid
        {
            get
            {
                if (string.IsNullOrEmpty(Value)) return false;
                for (int i = 0; i < Value.Length; i++)
                {
                    char c = Value[i];
                    if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z')
                        && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') return false;
                }
                return true;
            }
        }
        #endregion

        // --------------------------------------------------------
        #region 外部方法
        // 保留非法输入以便操作入口返回统一失败结果；default 表示未指定。
        public FarmId(string value) { Value = value; }
        public bool Equals(FarmId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is FarmId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public int CompareTo(FarmId other) => string.Compare(Value, other.Value, StringComparison.Ordinal);
        public override string ToString() => Value ?? string.Empty;
        #endregion
    }
}
