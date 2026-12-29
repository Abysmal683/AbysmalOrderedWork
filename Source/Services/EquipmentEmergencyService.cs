using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using AbysmalOrderedWork.Core;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// Runtime/session-only Emergency intent per pawn keyed by caller source.
    /// State is weak-keyed so pawns are never retained across saves or map
    /// teardown; it is reset on game lifecycle and cleanup.
    /// </summary>
    internal static class EquipmentEmergencyService
    {
        private sealed class State
        {
            public readonly Dictionary<string, int> Sources =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        private static readonly ConditionalWeakTable<Pawn, State> states =
            new ConditionalWeakTable<Pawn, State>();

        internal static event Action<EquipmentEmergencyChangedEventArgs>? EmergencyChanged;

        internal static bool HasIntent(Pawn? pawn)
        {
            if (pawn == null || !states.TryGetValue(pawn, out State? state)
                || state == null)
            {
                return false;
            }
            foreach (int count in state.Sources.Values)
            {
                if (count > 0)
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool IsEmergencyActive(Pawn? pawn)
        {
            if (pawn == null)
            {
                return false;
            }
            return EquipmentEmergencyRules.IsEmergencyActive(pawn.Drafted, HasIntent(pawn));
        }

        internal static bool Set(Pawn? pawn, string? source, bool active)
        {
            string? normalized = EquipmentEmergencyRules.NormalizeSource(source);
            if (pawn == null || normalized == null)
            {
                return false;
            }
            bool before = HasIntent(pawn);
            if (active)
            {
                State state = states.GetOrCreateValue(pawn);
                if (state.Sources.TryGetValue(normalized, out int count) && count > 0)
                {
                    return false;
                }
                state.Sources[normalized] = 1;
            }
            else
            {
                if (!states.TryGetValue(pawn, out State? state) || state == null
                    || !state.Sources.Remove(normalized))
                {
                    return false;
                }
                if (state.Sources.Count == 0)
                {
                    states.Remove(pawn);
                }
            }
            bool after = HasIntent(pawn);
            if (after != before)
            {
                NotifyChanged(pawn, after);
            }
            return true;
        }

        internal static IDisposable Request(Pawn? pawn, string? source)
        {
            string? normalized = EquipmentEmergencyRules.NormalizeSource(source);
            if (pawn == null || normalized == null)
            {
                return NoOpSubscription.Instance;
            }
            bool before = HasIntent(pawn);
            State state = states.GetOrCreateValue(pawn);
            state.Sources.TryGetValue(normalized, out int count);
            state.Sources[normalized] = count + 1;
            if (!before)
            {
                NotifyChanged(pawn, true);
            }
            return new Subscription(pawn, normalized);
        }

        internal static bool Release(Pawn? pawn, string? source)
        {
            string? normalized = EquipmentEmergencyRules.NormalizeSource(source);
            if (pawn == null || normalized == null
                || !states.TryGetValue(pawn, out State? state) || state == null
                || !state.Sources.TryGetValue(normalized, out int count) || count <= 0)
            {
                return false;
            }
            bool before = HasIntent(pawn);
            if (count <= 1)
            {
                state.Sources.Remove(normalized);
                if (state.Sources.Count == 0)
                {
                    states.Remove(pawn);
                }
            }
            else
            {
                state.Sources[normalized] = count - 1;
            }
            bool after = HasIntent(pawn);
            if (after != before)
            {
                NotifyChanged(pawn, after);
            }
            return true;
        }

        internal static bool Clear(Pawn? pawn, string? source)
        {
            string? normalized = EquipmentEmergencyRules.NormalizeSource(source);
            if (pawn == null || normalized == null
                || !states.TryGetValue(pawn, out State? state) || state == null)
            {
                return false;
            }
            bool before = HasIntent(pawn);
            if (!state.Sources.Remove(normalized))
            {
                return false;
            }
            if (state.Sources.Count == 0)
            {
                states.Remove(pawn);
            }
            bool after = HasIntent(pawn);
            if (after != before)
            {
                NotifyChanged(pawn, after);
            }
            return true;
        }

        internal static bool ClearAll(Pawn? pawn)
        {
            if (pawn == null || !states.TryGetValue(pawn, out State? state)
                || state == null || state.Sources.Count == 0)
            {
                return false;
            }
            bool before = HasIntent(pawn);
            state.Sources.Clear();
            states.Remove(pawn);
            if (before)
            {
                NotifyChanged(pawn, false);
            }
            return true;
        }

        /// <summary>Clears every runtime Emergency intent without touching pawns or jobs.</summary>
        internal static void ResetAll()
        {
            states.Clear();
        }

        private static void NotifyChanged(Pawn pawn, bool externalIntentActive)
        {
            Action<EquipmentEmergencyChangedEventArgs>? handlers = EmergencyChanged;
            if (handlers == null)
            {
                return;
            }
            EquipmentEmergencyChangedEventArgs args =
                new EquipmentEmergencyChangedEventArgs
                {
                    Pawn = pawn,
                    ExternalIntentActive = externalIntentActive,
                    EmergencyActive = EquipmentEmergencyRules.IsEmergencyActive(
                        pawn.Drafted, externalIntentActive)
                };
            Delegate[] invocationList = handlers.GetInvocationList();
            for (int index = 0; index < invocationList.Length; index++)
            {
                try
                {
                    ((Action<EquipmentEmergencyChangedEventArgs>)invocationList[index])(args);
                }
                catch (Exception exception)
                {
                    Log.ErrorOnce("[Abysmal Ordered Work] Equipment emergency intent handler failed: "
                        + exception, 733192 + index);
                }
            }
        }

        private sealed class Subscription : IDisposable
        {
            private readonly System.WeakReference<Pawn> pawnRef;
            private readonly string source;
            private int disposed;

            internal Subscription(Pawn pawn, string source)
            {
                pawnRef = new System.WeakReference<Pawn>(pawn);
                this.source = source;
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref disposed, 1) != 0)
                {
                    return;
                }
                if (pawnRef.TryGetTarget(out Pawn? pawn) && pawn != null)
                {
                    Release(pawn, source);
                }
            }
        }

        private sealed class NoOpSubscription : IDisposable
        {
            internal static readonly NoOpSubscription Instance = new NoOpSubscription();

            private NoOpSubscription()
            {
            }

            public void Dispose()
            {
            }
        }
    }
}
