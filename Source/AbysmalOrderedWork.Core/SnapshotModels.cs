using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Portable configuration snapshot envelope. The first supported object kind
    /// is <c>equipmentSet</c>; the envelope stays extensible for later kinds.
    /// </summary>
    public sealed class SnapshotEnvelope
    {
        public const string CurrentFormat = "abysmalorderedwork.snapshot";
        public const int CurrentSchemaVersion = 1;

        [JsonPropertyName("format")]
        public string Format { get; set; } = CurrentFormat;

        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        [JsonPropertyName("exportedUtc")]
        public string ExportedUtc { get; set; } = "";

        [JsonPropertyName("source")]
        public SnapshotSource? Source { get; set; }

        [JsonPropertyName("objects")]
        public List<SnapshotObject> Objects { get; set; } = new List<SnapshotObject>();
    }

    /// <summary>
    /// Advisory export metadata; never used to auto-install mods or read saves.
    /// </summary>
    public sealed class SnapshotSource
    {
        [JsonPropertyName("modVersion")]
        public string ModVersion { get; set; } = "";

        [JsonPropertyName("gameVersion")]
        public string GameVersion { get; set; } = "";

        [JsonPropertyName("kind")]
        public string Kind { get; set; } = "";

        [JsonPropertyName("activeMods")]
        public List<string> ActiveMods { get; set; } = new List<string>();
    }

    /// <summary>
    /// One object inside a snapshot envelope. Unknown kinds are ignored with a
    /// warning by validation.
    /// </summary>
    public sealed class SnapshotObject
    {
        public const string EquipmentSetKind = "equipmentSet";
        public const int CurrentEquipmentSetSchemaVersion = EquipmentSet.CurrentSchemaVersion;

        [JsonPropertyName("kind")]
        public string Kind { get; set; } = EquipmentSetKind;

        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = CurrentEquipmentSetSchemaVersion;

        [JsonPropertyName("data")]
        public EquipmentSet? Data { get; set; }
    }

    public enum SnapshotAction
    {
        Copy = 0,
        ReplaceContent = 1,
        Skip = 2
    }

    public static class SnapshotCode
    {
        public const string InvalidEnvelope = "invalid-envelope";
        public const string UnsupportedSchema = "unsupported-schema";
        public const string FutureSchema = "future-schema";
        public const string UnknownObjectKind = "unknown-object-kind";
        public const string UnsupportedEquipmentSetSchema = "unsupported-equipment-set-schema";
        public const string MissingObjectData = "missing-object-data";
        public const string NormalizationDropped = "normalization-dropped";
        public const string MissingDef = "missing-def";
        public const string ReplaceConfirmationRequired = "replace-confirmation-required";
        public const string ReplaceTargetRequired = "replace-target-required";
        public const string MultipleReplaceIgnored = "multiple-replace-ignored";
        public const string InvalidAction = "invalid-action";
    }

    public sealed class SnapshotWarning
    {
        public string Code { get; set; } = "";
        public string Message { get; set; } = "";
        public string? Kind { get; set; }
        public string? DefName { get; set; }
        public int Count { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }

    public sealed class SnapshotValidationResult
    {
        public bool IsValid { get; set; }
        public List<EquipmentSet> Sets { get; set; } = new List<EquipmentSet>();
        public List<SnapshotWarning> Warnings { get; set; } = new List<SnapshotWarning>();
        public List<SnapshotWarning> Errors { get; set; } = new List<SnapshotWarning>();
    }

    /// <summary>
    /// One planned import operation. Pure: it carries cloned content and never
    /// mutates the current target sets.
    /// </summary>
    public sealed class SnapshotOperation
    {
        public SnapshotAction Action { get; set; } = SnapshotAction.Skip;
        public string? TargetId { get; set; }
        public string? TargetName { get; set; }
        public string? FreshId { get; set; }
        public string? FreshName { get; set; }
        public EquipmentSet? Set { get; set; }
        public bool RequiresConfirmation { get; set; }
    }

    public sealed class SnapshotPlan
    {
        public bool IsValid { get; set; }
        public List<SnapshotOperation> Operations { get; set; } = new List<SnapshotOperation>();
        public List<SnapshotWarning> Warnings { get; set; } = new List<SnapshotWarning>();
        public List<SnapshotWarning> Errors { get; set; } = new List<SnapshotWarning>();
    }
}
