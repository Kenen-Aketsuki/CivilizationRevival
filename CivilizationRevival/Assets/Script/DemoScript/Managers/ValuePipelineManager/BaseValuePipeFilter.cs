using System;

namespace Demo.Managers
{
    /// <summary>
    /// 有参数数值流水线过滤器基类
    /// </summary>
    public abstract class BaseParamValuePipeFilter<TParam> : IValuePipeFilter
    {
        /// <summary>
        /// 数值管线步骤ID
        /// </summary>
        public abstract string Id { get; }

        /// <summary>
        /// 处理数值管线上下文（有参）
        /// </summary>
        public abstract ValuePipeContextItem HandleValuePipeContext(ValuePipeContextItem context, TParam param);


        ValuePipeContextItem IValuePipeFilter.HandleValuePipeContext(ValuePipeContextItem context, object param)
        {
            return HandleValuePipeContext(context, (TParam)param);
        }
    }

    /// <summary>
    /// 无参数数值流水线过滤器基类
    /// </summary>
    public abstract class BaseValuePipeFilter : IValuePipeFilter
    {
        /// <summary>
        /// 数值管线步骤ID
        /// </summary>
        public abstract string Id { get; }

        /// <summary>
        /// 处理数值管线上下文
        /// </summary>
        /// <param name="context">数值管线上下文</param>
        /// <param name="param">参数</param>
        /// <returns>处理后的数值管线上下文</returns>
        public abstract ValuePipeContextItem HandleValuePipeContext(ValuePipeContextItem context);

        /// <summary>
        /// 封装方法
        /// </summary>
        ValuePipeContextItem IValuePipeFilter.HandleValuePipeContext(ValuePipeContextItem context, object param)
        {
            return HandleValuePipeContext(context);
        }
    }

    /// <summary>
    /// 计算数值上下文结构体
    /// </summary>
    public struct ValuePipeContextItem
    {
        /// <summary>
        /// 数值
        /// </summary>
        public float value;

        /// <summary>
        /// 倍率
        /// </summary>
        public float rateValue;

        /// <summary>
        /// 最终计算数值
        /// </summary>
        public float finalValue => value * rateValue;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="value">数值</param>
        /// <param name="rateValue">倍率</param>
        public ValuePipeContextItem(float value = 0, float rateValue = 1)
        {
            this.value = value;
            this.rateValue = rateValue;
        }
    }

    /// <summary>
    /// 数值管线过滤器接口（统一有参/无参，调用处均传 context + param，无参时 param 为 null）
    /// </summary>
    public interface IValuePipeFilter
    {
        /// <summary>
        /// 数值管线步骤ID
        /// </summary>
        string Id { get; }

        /// <summary>
        /// 处理数值管线上下文（统一入口，无参过滤器忽略 param）
        /// </summary>
        /// <param name="context">数值管线上下文</param>
        /// <param name="param">可选参数，无参时传 null；有参时由调用方传入对应类型</param>
        /// <returns>处理后的数值管线上下文</returns>
        ValuePipeContextItem HandleValuePipeContext(ValuePipeContextItem context, object param);
    }
}