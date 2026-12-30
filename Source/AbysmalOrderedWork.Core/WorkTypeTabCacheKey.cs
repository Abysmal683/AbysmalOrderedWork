using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Immutable invalidation key for the Config Mod WorkType tab caches. Pure
    /// data only: profile selection, profile revision, a deterministic settings
    /// fingerprint, global tag library revision and active language.
    /// </summary>
    public sealed class WorkTypeTabCacheKey : IEquatable<WorkTypeTabCacheKey>
    {
        public WorkTypeTabCacheKey(string? profile, int profileRevision,
            long settingsSignature, int globalTagRevision, string? language)
        {
            Profile = profile ?? "";
            ProfileRevision = profileRevision;
            SettingsSignature = settingsSignature;
            GlobalTagRevision = globalTagRevision;
            Language = language ?? "";
        }

        public string Profile { get; }
        public int ProfileRevision { get; }
        public long SettingsSignature { get; }
        public int GlobalTagRevision { get; }
        public string Language { get; }

        public bool Equals(WorkTypeTabCacheKey? other)
        {
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            return string.Equals(Profile, other.Profile, StringComparison.Ordinal)
                && ProfileRevision == other.ProfileRevision
                && SettingsSignature == other.SettingsSignature
                && GlobalTagRevision == other.GlobalTagRevision
                && string.Equals(Language, other.Language, StringComparison.Ordinal);
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as WorkTypeTabCacheKey);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + StringComparer.Ordinal.GetHashCode(Profile);
                hash = hash * 31 + ProfileRevision;
                hash = hash * 31 + SettingsSignature.GetHashCode();
                hash = hash * 31 + GlobalTagRevision;
                hash = hash * 31 + StringComparer.Ordinal.GetHashCode(Language);
                return hash;
            }
        }
    }

    /// <summary>
    /// Deterministic order-sensitive FNV-1a fingerprint builder for the WorkType
    /// tab settings inputs. Pure Core helper: no Unity/RimWorld references.
    /// </summary>
    public struct WorkTypeTabFingerprintBuilder
    {
        private const long Seed = 1469598103934665603L;
        private const long Prime = 1099511628211L;

        private long hash;
        private bool started;

        public void Reset()
        {
            hash = Seed;
            started = true;
        }

        private void EnsureStarted()
        {
            if (!started)
            {
                Reset();
            }
        }

        private void AddRaw(long value)
        {
            unchecked
            {
                hash ^= value;
                hash *= Prime;
            }
        }

        public void Add(bool value)
        {
            EnsureStarted();
            AddRaw(value ? 1L : 0L);
        }

        public void Add(int value)
        {
            EnsureStarted();
            AddRaw((uint)value);
        }

        public void Add(float value)
        {
            EnsureStarted();
            AddRaw(BitConverter.SingleToInt32Bits(value));
        }

        public void Add(string? value)
        {
            EnsureStarted();
            if (value == null)
            {
                AddRaw(-1L);
                return;
            }
            AddRaw(value.Length);
            for (int index = 0; index < value.Length; index++)
            {
                AddRaw(value[index]);
            }
        }

        public void AddStrings(IEnumerable<string?>? values)
        {
            EnsureStarted();
            AddRaw(0x51L);
            if (values != null)
            {
                foreach (string? value in values)
                {
                    Add(value);
                }
            }
            AddRaw(0x5EL);
        }

        public void AddTags(IEnumerable<WorkTypeClothingTag?>? entries)
        {
            EnsureStarted();
            AddRaw(0x541L);
            if (entries != null)
            {
                foreach (WorkTypeClothingTag? entry in entries)
                {
                    if (entry == null)
                    {
                        AddRaw(-2L);
                        continue;
                    }
                    AddRaw(0x542L);
                    Add(entry.workTypeDefName);
                    Add(entry.tagName);
                }
            }
            AddRaw(0x54EL);
        }

        public void AddColor(string? defName, float r, float g, float b)
        {
            EnsureStarted();
            AddRaw(0x43L);
            Add(defName);
            Add(r);
            Add(g);
            Add(b);
        }

        public long Value
        {
            get
            {
                EnsureStarted();
                return hash;
            }
        }
    }
}
