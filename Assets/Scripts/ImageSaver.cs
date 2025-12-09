using System;
using System.IO;
using UnityEngine;

public static class ImageSaver
{
    /// <summary>
    /// Texture2D를 PNG로 저장하고, 저장된 전체 파일 경로를 반환.
    /// 저장 위치: Application.persistentDataPath/DogImages/dog_yyyyMMdd_HHmmss.png
    /// </summary>
    public static string SaveTextureToPng(Texture2D tex)
    {
        if (tex == null)
            throw new ArgumentNullException(nameof(tex));

        string folder = Path.Combine(Application.persistentDataPath, "DogImages");
        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        string fileName = "dog_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
        string fullPath = Path.Combine(folder, fileName);

        byte[] pngBytes = tex.EncodeToPNG();
        File.WriteAllBytes(fullPath, pngBytes);

        Debug.Log("[ImageSaver] Saved: " + fullPath);
        return fullPath;
    }
}
