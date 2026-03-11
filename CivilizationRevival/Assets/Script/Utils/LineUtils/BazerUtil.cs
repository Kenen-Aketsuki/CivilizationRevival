using System.Collections;
using System.Collections.Generic;
using UnityEditor.U2D.Path;
using UnityEngine;

/// <summary>
/// 贝塞尔曲线工具类，用于计算贝塞尔曲线上的点
/// </summary>
public class BazerUtil : BaseSingleton<BazerUtil>
{
    /// <summary>
    /// 获取三次贝塞尔曲线上某位置的点
    /// 注意：使用三次贝塞尔曲线，控制点数量必须为4
    /// </summary>
    /// <param name="controlPoints">控制点，一个起点一个终点两个中间控制点</param>
    /// <param name="persant">当前位置比例，取值范围0-1</param>
    /// <returns>当前位置</returns>   
    public Vector3 GetBazerPoint(List<Vector3> controlPoints, float persant)
    {
        if (controlPoints.Count < 4)
        {
            throw new System.ArgumentException("三次贝塞尔曲线需要至少4个控制点");
        }

        // 计算贝塞尔参数
        float u = 1 - persant;
        float tt = persant * persant;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * persant;

        // 计算曲线上的点
        Vector3 point = uuu * controlPoints[0]; // 第一项
        point += 3 * uu * persant * controlPoints[1]; // 第二项
        point += 3 * u * persant * controlPoints[2]; // 第三项
        point += ttt * controlPoints[3]; // 第四项

        return point;
    }

    /// <summary>
    /// 获取三次贝塞尔曲线在某点的切线方向
    /// </summary>
    /// <param name="controlPoints">控制点，一个起点一个终点两个中间控制点</param>
    /// <param name="persant">当前位置比例，取值范围0-1</param>
    /// <returns>该位置的切线方向向量</returns>
    /// <exception cref="System.ArgumentException"></exception>
    public Vector3 GetCubicBezierTangent(List<Vector3> controlPoints, float persant)
    {
        if (controlPoints.Count < 4)
        {
            throw new System.ArgumentException("三次贝塞尔曲线计算切线必须使用4个控制点");
        }

        float u = 1 - persant;
        float uu = u * u;
        float t2 = persant * persant;
        float tt = persant * t2;

        // 计算切线方向
        Vector3 tangent = 3 * uu * (controlPoints[1] - controlPoints[0]); // 第一段的导数
        tangent += 6 * u * persant * (controlPoints[2] - controlPoints[1]); // 第二段的导数
        tangent += 3 * t2 * (controlPoints[3] - controlPoints[2]); // 第三段的导数

        tangent.Normalize();

        return tangent;
    }
}
