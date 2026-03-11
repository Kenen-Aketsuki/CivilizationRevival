using System;

namespace Cfg
{
    /// <summary>
    /// 棋子组件字段特性，用于自定义 Inspector 中字段的显示
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public class PieceComFieldAttribute : Attribute
    {
        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// 提示信息
        /// </summary>
        public string Tooltip { get; set; }

        public PieceComFieldAttribute() { }

        public PieceComFieldAttribute(string displayName)
        {
            DisplayName = displayName;
        }
    }
}

