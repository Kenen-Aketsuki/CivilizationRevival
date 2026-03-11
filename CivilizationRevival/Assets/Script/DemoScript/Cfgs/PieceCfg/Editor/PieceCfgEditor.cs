using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Reflection;

namespace Cfg
{
    [CustomEditor(typeof(PieceCfg))]
    public class PieceCfgEditor : Editor
    {
        private PieceCfg pieceCfg;
        private PieceComType selectedComType = PieceComType.Move;

        private void OnEnable()
        {
            pieceCfg = target as PieceCfg;
            
            // 检查并修复依赖关系
            ValidateAndFixDependencies();
        }

        /// <summary>
        /// 验证并修复组件依赖关系
        /// </summary>
        private void ValidateAndFixDependencies()
        {
            if (pieceCfg == null || pieceCfg.ComponentConfigs == null) return;

            List<string> addedDependencies = new List<string>();
            bool needFix = false;

            // 检查每个组件的依赖
            foreach (var config in pieceCfg.ComponentConfigs.ToList())
            {
                if (config == null || config.DependList == null || config.DependList.Count == 0)
                    continue;

                // 检查是否缺少依赖
                foreach (var dependType in config.DependList)
                {
                    if (!pieceCfg.ComponentConfigs.Any(c => c != null && c.ComType == dependType))
                    {
                        needFix = true;
                        // 自动添加缺失的依赖
                        AddComponent(dependType, true);
                        
                        string dependName = GetComNameByType(dependType);
                        addedDependencies.Add($"{config.ComName} 需要 {dependName}");
                    }
                }
            }

            // 如果自动修复了依赖，显示提示
            if (needFix && addedDependencies.Count > 0)
            {
                Debug.LogWarning($"⚠️ 检测到缺失的依赖组件，已自动添加 nanoda:\n  " + 
                    string.Join("\n  ", addedDependencies));
                EditorUtility.SetDirty(pieceCfg);
            }
        }

        /// <summary>
        /// 尝试移除组件，检查依赖关系
        /// </summary>
        private bool TryRemoveComponent(PieceComBase componentToRemove)
        {
            if (componentToRemove == null) return false;

            // 查找依赖于当前组件的其他组件
            List<string> dependentComponents = new List<string>();
            
            foreach (var config in pieceCfg.ComponentConfigs)
            {
                if (config == null || config == componentToRemove) continue;
                
                if (config.DependList != null && config.DependList.Contains(componentToRemove.ComType))
                {
                    dependentComponents.Add(config.ComName);
                }
            }

            // 如果有其他组件依赖当前组件，阻止删除并显示提示
            if (dependentComponents.Count > 0)
            {
                string dependentList = string.Join("、", dependentComponents);
                EditorUtility.DisplayDialog(
                    "⚠️ 无法删除",
                    $"无法删除 {componentToRemove.ComName}！\n\n以下组件依赖于它：\n\n{dependentList}\n\n请先删除依赖组件，才能删除此组件。",
                    "确定"
                );
                
                Debug.LogWarning($"⚠️ 无法删除 {componentToRemove.ComName}，以下组件依赖于它: {dependentList} nanoda");
                return false;
            }

            // 执行删除
            pieceCfg.ComponentConfigs.Remove(componentToRemove);
            EditorUtility.SetDirty(pieceCfg);
            Debug.Log($"🗑️ 已删除 {componentToRemove.ComName} 组件 nanoda");
            
            return true;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // 处理快捷键
            HandleKeyboardShortcuts();

            // 绘制保存按钮
            DrawSaveButton();
            EditorGUILayout.Space();

            DrawBasicInfo();
            EditorGUILayout.Space();

            DrawECSConfiguration();
            EditorGUILayout.Space();

            serializedObject.ApplyModifiedProperties();
        }

