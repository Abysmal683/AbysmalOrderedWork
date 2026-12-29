using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// JSON persistence for the scheduler preset schema (current schema 2,
    /// legacy schema 1 accepted on permissive loads). Strict reads reject
    /// malformed or unsupported files without backup recovery or repair.
    /// </summary>
    public sealed class SchedulePresetJsonStore
    {
        private static readonly JsonSerializerOptions ExactReadOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly AtomicJsonRecordStore<SchedulePresetData> store;

        public SchedulePresetJsonStore(
            string directory,
            Action<string>? warning = null,
            Action<string>? error = null)
        {
            store = new AtomicJsonRecordStore<SchedulePresetData>(
                directory,
                preset => preset.SchemaVersion,
                1,
                SchedulePresetData.CurrentSchemaVersion,
                preset => preset.Normalize(),
                BeforeSave,
                AfterLoad,
                preset => preset.Id ?? "",
                NormalizeId,
                preset => preset.Name ?? "",
                false,
                warning ?? (_ => { }),
                error ?? (_ => { }));
        }

        public string DirectoryPath
        {
            get { return store.DirectoryPath; }
        }

        public string PathFor(string id)
        {
            return store.PathFor(id);
        }

        public List<SchedulePresetData> LoadAll()
        {
            return store.LoadAll();
        }

        public SchedulePresetData? TryLoadById(string id)
        {
            return store.TryLoadById(id);
        }

        public SchedulePresetData? TryLoad(string path)
        {
            return store.TryLoad(path);
        }

        /// <summary>
        /// Strictly reads one scheduler file without backup recovery, repair or
        /// normalization side effects on disk. Used by export/import so
        /// unreadable, malformed or unsupported files abort before mutation.
        /// </summary>
        public static bool TryReadExact(string path, out SchedulePresetData? preset,
            out string errorCode, out string errorMessage)
        {
            preset = null;
            errorCode = "";
            errorMessage = "";
            try
            {
                if (!File.Exists(path))
                {
                    errorCode = "missing";
                    errorMessage = "Schedule preset file not found: " + path;
                    return false;
                }
                string json = File.ReadAllText(path);
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        errorCode = "invalid-format";
                        errorMessage = "Schedule preset file is not a JSON object: " + path;
                        return false;
                    }
                    bool hasSchema = false;
                    bool hasId = false;
                    bool hasName = false;
                    int schemaVersion = 0;
                    foreach (JsonProperty property in document.RootElement.EnumerateObject())
                    {
                        if (string.Equals(property.Name, "schemaVersion",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            hasSchema = true;
                            if (property.Value.ValueKind == JsonValueKind.Number
                                && property.Value.TryGetInt32(out int parsed))
                            {
                                schemaVersion = parsed;
                            }
                        }
                        else if (string.Equals(property.Name, "id",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            hasId = property.Value.ValueKind == JsonValueKind.String;
                        }
                        else if (string.Equals(property.Name, "name",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            hasName = property.Value.ValueKind == JsonValueKind.String;
                        }
                    }
                    if (!hasSchema || !hasId || !hasName)
                    {
                        errorCode = "invalid-format";
                        errorMessage = "Schedule preset file is missing required fields: " + path;
                        return false;
                    }
                    if (schemaVersion < 1
                        || schemaVersion > SchedulePresetData.CurrentSchemaVersion)
                    {
                        errorCode = "unsupported-schema";
                        errorMessage = "Schedule preset schema version " + schemaVersion
                            + " is not supported; expected 1.."
                            + SchedulePresetData.CurrentSchemaVersion + ": " + path;
                        return false;
                    }
                }
                SchedulePresetData? value = JsonSerializer.Deserialize<SchedulePresetData>(
                    json, ExactReadOptions);
                if (value == null)
                {
                    errorCode = "invalid-format";
                    errorMessage = "Schedule preset file has no record: " + path;
                    return false;
                }
                if (value.SchemaVersion < 1
                    || value.SchemaVersion > SchedulePresetData.CurrentSchemaVersion)
                {
                    errorCode = "unsupported-schema";
                    errorMessage = "Schedule preset schema version " + value.SchemaVersion
                        + " is not supported; expected 1.."
                        + SchedulePresetData.CurrentSchemaVersion + ": " + path;
                    return false;
                }
                value.Normalize();
                value.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
                preset = value;
                return true;
            }
            catch (JsonException exception)
            {
                errorCode = "invalid-format";
                errorMessage = "Could not parse schedule preset file " + path + ": "
                    + exception.Message;
                return false;
            }
            catch (Exception exception)
            {
                errorCode = "unreadable";
                errorMessage = "Could not read schedule preset file " + path + ": "
                    + exception.Message;
                return false;
            }
        }

        public bool TryReadExactById(string id, out SchedulePresetData? preset,
            out string errorCode, out string errorMessage)
        {
            return TryReadExact(PathFor(id), out preset, out errorCode, out errorMessage);
        }

        public bool Save(SchedulePresetData? preset)
        {
            if (preset == null)
            {
                return false;
            }
            preset.Normalize();
            return store.Save(preset);
        }

        public bool Delete(string id)
        {
            return store.Delete(id);
        }

        private static void BeforeSave(SchedulePresetData preset)
        {
            preset.Normalize();
            preset.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            preset.ModifiedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture);
        }

        private static void AfterLoad(SchedulePresetData preset, string path)
        {
            if (string.IsNullOrEmpty(preset.ModifiedUtc))
            {
                preset.ModifiedUtc = File.GetLastWriteTime(path).ToString(
                    "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            }
        }

        private static string NormalizeId(string id)
        {
            return AtomicJsonRecordStore<SchedulePresetData>.SanitizeFileName(
                id, Guid.NewGuid().ToString("N"), false);
        }
    }
}
