using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace Atagi.Game.EditorTools
{
    /// <summary>
    /// Автоматическое скачивание ассетов из публичной папки Google Drive
    /// прямо из редактора Unity: модели/анимации Mixamo, киты Kenney (вокзал, дороги),
    /// текстуры снега. Раскладывает по нужным папкам проекта и импортирует.
    ///
    /// Меню: Atagi → 0. Скачать персонажа · 0.2 Скачать вокзал и снег.
    /// Никаких ручных копирований и переименований.
    /// </summary>
    public static class AtagiAssetDownloader
    {
        private const string DriveUrl = "https://drive.usercontent.google.com/download?id={0}&export=download&confirm=t";

        private const string CharacterFolder = "Assets/Atagi/Art/Characters/Ryzhik";
        private const string StationFolder = "Assets/Atagi/Resources/Atagi/Station";
        private const string TextureFolder = "Assets/Atagi/Resources/Atagi/Textures";

        private enum Kind
        {
            Model,
            ZipModels,
            Texture
        }

        private struct Entry
        {
            public string Id;
            public string FileName;
            public Kind Kind;
            public string TargetFolder;

            public Entry(string id, string fileName, Kind kind, string targetFolder)
            {
                Id = id;
                FileName = fileName;
                Kind = kind;
                TargetFolder = targetFolder;
            }
        }

        // ID файлов из папки Drive (обновляется при добавлении новых файлов).
        /// <summary>Кэш скачанных файлов вне проекта: переживает переустановку/пересборку проекта.</summary>
        private static string CacheFolder
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Atagi", "AssetCache");
            }
        }

        private static readonly Entry[] CharacterEntries =
        {
            new Entry("1aaWaCU5sa3fJ9XWqPghdDIxr4tJq1fIl", "Standing Idle.fbx", Kind.Model, CharacterFolder),
            new Entry("1o8NvPUYmdQPsgQsARw_4GVmjho8micCc", "Walking.fbx", Kind.Model, CharacterFolder),
            new Entry("1uwsp1nMJhux08nEWA-lAh3bi82nfAtT-", "Running.fbx", Kind.Model, CharacterFolder),
            new Entry("1noEe3elqoBkirAoUe-4XGYcLX4YiPFhh", "Jump.fbx", Kind.Model, CharacterFolder),
            new Entry("1-5_ArNwUN6xS0nmxdruuP4JkmtwYlh9i", "Jumping.fbx", Kind.Model, CharacterFolder),
            new Entry("1_vwVJP_QpWmzcpyWOmfsazOwfKyhOd5M", "Hook Punch.fbx", Kind.Model, CharacterFolder),
            new Entry("1vwC-WwDsh2vXlNSJu4YTZqQJXVqhR8Ei", "Ch42_nonPBR.fbx", Kind.Model, CharacterFolder),
            new Entry("1aFGtxj0o6rlmmOteuSYPOzLbDkT30aRu", "Breathing Idle.fbx", Kind.Model, CharacterFolder),
            new Entry("1K9JvfumFBBRtKHTH07qYj1-ylVxHrrt4", "Running (1).fbx", Kind.Model, CharacterFolder),
            new Entry("19_ko8f147kOtnIYL54bc4TBfifEhTl0B", "Zombie Punching.fbx", Kind.Model, CharacterFolder),
            new Entry("148W8Mjzso4opJZVyrArJBa5WMPGawmKW", "Unarmed Jump.fbx", Kind.Model, CharacterFolder),
            new Entry("1T_-Qp_jqbiRQ-ZgY3en4vYOt9LseQF1g", "Injured Run Jump.fbx", Kind.Model, CharacterFolder),
            new Entry("1oBPLTSBDlcyZuGC6zSTdKxfG8-YsfuNS", "Dying.fbx", Kind.Model, CharacterFolder)
        };

        private static readonly Entry[] EnvironmentEntries =
        {
            new Entry("1n3PcOhCdBKgFvYyj7y15aOuj2P0T2PMF", "kenney_city-kit-commercial_2.1.zip", Kind.ZipModels, StationFolder + "/CityKitCommercial"),
            new Entry("1VpYlno3ClwuFC7sFkeqxK9HhXvk3eB1a", "kenney_city-kit-roads.zip", Kind.ZipModels, StationFolder + "/CityKitRoads"),
            new Entry("17q6iQ4Sg9U-7hZlJ3NjVlzX7yQfxaQbM", "road-pack.fbx", Kind.Model, StationFolder + "/RoadPack"),
            new Entry("1k1wm2M1YkXVjtXwlW9fqze1RXfKgrky", "Models pack psx.zip", Kind.ZipModels, StationFolder + "/PsxModels"),
            new Entry("1Q05MuhmBY-X9gTqs-rW-WccK226jQ-6S", "snow_01_translucent_2k.png", Kind.Texture, TextureFolder),
            new Entry("1BaGzqfmIc2dpXhuEXaBsDpMfF49MBFDO", "snow_01_disp_2k.png", Kind.Texture, TextureFolder),
            new Entry("19rhfBt5Q0RQEAbLvl8YyGcBnj76mapgb", "snow_01_rough_2k.jpg", Kind.Texture, TextureFolder)
        };

        private static Queue<Entry> _queue;
        private static Entry _current;
        private static UnityWebRequest _request;
        private static string _tempPath;
        private static int _total;
        private static int _done;
        private static int _failed;
        private static int _restored;

        [MenuItem("Atagi/1. Скачать ассеты из Drive", false, 0)]
        public static void DownloadAll()
        {
            var all = new List<Entry>();
            all.AddRange(CharacterEntries);
            all.AddRange(EnvironmentEntries);
            Start(all.ToArray());
        }

        private static void Start(Entry[] entries)
        {
            if (_request != null)
            {
                EditorUtility.DisplayDialog("Atagi · Загрузка", "Загрузка уже идёт — дождитесь окончания.", "Ок");
                return;
            }

            EnsureFolder("Assets/Atagi/Art/Characters/Ryzhik");
            EnsureFolder("Assets/Atagi/Resources/Atagi/Station");
            EnsureFolder("Assets/Atagi/Resources/Atagi/Textures");

            _queue = new Queue<Entry>();
            _total = 0;
            _done = 0;
            _failed = 0;
            _restored = 0;

            for (int i = 0; i < entries.Length; i++)
            {
                string target = entries[i].Kind == Kind.ZipModels
                    ? entries[i].TargetFolder
                    : entries[i].TargetFolder + "/" + entries[i].FileName;

                // Уже скачано — пропускаем.
                if (entries[i].Kind == Kind.ZipModels ? AssetDatabase.IsValidFolder(entries[i].TargetFolder) : File.Exists(target))
                    continue;

                // Уже качали раньше — берём из кэша, интернет не нужен.
                if (RestoreFromCache(entries[i]))
                {
                    _restored++;
                    continue;
                }

                _queue.Enqueue(entries[i]);
                _total++;
            }

            if (_total == 0)
            {
                AssetDatabase.Refresh();

                string already = _restored > 0
                    ? "Всё уже было скачано ранее (" + _restored + " файлов восстановлены из кэша)."
                    : "Всё уже скачано.";

                Debug.Log("<b>[Atagi]</b> " + already + " Дальше: Atagi → 2. Собрать персонажа → Atagi → 3. Собрать сцену → Play.");
                EditorUtility.DisplayDialog("Atagi · Загрузка",
                    already + "\n\nДальше: Atagi → 2. Собрать персонажа → Atagi → 3. Собрать сцену → Play.", "Ок");
                return;
            }

            Debug.Log("[Atagi] Скачиваю файлов: " + _total);
            EditorApplication.update += Tick;
            StartNext();
        }

        private static void StartNext()
        {
            if (_queue.Count == 0)
            {
                Finish();
                return;
            }

            _current = _queue.Dequeue();
            _tempPath = Path.Combine(Path.GetTempPath(), "atagi_" + Guid.NewGuid().ToString("N") + Path.GetExtension(_current.FileName));

            string url = string.Format(DriveUrl, _current.Id);

            _request = UnityWebRequest.Get(url);
            _request.downloadHandler = new DownloadHandlerFile(_tempPath);
            _request.timeout = 600;

            EditorUtility.DisplayProgressBar("Atagi · Загрузка ассетов",
                _current.FileName + "  (" + (_done + 1) + "/" + _total + ")", (float)_done / Mathf.Max(1, _total));

            _request.SendWebRequest();
        }

        private static void Tick()
        {
            if (_request == null)
                return;

            if (!_request.isDone)
            {
                EditorUtility.DisplayProgressBar("Atagi · Загрузка ассетов",
                    _current.FileName + "  (" + (_done + 1) + "/" + _total + ")  " +
                    Mathf.RoundToInt(_request.downloadProgress * 100f) + "%",
                    (_done + _request.downloadProgress) / Mathf.Max(1, _total));

                return;
            }

            bool ok = string.IsNullOrEmpty(_request.error) && File.Exists(_tempPath) && new FileInfo(_tempPath).Length > 0;
            string error = _request.error;

            if (ok && !LooksValid(_current, _tempPath))
            {
                ok = false;
                error = "пришёл не тот файл (Google вернул страницу вместо данных)";
            }
            _request.Dispose();
            _request = null;

            if (!ok)
            {
                _failed++;
                Debug.LogError("[Atagi] Не удалось скачать «" + _current.FileName + "»: " + (error ?? "файл пустой") +
                               "\nСкачайте его вручную из папки Drive и положите в " + _current.TargetFolder);
                Cleanup();
                StartNext();
                return;
            }

            try
            {
                SaveToCache(_current, _tempPath);
                Apply(_current, _tempPath);
                _done++;
            }
            catch (Exception exception)
            {
                _failed++;
                Debug.LogError("[Atagi] Ошибка распаковки «" + _current.FileName + "»: " + exception.Message);
            }

            Cleanup();
            StartNext();
        }

        private static string CachePathFor(Entry entry)
        {
            return Path.Combine(CacheFolder, entry.Id + "_" + entry.FileName);
        }

        private static void SaveToCache(Entry entry, string file)
        {
            try
            {
                Directory.CreateDirectory(CacheFolder);
                File.Copy(file, CachePathFor(entry), true);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Atagi] Не удалось сохранить в кэш «" + entry.FileName + "»: " + exception.Message);
            }
        }

        private static bool RestoreFromCache(Entry entry)
        {
            string cached = CachePathFor(entry);

            if (!File.Exists(cached))
                return false;

            try
            {
                Apply(entry, cached);
                Debug.Log("[Atagi] Из кэша: " + entry.FileName + " → " + entry.TargetFolder);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Atagi] Кэш «" + entry.FileName + "» не подошёл: " + exception.Message);
                return false;
            }
        }

        /// <summary>
        /// Проверка «магических байтов»: Google Drive иногда отдаёт HTML-страницу
        /// вместо файла. Без этой проверки битый файл попал бы в проект как модель.
        /// </summary>
        private static bool LooksValid(Entry entry, string path)
        {
            try
            {
                byte[] head = new byte[24];

                using (FileStream stream = File.OpenRead(path))
                {
                    int read = stream.Read(head, 0, head.Length);

                    if (read < 8)
                        return false;

                    if (entry.Kind == Kind.ZipModels)
                        return head[0] == 'P' && head[1] == 'K';

                    if (entry.Kind == Kind.Texture)
                    {
                        if (head[0] == 0x89 && head[1] == 'P' && head[2] == 'N' && head[3] == 'G')
                            return true;

                        return head[0] == 0xFF && head[1] == 0xD8;
                    }

                    string ascii = Encoding.ASCII.GetString(head, 0, read);

                    return ascii.StartsWith("Kaydara FBX Binary") || ascii.StartsWith("; FBX");
                }
            }
            catch
            {
                return false;
            }
        }

        private static void Apply(Entry entry, string tempFile)
        {
            if (entry.Kind == Kind.ZipModels)
            {
                int extracted = ExtractZip(tempFile, entry.TargetFolder);
                AssetDatabase.Refresh();

                if (extracted > 0)
                    ReimportModels(entry.TargetFolder);

                AtagiKitTextures.RelinkAll();
                return;
            }

            string target = entry.TargetFolder + "/" + entry.FileName;
            File.Copy(tempFile, target, true);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
            Debug.Log("[Atagi] " + entry.FileName + " → " + entry.TargetFolder);
        }

        /// <summary>Распаковывает только нужные расширения (модели и текстуры), сохраняя структуру.</summary>
        private static int ExtractZip(string zipPath, string targetFolder)
        {
            int extracted = 0;
            EnsureFolder(targetFolder);

            using (FileStream stream = File.OpenRead(zipPath))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry item in archive.Entries)
                {
                    if (string.IsNullOrEmpty(item.Name))
                        continue;

                    string extension = Path.GetExtension(item.Name).ToLowerInvariant();

                    if (extension != ".fbx" && extension != ".obj" && extension != ".png" &&
                        extension != ".jpg" && extension != ".jpeg" && extension != ".tga")
                        continue;

                    string relative = item.FullName.Replace('\\', '/');
                    string destination = targetFolder + "/" + relative;
                    string directory = Path.GetDirectoryName(destination);

                    if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                        Directory.CreateDirectory(directory);

                    if (File.Exists(destination))
                        continue;

                    item.ExtractToFile(destination);
                    extracted++;
                }
            }

            Debug.Log("[Atagi] Распакован кит: " + Path.GetFileName(zipPath) + " → " + targetFolder +
                      " (файлов: " + extracted + ")");
            return extracted;
        }

        /// <summary>Переимпорт FBX в папке — чтобы Unity подхватил новые текстуры.</summary>
        private static void ReimportModels(string folder)
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (path.ToLowerInvariant().EndsWith(".fbx"))
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        private static void Cleanup()
        {
            try
            {
                if (!string.IsNullOrEmpty(_tempPath) && File.Exists(_tempPath))
                    File.Delete(_tempPath);
            }
            catch
            {
                // временный файл не критичен
            }

            _tempPath = null;
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            EditorUtility.ClearProgressBar();
            AssetDatabase.Refresh();

            string message = "Скачано: " + _done + " из " + _total +
                             (_restored > 0 ? "\nВосстановлено из кэша: " + _restored : string.Empty) +
                             (_failed > 0 ? "\nНе удалось: " + _failed + " (см. Console)" : string.Empty) +
                             "\n\nДальше: Atagi → 2. Собрать персонажа → Atagi → 3. Собрать сцену → Play.";

            int linked = AtagiKitTextures.RelinkAll();

            if (linked > 0)
                message += "\nТекстур привязано к моделям: " + linked;

            Debug.Log("<b>[Atagi]</b> " + message.Replace("\n", " "));
            EditorUtility.DisplayDialog("Atagi · Загрузка", message, "Ок");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string[] parts = path.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];

                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);

                current = next;
            }
        }
    }
}