        /// <summary>
        /// 处理键盘快捷键
        /// </summary>
        private void HandleKeyboardShortcuts()
        {
            Event e = Event.current;
            
            // Ctrl+S (Windows/Linux) 或 Cmd+S (Mac)
            if (e.type == EventType.KeyDown && 
                (e.control || e.command) && 
                e.keyCode == KeyCode.S)
            {
                SaveAsset();
                e.Use(); // 消费事件，防止继续传播
            }
        }

        /// <summary>
        /// 绘制保存按钮
        /// </summary>
        private void DrawSaveButton()
        {
            EditorGUILayout.BeginHorizontal();
            
            GUILayout.FlexibleSpace();
            
            GUI.backgroundColor = Color.green;
            if (GUILayout.Button("💾 保存配置 (Ctrl+S)", GUILayout.Height(30), GUILayout.Width(200)))
            {
                SaveAsset();
            }
            GUI.backgroundColor = Color.white;
            
            GUILayout.FlexibleSpace();
            
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// 保存资产
        /// </summary>
        private void SaveAsset()
        {
            if (pieceCfg == null) return;

            // 标记为脏状态
            EditorUtility.SetDirty(pieceCfg);
            
            // 强制保存资产
            AssetDatabase.SaveAssets();
            
            // 刷新资产数据库
            AssetDatabase.Refresh();
            
            Debug.Log($"✅ 已保存配置: {pieceCfg.name} nanoda");
        }

        private void DrawBasicInfo()
        {
            EditorGUILayout.LabelField("📋 基础信息", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();

            pieceCfg.Id = EditorGUILayout.TextField("ID:", pieceCfg.Id);
            pieceCfg.Name = EditorGUILayout.TextField("名称:", pieceCfg.Name);

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(pieceCfg);
            }
        }

        private void DrawECSConfiguration()
        {
            EditorGUILayout.LabelField("⚙️ ECS 组件配置", EditorStyles.boldLabel);

            // 显示已添加的组件列表
            if (pieceCfg.ComponentConfigs != null && pieceCfg.ComponentConfigs.Count > 0)
            {
                EditorGUILayout.LabelField("已添加的组件:", EditorStyles.boldLabel);

                for (int i = 0; i < pieceCfg.ComponentConfigs.Count; i++)
                {
                    var config = pieceCfg.ComponentConfigs[i];
                    if (config == null) continue;

                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.BeginHorizontal();

                    // 显示组件类型
                    EditorGUILayout.LabelField($"🔹 {config.ComName}", EditorStyles.boldLabel);

                    // 删除按钮
                    if (GUILayout.Button("删除", GUILayout.Width(60)))
                    {
                        // 检查是否有其他组件依赖于当前组件
                        if (TryRemoveComponent(config))
                        {
                            GUIUtility.ExitGUI();
                            return;
                        }
                    }

                    EditorGUILayout.EndHorizontal();

                    // 根据类型绘制配置项
                    EditorGUI.BeginChangeCheck();
                    DrawComponentConfig(config);
                    if (EditorGUI.EndChangeCheck())
                    {
                        EditorUtility.SetDirty(pieceCfg);
                    }

                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("暂无组件配置", MessageType.Info);
            }

            EditorGUILayout.Space();

            // 添加新组件
            EditorGUILayout.LabelField("添加新组件:", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            // 组件类型选择
            selectedComType = (PieceComType)EditorGUILayout.EnumPopup("组件类型:", selectedComType);

            // 添加按钮
            if (GUILayout.Button("➕ 添加组件", GUILayout.Width(120)))
            {
                AddComponent(selectedComType);
            }

            EditorGUILayout.EndHorizontal();

            // 显示当前可添加的组件类型快捷按钮
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("快捷添加:", EditorStyles.label);
            EditorGUILayout.BeginHorizontal();

            foreach (PieceComType type in System.Enum.GetValues(typeof(PieceComType)))
            {
                // 检查是否已存在该类型的组件
                bool exists = pieceCfg.ComponentConfigs != null &&
                              pieceCfg.ComponentConfigs.Any(c => c != null && c.ComType == type);

                GUI.enabled = !exists;
                GUI.backgroundColor = exists ? Color.gray : Color.green;

                // 获取组件名称用于显示
                string comName = GetComNameByType(type);
                if (GUILayout.Button($"+ {comName}"))
                {
                    AddComponent(type);
                }

                GUI.backgroundColor = Color.white;
                GUI.enabled = true;
            }

            EditorGUILayout.EndHorizontal();

            if (pieceCfg.ComponentConfigs != null && pieceCfg.ComponentConfigs.Any(c => c != null))
            {
                EditorGUILayout.HelpBox("💡 提示：每种组件类型只能添加一次", MessageType.Info);
            }
        }

        private void DrawComponentConfig(PieceComBase config)
        {
            if (config == null) return;

            // 使用反射获取所有公共字段（包括继承的字段）
            Type configType = config.GetType();
            FieldInfo[] fields = configType.GetFields(BindingFlags.Public | BindingFlags.Instance);

            foreach (FieldInfo field in fields)
            {
                // 跳过基类中定义的字段（如果有的话）
                if (field.DeclaringType == typeof(PieceComBase))
                    continue;

                DrawField(config, field);
            }
        }

        /// <summary>
        /// 根据字段类型自动绘制对应的编辑器控件
        /// </summary>
        private void DrawField(object obj, FieldInfo field)
        {
            // 检查是否有自定义特性
            var attribute = field.GetCustomAttribute(typeof(PieceComFieldAttribute)) as PieceComFieldAttribute;

            string label = attribute?.DisplayName ?? FormatFieldName(field.Name);
            string tooltip = attribute?.Tooltip;
            Type fieldType = field.FieldType;
            object currentValue = field.GetValue(obj);

            // 创建带提示的 GUIContent
            GUIContent guiContent = string.IsNullOrEmpty(tooltip)
                ? new GUIContent(label)
                : new GUIContent(label, tooltip);

            try
            {
                object newValue = null;

                // 根据字段类型绘制对应的控件
                if (fieldType == typeof(int))
                {
                    int intValue = (int)currentValue;
                    newValue = EditorGUILayout.IntField(label, intValue);
                }
                else if (fieldType == typeof(float))
                {
                    float floatValue = (float)currentValue;
                    newValue = EditorGUILayout.FloatField(label, floatValue);
                }
                else if (fieldType == typeof(bool))
                {
                    newValue = EditorGUILayout.Toggle(label, (bool)currentValue);
                }
                else if (fieldType == typeof(string))
                {
                    newValue = EditorGUILayout.TextField(label, (string)currentValue);
                }
                else if (fieldType == typeof(Vector2))
                {
                    newValue = EditorGUILayout.Vector2Field(label, (Vector2)currentValue);
                }
                else if (fieldType == typeof(Vector3))
                {
                    newValue = EditorGUILayout.Vector3Field(label, (Vector3)currentValue);
                }
                else if (fieldType == typeof(Color))
                {
                    newValue = EditorGUILayout.ColorField(label, (Color)currentValue);
                }
                else if (fieldType.IsEnum)
                {
                    newValue = EditorGUILayout.EnumPopup(label, (Enum)currentValue);
                }
                else if (fieldType == typeof(AnimationCurve))
                {
                    newValue = EditorGUILayout.CurveField(label, (AnimationCurve)currentValue);
                }
                else if (typeof(UnityEngine.Object).IsAssignableFrom(fieldType))
                {
                    newValue = EditorGUILayout.ObjectField(label, (UnityEngine.Object)currentValue, fieldType, false);
                }
                else if (fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(List<>))
                {
                    // 处理 List 类型
                    DrawList(obj, field, label, tooltip);
                    return; // List 的修改已在 DrawList 中处理，直接返回
                }
                else
                {
                    // 不支持的类型，显示提示
                    EditorGUILayout.LabelField(label, $"(不支持的类型: {fieldType.Name})");
                    return;
                }

                // 如果值发生变化，更新字段
                if (newValue != null && !newValue.Equals(currentValue))
                {
                    field.SetValue(obj, newValue);
                }
            }
            catch (Exception e)
            {
                EditorGUILayout.LabelField(label, $"(渲染错误: {e.Message})");
            }
        }

        /// <summary>
        /// 绘制 List 类型字段
        /// </summary>
        private void DrawList(object obj, FieldInfo field, string label, string tooltip)
        {
            var list = field.GetValue(obj) as System.Collections.IList;
            if (list == null) return;

            Type listType = field.FieldType;
            Type elementType = listType.GetGenericArguments()[0];

            // 显示列表标题和大小
            EditorGUILayout.BeginVertical("box");
            
            EditorGUILayout.BeginHorizontal();
            bool foldout = EditorGUILayout.Foldout(true, string.IsNullOrEmpty(tooltip) ? label : $"{label} (鼠标悬停查看说明)", true);
            
            // 添加元素按钮
            if (GUILayout.Button("➕", GUILayout.Width(30)))
            {
                object newElement = CreateDefaultValue(elementType);
                list.Add(newElement);
                EditorUtility.SetDirty(target);
            }
            
            EditorGUILayout.LabelField($"共 {list.Count} 项", GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(tooltip))
            {
                EditorGUILayout.HelpBox(tooltip, MessageType.Info);
            }

            if (foldout)
            {
                EditorGUI.indentLevel++;
                
                for (int i = 0; i < list.Count; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    
                    // 绘制列表元素
                    object element = list[i];
                    object newElement = DrawListElement(element, elementType, i);
                    
                    if (newElement != null && !newElement.Equals(element))
                    {
                        list[i] = newElement;
                        EditorUtility.SetDirty(target);
                    }
                    
                    // 删除按钮
                    if (GUILayout.Button("✖", GUILayout.Width(30)))
                    {
                        list.RemoveAt(i);
                        EditorUtility.SetDirty(target);
                        EditorGUILayout.EndHorizontal();
                        break;
                    }
                    
                    EditorGUILayout.EndHorizontal();
                }
                
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// 绘制列表元素
        /// </summary>
        private object DrawListElement(object element, Type elementType, int index)
        {
            // 如果是基本类型，直接绘制
            if (elementType == typeof(int))
            {
                return EditorGUILayout.IntField($"元素 {index}:", (int)element);
            }
            else if (elementType == typeof(float))
            {
                return EditorGUILayout.FloatField($"元素 {index}:", (float)element);
            }
            else if (elementType == typeof(string))
            {
                return EditorGUILayout.TextField($"元素 {index}:", (string)element);
            }
            else if (elementType == typeof(bool))
            {
                return EditorGUILayout.Toggle($"元素 {index}:", (bool)element);
            }
            else if (elementType.IsEnum)
            {
                return EditorGUILayout.EnumPopup($"元素 {index}:", (Enum)element);
            }
            else if (elementType.IsClass)
            {
                // 如果是类类型，绘制其所有字段
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField($"▼ 元素 {index}", EditorStyles.boldLabel);
                
                if (element != null)
                {
                    FieldInfo[] fields = elementType.GetFields(BindingFlags.Public | BindingFlags.Instance);
                    foreach (FieldInfo f in fields)
                    {
                        DrawField(element, f);
                    }
                }
                
                EditorGUILayout.EndVertical();
                return element;
            }
            
            return element;
        }

        /// <summary>
        /// 创建类型的默认值
        /// </summary>
        private object CreateDefaultValue(Type type)
        {
            if (type == typeof(int)) return 0;
            if (type == typeof(float)) return 0f;
            if (type == typeof(string)) return "";
            if (type == typeof(bool)) return false;
            if (type.IsEnum) return Enum.GetValues(type).GetValue(0);
            
            // 对于类类型，尝试创建实例
            if (type.IsClass)
            {
                try
                {
                    return Activator.CreateInstance(type);
                }
                catch
                {
                    return null;
                }
            }
            
            return null;
        }

        /// <summary>
        /// 格式化字段名称，使其更易读
        /// 例如: MoveSpeed -> 移动速度, AttackPower -> 攻击力
        /// </summary>
        private string FormatFieldName(string fieldName)
        {
            // 如果需要，可以在这里添加自定义的字段名称映射
            // 这里提供一个简单的驼峰命名转换
            if (string.IsNullOrEmpty(fieldName))
                return fieldName;

            // 在大写字母前插入空格
            string formatted = System.Text.RegularExpressions.Regex.Replace(fieldName, "([A-Z])", " $1").Trim();

            // 首字母大写
            if (formatted.Length > 0)
            {
                formatted = char.ToUpper(formatted[0]) + formatted.Substring(1);
            }

            return formatted + ":";
        }

        private void AddComponent(PieceComType type, bool isAutoDependency = false)
        {
            if (pieceCfg.ComponentConfigs == null)
            {
                pieceCfg.ComponentConfigs = new List<PieceComBase>();
            }

            // 检查是否已存在该类型的组件
            if (pieceCfg.ComponentConfigs.Any(c => c != null && c.ComType == type))
            {
                if (!isAutoDependency)
                {
                    string comName = GetComNameByType(type);
                    EditorUtility.DisplayDialog("警告", $"已存在 {comName} 组件！", "确定");
                }
                return;
            }

            // 使用反射自动创建对应类型的实例
            PieceComBase newConfig = CreateComponentByType(type);

            if (newConfig != null)
            {
                // 先添加依赖的组件（递归处理）
                if (newConfig.DependList != null && newConfig.DependList.Count > 0)
                {
                    List<string> addedDependencies = new List<string>();
                    
                    foreach (var dependType in newConfig.DependList)
                    {
                        // 检查依赖是否已存在
                        if (!pieceCfg.ComponentConfigs.Any(c => c != null && c.ComType == dependType))
                        {
                            // 递归添加依赖组件
                            AddComponent(dependType, true);
                            
                            string dependName = GetComNameByType(dependType);
                            addedDependencies.Add(dependName);
                        }
                    }
                    
                    // 如果自动添加了依赖，显示提示
                    if (addedDependencies.Count > 0 && !isAutoDependency)
                    {
                        string dependList = string.Join("、", addedDependencies);
                        Debug.Log($"🔗 自动添加依赖组件: {dependList} nanoda");
                    }
                }
                
                // 添加当前组件
                pieceCfg.ComponentConfigs.Add(newConfig);
                EditorUtility.SetDirty(pieceCfg);
                
                string logPrefix = isAutoDependency ? "🔗" : "✅";
                Debug.Log($"{logPrefix} 添加了 {newConfig.ComName} 组件配置nanoda");
            }
            else
            {
                string comName = GetComNameByType(type);
                Debug.LogError($"❌ 无法创建 {comName} 组件，找不到对应的类型nanoda");
            }
        }

        /// <summary>
        /// 使用反射根据枚举类型创建对应的组件实例
        /// </summary>
        private PieceComBase CreateComponentByType(PieceComType type)
        {
            // 获取当前程序集中所有继承自 PieceComBase 的类型
            Assembly assembly = Assembly.GetAssembly(typeof(PieceComBase));
            Type[] types = assembly.GetTypes();

            foreach (Type t in types)
            {
                // 检查是否继承自 PieceComBase，且不是抽象类
                if (t.IsSubclassOf(typeof(PieceComBase)) && !t.IsAbstract)
                {
                    try
                    {
                        // 尝试创建实例
                        PieceComBase instance = (PieceComBase)Activator.CreateInstance(t);

                        // 检查是否是目标类型
                        if (instance.ComType == type)
                        {
                            return instance;
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"⚠️ 无法创建类型 {t.Name} 的实例: {e.Message}");
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 根据组件类型获取组件名称
        /// </summary>
        private string GetComNameByType(PieceComType type)
        {
            // 尝试创建临时实例来获取名称
            PieceComBase tempInstance = CreateComponentByType(type);
            if (tempInstance != null)
            {
                return tempInstance.ComName;
            }

            // 如果无法创建实例，返回枚举名称
            return type.ToString();
        }
    }
}

