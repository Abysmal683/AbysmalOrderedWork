using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// JSON persistence for the equipment-set schema. Only records at the current
    /// schema version are accepted; older records are rejected on load.
    /// </summary>
    public sealed class EquipmentSetJsonStore
    {
        private static readonly JsonSerializerOptions ExactReadOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly AtomicJsonRecordStore<EquipmentSet> store;

        public EquipmentSetJsonStore(
            string directory,
            Action<string>? warning = null,
            Action<string>? error = null)
        {
            store = new AtomicJsonRecordStore<EquipmentSet>(
                directory,
                set => set.SchemaVersion,
                EquipmentSet.CurrentSchemaVersion,
                EquipmentSet.CurrentSchemaVersion,
                set => set.Normalize(),
                BeforeSave,
                null,
                set => set.Id,
                NormalizeId,
                set => set.Name,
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

        public List<EquipmentSet> LoadAll()
        {
            return store.LoadAll();
        }

        public EquipmentSet? TryLoadById(string id)
        {
            return store.TryLoadById(id);
        }

        public EquipmentSet? TryLoad(string path)
        {
            return store.TryLoad(path);
        }

        /// <summary>
        /// Strictly reads one record file without backup recovery or repair. Used by
        /// import/export validation so unreadable, malformed or unsupported files
        /// can abort an operation before it mutates any store.
        /// </summary>
        public static bool TryReadExact(string path, out EquipmentSet? set,
            out string errorCode, out string errorMessage)
        {
            set = null;
            errorCode = "";
            errorMessage = "";
            try
            {
                if (!File.Exists(path))
                {
                    errorCode = "missing";
                    errorMessage = "Equipment set file not found: " + path;
                    return false;
                }
                string json = File.ReadAllText(path);
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        errorCode = "invalid-format";
                        errorMessage = "Equipment set file is not a JSON object: " + path;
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
                        errorMessage = "Equipment set file is missing required fields: " + path;
                        return false;
                    }
                    if (schemaVersion != EquipmentSet.CurrentSchemaVersion)
                    {
                        errorCode = "unsupported-schema";
                        errorMessage = "Equipment set schema version " + schemaVersion
                            + " is not supported; expected " + EquipmentSet.CurrentSchemaVersion
                            + ": " + path;
                        return false;
                    }
                }
                EquipmentSet? value = JsonSerializer.Deserialize<EquipmentSet>(json,
                    ExactReadOptions);
                if (value == null)
                {
                    errorCode = "invalid-format";
                    errorMessage = "Equipment set file has no record: " + path;
                    return false;
                }
                if (value.SchemaVersion != EquipmentSet.CurrentSchemaVersion)
                {
                    errorCode = "unsupported-schema";
                    errorMessage = "Equipment set schema version " + value.SchemaVersion
                        + " is not supported; expected " + EquipmentSet.CurrentSchemaVersion
                        + ": " + path;
                    return false;
                }
                value.Normalize();
                set = value;
                return true;
            }
            catch (JsonException exception)
            {
                errorCode = "invalid-format";
                errorMessage = "Could not parse equipment set file " + path + ": "
                    + exception.Message;
                return false;
            }
            catch (Exception exception)
            {
                errorCode = "unreadable";
                errorMessage = "Could not read equipment set file " + path + ": "
                    + exception.Message;
                return false;
            }
        }

        public bool TryReadExactById(string id, out EquipmentSet? set,
            out string errorCode, out string errorMessage)
        {
            return TryReadExact(PathFor(id), out set, out errorCode, out errorMessage);
        }

        public bool Save(EquipmentSet? set)
        {
            if (set == null)
            {
                return false;
            }
            set.Normalize();
            return store.Save(set);
        }

        public bool Delete(string id)
        {
            return store.Delete(id);
        }

        private static void BeforeSave(EquipmentSet set)
        {
            set.Normalize();
            set.SchemaVersion = EquipmentSet.CurrentSchemaVersion;
            set.ModifiedUtc = DateTime.UtcNow.ToString("o");
        }

        private static string NormalizeId(string id)
        {
            return AtomicJsonRecordStore<EquipmentSet>.SanitizeFileName(
                id, Guid.NewGuid().ToString("N"), false);
        }
    }
}
