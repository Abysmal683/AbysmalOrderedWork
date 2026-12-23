using System;
using System.Reflection;
using OrderedWork.Core;
using Verse;

namespace OrderedWork.Services
{
    /// <summary>
    /// Optional bridge to Dreadarm.SimpleSidearms.Api.V1. No assembly reference,
    /// no hard dependency: if the API is absent every API query is false, while
    /// IsLoaded still detects the mod by type/assembly reflection.
    /// </summary>
    internal static class SimpleSidearmsCompat
    {
        private const string ApiTypeName = "Dreadarm.SimpleSidearms.Api.V1";
        private const string SwitchGiverTypeName =
            "Dreadarm.SimpleSidearms.Rimworld.JobGiver_QuicklySwitchWeapons";

        private static bool initialized;
        private static bool loaded;
        private static MethodInfo? hasExplicitIntent;
        private static MethodInfo? isCarrier;

        internal static bool IsLoaded
        {
            get
            {
                Initialize();
                return loaded;
            }
        }

        internal static PrimaryControlState CurrentPrimaryControlState()
        {
            return PrimaryControlRules.Resolve(
                OrderedWorkMod.Settings?.equipmentAutoPrimary != false,
                OrderedWorkMod.Settings?.equipmentDeferWeaponsToSidearms == true,
                IsLoaded);
        }

        internal static bool HasExplicitWeaponIntent(Pawn pawn)
        {
            Initialize();
            return InvokeBool(hasExplicitIntent, pawn);
        }

        internal static bool IsCarrier(Pawn pawn)
        {
            Initialize();
            return InvokeBool(isCarrier, pawn);
        }

        internal static bool ShouldYieldPrimaryToSidearms(Pawn pawn)
        {
            return pawn != null
                && CurrentPrimaryControlState().Owner == PrimaryControlOwner.Sidearms;
        }

        private static bool InvokeBool(MethodInfo? method, Pawn pawn)
        {
            if (method == null || pawn == null || Current.Game == null)
            {
                return false;
            }
            try
            {
                return method.Invoke(null, new object[] { pawn }) is bool value
                    && value;
            }
            catch
            {
                return false;
            }
        }

        private static void Initialize()
        {
            if (initialized)
            {
                return;
            }
            initialized = true;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    if (IsSimpleSidearmsAssembly(assembly))
                    {
                        loaded = true;
                    }
                    Type? candidate = assembly.GetType(ApiTypeName, false);
                    if (candidate == null)
                    {
                        continue;
                    }
                    loaded = true;
                    hasExplicitIntent = candidate.GetMethod(
                        "HasExplicitWeaponIntent",
                        BindingFlags.Public | BindingFlags.Static);
                    isCarrier = candidate.GetMethod(
                        "IsSidearmCarrier",
                        BindingFlags.Public | BindingFlags.Static);
                }
                catch
                {
                    // A dynamic or partially loaded assembly must not break the bridge.
                }
            }
        }

        private static bool IsSimpleSidearmsAssembly(Assembly assembly)
        {
            string? name = assembly.GetName().Name;
            if (!string.IsNullOrEmpty(name)
                && name!.IndexOf("SimpleSidearms", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            return assembly.GetType(SwitchGiverTypeName, false) != null;
        }
    }
}
