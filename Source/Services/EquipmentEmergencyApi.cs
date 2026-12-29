using System;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// Event payload raised when a pawn's external Emergency intent flips between
    /// inactive and active. <see cref="ExternalIntentActive"/> is the API-owned
    /// intent only; <see cref="EmergencyActive"/> is vanilla draft OR intent.
    /// </summary>
    public sealed class EquipmentEmergencyChangedEventArgs : EventArgs
    {
        /// <summary>Pawn whose external intent changed; never null when raised.</summary>
        public Pawn? Pawn { get; internal set; }

        /// <summary>True when any external source still holds Emergency intent.</summary>
        public bool ExternalIntentActive { get; internal set; }

        /// <summary>Effective Emergency state: vanilla draft OR external intent.</summary>
        public bool EmergencyActive { get; internal set; }
    }

    /// <summary>
    /// Stable public runtime API for activating Emergency ("draft") equipment sets
    /// on a pawn without vanilla draft. External mods call it with their own source
    /// token. State lives only in memory for the current session, is keyed by
    /// normalized source token (trimmed; blank tokens are invalid), and is not
    /// saved: callers must reapply intent after a game load. Effective Emergency
    /// state is vanilla <see cref="Pawn.Drafted"/> OR any external intent, so
    /// vanilla draft behavior is unchanged when no intent is set.
    /// </summary>
    public static class EquipmentEmergencyApi
    {
        /// <summary>
        /// True when the pawn is drafted or at least one external source holds
        /// Emergency intent. Null pawns are false. Runtime/session-only state.
        /// </summary>
        public static bool IsEmergencyActive(Pawn? pawn)
        {
            return EquipmentEmergencyService.IsEmergencyActive(pawn);
        }

        /// <summary>
        /// True when at least one external source holds Emergency intent for the
        /// pawn (draft alone does not count). Null pawns are false.
        /// </summary>
        public static bool HasEmergencyIntent(Pawn? pawn)
        {
            return EquipmentEmergencyService.HasIntent(pawn);
        }

        /// <summary>
        /// Sets the pawn's intent for one source token. <paramref name="active"/> true
        /// ensures that source holds at least one request without duplicating it;
        /// false removes that source and all of its requests. Returns true when the
        /// stored state changed. Invalid pawns or blank sources are no-ops returning false.
        /// </summary>
        public static bool SetEmergencyIntent(Pawn? pawn, string? source, bool active)
        {
            return EquipmentEmergencyService.Set(pawn, source, active);
        }

        /// <summary>
        /// Adds one reference-counted Emergency request for <paramref name="source"/>
        /// and returns a disposable subscription; disposing releases exactly one
        /// request. Invalid pawns or blank sources return a safe no-op subscription.
        /// The subscription is session-only and does not keep the pawn alive.
        /// </summary>
        public static IDisposable RequestEmergencyIntent(Pawn? pawn, string? source)
        {
            return EquipmentEmergencyService.Request(pawn, source);
        }

        /// <summary>
        /// Removes all requests for one source token from the pawn. Returns true
        /// when that source was present. Invalid pawns or blank sources are no-ops.
        /// </summary>
        public static bool ClearEmergencyIntent(Pawn? pawn, string? source)
        {
            return EquipmentEmergencyService.Clear(pawn, source);
        }

        /// <summary>
        /// Removes every external Emergency source from the pawn. Returns true when
        /// any source was present. Draft state itself is never modified.
        /// </summary>
        public static bool ClearAllEmergencyIntents(Pawn? pawn)
        {
            return EquipmentEmergencyService.ClearAll(pawn);
        }

        /// <summary>
        /// Raised only when the pawn's external intent flips between inactive and
        /// active (not on draft changes or count changes that keep intent active).
        /// Handlers are isolated: an exception is logged once and does not affect
        /// state or other handlers.
        /// </summary>
        public static event Action<EquipmentEmergencyChangedEventArgs>? EmergencyChanged
        {
            add => EquipmentEmergencyService.EmergencyChanged += value;
            remove => EquipmentEmergencyService.EmergencyChanged -= value;
        }
    }
}
