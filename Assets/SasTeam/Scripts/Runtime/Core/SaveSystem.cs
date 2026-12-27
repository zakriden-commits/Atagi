using System;
using System.IO;
using UnityEngine;

namespace SasTeam.Core
{
    /// <summary>Сохранение и загрузка JSON в Application.persistentDataPath.</summary>
    public static class SaveSystem
    {
        /// <summary>Базовая папка сохранений.</summary>
        public static string Root => Application.persistentDataPath;

        /// <summary>Полный путь к файлу сохранения.</summary>
        public static string GetPath(string fileName) => Path.Combine(Root, fileName);

        /// <summary>Сохранить объект в JSON.</summary>
        public static bool Save<T>(T data, string fileName)
        {
            try
            {
                string path = GetPath(fileName);
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(path, json);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Не удалось сохранить " + fileName + ": " + e.Message);
                return false;
            }
        }

        /// <summary>Загрузить объект из JSON. Возвращает null, если файла нет.</summary>
        public static T Load<T>(string fileName) where T : class, new()
        {
            try
            {
                string path = GetPath(fileName);
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrEmpty(json)) return null;
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Не удалось загрузить " + fileName + ": " + e.Message);
                return null;
            }
        }

        /// <summary>Есть ли файл сохранения.</summary>
        public static bool Exists(string fileName) => File.Exists(GetPath(fileName));

        /// <summary>Удалить файл сохранения.</summary>
        public static void Delete(string fileName)
        {
            try
            {
                string path = GetPath(fileName);
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Не удалось удалить " + fileName + ": " + e.Message);
            }
        }

        /// <summary>Папка для фотографий (создаётся при необходимости).</summary>
        public static string GetPhotoFolder(string subFolder)
        {
            string path = Path.Combine(Root, subFolder);
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
            return path;
        }

        /// <summary>Загрузить фото с диска в текстуру.</summary>
        public static Texture2D LoadTexture(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
                return tex.LoadImage(bytes) ? tex : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSystem] Не удалось загрузить фото " + path + ": " + e.Message);
                return null;
            }
        }
    }
}
