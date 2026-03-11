using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

internal class AudioMgr : BaseSingleton<AudioMgr>
{
    //支持的音频扩展名
    string[] AUDIO_EXPAND_NAMES = { ".wav", ".mp3", ".ogg" };
    AudioType[] AUDIO_TYPES = { AudioType.WAV, AudioType.MPEG, AudioType.OGGVORBIS };

    /// <summary>
    /// 读取数据包中的音频文件
    /// </summary>
    /// <param name="audioPath">文件路径</param>
    /// <param name="callback">加载完成回调</param>
    /// <param name="args">回调参数</param>
    /// <exception cref="PathIsNullException">路径为空异常</exception>
    /// <exception cref="FileNotFoundException">文件不存在异常</exception>
    public void LoadDataPackAudio(string audioPath, Action<AudioClip, object> callback, object args = null)
    {
        IReleaseable storedItem = ReleaseMgr.I.GetResourceItem(audioPath);
        if (storedItem != null)
        {
            ReleaseMgr.I.AddResource(audioPath);
            if (callback != null) callback((storedItem as AssetItem<AudioClip>).item, args);
            return;
        }

        if (string.IsNullOrEmpty(audioPath)) throw new PathIsNullException();

        int i = 0;
        string finalPath = "";
        for (; i < AUDIO_EXPAND_NAMES.Length; i++)
        {
            finalPath = audioPath + AUDIO_EXPAND_NAMES[i];
            if (File.Exists(audioPath + AUDIO_EXPAND_NAMES[i])) break;
        }
        if (i == AUDIO_EXPAND_NAMES.Length) throw new FileNotFoundException(audioPath);

        UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file:///" + finalPath, AUDIO_TYPES[i]);
        UnityWebRequestAsyncOperation opera = www.SendWebRequest();

        IEnumerator WwwWaiter()
        {
            while (!opera.isDone)
            {
                yield return null;
            }
            AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
            clip.name = Path.GetFileName(finalPath);
            ReleaseMgr.I.AddResource(audioPath, new AssetItem<AudioClip>(clip, ResLoadType.DataPack));

            if (callback != null) callback(clip, args);
        }

        AsyncWaiter.I.StartCoroutine(WwwWaiter());
    }

    /// <summary>
    /// 加载音频资源（通用方法）
    /// </summary>
    /// <param name="audioPath">音频路径</param>
    /// <param name="callback">加载完成回调</param>
    /// <param name="args">回调参数</param>
    public void LoadAudio(string audioPath, Action<AudioClip, object> callback, object args = null)
    {
        AssetLoader.LoadResource<AudioClip>(audioPath, callback, args);
    }

    /// <summary>
    /// 同步加载音频资源
    /// </summary>
    /// <param name="audioPath">音频路径</param>
    /// <returns>加载的音频，失败返回null</returns>
    public AudioClip LoadAudioSync(string audioPath)
    {
        return AssetLoader.LoadResourceSync<AudioClip>(audioPath);
    }

    /// <summary>
    /// 释放音频资源
    /// </summary>
    /// <param name="audioPath">音频路径</param>
    public void ReleaseAudio(string audioPath)
    {
        AssetLoader.ReleaseResource(audioPath);
    }

    /// <summary>
    /// 检查音频资源是否存在
    /// </summary>
    /// <param name="audioPath">音频路径</param>
    /// <returns>是否存在</returns>
    public bool HasAudio(string audioPath)
    {
        return AssetLoader.HasResource(audioPath);
    }
}
