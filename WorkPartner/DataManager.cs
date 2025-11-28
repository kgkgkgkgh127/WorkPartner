using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading;

namespace WorkPartner
{
    public static class DataManager
    {
        private static readonly string AppDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WorkPartner");
        public static readonly string SettingsFilePath = Path.Combine(AppDataPath, "settings.json");
        public static readonly string TasksFilePath = Path.Combine(AppDataPath, "tasks.json");
        public static readonly string TodosFilePath = Path.Combine(AppDataPath, "todos.json");
        public static readonly string TimeLogFilePath = Path.Combine(AppDataPath, "timelogs.json");
        public static readonly string MemosFilePath = Path.Combine(AppDataPath, "memos.json");
        public static readonly string ItemsDbFilePath = Path.Combine(AppDataPath, "items_db.json");
        public static readonly string ModelFilePath = Path.Combine(AppDataPath, "model_input.json");

        public static readonly string UserModelFilePath = Path.Combine(AppDataPath, "user_model.zip");
        internal static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        private static Timer _saveTimer;
        private static Action _pendingSaveAction;
        private const int SaveDelayMilliseconds = 1500;

        public static event Action SettingsUpdated;

        static DataManager()
        {
            Directory.CreateDirectory(AppDataPath);

            InitializeDefaultDatabase(ItemsDbFilePath, "items_db.json");
            InitializeDefaultDatabase(ModelFilePath, "model_input.json");
        }

        private static void InitializeDefaultDatabase(string destinationPath, string sourceFileName)
        {
            if (File.Exists(destinationPath))
            {
                return;
            }

            try
            {
                string sourcePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, sourceFileName);

                if (File.Exists(sourcePath))
                {
                    File.Copy(sourcePath, destinationPath);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"Source file not found: {sourcePath}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error copying default file '{sourceFileName}': {ex.Message}");
            }
        }


        public static AppSettings LoadSettings()
        {
            if (!File.Exists(SettingsFilePath))
            {
                var defaultSettings = new AppSettings();
                WriteSettingsToFile(defaultSettings);
                return defaultSettings;
            }
            try
            {
                string json;
                using (var stream = new FileStream(SettingsFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(stream))
                {
                    json = reader.ReadToEnd();
                }

                return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            }
            catch
            {
                var backupSettings = new AppSettings();
                WriteSettingsToFile(backupSettings);
                return backupSettings;
            }
        }

        public static void WriteSettingsToFile(AppSettings settings)
        {
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsFilePath, json);
        }

        public static void SaveSettings(AppSettings settings)
        {
            WriteSettingsToFile(settings);
            SettingsUpdated?.Invoke();
        }

        private static void DebounceSave<T>(string filePath, T data)
        {
            _pendingSaveAction = () =>
            {
                try
                {
                    string json = JsonSerializer.Serialize(data, JsonOptions);

                    using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read))
                    using (var writer = new StreamWriter(stream))
                    {
                        writer.Write(json);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error saving {Path.GetFileName(filePath)}: {ex.Message}");
                }
            };

            _saveTimer?.Dispose();
            _saveTimer = new Timer(DoSave, null, SaveDelayMilliseconds, Timeout.Infinite);
        }

        private static void DoSave(object state)
        {
            _pendingSaveAction?.Invoke();
            _pendingSaveAction = null;
        }

        public static void SaveTasks(IEnumerable<TaskItem> tasks)
        {
            try
            {
                string json = JsonSerializer.Serialize(tasks, JsonOptions);
                File.WriteAllText(TasksFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving {Path.GetFileName(TasksFilePath)}: {ex.Message}");
            }
        }

        public static void SaveTodos(IEnumerable<TodoItem> todos)
        {
            try
            {
                string json = JsonSerializer.Serialize(todos, JsonOptions);
                File.WriteAllText(TodosFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving {Path.GetFileName(TodosFilePath)}: {ex.Message}");
            }
        }


        public static void SaveTimeLogs(ObservableCollection<TimeLogEntry> logs)
        {
            DebounceSave(TimeLogFilePath, logs);
        }

        public static void SaveTimeLogsImmediately(ObservableCollection<TimeLogEntry> logs)
        {
            try
            {
                string json = JsonSerializer.Serialize(logs, JsonOptions);
                File.WriteAllText(TimeLogFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving {Path.GetFileName(TimeLogFilePath)}: {ex.Message}");
            }
        }
    }
}
