using System;
using System.Runtime.CompilerServices;

namespace Utils
{
    /// <summary>
    /// 基于枚举的键类型，用 (枚举类型, 枚举整数值) 作为字典键，避免装箱。
    /// 与具体业务（如事件系统）无关，可复用于任意枚举索引场景。
    /// </summary>
    public struct EnumKey : IEquatable<EnumKey>
    {
        public readonly Type EnumType;
        public readonly int EnumValue;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EnumKey(Enum enumValue)
        {
            EnumType = enumValue.GetType();
            EnumValue = Convert.ToInt32(enumValue);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(EnumKey other)
        {
            return EnumType == other.EnumType && EnumValue == other.EnumValue;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals(object obj)
        {
            return obj is EnumKey other && Equals(other);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            return HashCode.Combine(EnumType, EnumValue);
        }
    }
}
