using System.Xml.Serialization;
using UnityEngine;

/**
 * XML 序列化用的一些类，用于解决 C# 自带 XML 序列化工具无法序列化Unity对象的问题
 */
namespace Demo.XmlUtil
{
    /// <summary>
    /// Vector 的 XML 序列化包装类，包括 Vector3、 Vector3Int、Vector2、Vector2Int
    /// </summary>
    public class XmlVector
    {
        [XmlAttribute("x")]
        public float x;

        [XmlAttribute("y")]
        public float y;

        [XmlAttribute("z")]
        public float z;

        #region 构造函数

        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public XmlVector()
        {
            x = 0;
            y = 0;
            z = 0;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="x">X 坐标</param>
        /// <param name="y">Y 坐标</param>
        /// <param name="z">Z 坐标</param>
        public XmlVector(float x = 0, float y = 0, float z = 0)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        #endregion

        #region Vector3 支持

        /// <summary>
        /// 从 Vector3 创建
        /// </summary>
        /// <param name="vector">Vector3</param>
        public XmlVector(Vector3 vector)
        {
            x = vector.x;
            y = vector.y;
            z = vector.z;
        }

        /// <summary>
        /// 转换为 Vector3
        /// </summary>
        /// <returns>Vector3</returns>
        public Vector3 ToVector3()
        {
            return new Vector3(x, y, z);
        }

        /// <summary>
        /// 隐式转换：从 Vector3 转换为 XmlVector
        /// </summary>
        /// <param name="vector">Vector3</param>
        public static implicit operator XmlVector(Vector3 vector)
        {
            return new XmlVector(vector);
        }

        /// <summary>
        /// 隐式转换：从 XmlVector 转换为 Vector3
        /// </summary>
        /// <param name="xmlVector">XmlVector</param>
        public static implicit operator Vector3(XmlVector xmlVector)
        {
            if (xmlVector == null)
                return Vector3.zero;
            return xmlVector.ToVector3();
        }

        #endregion

        #region Vector3Int 支持

        /// <summary>
        /// 从 Vector3Int 创建
        /// </summary>
        /// <param name="vector">Vector3Int</param>
        public XmlVector(Vector3Int vector)
        {
            x = vector.x;
            y = vector.y;
            z = vector.z;
        }

        /// <summary>
        /// 转换为 Vector3Int，会对每个值向下取整，请注意
        /// </summary>
        /// <returns>Vector3Int</returns>
        public Vector3Int ToVector3Int()
        {
            return new Vector3Int(Mathf.FloorToInt(x), Mathf.FloorToInt(y), Mathf.FloorToInt(z));
        }

        /// <summary>
        /// 隐式转换：从 Vector3Int 转换为 XmlVector
        /// </summary>
        /// <param name="vector">Vector3Int</param>
        public static implicit operator XmlVector(Vector3Int vector)
        {
            return new XmlVector(vector);
        }

        /// <summary>
        /// 隐式转换：从 XmlVector 转换为 Vector3Int
        /// </summary>
        /// <param name="xmlVector">XmlVector</param>
        public static implicit operator Vector3Int(XmlVector xmlVector)
        {
            if (xmlVector == null)
                return Vector3Int.zero;
            return xmlVector.ToVector3Int();
        }

        #endregion

        #region Vector2 支持

        /// <summary>
        /// 从 Vector2 创建（z 设为 0）
        /// </summary>
        /// <param name="vector">Vector2</param>
        public XmlVector(Vector2 vector)
        {
            x = vector.x;
            y = vector.y;
            z = 0;
        }

        /// <summary>
        /// 转换为 Vector2（忽略 z 值）
        /// </summary>
        /// <returns>Vector2</returns>
        public Vector2 ToVector2()
        {
            return new Vector2(x, y);
        }

        /// <summary>
        /// 隐式转换：从 Vector2 转换为 XmlVector
        /// </summary>
        /// <param name="vector">Vector2</param>
        public static implicit operator XmlVector(Vector2 vector)
        {
            return new XmlVector(vector);
        }

        /// <summary>
        /// 隐式转换：从 XmlVector 转换为 Vector2
        /// </summary>
        /// <param name="xmlVector">XmlVector</param>
        public static implicit operator Vector2(XmlVector xmlVector)
        {
            if (xmlVector == null)
                return Vector2.zero;
            return xmlVector.ToVector2();
        }

        #endregion

        #region Vector2Int 支持

        /// <summary>
        /// 从 Vector2Int 创建（z 设为 0）
        /// </summary>
        /// <param name="vector">Vector2Int</param>
        public XmlVector(Vector2Int vector)
        {
            x = vector.x;
            y = vector.y;
            z = 0;
        }

        /// <summary>
        /// 转换为 Vector2Int，会对每个值向下取整，请注意（忽略 z 值）
        /// </summary>
        /// <returns>Vector2Int</returns>
        public Vector2Int ToVector2Int()
        {
            return new Vector2Int(Mathf.FloorToInt(x), Mathf.FloorToInt(y));
        }

        /// <summary>
        /// 隐式转换：从 Vector2Int 转换为 XmlVector
        /// </summary>
        /// <param name="vector">Vector2Int</param>
        public static implicit operator XmlVector(Vector2Int vector)
        {
            return new XmlVector(vector);
        }

        /// <summary>
        /// 隐式转换：从 XmlVector 转换为 Vector2Int
        /// </summary>
        /// <param name="xmlVector">XmlVector</param>
        public static implicit operator Vector2Int(XmlVector xmlVector)
        {
            if (xmlVector == null)
                return Vector2Int.zero;
            return xmlVector.ToVector2Int();
        }

        #endregion

        #region 通用方法

        /// <summary>
        /// 返回对象的字符串表示
        /// </summary>
        /// <returns>字符串表示</returns>
        public override string ToString()
        {
            return $"({x}, {y}, {z})";
        }

        #endregion
    }
}