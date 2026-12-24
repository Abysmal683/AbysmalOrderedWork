using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Config;
using OrderedWork.Data;
using OrderedWork.Jobs;
using OrderedWork.Services;
using OrderedWork.UI;
using OrderedWork.UI.Layout;

namespace OrderedWork.Tests
{
    internal static class Program
    {
        private static int failures;

        private static int Main()
        {
            EquipmentInventoryRules.IsHandEquippable = _ => true;
            Run("NormalizeOrder appends all when order is empty", TestEmptyOrderAppendsAll);
            Run("NormalizeOrder keeps custom order first", TestCustomOrderWins);
            Run("NormalizeOrder drops unknown ids and duplicates", TestUnknownAndDuplicates);
            Run("BuildRanks assigns dense 1..N without gaps", TestDenseRanks);
            Run("BuildRanks appends missing available ids", TestMissingAppended);
            Run("BuildRanks handles empty available", TestEmptyAvailable);
            Run("NormalizeOrder tolerates null inputs", TestNullInputs);
            Run("RecommendationScorePolicy handles no relevant skill", TestScoreNoSkill);
            Run("RecommendationScorePolicy handles None", TestScoreNone);
            Run("RecommendationScorePolicy applies Minor weights", TestScoreMinor);
            Run("RecommendationScorePolicy applies Major weights", TestScoreMajor);
            Run("RecommendationScorePolicy respects min level", TestScoreMinLevel);
            Run("RecommendationScorePolicy supports negative weights", TestScoreNegative);
            Run("RecommendationScorePolicy disables level-zero passion", TestScoreLevelZeroDisabled);
            Run("RecommendationScorePolicy lets a bad slow passion grow", TestScoreBadSlowPassion);
            Run("HourFocusStack prepends focus without replacing base", TestFocusPrepends);
            Run("HourFocusStack falls back to next available focus", TestFocusFallback);
            Run("HourFocusStack keeps base when all focus is unavailable", TestFocusAllUnavailable);
            Run("HourFocusStack ignores focus outside base order", TestFocusOutsideBase);
            Run("HourFocusStack normalizes to the storage cap and the requested column cap", TestFocusNormalize);
            Run("HourFocusStack clamps priority columns to the 1..8 range", TestFocusClampPriorityColumns);
            Run("HourFocusStack partitions priority columns and preserves overflow", TestFocusPriorityColumns);
            Run("HourFocusStack lists remaining works after the prioritized columns", TestFocusRemainingWorks);
            Run("HourFocusStack paints and erases priority slots", TestFocusPaintPriority);
            Run("HourFocusStack leaves base order unchanged", TestFocusBaseUnchanged);
            Run("HourFocusStack moves and adds priority rows within the configured columns", TestFocusMoveAndAddPriority);
            Run("AtomicJsonRecordStore roundtrips and backs up", TestAtomicStoreRoundtrip);
            Run("AtomicJsonRecordStore rejects unsupported schema", TestAtomicStoreSchema);
            Run("AtomicJsonRecordStore load all ignores backup files", TestAtomicStoreLoadAllIgnoresBackups);
            Run("Profile normalize drops null, empty and duplicate givers", TestProfileNormalize);
            Run("Profile clone rebuilds an independent reference copy", TestProfileClone);
            Run("Profile create split moves selected givers", TestProfileCreateSplit);
            Run("Profile reconcile restores merge ownership", TestProfileRevertMerge);
            Run("Profile reconcile restores order sequence", TestProfileRevertOrder);
            Run("Apparel slot key includes body, group and layer", TestApparelSlotKeyIdentity);
            Run("Apparel footprint normalizes and deduplicates cells", TestApparelFootprintNormalize);
            Run("Cell rule normalizes alternatives by local priority", TestCellRuleNormalize);
            Run("Equipment set normalizes cells and inventory", TestEquipmentSetNormalize);
            Run("Equipment set normalization preserves unknown cell and inventory defs", TestEquipmentSetNormalizePreservesUnknownDefs);
            Run("Equipment set builds one execution order", TestEquipmentSetExecutionOrder);
            Run("Equipment set moves execution entries", TestEquipmentSetMovesExecutionEntry);
            Run("Equipment set moves inventory execution entries", TestEquipmentSetMovesInventoryEntry);
            Run("Equipment set editing adds every footprint cell", TestEquipmentSetEditingAddsFootprint);
            Run("Equipment set editing removes every footprint cell", TestEquipmentSetEditingRemovesFootprint);
            Run("Equipment set editing moves local priority", TestEquipmentSetEditingMovesAlternative);
            Run("Equipment set editing moves a cell execution entry", TestEquipmentSetEditingMovesExecutionCell);
            Run("Equipment set editing removes target and matching items", TestEquipmentSetEditingRemovesSharedCells);
            Run("Equipment set editing groups by primary apparel", TestEquipmentSetEditingGroupsByPrimary);
            Run("Equipment set editing moves weapon alternatives", TestEquipmentSetEditingMovesWeaponAlternative);
            Run("Equipment set editing detects an already grouped set", TestEquipmentSetEditingDetectsGroupedByPrimary);
            Run("Equipment set editing moves execution groups", TestEquipmentSetEditingMovesExecutionGroup);
            Run("Equipment resolver keeps mandatory over lower sets", TestEquipmentResolverMandatoryWins);
            Run("Equipment resolver honors execution order for compatibility", TestEquipmentResolverExecutionOrderRules);
            Run("Equipment resolver falls back after an incompatible alternative", TestEquipmentResolverFallbackAfterIncompatible);
            Run("Equipment resolver enforces yellow reservations by order", TestEquipmentResolverYellowReservationOrder);
            Run("Equipment resolver keeps blue under a later conflict", TestEquipmentResolverKeepsBlueUnderLaterConflict);
            Run("Equipment resolver reuses a hole cell when a later piece fits", TestEquipmentResolverHoleCellCanBeOccupiedLater);
            Run("Equipment resolver turns a hole cell yellow when later reserved", TestEquipmentResolverHoleCellCanBeReservedLater);
            Run("Equipment resolver does not paint yellow for a blue fallback", TestEquipmentResolverFallbackDoesNotPaintYellow);
            Run("Equipment plan analysis reports holes and piece colors", TestEquipmentPlanAnalysisHolesAndPieces);
            Run("Equipment plan analysis unions active sets", TestEquipmentPlanAnalysisMultipleSets);
            Run("Equipment tag status reports complete, contributing and inactive", TestEquipmentTagStatus);
            Run("Equipment tag status does not inherit coverage from a higher tag", TestEquipmentTagStatusHigherLayer);
            Run("Equipment tag status shares an identical selected piece", TestEquipmentTagSharedCoverage);
            Run("Equipment primary status follows the equipped weapon", TestEquipmentPrimaryCoverageActual);
            Run("Equipment tag status reports pending until the piece is worn", TestEquipmentTagPending);
            Run("Equipment tag status ignores foreign plan selections", TestEquipmentTagForeignSelection);
            Run("Equipment emergency pending is paused outside draft", TestEquipmentTagEmergencyPaused);
            Run("Equipment inventory plan reports demand and missing stock", TestEquipmentInventoryPlanMath);
            Run("Equipment inventory plan treats an equipped copy as available", TestEquipmentInventoryPlanEquipped);
            Run("Equipment candidate evaluation previews available pieces", TestEquipmentCandidateEvaluation);
            Run("Equipment resolver allows the same apparel in different sets", TestEquipmentResolverDuplicateAcrossSets);
            Run("Equipment resolver lets WorkType replace Principal", TestEquipmentResolverWorkTypeWins);
            Run("Equipment resolver claims multi-cell footprints", TestEquipmentResolverMultiCell);
            Run("Equipment resolver unions inventory and overflows primary", TestEquipmentResolverInventory);
            Run("Equipment resolver applies pawn inventory adjustments", TestEquipmentResolverInventoryOverride);
            Run("Equipment inventory order preserves saved positions", TestEquipmentInventoryOrder);
            Run("Inventory groups normalize duplicates and empty groups", TestInventoryGroupNormalize);
            Run("Inventory groups keep one homogeneous hand group", TestInventoryGroupHandMark);
            Run("Missing def hand group keeps primary mark through JSON roundtrip", TestMissingDefHandGroupRoundtrip);
            Run("Unknown def entries stay reorderable in cells groups and execution order", TestUnknownDefsRemainReorderable);
            Run("Inventory group OR arithmetic reports demand available missing", TestInventoryGroupOrMath);
            Run("Inventory resolver deactivates duplicate group claims", TestInventoryGroupDuplicateClaim);
            Run("Equipment set schema 2 legacy JSON is rejected", TestEquipmentSetSchemaTwoJsonRejected);
            Run("Inventory group picks an alternative by local priority", TestInventoryGroupPickPriority);
            Run("Inventory group upgrade replaces a worse carried alternative", TestInventoryGroupUpgrade);
            Run("Inventory group weight reports min max and average", TestInventoryGroupWeightRange);
            Run("Inventory group editing guards duplicates and hand mark", TestInventoryGroupEditing);
            Run("Inventory empty group cleanup removes only deselected empty groups", TestInventoryEmptyGroupCleanup);
            Run("Inventory empty group cleanup keeps filled groups and count 0 removal", TestInventoryEmptyGroupCleanupKeepsFilledGroups);
            Run("Inventory group list override rules build the effective alternative list", TestInventoryGroupListOverrideRules);
            Run("Inventory group list override rules tolerate null and blank input", TestInventoryGroupListOverrideRulesNull);
            Run("Equipment resolver applies added group alternatives as extras", TestEquipmentResolverInventoryListOverrideAdded);
            Run("Equipment resolver excludes removed group alternatives but keeps the set contribution", TestEquipmentResolverInventoryListOverrideRemoved);
            Run("Equipment resolver list override keeps hand primary ownership", TestEquipmentResolverInventoryListOverrideHand);
            Run("Equipment assignment rules validate group list override kinds", TestEquipmentAssignmentRulesGroupListKinds);
            Run("Inventory group removed-only def deactivates group and frees later claim", TestInventoryGroupRemovedOnlyFreesLaterClaim);
            Run("Inventory group added extra claimed elsewhere is inactive", TestInventoryGroupAddedExtraClaimedElsewhereInactive);
            Run("Equipment list override accessors tolerate null maps", TestEquipmentOverridesListAccessorsNullMaps);
            Run("Inventory group order override reorders effective alternatives", TestInventoryGroupOrderOverrideRules);
            Run("Equipment resolver applies group order override to alternatives and primary", TestEquipmentResolverInventoryOrderOverride);
            Run("Equipment overrides order accessors tolerate null maps", TestEquipmentOverridesOrderAccessorsNullMaps);
            Run("Equipment assignment rules validate group order override kind", TestEquipmentAssignmentRulesOrderKind);
            Run("Inventory group order override interactions keep override combinations coherent", TestInventoryGroupOrderOverrideInteractions);
            Run("Inventory group order override resolution reorders claims and primary", TestInventoryGroupOrderOverrideResolution);
            Run("Inventory group order override keeps added extra claimed elsewhere inactive", TestInventoryGroupOrderOverrideAddedExtraClaimedInactive);
            Run("Equipment set primary clears other hand groups", TestEquipmentSetPrimaryClearsOthers);
            Run("Equipment resolver keeps ordered primary alternatives", TestEquipmentResolverPrimaryAlternatives);
            Run("Equipment resolver keeps tag primary demand under force", TestEquipmentForcedPrimaryKeepsTagInventory);
            Run("Equipment resolver leaves untagged forced primary as ghost", TestEquipmentUntaggedForcedPrimary);
            Run("Equipment resolver sums duplicate primary tags", TestEquipmentDuplicatePrimaryTags);
            Run("Equipment resolver preserves forced cells", TestEquipmentResolverForced);
            Run("Equipment resolver reports mandatory coverage", TestEquipmentResolverMandatoryCoverage);
            Run("Equipment resolver repairs unavailable apparel with the next alternative", TestEquipmentResolverCoverageRepair);
            Run("Equipment resolver reports unavailable mandatory coverage", TestEquipmentResolverCoverageUnavailable);
            Run("Equipment resolver falls back to Principal", TestEquipmentResolverPrincipalFallback);
            Run("Equipment resolver skips missing defs and resolves them when the catalog returns", TestEquipmentResolverMissingDefTolerance);
            Run("Equipment set JSON store roundtrips and deletes", TestEquipmentSetJsonStoreRoundtrip);
            Run("Equipment set JSON store rejects schema 1", TestEquipmentSetJsonStoreRejectsSchemaOne);
            Run("Equipment set JSON store rejects schema 2", TestEquipmentSetJsonStoreRejectsSchemaTwo);
            Run("Equipment set naming picks a unique default", TestEquipmentSetNamingUnique);
            Run("Snapshot envelope validates fields objects and set schema", TestSnapshotEnvelopeValidation);
            Run("Snapshot future schema is rejected with an empty plan", TestSnapshotFutureSchemaRejected);
            Run("Snapshot unknown object kind warns and is ignored", TestSnapshotUnknownKindWarning);
            Run("Snapshot unknown defNames are kept and warned", TestSnapshotUnknownDefsWarnedAndKept);
            Run("Snapshot normalization drops duplicates and invalid entries safely", TestSnapshotNormalizationSafety);
            Run("Snapshot copy plan uses a fresh id and readable unique suffix", TestSnapshotCopyPlanFreshGuidAndUniqueName);
            Run("Snapshot replace content keeps target identity only with confirmation", TestSnapshotReplaceContentRequiresConfirmation);
            Run("Snapshot skip and invalid payloads plan zero mutations", TestSnapshotSkipAndInvalidPayloadNoMutation);
            Run("Snapshot missing or empty names stay safe", TestSnapshotMissingOrEmptyNamesSafe);
            Run("Snapshot export creates a global library record and preserves content", TestSnapshotExportCreatesGlobalRecord);
            Run("Snapshot export same id updates global content with a backup", TestSnapshotExportSameIdUpdatesKeepingIdentity);
            Run("Snapshot export name conflict blocks unless explicit global replace keeps name and id", TestSnapshotExportNameConflictAndReplaceGlobal);
            Run("Snapshot import creates a fresh local copy with unique readable names", TestSnapshotImportCreatesFreshLocalCopyWithUniqueName);
            Run("Snapshot replace local content requires confirmation and keeps target identity", TestSnapshotReplaceLocalContentRequiresConfirmAndKeepsIdentity);
            Run("Snapshot name validation rejects unsafe names without writing", TestSnapshotNameValidationRejectsUnsafeNames);
            Run("Snapshot invalid global files abort with no local mutation", TestSnapshotInvalidGlobalFilesAbortWithoutMutation);
            Run("Snapshot pre-import backup is written and backup failure aborts", TestSnapshotBackupCreatedAndFailureAborts);
            Run("Snapshot replace global content requires confirmation and keeps target identity", TestSnapshotReplaceGlobalContentKeepsTargetIdentity);
            Run("Snapshot global library strict load and delete abort on invalid files", TestSnapshotGlobalLibraryStrictLoadAndDelete);
            Run("Global tag manager and library-mode editor wiring and localization stay connected", TestGlobalTagManagerAndLibraryEditorWiring);
            Run("Snapshot transfer service source guards pin fixed paths logging and invalidation", TestSnapshotServiceSourceGuards);
            Run("Save name field rules validate shared names duplicates and error keys", TestSaveNameFieldRules);
            Run("Equipment transfer UI wiring and localization stay connected", TestEquipmentTransferUiWiringAndLocalization);
            Run("Per-save equipment config copies source sets without mutating them", TestSaveEquipmentConfigCopyIsolation);
            Run("Per-save equipment config preserves ids names and unknown defs", TestSaveEquipmentConfigPreservesIdentityAndUnknownDefs);
            Run("Per-save equipment config migrates the WorkType assignment map", TestSaveEquipmentConfigMigrationMapCopy);
            Run("Per-save equipment config never re-syncs after the migration marker", TestSaveEquipmentConfigNoResyncAfterMarker);
            Run("Per-save equipment config seeds new saves from the global library", TestSaveEquipmentConfigNewSaveSeeding);
            Run("Per-save equipment config normalizes null and legacy payloads", TestSaveEquipmentConfigNormalizeLegacyAndNull);
            Run("Per-save WorkType to set map lookup set remove and normalize", TestSaveWorkTypeEquipmentSetMapRules);
            Run("Per-save equipment config source guards pin Scribe fields and lifecycle", TestSaveEquipmentConfigSourceGuards);
            Run("Local equipment store resolves the save copy over the global library", TestLocalEquipmentStoreResolutionPrefersSaveCopy);
            Run("Local equipment store delete clears local WorkType and pawn references", TestLocalEquipmentStoreDeleteClearsReferences);
            Run("Local equipment store keeps the global library isolated", TestLocalEquipmentStoreLibraryIsolation);
            Run("Local equipment store bumps revision only when content changes", TestLocalEquipmentStoreRevisionAndInvalidation);
            Run("Equipment set cache never leaks across game contexts or versions", TestLocalEquipmentStoreCacheContextIsolation);
            Run("WorkType assignment changes stay in the save and never touch the profile", TestLocalWorkTypeAssignmentStaysLocal);
            Run("Local equipment store runtime source guards pin save-local resolution", TestLocalEquipmentStoreRuntimeSourceGuards);
            Run("Local equipment store lifecycle source guards pin context and cache invalidation", TestLocalEquipmentStoreLifecycleSourceGuards);
            Run("Per-save schedule config copies presets preserving unknown assignment defs", TestSaveScheduleConfigCopyIsolationAndUnknownDefs);
            Run("Per-save schedule config migrates once and never re-syncs after the marker", TestSaveScheduleConfigMigrationAndNoResync);
            Run("Per-save schedule config new-save seeding honors None List and All", TestSaveScheduleConfigNewSaveSeedingModes);
            Run("Per-save schedule local store bumps revision and resolves dangling ids safely", TestSaveScheduleConfigLocalStoreAndDanglingReferences);
            Run("Schedule snapshot export creates updates and replaces global library records", TestScheduleSnapshotExportConflictAndReplaceGlobal);
            Run("Schedule snapshot import creates fresh local copies with readable unique names", TestScheduleSnapshotImportFreshCopyAndNames);
            Run("Schedule snapshot replace local content requires confirmation and keeps target identity", TestScheduleSnapshotReplaceLocalContentRequiresConfirm);
            Run("Schedule snapshot invalid library files abort with no local mutation", TestScheduleSnapshotInvalidFilesAbortWithoutMutation);
            Run("Schedule snapshot pre-import backup is written and backup failure aborts", TestScheduleSnapshotBackupCreatedAndFailureAborts);
            Run("Schedule transfer UI wiring and localization stay connected", TestScheduleTransferUiWiringAndLocalization);
            Run("Schedule per-save lifecycle source guards pin Scribe store and cache invalidation", TestSchedulePerSaveLifecycleSourceGuards);
            Run("Equipment view layout keeps slot identity through rename and reorder", TestEquipmentViewLayout);
            Run("Equipment assignment rules normalize ids and override keys", TestEquipmentAssignmentRules);
            Run("Equipment pre-work allowlist excludes forced, utility and emergency jobs", TestEquipmentPreWorkRules);
            Run("Work destination resolves building, bed, unit, target cell and pawn fallback", TestWorkDestinationRules);
            Run("Anchor station eligibility uses destination reference and WorkType filter", TestAnchorStationRules);
            Run("Anchor release destination prefers compatible station and falls back to pawn", TestAnchorReleaseDestinationSelection);
            Run("Anchor route corridor unions search surroundings and release falls back locally", TestAnchorRouteCorridorAndRelease);
            Run("Doctor patient work destination makes hospital anchor eligible", TestDoctorPatientAnchorEligibility);
            Run("Equipment plan job rules recognize every plan job def as pending", TestEquipmentPlanJobRules);
            Run("Equipment cycle rules gate pending plans, new cycles and no-op backoff", TestEquipmentCycleRules);
            Run("Equipment pending wear rules compare and own the pending slot", TestEquipmentPendingWearRules);
            Run("Worn and pending comparisons never block a better candidate", TestEquipmentWornAndPendingNoDowngrade);
            Run("Pending work restore rules honor grace, cancellation and map discard", TestPendingWorkRestoreRules);
            Run("Queued different WorkType cancels restore and starts direct dressing cycle", TestDirectNextWorkTypeCycleRules);
            Run("Pre-work release rules keep required groups and drop surplus", TestPreWorkInventoryReleaseRules);
            Run("Inventory upgrade release count preserves the group target", TestInventoryUpgradeReleaseCount);
            Run("Inventory cleanup keeps plan required defs and drops surplus", TestInventoryCleanupRequiredDefs);
            Run("Inventory cleanup adds only explicit extra required defs", TestInventoryCleanupExtraRequiredDefs);
            Run("Inventory cleanup surplus list keeps required and drops the rest", TestInventoryCleanupSurplusDefs);
            Run("Container extraction rules gate building use and classify item sources", TestEquipmentContainerRules);
            Run("Outfit stand swap rules match vanilla explicit-only swap", TestOutfitStandSwapRules);
            Run("Equipment route rules measure the container cell for held items", TestEquipmentRouteRules);
            Run("Equipment route rules treat vanilla Wear from a container as travel", TestVanillaWearRouteRules);
            Run("Primary control rules resolve all six mode and Sidearms combinations", TestPrimaryControlRules);
            Run("Primary control rules gate automatic and explicit primary planning", TestPrimaryControlPlanningGate);
            Run("Primary control legacy settings migrate to Off, Secondary or Primary", TestPrimaryControlLegacyMigration);
            Run("Hunting weapon mode normalizes and migrates legacy boolean", TestHuntingWeaponModeRules);
            Run("Hunting weapon suitability excludes special and conditional weapons", TestHuntingWeaponSuitability);
            Run("Hunting weapon selection prioritizes effective range then score and quality", TestHuntingWeaponSelection);
            Run("Hunting state machine selects vanilla ranged fallback forced and cancel", TestHuntingStateRules);
            Run("Hunting backoff and negative search throttle helpers", TestHuntingBackoffRules);
            Run("Equipment editor context starts empty", TestEquipmentEditorContextStartsEmpty);
            Run("Equipment editor context cell selection clears weapon and inventory", TestEquipmentEditorContextCellClearsPickers);
            Run("Equipment editor context keeps modes exclusive", TestEquipmentEditorContextModesExclusive);
            Run("Equipment editor context toggles and reset", TestEquipmentEditorContextTogglesAndReset);
            Run("Equipment weight sums effective apparel and inventory", TestEquipmentWeightCalculatorSumsExpectedGear);
            Run("Equipment weight ignores unknown defs and null sets", TestEquipmentWeightCalculatorIgnoresUnknown);
            Run("Equipment job def store flags follow the _Store suffix", TestEquipmentJobDefStoreFlags);
            Run("Equipment inventory local rows build set overrides", TestInventoryLocalRowsSetOverrides);
            Run("Equipment inventory local rows append owned alternatives", TestInventoryLocalRowsOwned);
            Run("Equipment inventory local row state precedence", TestInventoryLocalRowStatePrecedence);
            Run("Equipment inventory override reason classification", TestInventoryOverrideReasonClassification);
            Run("Equipment required card border classification", TestRequiredCardBorderClassification);
            Run("Equipment personal card border classification", TestPersonalCardBorderClassification);
            Run("Equipment inventory view rule enum contract", TestInventoryViewRuleEnumContract);
            Run("Equipment inventory reorder index math", TestInventoryViewReorderMath);
            Run("Equipment inventory reorder applies a move", TestInventoryViewMoveItem);
            Run("Equipment inventory count step clamps at the minimum", TestInventoryViewStepCount);
            Run("Equipment inventory plan states allocate demand in order", TestInventoryViewPlanStates);
            Run("Equipment inventory view rules R3 regression edge cases", TestInventoryViewR3Regressions);
            Run("Drag midpoint decides before in the first half", TestDragMidpointBefore);
            Run("Drag midpoint places the boundary in the second half", TestDragMidpointBoundary);
            Run("Drag gap inserts before and after the target", TestDragGapInsertIndex);
            Run("Drag gap appends after the last item", TestDragGapAppendAfterLast);
            Run("Drag gap shifts following indices and keeps idle slots", TestDragGapShiftedIndex);
            Run("Drag gap reports no gap when idle or body mode is off", TestDragGapIdle);
            Run("Drag lift shifts the gap when the source is hidden", TestDragLiftGapIndex);
            Run("Drag lift compacts visible items around the hidden source", TestDragLiftVisibleIndex);
            Run("Drag lift keeps the slot count unchanged in body mode", TestDragLiftSlotCount);
            Run("Drag gap visible count hides only the lifted source", TestDragGapVisibleCount);
            Run("Drag ghost gap is idle without a drag or target", TestDragGhostGapIndex);
            Run("Drag card layout counts label lines", TestDragCardLayoutLineCount);
            Run("Drag card layout clamps text to min and max width", TestDragCardLayoutWidth);
            Run("Drag card layout adds extra space to ghost cards", TestDragCardLayoutExtraSpace);
            Run("Drag card layout grows height for multi-line labels", TestDragCardLayoutHeight);
            Run("Drag lane ghost index hides the dragged card", TestDragLaneGhostIndex);
            Run("Drag lane keeps cards in place in line mode", TestDragLaneLineMode);
            Run("Drag lane reserves a phantom slot in body mode", TestDragLaneBodyMode);
            Run("Work type tint scale starts near-black and ends gold", TestTintScaleWorstAndBest);
            Run("Work type tint scale interpolates smoothly across stops", TestTintScaleSmoothAndOrdered);
            Run("Work type tint scale normalizes skill range and passion", TestTintScaleRangeAndPassion);
            Run("Work type tint scale clamps and tolerates degenerate ranges", TestTintScaleClampAndDegenerate);
            Run("Work type tint scale uses overcap color above the reference cap", TestTintScaleOvercapColor);
            Run("Work type tint reference cap clamps to 20 and lowers with mods", TestTintReferenceCap);
            Run("Skill tint rules default palette matches the WorkTypeTint scale", TestSkillTintDefaultsMatchWorkTypeTint);
            Run("Skill tint palette resolves clamped overrides and overcap", TestSkillTintOverridesClampAndDynamic);
            Run("Drag release poll cancels active drag only after a repaint with button up", TestDragReleasePoll);
            Run("Work Control card gesture removes on right-click only", TestDragCardGestureRemove);
            Run("Work Control card gesture starts a drag on a plain left press", TestDragCardGestureDragStart);
            Run("Split/Merge drop resolves add, remove and merge reorder", TestSplitMergeDragDropRules);
            Run("Split/Merge drop ignores invalid split reorder and clicks", TestSplitMergeDragDropRulesInvalid);
            Run("Schedule paint gesture accepts left paint and right erase only", TestDragPaintGesture);
            Run("Paint gesture paints on press and continues across cells", TestPaintGesturePaintsCells);
            Run("Paint gesture erases on right button and ignores other buttons", TestPaintGestureEraseAndIgnore);
            Run("Schedule rules sanitize empty and unknown slots to Anything", TestScheduleSanitizeToAnything);
            Run("Schedule rules fall back to first available when Anything is null", TestScheduleSanitizeFirstAvailable);
            Run("Schedule rules sanitize a slot list with padding", TestScheduleSanitizeSlots);
            Run("Schedule rules normalize preset slots to 24 non-empty entries", TestSchedulePresetNormalization);
            Run("Schedule hour gradient is night blue/violet at midnight and yellow at noon", TestScheduleHourGradient);
            Run("Schedule hour gradient wraps and interpolates smoothly by hour", TestScheduleHourGradientWrapAndInterpolation);
            Run("Zone target matches by area id or unique id", TestZoneTargetMatching);
            Run("Zone binding upsert replaces one map and preserves others", TestZoneBindingUpsert);
            Run("Zone binding normal-zone logic treats map 0 as a valid unique id", TestZoneBindingMapZero);
            Run("Zone binding resolution prefers saved binding over live area", TestZoneBindingResolution);
            Run("Zone bulk assignment updates every pawn and preserves other maps", TestZoneBulkAssignment);
            Run("Zone used-by count unions bindings and live area without duplicates", TestZoneUsageCounts);
            Run("Zone affected pawns include bindings and live users", TestZoneAffectedPawns);
            Run("Zone delete reassignment replaces matching bindings only", TestZoneDeleteReassignment);
            Run("Zone color rules normalize hex and palette values", TestZoneColorRules);
            Run("Zone binding no longer matches by legacy label-only fallback", TestZoneLegacyBindingRemoved);
            Run("Zone key matching drives usage, affected pawns and reassignment", TestZoneKeyMatching);
            Run("Zone list uses live map areas with their own colors", TestZoneAreaList);
            Run("Zone area names check duplicates only within the current map", TestZoneAreaLabelRules);
            Run("Zone default create name picks the next free localized Area N", TestZoneDefaultAreaName);
            Run("Zone create allows empty text and validates names within the map",
                TestZoneCreateAvailability);
            Run("Zone delete reassignment stays disabled with zero affected pawns",
                TestZoneDeleteReassignState);
            Run("Zone list filters technical vanilla areas from the important list", TestZoneTechnicalFilter);
            Run("Zone permissions allow Home area actions and allowed zones all actions", TestZonePermissions);
            Run("Zone entry red state only flags existing zero-cell areas", TestZoneEmptyState);
            Run("Zone color hex formats and clamps RGB components", TestZoneColorFormat);
            Run("Zone color source always follows the live area color", TestZoneColorSourceLive);
            Run("Zone manager metrics fit the reduced window and wrap actions", TestZoneManagerMetrics);
            Run("Zone feature gates default on and stay beneath the safe-zone default", TestZoneFeatureGateRules);
            Run("Zone feature UI visibility and release attribution rules", TestZoneFeatureUiAndReleaseRules);
            Run("Hidden zones reserve no Schedule gap or minimum height", TestZoneHiddenScheduleLayout);
            Run("Hidden safe zones keep the Zone Manager map layout compact", TestZoneManagerHiddenSafeZoneLayout);
            Run("Zones off hides Work Control Zones button and zone column toggle", TestWorkControlZoneControlsHiddenLayout);
            Run("Details zone override switch and Zones button share a row without overlap", TestDetailsZoneRowLayout);
            Run("Work Control top-bar Zones button and zone toggle share Equipment row without overlap", TestWorkControlTopBarZoneControlsLayout);
            Run("Zone manager safe-zone header allocates title and chip widths dynamically", TestSafeZoneHeaderLayoutMetrics);
            Run("Normal-zone link rules mirror per-map pawn overrides", TestNormalZoneLinkRules);
            Run("Work Control zone column metrics stay hidden by default and align with rows",
                TestWorkControlZoneColumnMetrics);
            Run("Work Control zone column defaults on and migrates older configs",
                TestWorkControlZoneColumnDefault);
            Run("Zone column cells resolve Unrestricted and live area targets",
                TestZoneColumnCell);
            Run("Work Control zone column paint row hit spans whole rows",
                TestWorkControlZonePaintRowHit);
            Run("Work Control zone column paint traversal covers skipped and reversed rows",
                TestWorkControlZonePaintTraversal);
            Run("Zone picker search matches labels and keys case-insensitively",
                TestZonePickerSearch);
            Run("Zone picker starts with no selection and clears out-of-range selection",
                TestZonePickerSelection);
            Run("Zone picker height fits up to ten rows and caps beyond",
                TestZonePickerWindowHeight);
            Run("Picker window metrics stay consistent across picker dialogs",
                TestPickerWindowMetrics);
            Run("Migrated pickers use content-capped metrics with custom row heights",
                TestMigratedPickerMetrics);
            Run("Inline rename keys accept and cancel only while focused",
                TestInlineRenameKeys);
            Run("Safe zone weights default and clamp to the configured range", TestSafeZoneWeights);
            Run("Safe zone weighted score normalizes components and weights", TestSafeZoneWeightedScore);
            Run("Safe zone score helpers normalize danger temperature environment and distance", TestSafeZoneScoreHelpers);
            Run("Safe zone selection keeps a safe current zone", TestSafeZoneSelectionKeepsSafeCurrent);
            Run("Safe zone selection picks the best candidate with list-order tie break", TestSafeZoneSelectionBestAndTieBreak);
            Run("Safe zone selection falls back to the safest candidate and honors keep-current", TestSafeZoneSelectionFallback);
            Run("Safe zone guards skip drafted prisoners unspawned and world pawns but allow mental downed incapable", TestSafeZoneGuards);
            Run("Safe zone linked maps apply overrides without a source map", TestSafeZoneLinkedMapScopes);
            Run("Safe zone layered overrides resolve pawn map then map then global names and enabled", TestSafeZoneLayeredOverrides);
            Run("Safe zone scope control resolves linked and override states and labels", TestSafeZoneScopeControlRules);
            Run("Safe zone scope picker omits source heirs and keeps reset actions", TestSafeZoneScopeMenuEntries);
            Run("Safe zone scope reset options cover all pawns and maps layers", TestSafeZoneScopeResetOptionSet);
            Run("Safe zone edit scope edits shared config while linked and isolates unlinked maps", TestSafeZoneEditScope);
            Run("Safe zone follow map view moves only when enabled and panel map differs", TestSafeZoneFollowMapView);
            Run("Pawn zone clipboard snapshot copies shared zone, overrides, safe lists and enabled override", TestPawnZoneClipboardSnapshot);
            Run("Safe zone effective list uses per-map own, map override or shared names", TestSafeZoneEffectiveList);
            Run("Safe zone names normalize trims dedupes caps and canonicalizes Home", TestSafeZoneKeyNormalization);
            Run("Safe zone legacy normalization is gone and keys stay plain names", TestSafeZoneLegacyFreeNormalization);
            Run("Safe zone default Home list distinguishes unset and explicit empty",
                TestSafeZoneHomeDefault);
            Run("Safe zone name resolution matches area labels trimmed case-insensitively",
                TestSafeZoneNameResolution);
            Run("Safe zone rename follows a renamed area name", TestSafeZoneRenameName);
            Run("Safe zone entry state reports ok missing zone and no space", TestSafeZoneEntryState);
            Run("Safe zone toggle removes present names and adds missing names up to five", TestSafeZoneToggle);
            Run("Safe zone log category has its own bit and is included in All", TestSafeZoneLogCategory);
            Run("Equipment log categories split lifecycle search and verbose bits", TestEquipmentLogCategoriesSplit);
            Run("Equipment log routing maps scopes and legacy tags without overlap", TestEquipmentLogRouting);
            Run("Safe zone verbose logging requires both safe-zone and verbose scopes", TestSafeZoneLogVerboseGating);
            Run("Log throttle dedupes repeated keys and re-emits on key change or interval", TestLogThrottle);
            Run("Post-work restore summary only logs actionable queued work", TestPendingWorkRestoreSummaryPredicate);
            Run("Safe zone assignment runs only when unsafe or a need requires it", TestSafeZoneAssignmentDecision);
            Run("Safe zone selection is stable after restoring a safe zone", TestSafeZoneSelectionStableAfterSwitch);
            Run("Safe zone threat need requires real hostile or manhunter pawns with fresh cache",
                TestSafeZoneThreatRules);
            Run("Safe zone active threat gating rejects downed sleeping inactive and hidden threats",
                TestSafeZoneActiveThreatRules);
            Run("Safe zone threat cell predicate requires an inside standable resolved safe zone",
                TestSafeZoneThreatCellRules);
            Run("Safe zone per-pawn selection remains driven by distance and temperature",
                TestSafeZonePerPawnSelectionPreserved);
            Run("Safe zone comfort weight and richness score value bigger richer areas",
                TestSafeZoneComfortScore);
            Run("Safe zone selection prefers richer and food-rich areas on a distance tie",
                TestSafeZoneComfortTieBreak);
            Run("Safe zone calm restore remembers previous area and clears on calm",
                TestSafeZoneCalmRestoreRules);
            Run("Safe zone master switch gates evaluation and draft restore",
                TestSafeZoneMasterSwitch);
            Run("Safe zone draft restore keeps memory and undraft reactivates",
                TestSafeZoneDraftRestoreRules);
            Run("Safe zone enemy inside disqualifies and strongly penalizes an area",
                TestSafeZoneEnemyInsideRules);
            Run("Safe zone global default and per-pawn override resolve effective enabled",
                TestSafeZoneEnabledOverrideRules);
            Run("Safe zone per-pawn override persists when the global default toggles",
                TestSafeZoneOverridePersistence);
            Run("Safe zone map 0 is a valid linked map id and clipboard binding",
                TestSafeZoneMapZeroSentinel);
            Run("Safe zone unlinked map overrides apply to any map without a source restriction",
                TestSafeZoneLinkedMapOverrideRules);
            Run("Safe zone candidate names aggregate deduped across maps with map details",
                TestSafeZoneAggregatedCandidates);
            Run("Safe zone enabled switch follows the same uniform inheritance scope",
                TestSafeZoneSwitchScopeRules);
            Run("Safe zone candidate picker formats two-line rows, tooltip rows and search",
                TestSafeZoneCandidatePickerFormatting);
            Run("Safe zone pawn-map override hierarchy keeps map ownership per map",
                TestSafeZonePawnMapOverrideHierarchy);
            Run("Safe zone legacy removal keeps policy schema 10 and drops pawn-wide fallback",
                TestSafeZoneLegacyNormalizationRemoved);
            Run("Normal zone shared assignment and per-map override resolve map by map",
                TestNormalZoneInheritanceRules);
            Run("Normal zone link, unlink, override removal and reset rules",
                TestNormalZoneResetAndScopeRules);
            Run("Normal zone apply-to-all follows the map link into shared or map-override scope",
                TestNormalZoneApplyAllRules);
            Run("Normal zone unlink/override apply-to-all only writes per-map overrides",
                TestNormalZoneUnlinkOverrideRules);
            Run("Pawn zone switches mirror per-map overrides and toggle modes",
                TestPawnZoneSwitchRules);
            Run("Global apply-to-all normal-zone dialog follows the map link mode",
                TestNormalZoneApplyAllModeRules);
            Run("Zone manager selection toggles off on the selected row",
                TestZoneListSelectionToggle);
            Run("Work editor selection toggles on repeated click", TestWorkEditorSelectionToggle);
            Run("Work editor stats follow hover until selected", TestWorkEditorHoverFollow);
            Run("Work editor deselect clears the selection", TestWorkEditorDeselect);
            Run("Work editor giver hover keeps stats on the selected work", TestWorkEditorGiverHover);
            Run("Work editor givers follow hover and keep hover over the giver column", TestWorkEditorGiversFollowHover);
            Run("Work editor givers toggle works without a selection", TestWorkEditorGiversToggleWithoutSelection);
            Run("Work editor right-click remove keeps or clears selection", TestWorkEditorRemoveSemantics);
            Run("Work editor add work selects it once", TestWorkEditorAddSelects);
            Run("Add-worktype row keeps the passion icon next to the skill level text", TestAddTypeRowLayout);
            Run("Add-worktype popup widens to fit measured labels and uses more available area", TestAddTypeWindowWidth);
            Run("Add-worktype popup measures the real content row and caps its width to the screen",
                TestAddTypeWindowContentRow);
            Run("Ellipsis slack widens measured label rects without exceeding their space",
                TestEllipsisSlackFitting);
            Run("Focus remaining rows continue the priority numbering", TestFocusRowNumbers);
            Run("Schedule tab metrics fit every module at the default window size", TestScheduleTabMetrics);
            Run("Focus planning hidden schedule layout frees Focus space for Zone",
                TestFocusPlanningHiddenScheduleLayout);
            Run("Schedule hours title row keeps its buttons beside the title without overlap",
                TestScheduleHoursTitleRow);
            Run("Preset dialogs use a compact measured window size", TestPresetDialogWindowMetrics);
            Run("Preset dialog rows right-align compact actions and keep the label space",
                TestPresetDialogRowLayout);
            Run("Preset dialog action bars fit and right-align their buttons", TestPresetDialogActionRow);
            Run("Apply-all dialog buttons share one side-by-side row", TestApplyAllDialogSideBySideLayout);
            Run("Preset dialog selection clamps movement and detects activation",
                TestPresetDialogSelection);
            Run("Border precedence keeps the state color at selected thickness", TestUiBorderStateSelection);
            Run("Work panel columns fit the body and stay aligned", TestWorkPanelColumnLayout);
            Run("Work panel work types header keeps preset and action buttons inside the module",
                TestWorkPanelWorkTypesHeader);
            Run("Work panel metadata and giver sections contain their content", TestWorkPanelSectionHeights);
            Run("Work panel Cannot section grows up to five rows and scrolls beyond",
                TestWorkPanelUnableSectionHeight);
            Run("Equipment global preview resolves live entry by key", TestEquipmentGlobalPreviewResolution);
            Run("Equipment global row and ghost sublabels keep position, alternatives and location",
                TestEquipmentGlobalGroupSubLabel);
            Run("Equipment inventory local navigation opens Local when expanding or adding",
                TestInventoryLocalNavigationRules);
            Run("Settings tabs use module-centered order and unique sections",
                TestSettingsTabMapping);
            Run("Focus planning setting defaults on and resolves the master gate",
                TestFocusPlanningSettingGate);
            Run("Settings tab scroll state isolates offsets and measured heights",
                TestSettingsTabScrollState);
            Run("Auto-import rules resolve None, List union with extras and All",
                TestAutoImportRules);
            Run("Save name rules trim and reject unsafe names exactly",
                TestSaveNameRules);
            Run("WorkType clothing tag rules normalize template and detect missing tags",
                TestWorkTypeClothingTagRules);
            Run("Auto-import and WorkType clothing template settings source guards",
                TestAutoImportAndTemplateSettingsSourceGuards);
            Run("Whole-mod settings reset clears auto-import and clothing template defaults",
                TestAutoImportTemplateResetGuard);
            Run("New-save auto-import seeding honors None List include union All missing and fallback",
                TestNewSaveAutoImportSeeding);
            Run("WorkType clothing template apply resolves source and local copies with missing warnings",
                TestWorkTypeClothingApplyTemplateToSave);
            Run("WorkType clothing fallback names reconnect and normalize with Scribe compatibility",
                TestWorkTypeFallbackMapReconnect);
            Run("Auto-import and WorkType clothing UI wiring and localization stay connected",
                TestAutoImportAndWorkTypeClothingUiWiring);
            Run("Ui refresh rules default, clamp and resolve missing or invalid intervals",
                TestUiRefreshRulesDefaultsAndClamp);
            Run("Ui refresh rules freshness handles interval boundaries and clock reset",
                TestUiRefreshRulesFreshness);
            Run("Ui refresh snapshot reuse requires matching signature and freshness",
                TestUiRefreshRulesSnapshotReuse);
            Run("Frame timing accumulator formats one invariant summary and resets",
                TestFrameTimingAccumulatorSummary);
            Run("Frame timing accumulator emits after the frame window",
                TestFrameTimingAccumulatorFrameWindow);
            Run("Frame timing accumulator drops the old window on clock reset",
                TestFrameTimingAccumulatorClockReset);
            Run("Frame timing elapsed conversion and sample sanitization",
                TestFrameTimingElapsedAndSanitize);
            Run("Scroll rules prefer vertical plain wheel and horizontal Shift wheel with fallback",
                TestScrollRulesWheelAxisAndFallback);
            Run("Scroll rules overflow, delta, step and clamping",
                TestScrollRulesOverflowAndWheelMath);
            Run("Scroll rules reserve viewport gutters only on overflow",
                TestScrollRulesViewportReservation);
            Run("Scroll rules select the innermost nested owner with axis fallback",
                TestScrollRulesNestedOwnerSelection);
            Run("Scroll rules compute thumb length and offset from scroll progress",
                TestScrollRulesThumbGeometry);
            Run("Scroll rules snap row scroll and keep it within overflow",
                TestScrollRulesSnapScroll);
            Run("Scroll rules expose overflow tracks without an auto-hide option",
                TestScrollRulesNoAutoHideOption);
            Run("Scroll rules resolve explicit viewport overflow per axis",
                TestScrollRulesExplicitOverflow);
            Run("Scroll sources never invert wheel axes through increment keybinds",
                TestScrollRulesSourceHasNoKeybindAxisInversion);
            Run("Workspace windows share non-blocking policy flags and vanilla input",
                TestWorkspaceWindowPolicy);
            Run("Details header navigation buttons size from measured labels",
                TestDetailsHeaderNavigationMetrics);
            Run("Picker row width reserves the icon gutter for portrait rows",
                TestPickerRowIconWidth);
            Run("Details navigation uses small font and PawnPicker draws portraits",
                TestDetailsAndPawnPickerPolish);
            Run("Quality color rules define seven distinct readable defaults",
                TestQualityColorDefaults);
            Run("Quality color rules support dynamic slots and merge override slots",
                TestQualityColorDynamicSlotsAndMerge);
            Run("Quality color rules clamp resolve and format hex overrides",
                TestQualityColorOverridesAndHex);
            Run("Quality color settings and UI wiring stay override-ready",
                TestQualityColorSettingsAndUiWiring);
            Run("Skill tint settings, shared color picker and localization wiring stay connected",
                TestSkillTintSettingsAndUiWiring);
            Run("Quality color slot labels avoid Enum.IsDefined on byte-backed QualityCategory",
                TestQualityColorSlotLabelGuard);
            Run("WorkType color reset lives in the rules action row",
                TestWorkTypeResetActionRowGuard);
            Run("Missing def required inventory groups stay visible", TestMissingDefRequiredGroupSourceGuard);
            Run("Missing def addable and reorder source guards", TestMissingDefToleranceSourceGuards);
            Run("Missing def execution and def rule source guards", TestMissingDefExecutionSourceGuards);
            Run("Color swatches open the picker on both buttons with no right-click reset copy",
                TestColorSwatchRightClickGuard);
            Run("Pawn Equipment cells tint covered cells by worn quality without green fill",
                TestPawnCellQualityBackground);
            Run("Panel size rules resolve 10 large or 5 compact rows and clamp to screen bounds",
                TestPanelSizeRules);
            Run("Picker window metrics use 10/5 rows and clamp to the screen height",
                TestPickerWindowScreenHeightMetrics);
            Run("Panel sizing migration clamps windows and removes private caps",
                TestPanelSizeMigrationGuards);
            Run("Detail panel selection follows only a single eligible different colonist",
                TestDetailSelectionSyncRules);
            Run("Detail navigation tooltips include the current bound hotkey with label fallback",
                TestDetailNavigationHotkeyTooltips);
            Run("Ui spacing standard keeps constants, shared defaults and audit markers",
                TestUiSpacingContractGuard);

            Console.WriteLine(failures == 0 ? "All tests passed." : failures + " test(s) failed.");
            return failures == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                failures++;
                Console.WriteLine("FAIL " + name + ": " + ex.Message);
            }
        }

        private static void TestAutoImportRules()
        {
            Assert(AutoImportRules.DefaultMode == AutoImportMode.None,
                "default auto-import mode is None");
            Assert(AutoImportRules.NormalizeMode(0) == AutoImportMode.None,
                "zero normalizes to None");
            Assert(AutoImportRules.NormalizeMode(1) == AutoImportMode.List,
                "one normalizes to List");
            Assert(AutoImportRules.NormalizeMode(2) == AutoImportMode.All,
                "two normalizes to All");
            Assert(AutoImportRules.NormalizeMode(-1) == AutoImportMode.None,
                "negative modes default to None");
            Assert(AutoImportRules.NormalizeMode(99) == AutoImportMode.None,
                "out-of-range modes default to None");
            Assert(AutoImportRules.NormalizeMode((AutoImportMode)7) == AutoImportMode.None,
                "unknown enum values default to None");

            AssertSequence(new[] { "Alpha", "Beta", "beta" },
                AutoImportRules.NormalizeNames(new[] { " Alpha ", "Alpha", "", "  ", "Beta", "beta" }));
            AssertSequence(Array.Empty<string>(), AutoImportRules.NormalizeNames(null));
            Assert(AutoImportRules.ContainsExact(new[] { "Alpha", " Beta " }, "Alpha"),
                "exact contains matches trimmed names");
            Assert(AutoImportRules.ContainsExact(new[] { "Alpha", " Beta " }, "Beta"),
                "exact contains trims the candidate name");
            Assert(!AutoImportRules.ContainsExact(new[] { "Alpha", "Beta" }, "beta"),
                "exact contains never folds case");
            Assert(!AutoImportRules.ContainsExact(new[] { "Alpha" }, "Intruder"),
                "exact contains rejects missing names");
            Assert(!AutoImportRules.ContainsExact(new[] { "Alpha" }, ""),
                "exact contains rejects empty names");
            Assert(!AutoImportRules.ContainsExact(null, "Alpha"),
                "exact contains tolerates null lists");

            AssertSequence(Array.Empty<string>(), AutoImportRules.ResolveSelection(
                AutoImportMode.None,
                new[] { "Alpha", "Beta" },
                new[] { "Alpha", "Beta" },
                new[] { "WorkTag" },
                includeWorkTypeTags: true));
            AssertSequence(Array.Empty<string>(), AutoImportRules.ResolveSelection(
                (AutoImportMode)9,
                new[] { "Alpha" },
                new[] { "Alpha" },
                new[] { "WorkTag" },
                includeWorkTypeTags: true));

            AssertSequence(new[] { "Alpha", "alpha" }, AutoImportRules.ResolveSelection(
                AutoImportMode.List,
                new[] { " Alpha ", "alpha", "Alpha", "" },
                new[] { "Alpha", "Beta" },
                new[] { "Extra" },
                includeWorkTypeTags: false));
            AssertSequence(new[] { "Alpha", "alpha", "Extra", "Beta" }, AutoImportRules.ResolveSelection(
                AutoImportMode.List,
                new[] { " Alpha ", "alpha" },
                new[] { "Alpha", "Beta" },
                new[] { " Extra ", "Alpha", "Beta" },
                includeWorkTypeTags: true));
            AssertSequence(Array.Empty<string>(), AutoImportRules.ResolveSelection(
                AutoImportMode.List,
                null,
                new[] { "Alpha" },
                null,
                includeWorkTypeTags: false));
            AssertSequence(new[] { "Extra" }, AutoImportRules.ResolveSelection(
                AutoImportMode.List,
                null,
                new[] { "Alpha" },
                new[] { "Extra" },
                includeWorkTypeTags: true));

            AssertSequence(new[] { "Beta", "Alpha", "alpha" }, AutoImportRules.ResolveSelection(
                AutoImportMode.All,
                new[] { "OnlySelected" },
                new[] { " Beta ", "Alpha", "Beta", "alpha", "" },
                new[] { "Extra" },
                includeWorkTypeTags: true));
            AssertSequence(Array.Empty<string>(), AutoImportRules.ResolveSelection(
                AutoImportMode.All,
                new[] { "Alpha" },
                null,
                new[] { "Extra" },
                includeWorkTypeTags: true));

            AssertSequence(new[] { "Alpha", "Beta" }, AutoImportRules.ToggleSelectedName(
                new[] { " Alpha ", "Alpha" }, " Beta ", true));
            AssertSequence(new[] { "Alpha" }, AutoImportRules.ToggleSelectedName(
                new[] { "Alpha", "Beta" }, " Beta ", false));
            AssertSequence(new[] { "Alpha" }, AutoImportRules.ToggleSelectedName(
                new[] { "Alpha" }, "   ", true));
        }

        private static void TestSaveNameRules()
        {
            SaveNameValidation valid = SaveNameRules.Validate("  My Kit 2  ");
            Assert(valid.IsValid, "inner spaces and outer whitespace validate after trim");
            Assert(valid.Error == SaveNameError.None, "valid names use the None error");
            AssertEqual("none", valid.Reason);
            AssertEqual("My Kit 2", valid.NormalizedName);

            SaveNameValidation variant = SaveNameRules.Validate("my kit 2");
            Assert(variant.IsValid, "case variants stay valid");
            AssertEqual("my kit 2", variant.NormalizedName);
            Assert(variant.NormalizedName != valid.NormalizedName,
                "names stay case-sensitive instead of folding");
            Assert(SaveNameRules.IsValid("Okay Kit"), "helper accepts a valid name");
            Assert(!SaveNameRules.IsValid("Bad/Name"), "helper rejects an invalid name");

            Assert(SaveNameRules.Validate(null).Error == SaveNameError.Empty,
                "null names are rejected as empty");
            Assert(SaveNameRules.Validate("").Error == SaveNameError.Empty,
                "empty names are rejected");
            SaveNameValidation blank = SaveNameRules.Validate("   ");
            Assert(blank.Error == SaveNameError.Empty, "whitespace-only names are rejected as empty");
            AssertEqual("", blank.NormalizedName);
            AssertEqual("empty", blank.Reason);

            foreach (string invalidText in new[]
            {
                "Bad<Name", "Bad>Name", "Bad:Name", "Bad\"Name", "Bad/Name",
                "Bad\\Name", "Bad|Name", "Bad?Name", "Bad*Name"
            })
            {
                SaveNameValidation invalid = SaveNameRules.Validate(invalidText);
                Assert(invalid.Error == SaveNameError.InvalidCharacter,
                    "invalid filename symbol is rejected: " + invalidText);
                AssertEqual("invalid-character", invalid.Reason);
            }

            SaveNameValidation tab = SaveNameRules.Validate("Bad\tName");
            Assert(tab.Error == SaveNameError.ControlCharacter, "control characters are rejected");
            AssertEqual("control-character", tab.Reason);
            Assert(SaveNameRules.Validate("Bad\nName").Error == SaveNameError.ControlCharacter,
                "newline control characters are rejected");

            foreach (string reserved in new[]
            {
                "CON", "con", "Prn.txt", "AUX.tar.gz", "NUL", "COM1", "com9.txt",
                "LPT1", "lpt9.log"
            })
            {
                SaveNameValidation result = SaveNameRules.Validate(reserved);
                Assert(result.Error == SaveNameError.ReservedDeviceName,
                    "reserved device name is rejected: " + reserved);
                AssertEqual("reserved-device-name", result.Reason);
            }
            Assert(SaveNameRules.Validate("COM0").IsValid, "COM0 is not a reserved device name");
            Assert(SaveNameRules.Validate("CONSOLE").IsValid,
                "longer names starting with a reserved prefix are allowed");

            SaveNameValidation trailingDot = SaveNameRules.Validate("Name.");
            Assert(trailingDot.Error == SaveNameError.TrailingDotOrSpace,
                "trailing dots are rejected");
            AssertEqual("trailing-dot-or-space", trailingDot.Reason);
            Assert(SaveNameRules.Validate("Name . ").Error == SaveNameError.TrailingDotOrSpace,
                "trailing dot after trimming outer whitespace is rejected");
            Assert(SaveNameRules.Validate("Name .txt").IsValid,
                "dots inside the name stay valid");
            SaveNameValidation trimmed = SaveNameRules.Validate("Name ");
            Assert(trimmed.IsValid && trimmed.NormalizedName == "Name",
                "outer whitespace is trimmed before checking trailing state");
        }

        private static void TestWorkTypeClothingTagRules()
        {
            List<WorkTypeClothingTag> normalized = WorkTypeClothingTagRules.Normalize(new[]
            {
                new WorkTypeClothingTag(" Doctor ", " Formal "),
                null,
                new WorkTypeClothingTag("", "Orphan"),
                new WorkTypeClothingTag("Cook", "   "),
                new WorkTypeClothingTag("Doctor", "MissingGlobal"),
                new WorkTypeClothingTag("Haul", "missing case variant")
            });
            AssertSequence(new[] { "Doctor", "Haul" },
                normalized.Select(entry => entry.workTypeDefName));
            AssertEqual("Formal", normalized[0].tagName);
            AssertEqual("missing case variant", normalized[1].tagName);
            Assert(WorkTypeClothingTagRules.Normalize(null).Count == 0,
                "null template normalizes to empty");

            AssertEqual("Formal", WorkTypeClothingTagRules.LookupTagName(normalized, "  Doctor  "));
            Assert(WorkTypeClothingTagRules.LookupTagName(normalized, "doctor") == null,
                "WorkType lookup stays exact");
            Assert(WorkTypeClothingTagRules.LookupTagName(null, "Doctor") == null,
                "null template lookup is safe");
            AssertEqual("missing case variant",
                WorkTypeClothingTagRules.LookupTagName(normalized, "Haul"));

            List<string> available = new List<string> { "Formal", "Cook" };
            Assert(WorkTypeClothingTagRules.TagExists(available, "Formal"),
                "available exact tag name exists");
            Assert(!WorkTypeClothingTagRules.TagExists(available, "formal"),
                "tag existence never folds case");
            Assert(!WorkTypeClothingTagRules.TagExists(available, "missing case variant"),
                "missing tag names are reported before recreation");
            Assert(!WorkTypeClothingTagRules.TagExists(null, "Formal"),
                "tag existence tolerates null available lists");
            AssertSequence(new[] { "Haul" },
                WorkTypeClothingTagRules.FindMissing(normalized, available)
                    .Select(entry => entry.workTypeDefName));
            AssertSequence(new[] { "missing case variant" },
                WorkTypeClothingTagRules.FindMissingTagNames(normalized, available));

            available.Add("missing case variant");
            AssertEqual(0, WorkTypeClothingTagRules.FindMissing(normalized, available).Count);
            AssertEqual(0, WorkTypeClothingTagRules.FindMissingTagNames(normalized, available).Count);
            AssertEqual("missing case variant",
                WorkTypeClothingTagRules.LookupTagName(normalized, "Haul"));

            List<WorkTypeClothingTag> assigned = WorkTypeClothingTagRules.SetTag(
                normalized, "Cook", " CookTag ");
            AssertSequence(new[] { "Doctor", "Haul", "Cook" },
                assigned.Select(entry => entry.workTypeDefName));
            AssertEqual("CookTag", WorkTypeClothingTagRules.LookupTagName(assigned, "Cook"));
            List<WorkTypeClothingTag> replaced = WorkTypeClothingTagRules.SetTag(
                assigned, " Doctor ", "NewTag");
            AssertEqual(3, replaced.Count);
            AssertEqual("NewTag", replaced[0].tagName);
            AssertEqual("CookTag", WorkTypeClothingTagRules.LookupTagName(replaced, "Cook"));

            List<WorkTypeClothingTag> cleared = WorkTypeClothingTagRules.ClearTag(replaced, "Doctor");
            AssertEqual(2, cleared.Count);
            Assert(WorkTypeClothingTagRules.LookupTagName(cleared, "Doctor") == null,
                "clear removes the WorkType entry");
            List<WorkTypeClothingTag> clearedBlank = WorkTypeClothingTagRules.SetTag(
                cleared, "Haul", "   ");
            AssertEqual(1, clearedBlank.Count);
            Assert(WorkTypeClothingTagRules.LookupTagName(clearedBlank, "Haul") == null,
                "blank tag clears the assignment");
            Assert(WorkTypeClothingTagRules.SetTag(null, "", "Tag").Count == 0,
                "blank WorkType assignment is a safe no-op");
            AssertEqual("no se encontró archivo con dicho nombre",
                WorkTypeClothingTagRules.MissingTagTooltipText);
        }

        private static void TestAutoImportAndTemplateSettingsSourceGuards()
        {
            string root = FindRepoRoot();
            string autoRulesPath = Path.Combine(root, "Source", "OrderedWork.Core",
                "AutoImportRules.cs");
            string saveNamePath = Path.Combine(root, "Source", "OrderedWork.Core",
                "SaveNameRules.cs");
            string tagRulesPath = Path.Combine(root, "Source", "OrderedWork.Core",
                "WorkTypeClothingTagRules.cs");
            Assert(File.Exists(autoRulesPath) && File.Exists(saveNamePath)
                    && File.Exists(tagRulesPath),
                "Batch 1 pure Core rule files exist");
            foreach (string path in new[] { autoRulesPath, saveNamePath, tagRulesPath })
            {
                string core = File.ReadAllText(path);
                Assert(core.IndexOf("namespace OrderedWork.Core", StringComparison.Ordinal) >= 0
                        && core.IndexOf("using Verse", StringComparison.Ordinal) < 0
                        && core.IndexOf("using RimWorld", StringComparison.Ordinal) < 0,
                    "Core rule file stays free of RimWorld types: " + Path.GetFileName(path));
            }

            string settings = File.ReadAllText(Path.Combine(root, "Source", "Config",
                "OrderedWorkSettings.cs"));
            foreach (string field in new[]
            {
                "public AutoImportMode autoImportTagsMode = AutoImportRules.DefaultMode;",
                "public List<string> autoImportTagsList = new List<string>();",
                "public bool autoImportTagsIncludeWorkTypes;",
                "public AutoImportMode autoImportSchedulerMode = AutoImportRules.DefaultMode;",
                "public List<string> autoImportSchedulerList = new List<string>();",
                "public AutoImportMode autoImportFocusMode = AutoImportRules.DefaultMode;",
                "public List<string> autoImportFocusList = new List<string>();",
                "public List<WorkTypeClothingTagEntry> workTypeClothingTags = new List<WorkTypeClothingTagEntry>();"
            })
            {
                Assert(settings.IndexOf(field, StringComparison.Ordinal) >= 0,
                    "settings field with default exists: " + field);
            }
            foreach (string key in new[]
            {
                "\"autoImportTagsMode\"", "\"autoImportTagsList\"",
                "\"autoImportTagsIncludeWorkTypes\"", "\"autoImportSchedulerMode\"",
                "\"autoImportSchedulerList\"", "\"autoImportFocusMode\"",
                "\"autoImportFocusList\"", "\"workTypeClothingTags\""
            })
            {
                Assert(settings.IndexOf(key, StringComparison.Ordinal) >= 0,
                    "settings Scribe exposes key " + key);
            }
            Assert(settings.IndexOf("class WorkTypeClothingTagEntry : IExposable",
                        StringComparison.Ordinal) >= 0
                    && settings.IndexOf("Scribe_Values.Look(ref workTypeDefName, \"workTypeDefName\", \"\")",
                        StringComparison.Ordinal) >= 0
                    && settings.IndexOf("Scribe_Values.Look(ref tagName, \"tagName\", \"\")",
                        StringComparison.Ordinal) >= 0,
                "WorkType clothing template entry is Scribe exposable by exact names");
            foreach (string normalization in new[]
            {
                "AutoImportRules.NormalizeMode(tagsMode)",
                "AutoImportRules.NormalizeMode(schedulerMode)",
                "AutoImportRules.NormalizeMode(focusMode)",
                "AutoImportRules.NormalizeNames(autoImportTagsList)",
                "AutoImportRules.NormalizeNames(autoImportSchedulerList)",
                "AutoImportRules.NormalizeNames(autoImportFocusList)",
                "if (autoImportTagsList == null) autoImportTagsList = new List<string>();",
                "if (autoImportSchedulerList == null) autoImportSchedulerList = new List<string>();",
                "if (autoImportFocusList == null) autoImportFocusList = new List<string>();",
                "if (workTypeClothingTags == null) workTypeClothingTags = new List<WorkTypeClothingTagEntry>();",
                "WorkTypeClothingTagRules.Normalize"
            })
            {
                Assert(settings.IndexOf(normalization, StringComparison.Ordinal) >= 0,
                    "settings load normalization exists: " + normalization);
            }
        }

        private static void TestAutoImportTemplateResetGuard()
        {
            string root = FindRepoRoot();
            string mod = File.ReadAllText(Path.Combine(root, "Source", "OrderedWorkMod.cs"));
            foreach (string reset in new[]
            {
                "Settings.autoImportTagsMode = AutoImportRules.DefaultMode;",
                "Settings.autoImportTagsList.Clear();",
                "Settings.autoImportTagsIncludeWorkTypes = false;",
                "Settings.autoImportSchedulerMode = AutoImportRules.DefaultMode;",
                "Settings.autoImportSchedulerList.Clear();",
                "Settings.autoImportFocusMode = AutoImportRules.DefaultMode;",
                "Settings.autoImportFocusList.Clear();",
                "Settings.workTypeClothingTags.Clear();"
            })
            {
                Assert(mod.IndexOf(reset, StringComparison.Ordinal) >= 0,
                    "ResetAllSettings covers " + reset);
            }
        }

        private static void TestNewSaveAutoImportSeeding()
        {
            EquipmentSet formal = new EquipmentSet { Id = "global-formal", Name = "Formal" };
            EquipmentSet casual = new EquipmentSet { Id = "global-casual", Name = "Casual" };
            EquipmentSet[] library = { formal, casual };
            List<WorkTypeClothingTag> template = new List<WorkTypeClothingTag>
            {
                new WorkTypeClothingTag("Doctor", "Formal"),
                new WorkTypeClothingTag("Cook", "Casual"),
                new WorkTypeClothingTag("Haul", "MissingGlobal")
            };

            SaveEquipmentConfig none = new SaveEquipmentConfig();
            NewSaveAutoImportResult noneResult = SaveEquipmentConfigRules.SeedNewSaveFromAutoImport(
                none, library, AutoImportMode.None, new[] { "Formal" },
                includeWorkTypeTags: true, template);
            Assert(none.Initialized, "new save auto-import marks the local config initialized");
            AssertEqual(0, none.EquipmentSets.Count);
            AssertEqual(0, none.WorkTypeEquipmentSetMap.Count);
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(none, "Doctor") == null,
                "None mode never assigns template tags");
            AssertEqual("Formal", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(none, "Doctor"));
            AssertEqual("Casual", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(none, "Cook"));
            AssertEqual("MissingGlobal", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(none, "Haul"));
            AssertSequence(new[] { "MissingGlobal" }, noneResult.MissingTemplateTagNames);
            AssertEqual(0, noneResult.ImportedTagNames.Count);

            SaveEquipmentConfig listExcluded = new SaveEquipmentConfig();
            NewSaveAutoImportResult listExcludedResult = SaveEquipmentConfigRules.SeedNewSaveFromAutoImport(
                listExcluded, library, AutoImportMode.List, new[] { "Formal" },
                includeWorkTypeTags: false, template);
            AssertEqual(1, listExcluded.EquipmentSets.Count);
            AssertEqual("global-formal", listExcluded.EquipmentSets[0].Id);
            AssertEqual("global-formal", SaveEquipmentConfigRules.LookupWorkTypeSetId(listExcluded, "Doctor"));
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(listExcluded, "Cook") == null,
                "List without include does not import template-only tags");
            AssertEqual("Casual", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(listExcluded, "Cook"));
            AssertEqual("MissingGlobal", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(listExcluded, "Haul"));
            AssertSequence(new[] { "Formal" }, listExcludedResult.ImportedTagNames);
            AssertSequence(new[] { "Cook", "Haul" }, listExcludedResult.FallbackWorkTypes);

            SaveEquipmentConfig included = new SaveEquipmentConfig();
            NewSaveAutoImportResult includedResult = SaveEquipmentConfigRules.SeedNewSaveFromAutoImport(
                included, library, AutoImportMode.List, new[] { "Formal" },
                includeWorkTypeTags: true, template);
            AssertEqual(2, included.EquipmentSets.Count);
            AssertEqual("global-formal", SaveEquipmentConfigRules.LookupWorkTypeSetId(included, "Doctor"));
            AssertEqual("global-casual", SaveEquipmentConfigRules.LookupWorkTypeSetId(included, "Cook"));
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(included, "Haul") == null,
                "missing global tag never assigns");
            AssertEqual("MissingGlobal", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(included, "Haul"));
            AssertSequence(new[] { "Formal", "Casual" }, includedResult.ImportedTagNames);
            AssertSequence(new[] { "MissingGlobal" }, includedResult.MissingTemplateTagNames);
            Assert(includedResult.MissingSelectedTagNames.Contains("MissingGlobal"),
                "missing template names requested by include are reported as missing globals");

            SaveEquipmentConfig onlyWorkTypes = new SaveEquipmentConfig();
            NewSaveAutoImportResult onlyWorkTypesResult = SaveEquipmentConfigRules.SeedNewSaveFromAutoImport(
                onlyWorkTypes, library, AutoImportMode.List, Array.Empty<string>(),
                includeWorkTypeTags: true, template);
            AssertEqual(2, onlyWorkTypes.EquipmentSets.Count);
            AssertEqual("global-formal", SaveEquipmentConfigRules.LookupWorkTypeSetId(onlyWorkTypes, "Doctor"));
            AssertEqual("global-casual", SaveEquipmentConfigRules.LookupWorkTypeSetId(onlyWorkTypes, "Cook"));
            AssertSequence(new[] { "Doctor", "Cook" }, onlyWorkTypesResult.AppliedWorkTypes);
            AssertSequence(new[] { "Formal", "Casual" }, onlyWorkTypesResult.ImportedTagNames);

            SaveEquipmentConfig all = new SaveEquipmentConfig();
            NewSaveAutoImportResult allResult = SaveEquipmentConfigRules.SeedNewSaveFromAutoImport(
                all, library, AutoImportMode.All, new[] { "Ignored" },
                includeWorkTypeTags: false, template);
            AssertEqual(2, all.EquipmentSets.Count);
            AssertEqual("global-formal", SaveEquipmentConfigRules.LookupWorkTypeSetId(all, "Doctor"));
            AssertEqual("global-casual", SaveEquipmentConfigRules.LookupWorkTypeSetId(all, "Cook"));
            AssertSequence(new[] { "MissingGlobal" }, allResult.MissingTemplateTagNames);
            AssertSequence(new[] { "Casual", "Formal" }, allResult.ImportedTagNames);

            SaveEquipmentConfig dedupe = new SaveEquipmentConfig();
            NewSaveAutoImportResult dedupeResult = SaveEquipmentConfigRules.SeedNewSaveFromAutoImport(
                dedupe, library, AutoImportMode.List, Array.Empty<string>(),
                includeWorkTypeTags: true,
                new[]
                {
                    new WorkTypeClothingTag("Doctor", "Formal"),
                    new WorkTypeClothingTag("Cook", "Formal")
                });
            AssertEqual(1, dedupe.EquipmentSets.Count);
            AssertEqual(1, dedupeResult.ImportedTagNames.Count);
            AssertEqual("global-formal", SaveEquipmentConfigRules.LookupWorkTypeSetId(dedupe, "Doctor"));
            AssertEqual("global-formal", SaveEquipmentConfigRules.LookupWorkTypeSetId(dedupe, "Cook"));

            SaveEquipmentConfig missingSelected = new SaveEquipmentConfig();
            NewSaveAutoImportResult missingSelectedResult = SaveEquipmentConfigRules.SeedNewSaveFromAutoImport(
                missingSelected, library, AutoImportMode.List,
                new[] { "Formal", "NoSuchTag" }, includeWorkTypeTags: false, null);
            AssertSequence(new[] { "NoSuchTag" }, missingSelectedResult.MissingSelectedTagNames);
            AssertEqual("global-formal", missingSelected.EquipmentSets[0].Id);
        }

        private static void TestWorkTypeClothingApplyTemplateToSave()
        {
            EquipmentSet globalFormal = new EquipmentSet { Id = "global-formal", Name = "Formal" };
            EquipmentSet globalNew = new EquipmentSet { Id = "global-new", Name = "NewTag" };
            EquipmentSet globalShared = new EquipmentSet { Id = "shared-id", Name = "GlobalSharedName" };
            EquipmentSet[] library = { globalFormal, globalNew, globalShared };

            SaveEquipmentConfig config = new SaveEquipmentConfig { Initialized = true };
            SaveEquipmentConfigRules.UpsertSet(config,
                new EquipmentSet { Id = "local-formal", Name = "Formal" });
            SaveEquipmentConfigRules.UpsertSet(config,
                new EquipmentSet { Id = "shared-id", Name = "LocalSharedName" });
            SaveEquipmentConfigRules.UpsertSet(config,
                new EquipmentSet { Id = "local-other", Name = "Other" });
            SaveEquipmentConfigRules.SetWorkTypeSetId(config, "Doctor", "local-other");
            SaveEquipmentConfigRules.SetWorkTypeSetId(config, "Haul", "local-other");
            SaveEquipmentConfigRules.SetWorkTypeTagFallback(config, "Haul", "KeepFallback");
            SaveEquipmentConfigRules.SetWorkTypeSetId(config, "Hunter", "local-other");

            WorkTypeClothingApplyResult result = WorkTypeClothingTagRules.ApplyTemplateToSave(
                config, library, new[]
                {
                    new WorkTypeClothingTag("Doctor", "Formal"),
                    new WorkTypeClothingTag("Cook", "NewTag"),
                    new WorkTypeClothingTag("Warden", "GlobalSharedName"),
                    new WorkTypeClothingTag("Hunter", "MissingGlobal")
                });

            AssertEqual(4, config.EquipmentSets.Count);
            AssertEqual(1, config.EquipmentSets.Count(set => set.Name == "Formal"));
            AssertEqual(1, config.EquipmentSets.Count(set => set.Id == "shared-id"));
            AssertEqual("local-formal", SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Doctor"));
            AssertEqual("global-new", SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Cook"));
            AssertEqual("shared-id", SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Warden"));
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Hunter") == null,
                "missing global tag clears the template-covered WorkType assignment");
            AssertEqual("MissingGlobal", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(config, "Hunter"));
            Assert(SaveEquipmentConfigRules.LookupWorkTypeTagFallback(config, "Doctor") == null,
                "resolved template entry clears any dangling fallback");
            AssertEqual("local-other", SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Haul"));
            AssertEqual("KeepFallback", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(config, "Haul"));
            AssertSequence(new[] { "Doctor", "Cook", "Warden" }, result.AssignedWorkTypes);
            AssertSequence(new[] { "Hunter" }, result.MissingWorkTypes);
            AssertSequence(new[] { "MissingGlobal" }, result.MissingTagNames);
            AssertSequence(new[] { "NewTag" }, result.ImportedTagNames);
            Assert(result.ReusedLocalTagNames.Contains("Formal"),
                "local copy reused by exact name is reported");
            Assert(result.ReusedLocalTagNames.Contains("GlobalSharedName"),
                "local copy reused by matching global id is reported");
            AssertEqual("GlobalSharedName", globalShared.Name);
            AssertEqual("Formal", globalFormal.Name);

            SaveEquipmentConfig dedupe = new SaveEquipmentConfig { Initialized = true };
            WorkTypeClothingApplyResult dedupeResult = WorkTypeClothingTagRules.ApplyTemplateToSave(
                dedupe, new[] { globalNew }, new[]
                {
                    new WorkTypeClothingTag("Doctor", "NewTag"),
                    new WorkTypeClothingTag("Cook", "NewTag")
                });
            AssertEqual(1, dedupe.EquipmentSets.Count);
            AssertEqual(1, dedupeResult.ImportedTagNames.Count);
            AssertEqual("global-new", SaveEquipmentConfigRules.LookupWorkTypeSetId(dedupe, "Doctor"));
            AssertEqual("global-new", SaveEquipmentConfigRules.LookupWorkTypeSetId(dedupe, "Cook"));
            Assert(WorkTypeClothingTagRules.ApplyTemplateToSave(null, library, null).MissingTagNames.Count == 0,
                "null config apply is safe");
        }

        private static void TestWorkTypeFallbackMapReconnect()
        {
            SaveEquipmentConfig config = new SaveEquipmentConfig();
            SaveEquipmentConfigRules.SetWorkTypeTagFallback(config, " Doctor ", " Formal ");
            AssertEqual("Formal", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(config, "Doctor"));
            Assert(SaveEquipmentConfigRules.ResolveWorkTypeSetId(config, "Doctor") == null,
                "missing local tag resolves nothing");
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Doctor") == null,
                "T5 map lookup remains raw map-only");

            SaveEquipmentConfigRules.UpsertSet(config,
                new EquipmentSet { Id = "local-formal", Name = "Formal" });
            AssertEqual("local-formal", SaveEquipmentConfigRules.ResolveWorkTypeSetId(config, "Doctor"));
            Dictionary<string, string> resolved =
                SaveEquipmentConfigRules.ResolveWorkTypeAssignments(config);
            AssertEqual("local-formal", resolved["Doctor"]);
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Doctor") == null,
                "fallback reconnect does not mutate the T5 map");

            Assert(SaveEquipmentConfigRules.SetWorkTypeSetId(config, "Doctor", "mapped-id"),
                "explicit map assignment updates the map");
            Assert(SaveEquipmentConfigRules.LookupWorkTypeTagFallback(config, "Doctor") == null,
                "explicit map assignment clears the dangling fallback");
            AssertEqual("mapped-id", SaveEquipmentConfigRules.ResolveWorkTypeSetId(config, "Doctor"));
            Assert(SaveEquipmentConfigRules.RemoveWorkTypeSetId(config, "Doctor"),
                "explicit removal clears the map entry");
            Assert(SaveEquipmentConfigRules.ResolveWorkTypeSetId(config, "Doctor") == null,
                "manual clear also clears the reconnect fallback");

            SaveEquipmentConfig legacy = new SaveEquipmentConfig
            {
                WorkTypeClothingTagFallbackMap = null!
            };
            SaveEquipmentConfigRules.Normalize(legacy);
            Assert(legacy.WorkTypeClothingTagFallbackMap != null
                    && legacy.WorkTypeClothingTagFallbackMap.Count == 0,
                "legacy null fallback map normalizes to empty");

            SaveEquipmentConfig messy = new SaveEquipmentConfig
            {
                WorkTypeClothingTagFallbackMap = new Dictionary<string, string>
                {
                    { " Haul ", " Missing " },
                    { "Cook", " " },
                    { "", "Ignored" }
                }
            };
            SaveEquipmentConfigRules.Normalize(messy);
            AssertEqual(1, messy.WorkTypeClothingTagFallbackMap.Count);
            AssertEqual("Missing", SaveEquipmentConfigRules.LookupWorkTypeTagFallback(messy, "Haul"));

            string root = FindRepoRoot();
            string adapter = File.ReadAllText(Path.Combine(root, "Source", "Game",
                "SaveEquipmentConfig.cs"));
            Assert(adapter.IndexOf("\"workTypeClothingTagFallbacks\"", StringComparison.Ordinal) >= 0
                    && adapter.IndexOf("tagName", StringComparison.Ordinal) >= 0,
                "Scribe adapter persists the additive WorkType fallback block");
        }

        private static void TestAutoImportAndWorkTypeClothingUiWiring()
        {
            string root = FindRepoRoot();
            string autoImportPath = Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.AutoImport.cs");
            string clothingPath = Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.WorkTypeClothing.cs");
            string pickerPath = Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkTypeClothingTagPicker.cs");
            string generalTabPath = Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.GeneralTab.cs");
            string rulesTabPath = Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.RulesTab.cs");
            string settingsTabsPath = Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.SettingsTabs.cs");
            foreach (string path in new[]
            {
                autoImportPath, clothingPath, pickerPath, generalTabPath,
                rulesTabPath, settingsTabsPath
            })
            {
                Assert(File.Exists(path), "Batch 3a UI source file exists: " + path);
            }

            string autoImport = File.ReadAllText(autoImportPath);
            foreach (string marker in new[]
            {
                "OrderedWork.Config.AutoImport.ModeNone",
                "OrderedWork.Config.AutoImport.ModeList",
                "OrderedWork.Config.AutoImport.ModeAll",
                "UiButtonBar.Button",
                "UiColors.SelectionGreen",
                "AutoImportRules.ToggleSelectedName",
                "AutoImportRules.ContainsExact",
                "Widgets.CheckboxLabeled",
                "if (mode == AutoImportMode.List)",
                "bool editable = mode == AutoImportMode.List",
                "bool disabled = !editable",
                "IncludeWorkTypeTags",
                "autoImportTagsMode",
                "autoImportSchedulerMode",
                "autoImportFocusMode",
                "autoImportTagsIncludeWorkTypes",
                "autoImportTagsList",
                "autoImportSchedulerList",
                "autoImportFocusList",
                "EquipmentSetStore.LoadLibraryAll",
                "SchedulePresetStore.LoadAll",
                "WorkFocusPresetStore.LoadAll",
                "WorkTypeNotice",
                "PendingSystemsNote"
            })
            {
                Assert(autoImport.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "auto-import UI wiring marker exists: " + marker);
            }

            string generalTab = File.ReadAllText(generalTabPath);
            Assert(generalTab.IndexOf("SettingsTabs.AutoImportSection", StringComparison.Ordinal) >= 0
                    && generalTab.IndexOf("DrawAutoImportSection(list)", StringComparison.Ordinal) >= 0,
                "General tab embeds the dedicated auto-import section");

            string settingsTabs = File.ReadAllText(settingsTabsPath);
            Assert(settingsTabs.IndexOf("WorkTypeClothingSection = \"work-type-clothing-tags\"",
                        StringComparison.Ordinal) >= 0
                    && settingsTabs.IndexOf("AutoImportSection = \"general-auto-import\"",
                        StringComparison.Ordinal) >= 0,
                "settings tab section keys expose WorkType clothing and auto-import sections");

            string rulesTab = File.ReadAllText(rulesTabPath);
            Assert(rulesTab.IndexOf("SettingsTabs.WorkTypeClothingSection", StringComparison.Ordinal) >= 0
                    && rulesTab.IndexOf("DrawWorkTypeClothingCompatibility(list)",
                        StringComparison.Ordinal) >= 0,
                "WorkType tab draws the clothing compatibility section");

            string clothing = File.ReadAllText(clothingPath);
            foreach (string marker in new[]
            {
                "Settings.workTypeClothingTags",
                "WorkTypeClothingTagRules.SetTag",
                "WorkTypeClothingTagRules.ClearTag",
                "WorkTypeClothingTagRules.TagExists",
                "WorkTypeClothingTagRules.LookupTagName",
                "WorkTypeClothingTagRules.ApplyTemplateToSave",
                "WorkTypeClothingTagRules.MissingTagTooltipText",
                "OrderedWork.Config.Rules.WorkTypeClothing.MissingTagTip",
                "OrderedWork.Config.Rules.WorkTypeClothing.AutoImportNotice",
                "EquipmentSetStore.LoadLibraryAll",
                "Dialog_WorkTypeClothingTagPicker",
                "Current.Game != null",
                "EquipmentSetStore.UsingLocalEquipmentConfig",
                "EquipmentSetStore.NotifyLocalChanged",
                "Messages.Message",
                "Log.Warning",
                "UiButtonBar.Button",
                "canApply"
            })
            {
                Assert(clothing.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "WorkType clothing UI wiring marker exists: " + marker);
            }

            string picker = File.ReadAllText(pickerPath);
            foreach (string marker in new[]
            {
                "EquipmentSetStore.LoadLibraryAll",
                "UiPresetDialog.DrawPickerRow",
                "UiScrollPane.Draw",
                "absorbInputAroundWindow = true",
                "WorkTypeClothing.None",
                "WorkTypeClothing.Select"
            })
            {
                Assert(picker.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "WorkType clothing picker marker exists: " + marker);
            }
            Assert(picker.IndexOf("TextField", StringComparison.Ordinal) < 0
                    && picker.IndexOf("UiNameField", StringComparison.Ordinal) < 0,
                "WorkType clothing picker offers only existing global tags and no free-typed name");

            string[] keys =
            {
                "OrderedWork.Config.General.AutoImportSection",
                "OrderedWork.Config.Rules.WorkTypeClothingSection",
                "OrderedWork.Config.AutoImport.Info",
                "OrderedWork.Config.AutoImport.TagsTitle",
                "OrderedWork.Config.AutoImport.SchedulerTitle",
                "OrderedWork.Config.AutoImport.FocusTitle",
                "OrderedWork.Config.AutoImport.ModeNone",
                "OrderedWork.Config.AutoImport.ModeList",
                "OrderedWork.Config.AutoImport.ModeAll",
                "OrderedWork.Config.AutoImport.ModeNoneTip",
                "OrderedWork.Config.AutoImport.ModeListTip",
                "OrderedWork.Config.AutoImport.ModeAllTip",
                "OrderedWork.Config.AutoImport.IncludeWorkTypeTags",
                "OrderedWork.Config.AutoImport.IncludeWorkTypeTagsTip",
                "OrderedWork.Config.AutoImport.WorkTypeNotice",
                "OrderedWork.Config.AutoImport.NoneWorkTypeNotice",
                "OrderedWork.Config.AutoImport.ListDisabledTip",
                "OrderedWork.Config.AutoImport.EmptyList",
                "OrderedWork.Config.AutoImport.ListLabel",
                "OrderedWork.Config.AutoImport.PendingSystemsNote",
                "OrderedWork.Config.Rules.WorkTypeClothing.Info",
                "OrderedWork.Config.Rules.WorkTypeClothing.AutoImportNotice",
                "OrderedWork.Config.Rules.WorkTypeClothing.None",
                "OrderedWork.Config.Rules.WorkTypeClothing.Select",
                "OrderedWork.Config.Rules.WorkTypeClothing.TagButtonTip",
                "OrderedWork.Config.Rules.WorkTypeClothing.MissingTagTip",
                "OrderedWork.Config.Rules.WorkTypeClothing.Apply",
                "OrderedWork.Config.Rules.WorkTypeClothing.ApplyTip",
                "OrderedWork.Config.Rules.WorkTypeClothing.ApplyDisabledTip",
                "OrderedWork.Config.Rules.WorkTypeClothing.Applied",
                "OrderedWork.Config.Rules.WorkTypeClothing.ApplyMissing",
                "OrderedWork.Config.Rules.WorkTypeClothing.PickerTitle",
                "OrderedWork.Config.Rules.WorkTypeClothing.PickerEmpty",
                "OrderedWork.Config.Rules.WorkTypeClothing.PickerHint"
            };
            foreach (string language in new[] { "English", "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.xml"));
                foreach (string key in keys)
                {
                    Assert(loc.IndexOf("<" + key + ">", StringComparison.Ordinal) >= 0,
                        "localization " + language + " defines " + key);
                }
                Assert(loc.IndexOf("<OrderedWork.Config.Rules.WorkTypeClothing.MissingTagTip>no se encontró archivo con dicho nombre</OrderedWork.Config.Rules.WorkTypeClothing.MissingTagTip>",
                        StringComparison.Ordinal) >= 0,
                    "missing tag tooltip uses the exact text in " + language);
            }
            foreach (string language in new[] { "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.xml"));
                Assert(loc.IndexOf("<OrderedWork.Config.AutoImport.IncludeWorkTypeTags>Incluir tags asignados a WorkTypes</OrderedWork.Config.AutoImport.IncludeWorkTypeTags>",
                        StringComparison.Ordinal) >= 0,
                    "include WorkType checkbox label is exact in " + language);
            }
        }

        private static void TestEmptyOrderAppendsAll()
        {
            List<string> result = DenseRank.NormalizeOrder(Array.Empty<string>(), new[] { "Doctor", "Cook", "Haul" });
            AssertSequence(new[] { "Doctor", "Cook", "Haul" }, result);
        }

        private static void TestCustomOrderWins()
        {
            List<string> result = DenseRank.NormalizeOrder(new[] { "Haul", "Doctor" }, new[] { "Doctor", "Cook", "Haul" });
            AssertSequence(new[] { "Haul", "Doctor", "Cook" }, result);
        }

        private static void TestUnknownAndDuplicates()
        {
            List<string> result = DenseRank.NormalizeOrder(
                new[] { "Doctor", "Missing", "Doctor", "Cook" },
                new[] { "Doctor", "Cook" });
            AssertSequence(new[] { "Doctor", "Cook" }, result);
        }

        private static void TestDenseRanks()
        {
            Dictionary<string, int> ranks = DenseRank.BuildRanks(
                new[] { "Cook", "Doctor" },
                new[] { "Doctor", "Cook", "Haul" });
            AssertEqual(1, ranks["Cook"]);
            AssertEqual(2, ranks["Doctor"]);
            AssertEqual(3, ranks["Haul"]);
            AssertEqual(3, ranks.Count);
        }

        private static void TestMissingAppended()
        {
            Dictionary<string, int> ranks = DenseRank.BuildRanks(
                new[] { "Doctor" },
                new[] { "Doctor", "Cook", "Haul" });
            AssertEqual(1, ranks["Doctor"]);
            AssertEqual(2, ranks["Cook"]);
            AssertEqual(3, ranks["Haul"]);
        }

        private static void TestEmptyAvailable()
        {
            Dictionary<string, int> ranks = DenseRank.BuildRanks(new[] { "Doctor" }, Array.Empty<string>());
            AssertEqual(0, ranks.Count);
        }

        private static void TestNullInputs()
        {
            List<string> result = DenseRank.NormalizeOrder(null, null);
            AssertEqual(0, result.Count);
        }

        private static void TestScoreNoSkill()
        {
            AssertEqual(0, RecommendationScorePolicy.Score(-1, false, -3, 0, 0, true));
        }

        private static void TestScoreNone()
        {
            AssertEqual(-3, RecommendationScorePolicy.Score(0, false, -3, 0, 0, true));
            AssertEqual(6, RecommendationScorePolicy.Score(3, false, -3, 0, 0, true));
        }

        private static void TestScoreMinor()
        {
            AssertEqual(1, RecommendationScorePolicy.Score(0, true, 1, 2, 0, true));
            AssertEqual(4, RecommendationScorePolicy.Score(1, true, 1, 2, 0, true));
            AssertEqual(6, RecommendationScorePolicy.Score(2, true, 1, 2, 0, true));
        }

        private static void TestScoreMajor()
        {
            AssertEqual(3, RecommendationScorePolicy.Score(0, true, 3, 4, 0, true));
            AssertEqual(10, RecommendationScorePolicy.Score(3, true, 3, 4, 0, true));
        }

        private static void TestScoreMinLevel()
        {
            AssertEqual(-3, RecommendationScorePolicy.Score(0, true, 5, 6, 5, true));
            AssertEqual(8, RecommendationScorePolicy.Score(4, true, 5, 6, 5, true));
            AssertEqual(16, RecommendationScorePolicy.Score(5, true, 5, 6, 5, true));
        }

        private static void TestScoreNegative()
        {
            AssertEqual(-5, RecommendationScorePolicy.Score(0, true, -5, -2, 0, true));
            AssertEqual(0, RecommendationScorePolicy.Score(1, true, -5, -2, 0, true));
        }

        private static void TestScoreLevelZeroDisabled()
        {
            AssertEqual(-3, RecommendationScorePolicy.Score(0, true, 3, 4, 0, false));
            AssertEqual(10, RecommendationScorePolicy.Score(3, true, 3, 4, 0, false));
        }

        private static void TestScoreBadSlowPassion()
        {
            AssertEqual(-4, RecommendationScorePolicy.Score(0, true, -4, 1, 0, true));
            AssertEqual(21, RecommendationScorePolicy.Score(10, true, -4, 1, 0, true));
            AssertEqual(20, RecommendationScorePolicy.Score(10, false, -3, 0, 0, true));
        }

        private static void TestProfileNormalize()
        {
            WorkConfigProfile profile = new WorkConfigProfile();
            profile.WorkTypes["A"] = new WorkTypeConfig
            {
                Givers = new List<GiverConfig>
                {
                    null,
                    new GiverConfig { DefName = "G", Order = 2 },
                    new GiverConfig { DefName = "G", Order = 0 },
                    new GiverConfig { DefName = "" }
                }
            };
            WorkConfigProfileService.Normalize(profile);
            AssertEqual(1, profile.WorkTypes["A"].Givers.Count);
            Assert(profile.WorkTypes["A"].Givers[0].DefName == "G", "normalized giver name");
        }

        private static void TestProfileClone()
        {
            WorkConfigProfile source = new WorkConfigProfile
            {
                Profile = "reference",
                WorkTypes =
                {
                    ["A"] = new WorkTypeConfig
                    {
                        Label = "A",
                        Givers = new List<GiverConfig> { new GiverConfig { DefName = "G", Order = 0 } }
                    }
                }
            };
            WorkConfigProfile clone = WorkConfigProfileService.CloneForProfile(source, "active");
            Assert(clone.Profile == "active", "clone profile name");
            Assert(clone.WorkTypes["A"].Givers[0].DefName == "G", "clone giver");
            clone.WorkTypes["A"].Givers[0].DefName = "Changed";
            Assert(source.WorkTypes["A"].Givers[0].DefName == "G", "clone is independent");
        }
        private static void TestProfileCreateSplit()
        {
            WorkConfigProfile profile = new WorkConfigProfile();
            profile.WorkTypes["Origin"] = new WorkTypeConfig
            {
                Givers = new List<GiverConfig>
                {
                    new GiverConfig { DefName = "G", Order = 0 },
                    new GiverConfig { DefName = "H", Order = 1 }
                }
            };
            WorkTypeConfig split;
            Assert(WorkConfigReconciler.CreateSplit(profile, "Origin", "OrderedWork_New", new[] { "G" },
                "New", "new", "", "test", out split), "split reports mutation");
            Assert(split != null && split.Base == "Origin", "split base");
            AssertSequence(new[] { "G" }, split.Givers.Select(g => g.DefName).ToList());
            AssertSequence(new[] { "H" }, profile.WorkTypes["Origin"].Givers.Select(g => g.DefName).ToList());
        }
        private static void TestProfileRevertMerge()
        {
            WorkConfigProfile reference = new WorkConfigProfile();
            reference.WorkTypes["Target"] = new WorkTypeConfig { Givers = new List<GiverConfig> { new GiverConfig { DefName = "G", Order = 0 } } };
            reference.WorkTypes["Origin"] = new WorkTypeConfig { Givers = new List<GiverConfig> { new GiverConfig { DefName = "H", Order = 0 } } };

            WorkConfigProfile profile = new WorkConfigProfile();
            profile.WorkTypes["Target"] = new WorkTypeConfig
            {
                Givers = new List<GiverConfig>
                {
                    new GiverConfig { DefName = "G", Order = 0 },
                    new GiverConfig { DefName = "H", Order = 1 }
                }
            };
            profile.WorkTypes["Origin"] = new WorkTypeConfig { Givers = new List<GiverConfig>() };

            Assert(WorkConfigReconciler.RevertMerge(profile, reference, "Target"), "merge revert reports mutation");
            AssertSequence(new[] { "G" }, profile.WorkTypes["Target"].Givers.Select(g => g.DefName).ToList());
            AssertSequence(new[] { "H" }, profile.WorkTypes["Origin"].Givers.Select(g => g.DefName).ToList());
        }

        private static void TestProfileRevertOrder()
        {
            WorkConfigProfile reference = new WorkConfigProfile();
            reference.WorkTypes["A"] = new WorkTypeConfig
            {
                Givers = new List<GiverConfig>
                {
                    new GiverConfig { DefName = "Second", Order = 0 },
                    new GiverConfig { DefName = "First", Order = 1 }
                }
            };
            WorkConfigProfile profile = new WorkConfigProfile();
            profile.WorkTypes["A"] = new WorkTypeConfig
            {
                Givers = new List<GiverConfig>
                {
                    new GiverConfig { DefName = "First", Order = 0 },
                    new GiverConfig { DefName = "Second", Order = 1 }
                }
            };

            Assert(WorkConfigReconciler.RevertOrder(profile, reference, "A"), "order revert reports mutation");
            AssertSequence(new[] { "Second", "First" }, profile.WorkTypes["A"].Givers.Select(g => g.DefName).ToList());
        }        private sealed class AtomicTestRecord
        {
            public int SchemaVersion { get; set; } = 1;
            public string Id { get; set; } = "";
            public string Name { get; set; } = "";
        }

        private static void TestAtomicStoreRoundtrip()
        {
            string root = Path.Combine(Path.GetTempPath(), "orderedwork-store-" + Guid.NewGuid().ToString("N"));
            try
            {
                AtomicJsonRecordStore<AtomicTestRecord> store = new AtomicJsonRecordStore<AtomicTestRecord>(
                    root,
                    value => value.SchemaVersion,
                    1,
                    1,
                    value => value.Name = value.Name ?? "",
                    null,
                    null,
                    value => value.Id,
                    value => AtomicJsonRecordStore<AtomicTestRecord>.SanitizeFileName(value, "record", false),
                    value => value.Name,
                    false,
                    null,
                    null);

                AtomicTestRecord record = new AtomicTestRecord { Id = "one", Name = "Alpha" };
                Assert(store.Save(record), "save first record");
                Assert(File.Exists(Path.Combine(root, "one.json")), "record file exists");
                record.Name = "Beta";
                Assert(store.Save(record), "save second record");
                Assert(File.Exists(Path.Combine(root, "one.json.bak")), "backup exists");
                AtomicTestRecord loaded = store.TryLoadById("one");
                Assert(loaded != null && loaded.Name == "Beta", "roundtrip");
                File.WriteAllText(Path.Combine(root, "one.json"), "{ corrupt");
                loaded = store.TryLoadById("one");
                Assert(loaded != null && loaded.Name == "Alpha", "backup fallback");
                Assert(File.ReadAllText(Path.Combine(root, "one.json")).Contains("Alpha"), "main repaired from backup");
                Assert(store.LoadAll().Count == 1, "load all");
                Assert(store.Delete("one"), "delete");
                Assert(!File.Exists(Path.Combine(root, "one.json")), "delete removes file");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestAtomicStoreSchema()
        {
            string root = Path.Combine(Path.GetTempPath(), "orderedwork-store-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(root);
                File.WriteAllText(Path.Combine(root, "bad.json"),
                    "{\"SchemaVersion\":2,\"Id\":\"bad\",\"Name\":\"bad\"}");
                AtomicJsonRecordStore<AtomicTestRecord> store = new AtomicJsonRecordStore<AtomicTestRecord>(
                    root,
                    value => value.SchemaVersion,
                    1,
                    1,
                    null,
                    null,
                    null,
                    value => value.Id,
                    value => value,
                    value => value.Name,
                    false,
                    null,
                    null);
                Assert(store.TryLoadById("bad") == null, "unsupported schema rejected");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
        private static void TestAtomicStoreLoadAllIgnoresBackups()
        {
            string root = Path.Combine(Path.GetTempPath(), "orderedwork-store-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(root);
                List<string> warnings = new List<string>();
                AtomicJsonRecordStore<AtomicTestRecord> store = new AtomicJsonRecordStore<AtomicTestRecord>(
                    root,
                    value => value.SchemaVersion,
                    1,
                    1,
                    null,
                    null,
                    null,
                    value => value.Id,
                    value => AtomicJsonRecordStore<AtomicTestRecord>.SanitizeFileName(value, "record", false),
                    value => value.Name,
                    false,
                    message => warnings.Add(message),
                    null);

                File.WriteAllText(Path.Combine(root, "one.json"),
                    "{\"SchemaVersion\":1,\"Id\":\"one\",\"Name\":\"Main\"}");
                File.WriteAllText(Path.Combine(root, "one.json.bak"),
                    "{\"SchemaVersion\":1,\"Id\":\"one\",\"Name\":\"Backup\"}");
                File.WriteAllText(Path.Combine(root, "orphan.json.bak"),
                    "{\"SchemaVersion\":1,\"Id\":\"orphan\",\"Name\":\"Orphan\"}");
                File.WriteAllText(Path.Combine(root, "legacy.json.bak"),
                    "{\"SchemaVersion\":2,\"Id\":\"legacy\",\"Name\":\"Legacy\"}");

                List<AtomicTestRecord> loaded = store.LoadAll();
                AssertEqual(1, loaded.Count);
                AssertEqual("one", loaded[0].Id);
                AssertEqual("Main", loaded[0].Name);
                AssertEqual(0, warnings.Count);

                File.WriteAllText(Path.Combine(root, "bad.json"),
                    "{\"SchemaVersion\":2,\"Id\":\"bad\",\"Name\":\"bad\"}");
                loaded = store.LoadAll();
                AssertEqual(1, loaded.Count);
                AssertEqual(1, warnings.Count);
                Assert(warnings[0].Contains("unsupported schema"), "unsupported schema of a main file still warns");

                AtomicTestRecord recovered = store.TryLoadById("orphan");
                Assert(recovered != null && recovered.Name == "Orphan", "backup stays recovery-only via TryLoad");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestFocusPrepends()
        {
            List<string> effective = HourFocusStack.BuildEffectiveOrder(
                new[] { "Hunter", "Doctor", "Cook", "Fish" },
                new[] { "Fish", "Cook" });
            AssertSequence(new[] { "Fish", "Cook", "Hunter", "Doctor" }, effective);
        }

        private static void TestFocusFallback()
        {
            List<string> effective = HourFocusStack.BuildEffectiveOrder(
                new[] { "Hunter", "Doctor", "Cook", "Fish" },
                new[] { "Fish", "Cook" },
                id => id != "Fish");
            AssertSequence(new[] { "Cook", "Hunter", "Doctor" }, effective);
        }

        private static void TestFocusAllUnavailable()
        {
            List<string> effective = HourFocusStack.BuildEffectiveOrder(
                new[] { "Hunter", "Doctor" },
                new[] { "Fish", "Cook" },
                id => id == "Hunter" || id == "Doctor");
            AssertSequence(new[] { "Hunter", "Doctor" }, effective);
        }

        private static void TestFocusOutsideBase()
        {
            List<string> effective = HourFocusStack.BuildEffectiveOrder(
                new[] { "Hunter", "Doctor" },
                new[] { "Artist" });
            AssertSequence(new[] { "Hunter", "Doctor" }, effective);
        }

        private static void TestFocusNormalize()
        {
            List<string> focus = HourFocusStack.NormalizeFocus(new[] { "Fish", "Cook", "Fish", "Doctor", "Mine" }, 3);
            AssertSequence(new[] { "Fish", "Cook", "Doctor" }, focus);
            List<string> stored = HourFocusStack.NormalizeFocus(new[] { "Fish", "Cook", "Fish", "Doctor", "Mine" });
            AssertSequence(new[] { "Fish", "Cook", "Doctor", "Mine" }, stored);
        }

        private static void TestFocusClampPriorityColumns()
        {
            AssertEqual(1, HourFocusStack.ClampPriorityColumns(0));
            AssertEqual(1, HourFocusStack.ClampPriorityColumns(-4));
            AssertEqual(1, HourFocusStack.ClampPriorityColumns(1));
            AssertEqual(3, HourFocusStack.ClampPriorityColumns(HourFocusStack.DefaultPriorityColumns));
            AssertEqual(8, HourFocusStack.ClampPriorityColumns(8));
            AssertEqual(8, HourFocusStack.ClampPriorityColumns(9));
            AssertEqual(8, HourFocusStack.MaxPriorityColumns);
            AssertEqual(8, HourFocusStack.MaxFocus);
        }

        private static void TestFocusPriorityColumns()
        {
            List<string> stored = new List<string> { "Fish", "Cook", "Doctor", "Mine", "Hunt" };
            AssertSequence(new[] { "Fish", "Cook", "Doctor" }, HourFocusStack.PriorityColumns(stored, 3));
            AssertSequence(new[] { "Mine", "Hunt" }, HourFocusStack.OverflowFocus(stored, 3));
            AssertSequence(new[] { "Fish", "", "" }, HourFocusStack.PriorityColumns(new[] { "Fish" }, 3));
            AssertSequence(new[] { "Fish" }, HourFocusStack.PriorityColumns(stored, 0));

            List<string> stored8 = new List<string> { "A", "B", "C", "D", "E", "F", "G", "H" };
            AssertSequence(stored8, HourFocusStack.NormalizeFocus(stored8));
            AssertSequence(new[] { "A", "B" }, HourFocusStack.PriorityColumns(stored8, 2));
            AssertSequence(new[] { "C", "D", "E", "F", "G", "H" }, HourFocusStack.OverflowFocus(stored8, 2));
            AssertEqual(8, HourFocusStack.PriorityColumns(stored8, 40).Count);
        }

        private static void TestFocusRemainingWorks()
        {
            List<string> baseOrder = new List<string> { "Hunter", "Doctor", "Cook", "Fish", "Mine" };
            List<string> focus = new List<string> { "Fish", "Cook" };
            AssertSequence(new[] { "Hunter", "Doctor", "Mine" },
                HourFocusStack.RemainingWorks(baseOrder, focus, 3, null));
            AssertSequence(new[] { "Hunter", "Mine" },
                HourFocusStack.RemainingWorks(baseOrder, focus, 3, id => id != "Doctor"));
            AssertSequence(new[] { "Hunter", "Doctor", "Cook", "Fish" },
                HourFocusStack.RemainingWorks(baseOrder, new List<string> { "Mine", "Doctor", "Fish" }, 1, null));
        }

        private static void TestFocusPaintPriority()
        {
            AssertSequence(new[] { "Doctor", "Cook" },
                HourFocusStack.PaintPriority(new List<string> { "Cook" }, 0, "Doctor", 3));
            AssertSequence(new[] { "Fish", "Doctor", "Cook" },
                HourFocusStack.PaintPriority(new List<string> { "Doctor", "Cook", "Fish" }, 0, "Fish", 3));
            AssertSequence(new[] { "Doctor", "Cook" },
                HourFocusStack.PaintPriority(new List<string> { "Doctor" }, 1, "Cook", 3));
            AssertSequence(new[] { "Doctor", "Mine" },
                HourFocusStack.PaintPriority(new List<string> { "Doctor", "Cook" }, 2, "Mine", 2));
            AssertSequence(new[] { "Doctor" },
                HourFocusStack.PaintPriority(new List<string> { "Doctor" }, 0, null, 3));
            AssertSequence(new[] { "Doctor", "Fish" },
                HourFocusStack.ErasePriority(new List<string> { "Doctor", "Cook", "Fish" }, 1, 3));
            AssertSequence(new[] { "Doctor" },
                HourFocusStack.ErasePriority(new List<string> { "Doctor" }, 2, 3));
        }

        private static void TestFocusBaseUnchanged()
        {
            List<string> baseOrder = new List<string> { "Hunter", "Doctor", "Cook" };
            HourFocusStack.BuildEffectiveOrder(baseOrder, new[] { "Cook" });
            AssertSequence(new[] { "Hunter", "Doctor", "Cook" }, baseOrder);
        }

        private static void TestFocusMoveAndAddPriority()
        {
            List<string> focus = new List<string> { "A", "B", "C" };
            AssertSequence(new[] { "B", "C", "A" }, HourFocusStack.MovePriority(focus, 0, 2, 3));
            AssertSequence(new[] { "C", "A", "B" }, HourFocusStack.MovePriority(focus, 2, 0, 3));
            AssertSequence(new[] { "A", "B", "C" }, HourFocusStack.MovePriority(focus, -1, 2, 3));
            AssertSequence(new[] { "A", "B", "C" }, HourFocusStack.MovePriority(focus, 3, 0, 3));
            AssertSequence(new[] { "A", "B", "C" }, HourFocusStack.MovePriority(focus, 1, 1, 3));
            AssertSequence(new[] { "A", "B" }, HourFocusStack.MovePriority(focus, 0, 2, 2));

            List<string> partial = new List<string> { "A", "B" };
            AssertSequence(new[] { "B", "A" }, HourFocusStack.MovePriority(partial, 0, 2, 3));
            AssertSequence(new[] { "A", "B", "D" }, HourFocusStack.AddPriority(partial, "D", 3));
            AssertSequence(new[] { "A", "B" }, HourFocusStack.AddPriority(partial, "D", 2));
            AssertSequence(new[] { "A", "B" }, HourFocusStack.AddPriority(partial, "A", 3));
            AssertSequence(new[] { "A", "B" }, HourFocusStack.AddPriority(partial, " ", 3));
            AssertSequence(new[] { "A", "B" }, HourFocusStack.AddPriority(partial, null, 3));
        }
        private static ApparelSlotKey TorsoShell()
        {
            return new ApparelSlotKey("Human", "Torso", "Shell");
        }

        private static ApparelSlotKey LegsShell()
        {
            return new ApparelSlotKey("Human", "Legs", "Shell");
        }

        private static InventoryGroup Group(string id, int count, bool equipInHand,
            params string[] alternatives)
        {
            return new InventoryGroup
            {
                Id = id,
                Count = count,
                EquipInHand = equipInHand,
                Alternatives = alternatives
                    .Select((defName, index) => new InventoryAlternative
                    {
                        DefName = defName,
                        Priority = index
                    })
                    .ToList()
            };
        }

        private static CellRule Rule(ApparelSlotKey cell, params string[] alternatives)
        {
            return new CellRule
            {
                Cell = cell,
                Alternatives = alternatives
                    .Select((defName, index) => new CellAlternative { DefName = defName, Priority = index })
                    .ToList()
            };
        }

        private static ApparelFootprint Footprint(string defName, params ApparelSlotKey[] cells)
        {
            return new ApparelFootprint { DefName = defName, Cells = cells.ToList() };
        }

        private static ApparelFootprint FootprintWithBlocked(
            string defName,
            IEnumerable<ApparelSlotKey> cells,
            IEnumerable<ApparelSlotKey> blockedCells)
        {
            return new ApparelFootprint
            {
                DefName = defName,
                Cells = cells.ToList(),
                BlockedCells = blockedCells.ToList()
            };
        }

        private static Dictionary<string, ApparelFootprint> Footprints(params ApparelFootprint[] footprints)
        {
            return footprints.ToDictionary(footprint => footprint.DefName, StringComparer.Ordinal);
        }

        private static EquipmentResolutionContext Context(
            IEnumerable<EquipmentSet> sets,
            IEnumerable<string> allowed,
            Dictionary<string, ApparelFootprint> footprints,
            string activeWorkType = null,
            bool emergencyActive = false,
            EquipmentOverrides overrides = null,
            Func<string, bool> isApparelAvailable = null,
            Func<string, string, bool> canWearTogether = null)
        {
            return new EquipmentResolutionContext(
                footprints,
                allowed,
                sets,
                activeWorkType,
                emergencyActive,
                overrides,
                isApparelAvailable,
                canWearTogether);
        }

        private static void TestEquipmentResolverExecutionOrderRules()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(head, "HeadArmor"),
                    Rule(torso, "TorsoArmor")
                },
                ExecutionOrder = new List<EquipmentEntry>
                {
                    new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = torso },
                    new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = head }
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { set },
                new[] { "HeadArmor", "TorsoArmor" },
                Footprints(Footprint("HeadArmor", head), Footprint("TorsoArmor", torso)),
                canWearTogether: (left, right) =>
                    (left == "HeadArmor" && right == "TorsoArmor") ||
                    (left == "TorsoArmor" && right == "HeadArmor")
                        ? false
                        : true);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell.ContainsKey(torso), "execution order selects torso first");
            Assert(plan.ByCell[torso].DefName == "TorsoArmor", "torso wins by execution order");
            Assert(!plan.ByCell.ContainsKey(head), "blocked head is not selected");
            Assert(plan.CellStates.TryGetValue(head, out EquipmentCellState state), "blocked head cell has a state");
            Assert(state.Kind == EquipmentCellStateKind.Hole, "blocked head is a hole");
            Assert(state.Blocker == "TorsoArmor", "conflict reports the blocker");
        }

        private static void TestEquipmentResolverFallbackAfterIncompatible()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(torso, "TorsoArmor"),
                    Rule(head, "HeadBlocked", "HeadOk")
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { set },
                new[] { "TorsoArmor", "HeadBlocked", "HeadOk" },
                Footprints(
                    Footprint("TorsoArmor", torso),
                    Footprint("HeadBlocked", head),
                    Footprint("HeadOk", head)),
                canWearTogether: (left, right) =>
                    (left == "HeadBlocked" && right == "TorsoArmor") ||
                    (left == "TorsoArmor" && right == "HeadBlocked")
                        ? false
                        : true);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[torso].DefName == "TorsoArmor", "torso selected");
            Assert(plan.ByCell.ContainsKey(head), "head cell covered");
            Assert(plan.ByCell[head].DefName == "HeadOk", "incompatible head falls back to the next alternative");
            AssertEqual(1, plan.ByCell[head].Priority);
            Assert(plan.CellStates[head].Kind == EquipmentCellStateKind.Alternative, "fallback head is a valid alternative");
        }

        private static void TestEquipmentResolverYellowReservationOrder()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            ApparelSlotKey neck = new ApparelSlotKey("Human", "Neck", "Shell");
            EquipmentSet bigFirst = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(torso, "Big"),
                    Rule(head, "Small"),
                    Rule(neck, "NeckInvader")
                },
                ExecutionOrder = new List<EquipmentEntry>
                {
                    new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = torso },
                    new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = head },
                    new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = neck }
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { bigFirst },
                new[] { "Big", "Small", "NeckInvader" },
                Footprints(
                    FootprintWithBlocked("Big", new[] { torso }, new[] { head }),
                    Footprint("Small", head),
                    Footprint("NeckInvader", neck, head)),
                canWearTogether: (left, right) => true);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[torso].DefName == "Big", "big piece selected first");
            Assert(!plan.ByCell.ContainsKey(head), "invader cannot take a reserved yellow cell");
            Assert(plan.CellStates[head].Kind == EquipmentCellStateKind.Interference,
                "a failed invasion keeps the yellow reservation");
            Assert(plan.CellStates[head].DefName == "Big", "yellow cell keeps its reserving piece");
            Assert(plan.CellStates[neck].Kind == EquipmentCellStateKind.Hole,
                "the invader's other cells become holes");
            Assert(plan.CellStates[neck].Blocker == "Big", "hole cell names the reserving piece");

            EquipmentSet smallFirst = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule> { Rule(torso, "Big"), Rule(head, "Small") },
                ExecutionOrder = new List<EquipmentEntry>
                {
                    new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = head },
                    new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = torso }
                }
            };
            EquipmentPlan reversed = EquipmentResolver.Resolve(Context(
                new[] { smallFirst },
                new[] { "Big", "Small" },
                Footprints(
                    FootprintWithBlocked("Big", new[] { torso }, new[] { head }),
                    Footprint("Small", head)),
                canWearTogether: (left, right) => true));

            Assert(reversed.ByCell[head].DefName == "Small", "small piece keeps the cell");
            Assert(!reversed.ByCell.ContainsKey(torso), "big piece loses its own free cell");
            Assert(reversed.CellStates[torso].Kind == EquipmentCellStateKind.Hole, "big piece becomes a hole");
            Assert(reversed.CellStates[torso].Blocker == "Small", "hole cell names the occupant");
        }

        private static void TestEquipmentResolverKeepsBlueUnderLaterConflict()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(torso, "TorsoArmor"),
                    Rule(head, "HeadBlocked", "HeadOk"),
                    Rule(legs, "LegsBlocked")
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { set },
                new[] { "TorsoArmor", "HeadBlocked", "HeadOk", "LegsBlocked" },
                Footprints(
                    Footprint("TorsoArmor", torso),
                    Footprint("HeadBlocked", head),
                    Footprint("HeadOk", head),
                    Footprint("LegsBlocked", legs, head)),
                canWearTogether: (left, right) =>
                    (left == "TorsoArmor" && (right == "HeadBlocked" || right == "LegsBlocked")) ||
                    (right == "TorsoArmor" && (left == "HeadBlocked" || left == "LegsBlocked"))
                        ? false
                        : true);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[head].DefName == "HeadOk", "head falls back to the compatible alternative");
            Assert(plan.CellStates[head].Kind == EquipmentCellStateKind.Alternative, "fallback head is blue");
            Assert(plan.CellStates[legs].Kind == EquipmentCellStateKind.Hole, "blocked legs are a hole");
            Assert(plan.CellStates[head].Kind == EquipmentCellStateKind.Alternative,
                "a later conflict does not overwrite blue");
        }

        private static void TestEquipmentResolverHoleCellCanBeOccupiedLater()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            ApparelSlotKey neck = new ApparelSlotKey("Human", "Neck", "Shell");
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(torso, "TorsoArmor"),
                    Rule(head, "HeadBlocked"),
                    Rule(neck, "NeckPiece")
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { set },
                new[] { "TorsoArmor", "HeadBlocked", "NeckPiece" },
                Footprints(
                    Footprint("TorsoArmor", torso),
                    Footprint("HeadBlocked", head),
                    Footprint("NeckPiece", neck, head)),
                canWearTogether: (left, right) =>
                    (left == "TorsoArmor" && right == "HeadBlocked") ||
                    (right == "TorsoArmor" && left == "HeadBlocked")
                        ? false
                        : true);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[torso].DefName == "TorsoArmor", "torso selected");
            Assert(plan.ByCell.ContainsKey(head), "a later piece may occupy a hole cell");
            Assert(plan.ByCell[head].DefName == "NeckPiece", "later piece takes the hole cell");
            Assert(plan.CellStates[head].Kind == EquipmentCellStateKind.Direct, "hole cell becomes green");
            Assert(plan.CellStates[neck].Kind == EquipmentCellStateKind.Direct, "later piece is placed");
        }

        private static void TestEquipmentResolverHoleCellCanBeReservedLater()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(torso, "TorsoArmor"),
                    Rule(head, "HeadBlocked"),
                    Rule(legs, "LegsGuard")
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { set },
                new[] { "TorsoArmor", "HeadBlocked", "LegsGuard" },
                Footprints(
                    Footprint("TorsoArmor", torso),
                    Footprint("HeadBlocked", head),
                    FootprintWithBlocked("LegsGuard", new[] { legs }, new[] { head })),
                canWearTogether: (left, right) =>
                    (left == "TorsoArmor" && right == "HeadBlocked") ||
                    (right == "TorsoArmor" && left == "HeadBlocked")
                        ? false
                        : true);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[legs].DefName == "LegsGuard", "legs guard selected");
            Assert(plan.CellStates[head].Kind == EquipmentCellStateKind.Interference, "hole cell becomes yellow");
        }

        private static void TestEquipmentResolverFallbackDoesNotPaintYellow()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            ApparelSlotKey neck = new ApparelSlotKey("Human", "Neck", "Shell");
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(torso, "TorsoArmor"),
                    Rule(head, "HeadBlocked", "HeadFallback"),
                    Rule(legs, "LegsPiece")
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { set },
                new[] { "TorsoArmor", "HeadBlocked", "HeadFallback", "LegsPiece" },
                Footprints(
                    Footprint("TorsoArmor", torso),
                    Footprint("HeadBlocked", head),
                    FootprintWithBlocked("HeadFallback", new[] { head }, new[] { neck }),
                    Footprint("LegsPiece", legs, neck)),
                canWearTogether: (left, right) =>
                    (left == "TorsoArmor" && right == "HeadBlocked") ||
                    (right == "TorsoArmor" && left == "HeadBlocked")
                        ? false
                        : true);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[head].DefName == "HeadFallback", "fallback selected");
            Assert(plan.CellStates[head].Kind == EquipmentCellStateKind.Alternative, "fallback is blue");
            Assert(!plan.CellStates.ContainsKey(neck), "a blue fallback does not paint yellow");
            Assert(plan.HiddenReservations[neck] == "HeadFallback", "the blue fallback still holds the reservation");
            Assert(!plan.ByCell.ContainsKey(legs), "the hidden reservation still blocks a later piece");
            Assert(plan.CellStates[legs].Kind == EquipmentCellStateKind.Hole, "blocked later piece is a hole");
            Assert(plan.CellStates[legs].Blocker == "HeadFallback", "hole names the fallback");
        }

        private static void TestEquipmentPlanAnalysisHolesAndPieces()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();

            EquipmentSet missing = new EquipmentSet
            {
                Id = "missing",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule> { Rule(torso, "Armor"), Rule(legs, "Pants") }
            };
            EquipmentPlan unfilled = new EquipmentPlan();
            unfilled.CellStates[torso] = new EquipmentCellState
            {
                Kind = EquipmentCellStateKind.Direct,
                DefName = "Armor"
            };
            unfilled.Selections.Add(new EquipmentSelection
            {
                DefName = "Armor",
                Priority = 0,
                Cells = new List<ApparelSlotKey> { torso }
            });
            EquipmentPlanAnalysisResult missingResult = EquipmentPlanAnalysis.Analyze(
                missing,
                unfilled,
                Footprints(Footprint("Armor", torso), Footprint("Pants", legs)));

            AssertEqual(1, missingResult.Holes.Count);
            Assert(missingResult.Holes[0].Cell == legs, "missing hole is the legs cell");
            Assert(!missingResult.CanAssemble, "an unfilled rule means the set cannot be assembled");
            Assert(missingResult.PieceStates["Armor"].Color == EquipmentPieceColor.Green, "armor is green");
            Assert(missingResult.PieceStates["Pants"].Color == EquipmentPieceColor.Blue, "unfilled pants are a valid alternative");

            EquipmentSet covered = new EquipmentSet
            {
                Id = "covered",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule> { Rule(torso, "Armor"), Rule(legs, "Pants", "Alt") }
            };
            EquipmentPlan filled = new EquipmentPlan();
            filled.CellStates[torso] = new EquipmentCellState
            {
                Kind = EquipmentCellStateKind.Direct,
                DefName = "Armor"
            };
            filled.CellStates[legs] = new EquipmentCellState
            {
                Kind = EquipmentCellStateKind.Alternative,
                DefName = "Alt"
            };
            filled.Selections.Add(new EquipmentSelection
            {
                DefName = "Armor",
                Priority = 0,
                Cells = new List<ApparelSlotKey> { torso }
            });
            filled.Selections.Add(new EquipmentSelection
            {
                DefName = "Alt",
                Priority = 1,
                Cells = new List<ApparelSlotKey> { legs }
            });
            EquipmentPlanAnalysisResult coveredResult = EquipmentPlanAnalysis.Analyze(
                covered,
                filled,
                Footprints(
                    Footprint("Armor", torso),
                    Footprint("Pants", legs),
                    Footprint("Alt", legs)));

            AssertEqual(0, coveredResult.Holes.Count);
            Assert(coveredResult.CanAssemble, "a blue fallback fills the set");
            Assert(coveredResult.PieceStates["Armor"].Color == EquipmentPieceColor.Green, "armor stays green");
            Assert(coveredResult.PieceStates["Alt"].Color == EquipmentPieceColor.Blue, "fallback is blue");
            Assert(coveredResult.PieceStates["Pants"].Color == EquipmentPieceColor.Blue,
                "a fully covered piece is blue");
        }

        private static void TestEquipmentPlanAnalysisMultipleSets()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            EquipmentSet first = new EquipmentSet
            {
                Id = "first",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule> { Rule(torso, "Armor") }
            };
            EquipmentSet second = new EquipmentSet
            {
                Id = "second",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule> { Rule(legs, "Pants") }
            };
            EquipmentPlan plan = new EquipmentPlan();
            plan.CellStates[torso] = new EquipmentCellState
            {
                Kind = EquipmentCellStateKind.Direct,
                DefName = "Armor"
            };
            plan.Selections.Add(new EquipmentSelection
            {
                DefName = "Armor",
                Priority = 0,
                Cells = new List<ApparelSlotKey> { torso }
            });

            EquipmentPlanAnalysisResult result = EquipmentPlanAnalysis.Analyze(
                new[] { first, second },
                plan,
                Footprints(Footprint("Armor", torso), Footprint("Pants", legs)));

            AssertEqual(1, result.Holes.Count);
            Assert(result.Holes[0].Cell == legs, "union analysis keeps the second set hole");
            Assert(!result.CanAssemble, "union with a hole is incomplete");
            Assert(result.PieceStates["Armor"].Color == EquipmentPieceColor.Green, "first set piece is green");
            Assert(result.PieceStates["Pants"].Color == EquipmentPieceColor.Blue,
                "unselected set piece is a valid alternative");
        }

        private static void TestEquipmentCandidateEvaluation()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            ApparelSlotKey neck = new ApparelSlotKey("Human", "Neck", "Shell");
            ApparelSlotKey shoulders = new ApparelSlotKey("Human", "Shoulders", "Shell");
            ApparelSlotKey feet = new ApparelSlotKey("Human", "Feet", "Shell");
            ApparelSlotKey arms = new ApparelSlotKey("Human", "Arms", "Shell");

            EquipmentSet set = new EquipmentSet
            {
                Cells = new List<CellRule>
                {
                    Rule(torso, "Armor"),
                    Rule(neck, "Scarf"),
                    Rule(legs, "Pants")
                }
            };
            EquipmentPlan plan = new EquipmentPlan();
            plan.CellStates[torso] = new EquipmentCellState
            {
                Kind = EquipmentCellStateKind.Direct,
                DefName = "Armor"
            };
            plan.CellStates[neck] = new EquipmentCellState
            {
                Kind = EquipmentCellStateKind.Direct,
                DefName = "Scarf"
            };
            EquipmentSelection armorSelection = new EquipmentSelection
            {
                DefName = "Armor",
                Priority = 0,
                Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentSelection scarfSelection = new EquipmentSelection
            {
                DefName = "Scarf",
                Priority = 0,
                Cells = new List<ApparelSlotKey> { neck }
            };
            plan.Selections.Add(armorSelection);
            plan.Selections.Add(scarfSelection);
            plan.ByCell[torso] = armorSelection;
            plan.ByCell[neck] = scarfSelection;
            plan.HiddenReservations[shoulders] = "BluePiece";
            plan.CellStates[arms] = new EquipmentCellState
            {
                Kind = EquipmentCellStateKind.Interference,
                DefName = "Robe"
            };
            Func<string, string, bool> canWearTogether = (left, right) =>
                (left == "Coat" && right == "Armor") || (right == "Coat" && left == "Armor")
                    ? false
                    : true;

            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Helmet", head), canWearTogether).Color
                == EquipmentCandidateColor.Green, "free cell without rule is primary");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Pants", legs), canWearTogether).Color
                == EquipmentCandidateColor.Blue, "free cell with a rule is a fallback");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Cape", torso), canWearTogether).Color
                == EquipmentCandidateColor.Blue, "covered cell is blue");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Robe", torso, legs), canWearTogether).Color
                == EquipmentCandidateColor.Yellow, "mixed covered/free is blocked");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan,
                FootprintWithBlocked("Collar", new[] { torso }, new[] { neck }), canWearTogether).Color
                == EquipmentCandidateColor.Yellow, "occupied blocked cell is blocked");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan,
                FootprintWithBlocked("Collar", new[] { torso }, new[] { neck }), canWearTogether).Blocker
                == "Scarf", "blocked cell names the occupant");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Coat", torso), canWearTogether).Color
                == EquipmentCandidateColor.Yellow, "incompatible selected piece is blocked");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Coat", torso), canWearTogether).Blocker
                == "Armor", "incompatibility names the piece");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Pauldron", shoulders), canWearTogether).Color
                == EquipmentCandidateColor.Yellow, "hidden fallback reservation is blocked");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Pauldron", shoulders), canWearTogether).Blocker
                == "BluePiece", "hidden reservation names the fallback");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, Footprint("Boots", feet), canWearTogether).Color
                == EquipmentCandidateColor.Green, "free cell without rule is green");
            Assert(EquipmentPlanAnalysis.EvaluateCandidate(set, plan, null, canWearTogether).Color
                == EquipmentCandidateColor.Gray, "missing footprint is gray");
        }

        private static void TestEquipmentResolverMandatoryWins()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet mandatory = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule> { Rule(torso, "MandatoryArmor") }
            };
            EquipmentSet principal = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule> { Rule(torso, "CasualCoat") }
            };
            EquipmentResolutionContext context = Context(
                new[] { mandatory, principal },
                new[] { "MandatoryArmor", "CasualCoat" },
                Footprints(Footprint("MandatoryArmor", torso), Footprint("CasualCoat", torso)));

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell.ContainsKey(torso), "mandatory cell selected");
            Assert(plan.ByCell[torso].DefName == "MandatoryArmor", "mandatory wins");
            AssertEqual(0, plan.MandatoryUncovered.Count);
        }

        private static void TestEquipmentResolverDuplicateAcrossSets()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet mandatory = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule> { Rule(torso, "SharedArmor") }
            };
            EquipmentSet principal = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule> { Rule(torso, "SharedArmor") }
            };
            EquipmentResolutionContext context = Context(
                new[] { mandatory, principal },
                new[] { "SharedArmor" },
                Footprints(Footprint("SharedArmor", torso)));

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            AssertEqual(1, plan.Selections.Count);
            Assert(plan.ByCell[torso].DefName == "SharedArmor", "shared apparel selected once");
            AssertEqual(0, plan.Conflicts.Count);
        }

        private static void TestEquipmentResolverWorkTypeWins()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet work = new EquipmentSet
            {
                Id = "work",
                Role = EquipmentSetRole.WorkType,
                WorkTypeDefName = "Cook",
                Cells = new List<CellRule> { Rule(torso, "CookApron") }
            };
            EquipmentSet principal = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule> { Rule(torso, "CasualCoat") }
            };
            EquipmentResolutionContext context = Context(
                new[] { principal, work },
                new[] { "CookApron", "CasualCoat" },
                Footprints(Footprint("CookApron", torso), Footprint("CasualCoat", torso)),
                activeWorkType: "Cook");

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[torso].DefName == "CookApron", "work type replaces principal");
            Assert(plan.ByCell[torso].Source == EquipmentSelectionSource.WorkType, "work source");
        }

        private static void TestEquipmentResolverMultiCell()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            EquipmentSet principal = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(torso, "Robe"),
                    Rule(legs, "Pants")
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { principal },
                new[] { "Robe", "Pants" },
                Footprints(Footprint("Robe", torso, legs), Footprint("Pants", legs)));

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            AssertEqual(1, plan.Selections.Count);
            Assert(plan.ByCell[torso].DefName == "Robe", "robe claims torso");
            Assert(plan.ByCell[legs].DefName == "Robe", "robe claims legs");
        }

        private static void TestEquipmentResolverPrimaryAlternatives()
        {
            EquipmentSet set = new EquipmentSet
            {
                Id = "primary",
                Role = EquipmentSetRole.Principal,
                Inventory = new List<InventoryGroup>
                {
                    Group("hand", 1, true, "Rifle", "Knife")
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { set },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>());

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.PrimaryEquipmentDefName == "Rifle", "first alternative is primary");
            AssertEqual(2, plan.PrimaryEquipmentAlternatives.Count);
            Assert(plan.PrimaryEquipmentAlternatives[1] == "Knife", "second alternative is retained");
            AssertEqual(1, plan.InventoryEntries.Count);
            Assert(plan.InventoryEntries[0].EquipInHand, "hand group entry is marked");
            AssertEqual(1, plan.InventoryEntries[0].Target);
        }

        private static void TestEquipmentForcedPrimaryKeepsTagInventory()
        {
            EquipmentSet dominant = new EquipmentSet
            {
                Id = "dominant",
                Role = EquipmentSetRole.Mandatory,
                Inventory = new List<InventoryGroup> { Group("bow", 1, true, "Bow") }
            };
            EquipmentSet forcedOwner = new EquipmentSet
            {
                Id = "forced",
                Role = EquipmentSetRole.Principal,
                Inventory = new List<InventoryGroup> { Group("rk", 1, true, "Rifle", "Knife") }
            };
            EquipmentOverrides overrides = new EquipmentOverrides
            {
                PrimaryEquipmentDefName = "Rifle"
            };
            EquipmentResolutionContext context = Context(
                new[] { dominant, forcedOwner },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.PrimaryEquipmentDefName == "Rifle", "forced primary wins");
            AssertEqual(2, plan.InventoryEntries.Count);
            AssertEqual(1, plan.InventoryEntries[0].Target);
            AssertEqual(1, plan.InventoryEntries[1].Target);
            Assert(plan.InventoryEntries.Any(entry => entry.DefName == "Bow" && entry.Target == 1),
                "dominant hand group keeps its demand");
            Assert(plan.InventoryEntries.Any(entry => entry.DefName == "Rifle" && entry.Target == 1),
                "forced owner hand group keeps its demand");
        }

        private static void TestEquipmentUntaggedForcedPrimary()
        {
            EquipmentSet dominant = new EquipmentSet
            {
                Id = "dominant",
                Role = EquipmentSetRole.Principal,
                Inventory = new List<InventoryGroup> { Group("bow", 1, true, "Bow") }
            };
            EquipmentOverrides overrides = new EquipmentOverrides
            {
                PrimaryEquipmentDefName = "Rifle"
            };
            EquipmentPlan plan = EquipmentResolver.Resolve(Context(
                new[] { dominant }, Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides));

            Assert(plan.PrimaryEquipmentDefName == "Rifle", "forced untagged primary wins");
            AssertEqual(1, plan.InventoryEntries.Count);
            Assert(plan.InventoryEntries[0].DefName == "Bow", "bow demand remains");
            AssertEqual(1, plan.InventoryEntries[0].Target);
            Assert(!plan.InventoryEntries.Any(entry => entry.DefName == "Rifle"),
                "untagged forced primary has no natural inventory demand");
        }

        private static void TestEquipmentDuplicatePrimaryTags()
        {
            EquipmentSet first = new EquipmentSet
            {
                Id = "first",
                Role = EquipmentSetRole.Mandatory,
                Inventory = new List<InventoryGroup> { Group("g1", 1, true, "Bow") }
            };
            EquipmentSet second = new EquipmentSet
            {
                Id = "second",
                Role = EquipmentSetRole.Principal,
                Inventory = new List<InventoryGroup> { Group("g2", 1, true, "Bow") }
            };
            EquipmentPlan plan = EquipmentResolver.Resolve(Context(
                new[] { first, second }, Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal)));

            Assert(!plan.InventoryEntries[0].Deactivated, "first group claims Bow");
            Assert(plan.InventoryEntries[1].Deactivated, "duplicate hand group is deactivated");
            Assert(!plan.InventoryEntries[1].Alternatives[0].Active,
                "duplicate alternative is kept disabled");
            AssertEqual(1, plan.PrimaryEquipmentAlternatives.Count);
        }

        private static void TestEquipmentResolverInventory()
        {
            EquipmentSet mandatory = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("handA", 1, true, "Rifle"),
                    Group("foodA", 2, false, "Food")
                }
            };
            EquipmentSet principal = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Order = 2,
                Inventory = new List<InventoryGroup>
                {
                    Group("handB", 1, true, "Pistol"),
                    Group("foodB", 3, false, "Food")
                }
            };
            EquipmentResolutionContext context = Context(
                new[] { principal, mandatory },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal));

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.PrimaryEquipmentDefName == "Rifle", "first primary wins");
            AssertEqual(4, plan.InventoryEntries.Count);
            InventoryPlanEntry foodFirst = plan.InventoryEntries.First(entry => entry.GroupId == "foodA");
            InventoryPlanEntry foodSecond = plan.InventoryEntries.First(entry => entry.GroupId == "foodB");
            AssertEqual(2, foodFirst.Target);
            Assert(!foodFirst.Deactivated, "first Food group claims the def");
            Assert(foodSecond.Deactivated, "second Food group loses its only alternative");
            Assert(!foodSecond.Alternatives[0].Active, "duplicate def is disabled, not deleted");
            AssertEqual(1, foodSecond.Alternatives.Count);
        }

        private static void TestEquipmentResolverInventoryOverride()
        {
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Inventory = new List<InventoryGroup> { Group("food", 5, false, "Food") }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroups["food"] = 2;
            EquipmentResolutionContext context = Context(
                new[] { set },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            AssertEqual(1, plan.InventoryEntries.Count);
            AssertEqual(5, plan.InventoryEntries[0].FromSets);
            AssertEqual(2, plan.InventoryEntries[0].Delta);
            AssertEqual(7, plan.InventoryEntries[0].Target);

            overrides.InventoryGroups["food"] = -2;
            context = Context(
                new[] { set },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);
            plan = EquipmentResolver.Resolve(context);
            AssertEqual(3, plan.InventoryEntries[0].Target);
            AssertEqual(-2, plan.InventoryEntries[0].Delta);
        }

        private static void TestInventoryGroupListOverrideRules()
        {
            List<InventoryAlternative> effective = InventoryGroupOverrideRules.EffectiveAlternatives(
                new[]
                {
                    new InventoryAlternative { DefName = "A", Priority = 0 },
                    new InventoryAlternative { DefName = "B", Priority = 1 },
                    new InventoryAlternative { DefName = "C", Priority = 2 }
                },
                new[] { "D", "C", "E" },
                new[] { "A", "E" });

            AssertEqual(3, effective.Count);
            Assert(effective[0].DefName == "B", "removed A is excluded");
            Assert(effective[1].DefName == "C", "base order is preserved");
            Assert(effective[2].DefName == "D", "added extras are appended");
            AssertEqual(0, effective[0].Priority);
            AssertEqual(1, effective[1].Priority);
            AssertEqual(2, effective[2].Priority);
            Assert(!effective.Any(value => value.DefName == "E"),
                "a def both added and removed stays removed");
        }

        private static void TestInventoryGroupListOverrideRulesNull()
        {
            AssertEqual(0, InventoryGroupOverrideRules.EffectiveAlternatives(null, null, null).Count);
            AssertEqual(1, InventoryGroupOverrideRules.EffectiveAlternatives(null, new[] { "" , "  ", "X" }, null).Count);
            List<InventoryAlternative> baseOnly = InventoryGroupOverrideRules.EffectiveAlternatives(
                new[] { new InventoryAlternative { DefName = "A", Priority = 0 } },
                null,
                new[] { "" });
            AssertEqual(1, baseOnly.Count);
            Assert(baseOnly[0].DefName == "A", "blank removals are ignored");
        }

        private static void TestEquipmentResolverInventoryListOverrideAdded()
        {
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("food", 2, false, "Food")
                }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupAdded["food"] = new List<string> { "Meal" };
            EquipmentResolutionContext context = Context(
                new[] { set },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            AssertEqual(1, plan.InventoryEntries.Count);
            InventoryPlanEntry entry = plan.InventoryEntries[0];
            AssertEqual(2, entry.FromSets);
            AssertEqual(0, entry.Delta);
            AssertEqual(2, entry.Target);
            AssertEqual(1, entry.SourceSetIds.Count);
            Assert(entry.SourceSetIds[0] == "principal", "set contribution keeps its set id");
            AssertEqual(2, entry.Alternatives.Count);
            Assert(entry.OrderedAlternatives.First().DefName == "Food", "base alternative keeps priority 0");
            Assert(entry.OrderedAlternatives.Last().DefName == "Meal", "added extra is appended");
            Assert(entry.ActiveAlternatives.Any(value => value.DefName == "Meal"),
                "added extra is active for resolution");
            Assert(!entry.Deactivated, "group with an added extra stays active");
        }

        private static void TestEquipmentResolverInventoryListOverrideRemoved()
        {
            EquipmentSet set = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("food", 2, false, "Food", "Meal")
                }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupRemoved["food"] = new List<string> { "Food" };
            EquipmentResolutionContext context = Context(
                new[] { set },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            InventoryPlanEntry entry = plan.InventoryEntries[0];
            AssertEqual(2, entry.FromSets);
            AssertEqual(2, entry.Target);
            Assert(entry.SourceSetIds.Count == 1 && entry.SourceSetIds[0] == "principal",
                "removing a def keeps the set contribution");
            AssertEqual(1, entry.Alternatives.Count);
            Assert(entry.Alternatives[0].DefName == "Meal", "removed def is excluded from resolution");
            Assert(entry.Alternatives[0].Active, "remaining alternative stays active");
            Assert(!entry.Deactivated, "group with a remaining alternative stays active");

            overrides.InventoryGroupRemoved["food"] = new List<string> { "Food", "Meal" };
            context = Context(
                new[] { set },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);
            plan = EquipmentResolver.Resolve(context);
            entry = plan.InventoryEntries.First(value => value.GroupId == "food");
            AssertEqual(0, entry.Alternatives.Count);
            AssertEqual(2, entry.FromSets);
            AssertEqual(2, entry.Target);
            Assert(entry.Deactivated, "a group with every def removed is deactivated");
        }

        private static void TestEquipmentResolverInventoryListOverrideHand()
        {
            EquipmentSet set = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("hand", 1, true, "Rifle", "Pistol")
                }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupRemoved["hand"] = new List<string> { "Rifle" };
            overrides.InventoryGroupAdded["hand"] = new List<string> { "Club" };
            EquipmentResolutionContext context = Context(
                new[] { set },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.PrimaryEquipmentDefName == "Pistol", "removed primary alternative is skipped");
            Assert(plan.PrimaryEquipmentAlternatives.Contains("Pistol"), "remaining primary alternative stays");
            Assert(plan.PrimaryEquipmentAlternatives.Contains("Club"), "added extra joins primary alternatives");
            Assert(!plan.PrimaryEquipmentAlternatives.Contains("Rifle"), "removed def leaves primary alternatives");
            Assert(plan.PrimaryOwnerSetId == "mandatory", "primary ownership keeps the source set");
        }

        private static void TestEquipmentAssignmentRulesGroupListKinds()
        {
            Assert(EquipmentAssignmentRules.IsValidOverride(
                EquipmentAssignmentRules.InventoryGroupAddKind, "Meal", "food"),
                "add kind needs group id and def");
            Assert(!EquipmentAssignmentRules.IsValidOverride(
                EquipmentAssignmentRules.InventoryGroupAddKind, "Meal", ""),
                "add kind without a group id is invalid");
            Assert(!EquipmentAssignmentRules.IsValidOverride(
                EquipmentAssignmentRules.InventoryGroupRemoveKind, "", "food"),
                "remove kind without a def is invalid");
            Assert(EquipmentAssignmentRules.IsInventoryGroupListKind(EquipmentAssignmentRules.InventoryGroupAddKind),
                "add kind is a list kind");
            Assert(EquipmentAssignmentRules.IsInventoryGroupListKind(EquipmentAssignmentRules.InventoryGroupRemoveKind),
                "remove kind is a list kind");
            Assert(!EquipmentAssignmentRules.IsInventoryGroupListKind(EquipmentAssignmentRules.InventoryGroupKind),
                "the count kind is not a list kind");
            Assert(EquipmentAssignmentRules.GroupAlternativeKey("k", "g", "d")
                == EquipmentAssignmentRules.GroupAlternativeKey(" k ", " g ", " d "),
                "group alternative key trims its parts");
        }

        private static void TestInventoryGroupRemovedOnlyFreesLaterClaim()
        {
            EquipmentSet first = new EquipmentSet
            {
                Id = "first",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("firstGroup", 1, false, "Food")
                }
            };
            EquipmentSet second = new EquipmentSet
            {
                Id = "second",
                Role = EquipmentSetRole.Principal,
                Order = 2,
                Inventory = new List<InventoryGroup>
                {
                    Group("secondGroup", 1, false, "Food")
                }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupRemoved["firstGroup"] = new List<string> { "Food" };
            EquipmentResolutionContext context = Context(
                new[] { first, second },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            InventoryPlanEntry firstEntry = plan.InventoryEntries.First(value => value.GroupId == "firstGroup");
            InventoryPlanEntry secondEntry = plan.InventoryEntries.First(value => value.GroupId == "secondGroup");
            AssertEqual(0, firstEntry.Alternatives.Count);
            Assert(firstEntry.Deactivated, "a group whose only def is removed is deactivated");
            Assert(!secondEntry.Deactivated, "later group is not deactivated by an emptied earlier group");
            AssertEqual(1, secondEntry.Alternatives.Count);
            Assert(secondEntry.Alternatives[0].DefName == "Food", "later group keeps the freed def");
            Assert(secondEntry.Alternatives[0].Active, "the freed def is claimed active by the later group");
        }

        private static void TestInventoryGroupAddedExtraClaimedElsewhereInactive()
        {
            EquipmentSet first = new EquipmentSet
            {
                Id = "first",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("firstGroup", 1, false, "Food")
                }
            };
            EquipmentSet second = new EquipmentSet
            {
                Id = "second",
                Role = EquipmentSetRole.Principal,
                Order = 2,
                Inventory = new List<InventoryGroup>
                {
                    Group("secondGroup", 1, false, "Meal")
                }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupAdded["secondGroup"] = new List<string> { "Food" };
            EquipmentResolutionContext context = Context(
                new[] { first, second },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            InventoryPlanEntry secondEntry = plan.InventoryEntries.First(value => value.GroupId == "secondGroup");
            AssertEqual(2, secondEntry.Alternatives.Count);
            Assert(!secondEntry.Deactivated, "group keeps its own base alternative active");
            InventoryAlternativeState baseAlternative = secondEntry.Alternatives
                .First(value => value.DefName == "Meal");
            InventoryAlternativeState addedExtra = secondEntry.Alternatives
                .First(value => value.DefName == "Food");
            Assert(baseAlternative.Active, "base alternative stays active");
            Assert(!addedExtra.Active, "added extra claimed by an earlier group is inactive");
        }

        private static void TestEquipmentOverridesListAccessorsNullMaps()
        {
            EquipmentOverrides overrides = new EquipmentOverrides
            {
                InventoryGroupAdded = null,
                InventoryGroupRemoved = null
            };

            AssertEqual(0, overrides.AddedFor("food").Count);
            AssertEqual(0, overrides.RemovedFor("food").Count);
            Assert(!overrides.HasGroupListOverride("food"),
                "null list maps mean no list override");
        }

        private static void TestInventoryGroupOrderOverrideRules()
        {
            List<InventoryAlternative> effective = InventoryGroupOverrideRules.EffectiveAlternatives(
                new[]
                {
                    new InventoryAlternative { DefName = "A", Priority = 0 },
                    new InventoryAlternative { DefName = "B", Priority = 1 },
                    new InventoryAlternative { DefName = "C", Priority = 2 }
                },
                new[] { "D", "C" },
                new[] { "B" },
                new[] { "C", "A", "C", "" });

            AssertEqual(3, effective.Count);
            Assert(effective[0].DefName == "C", "order override moves C first");
            Assert(effective[1].DefName == "A", "order override keeps A next");
            Assert(effective[2].DefName == "D", "unlisted additions follow in natural order");
            AssertEqual(0, effective[0].Priority);
            AssertEqual(1, effective[1].Priority);
            AssertEqual(2, effective[2].Priority);

            List<InventoryAlternative> single = InventoryGroupOverrideRules.EffectiveAlternatives(
                new[] { new InventoryAlternative { DefName = "A", Priority = 0 } },
                null,
                null,
                new[] { "A" });
            AssertEqual(1, single.Count);
            Assert(single[0].DefName == "A", "single-row order stays a no-op");

            List<InventoryAlternative> baseList = new List<InventoryAlternative>
            {
                new InventoryAlternative { DefName = "A", Priority = 0 },
                new InventoryAlternative { DefName = "B", Priority = 1 }
            };
            Assert(InventoryGroupOverrideRules.ListDiffers(baseList, null, null,
                new[] { "B", "A" }), "reordering counts as a list override");
            Assert(!InventoryGroupOverrideRules.ListDiffers(baseList, null, null,
                new[] { "A", "B" }), "same order is not an override");
        }

        private static void TestEquipmentResolverInventoryOrderOverride()
        {
            EquipmentSet set = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("hand", 1, true, "Rifle", "Bow", "Club")
                }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupOrder["hand"] = new List<string> { "Club", "Rifle", "Bow" };
            EquipmentResolutionContext context = Context(
                new[] { set },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            AssertEqual(1, plan.InventoryEntries.Count);
            InventoryPlanEntry entry = plan.InventoryEntries[0];
            AssertEqual(3, entry.Alternatives.Count);
            Assert(entry.OrderedAlternatives.First().DefName == "Club", "order override sets the first alternative");
            Assert(entry.OrderedAlternatives.Select(value => value.DefName)
                .SequenceEqual(new[] { "Club", "Rifle", "Bow" }), "order override keeps the full order");
            AssertEqual(0, entry.OrderedAlternatives.First().Priority);
            AssertEqual(1, entry.FromSets);
            AssertEqual(1, entry.Target);
            Assert(plan.PrimaryEquipmentDefName == "Club", "reordered hand alternative becomes primary");
        }

        private static void TestEquipmentOverridesOrderAccessorsNullMaps()
        {
            EquipmentOverrides overrides = new EquipmentOverrides
            {
                InventoryGroupAdded = null,
                InventoryGroupRemoved = null,
                InventoryGroupOrder = null
            };

            AssertEqual(0, overrides.OrderFor("food").Count);
            Assert(!overrides.HasGroupListOverride("food"),
                "null order map means no list override");
            Assert(overrides.IsEmpty, "null order map keeps the overrides empty");
        }

        private static void TestEquipmentAssignmentRulesOrderKind()
        {
            Assert(EquipmentAssignmentRules.IsValidOverride(
                EquipmentAssignmentRules.InventoryGroupOrderKind, "Club", "hand"),
                "order kind needs a group id and def");
            Assert(!EquipmentAssignmentRules.IsValidOverride(
                EquipmentAssignmentRules.InventoryGroupOrderKind, "", "hand"),
                "order kind without a def is invalid");
            Assert(EquipmentAssignmentRules.IsInventoryGroupListKind(
                EquipmentAssignmentRules.InventoryGroupOrderKind),
                "order kind is a list kind");
            Assert(EquipmentAssignmentRules.GroupAlternativeKey(
                EquipmentAssignmentRules.InventoryGroupOrderKind, "hand", "Club")
                == EquipmentAssignmentRules.GroupAlternativeKey(
                    EquipmentAssignmentRules.InventoryGroupOrderKind, " hand ", " Club "),
                "order kind uses the group alternative key");
        }

        private static void TestInventoryGroupOrderOverrideInteractions()
        {
            InventoryAlternative[] baseAlternatives =
            {
                new InventoryAlternative { DefName = "A", Priority = 0 },
                new InventoryAlternative { DefName = "B", Priority = 1 },
                new InventoryAlternative { DefName = "C", Priority = 2 }
            };

            // N25: order, additions and removals combine into one effective list.
            List<InventoryAlternative> combined = InventoryGroupOverrideRules.EffectiveAlternatives(
                baseAlternatives,
                new[] { "D" },
                new[] { "B" },
                new[] { "C", "D" });
            AssertSequence(new[] { "C", "D", "A" }, combined.Select(value => value.DefName));
            AssertEqual(0, combined[0].Priority);
            AssertEqual(1, combined[1].Priority);
            AssertEqual(2, combined[2].Priority);

            // N25: an order entry for a removed def must not resurrect it.
            List<InventoryAlternative> notResurrected = InventoryGroupOverrideRules.EffectiveAlternatives(
                new[]
                {
                    new InventoryAlternative { DefName = "A", Priority = 0 },
                    new InventoryAlternative { DefName = "B", Priority = 1 }
                },
                null,
                new[] { "A" },
                new[] { "A", "B" });
            AssertSequence(new[] { "B" }, notResurrected.Select(value => value.DefName));

            // N25: a def both added and removed stays removed and duplicates are no-ops.
            List<InventoryAlternative> duplicateGuards = InventoryGroupOverrideRules.EffectiveAlternatives(
                new[]
                {
                    new InventoryAlternative { DefName = "A", Priority = 0 },
                    new InventoryAlternative { DefName = "B", Priority = 1 }
                },
                new[] { "C", "C", "A" },
                new[] { "A" },
                new[] { "B", "B", "A" });
            AssertSequence(new[] { "B", "C" }, duplicateGuards.Select(value => value.DefName));

            // N25: an added def named by the order jumps ahead of the base list.
            List<InventoryAlternative> addedFirst = InventoryGroupOverrideRules.EffectiveAlternatives(
                baseAlternatives,
                new[] { "D" },
                null,
                new[] { "D", "A" });
            AssertSequence(new[] { "D", "A", "B", "C" }, addedFirst.Select(value => value.DefName));

            // N25: reorder with one row is a no-op; real changes count as overrides.
            Assert(!InventoryGroupOverrideRules.ListDiffers(
                new[] { new InventoryAlternative { DefName = "A", Priority = 0 } },
                null, null, new[] { "A" }), "single-row order stays a no-op");
            Assert(InventoryGroupOverrideRules.ListDiffers(
                baseAlternatives, null, null, new[] { "C", "A", "B" }),
                "reordering base alternatives counts as an override");
            Assert(InventoryGroupOverrideRules.ListDiffers(
                baseAlternatives, new[] { "D" }, null, null),
                "added extras count as an override");
            Assert(InventoryGroupOverrideRules.ListDiffers(
                baseAlternatives, null, new[] { "A" }, null),
                "removed defs count as an override");
            Assert(!InventoryGroupOverrideRules.ListDiffers(
                baseAlternatives, null, null, new[] { "A", "B", "C" }),
                "the identity order is not an override");

            // N25/N29: an order-only override is a real group override.
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupOrder["hand"] = new List<string> { "Club", "Rifle" };
            Assert(overrides.HasGroupListOverride("hand"),
                "order-only override marks the group as overridden");
            AssertSequence(new[] { "Club", "Rifle" }, overrides.OrderFor("hand"));
            AssertEqual(0, overrides.OrderFor(" ").Count);
            Assert(!overrides.HasGroupListOverride("miss"),
                "unknown group id has no override");
        }

        private static void TestInventoryGroupOrderOverrideResolution()
        {
            // N25/N28: an order override moves the group top def while the claim order
            // still deactivates duplicate defs claimed by an earlier group.
            EquipmentSet first = new EquipmentSet
            {
                Id = "first",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("firstGroup", 1, false, "Food", "Meal")
                }
            };
            EquipmentSet second = new EquipmentSet
            {
                Id = "second",
                Role = EquipmentSetRole.Principal,
                Order = 2,
                Inventory = new List<InventoryGroup>
                {
                    Group("secondGroup", 2, false, "Meal", "Pemmican")
                }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupOrder["firstGroup"] = new List<string> { "Meal", "Food" };
            EquipmentResolutionContext context = Context(
                new[] { first, second },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            InventoryPlanEntry firstEntry = plan.InventoryEntries
                .First(value => value.GroupId == "firstGroup");
            InventoryPlanEntry secondEntry = plan.InventoryEntries
                .First(value => value.GroupId == "secondGroup");
            AssertSequence(new[] { "Meal", "Food" },
                firstEntry.OrderedAlternatives.Select(value => value.DefName));
            Assert(firstEntry.DefName == "Meal", "order override sets the group top def");
            AssertEqual(1, firstEntry.FromSets);
            AssertEqual(1, firstEntry.Target);
            AssertEqual(2, secondEntry.Alternatives.Count);
            Assert(secondEntry.DefName == "Pemmican",
                "top def skips the duplicate claimed by the earlier group");
            InventoryAlternativeState duplicate = secondEntry.Alternatives
                .First(value => value.DefName == "Meal");
            InventoryAlternativeState own = secondEntry.Alternatives
                .First(value => value.DefName == "Pemmican");
            Assert(!duplicate.Active, "duplicate claimed by the earlier group stays inactive");
            Assert(own.Active, "later group keeps its own alternative active");
            AssertEqual(2, secondEntry.FromSets);
            AssertEqual(2, secondEntry.Target);

            // N25: an order override naming a removed def does not resurrect it; the
            // hand primary falls through to the next ordered active alternative.
            EquipmentSet hand = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("hand", 1, true, "Rifle", "Pistol")
                }
            };
            EquipmentOverrides handOverrides = new EquipmentOverrides();
            handOverrides.InventoryGroupRemoved["hand"] = new List<string> { "Rifle" };
            handOverrides.InventoryGroupAdded["hand"] = new List<string> { "Club" };
            handOverrides.InventoryGroupOrder["hand"] = new List<string> { "Rifle", "Pistol", "Club" };
            EquipmentResolutionContext handContext = Context(
                new[] { hand },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: handOverrides);

            EquipmentPlan handPlan = EquipmentResolver.Resolve(handContext);

            InventoryPlanEntry handEntry = handPlan.InventoryEntries
                .First(value => value.GroupId == "hand");
            AssertSequence(new[] { "Pistol", "Club" },
                handEntry.OrderedAlternatives.Select(value => value.DefName));
            Assert(handPlan.PrimaryEquipmentDefName == "Pistol",
                "removed primary def stays excluded after the order override");
            AssertSequence(new[] { "Pistol", "Club" }, handPlan.PrimaryEquipmentAlternatives);
            Assert(!handPlan.PrimaryEquipmentAlternatives.Contains("Rifle"),
                "removed def never re-enters primary alternatives");
            AssertEqual(1, handEntry.FromSets);
            AssertEqual(1, handEntry.Target);

            // N25: removing the last def keeps the group deactivated even when the
            // order override still names it, freeing the def for a later group.
            EquipmentSet emptied = new EquipmentSet
            {
                Id = "emptiedFirst",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("emptyGroup", 1, false, "Food")
                }
            };
            EquipmentSet later = new EquipmentSet
            {
                Id = "laterSecond",
                Role = EquipmentSetRole.Principal,
                Order = 2,
                Inventory = new List<InventoryGroup>
                {
                    Group("laterGroup", 1, false, "Food")
                }
            };
            EquipmentOverrides emptiedOverrides = new EquipmentOverrides();
            emptiedOverrides.InventoryGroupRemoved["emptyGroup"] = new List<string> { "Food" };
            emptiedOverrides.InventoryGroupOrder["emptyGroup"] = new List<string> { "Food" };
            emptiedOverrides.InventoryGroupOrder["laterGroup"] = new List<string> { "Food" };
            EquipmentResolutionContext emptiedContext = Context(
                new[] { emptied, later },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: emptiedOverrides);

            EquipmentPlan emptiedPlan = EquipmentResolver.Resolve(emptiedContext);

            InventoryPlanEntry emptyEntry = emptiedPlan.InventoryEntries
                .First(value => value.GroupId == "emptyGroup");
            InventoryPlanEntry laterEntry = emptiedPlan.InventoryEntries
                .First(value => value.GroupId == "laterGroup");
            AssertEqual(0, emptyEntry.Alternatives.Count);
            Assert(emptyEntry.Deactivated, "order override does not resurrect a removed def");
            Assert(!laterEntry.Deactivated, "later group keeps the freed def");
            Assert(laterEntry.Alternatives[0].DefName == "Food" && laterEntry.Alternatives[0].Active,
                "later group claims the freed def active");
        }

        private static void TestInventoryGroupOrderOverrideAddedExtraClaimedInactive()
        {
            EquipmentSet first = new EquipmentSet
            {
                Id = "first",
                Role = EquipmentSetRole.Mandatory,
                Order = 1,
                Inventory = new List<InventoryGroup>
                {
                    Group("firstGroup", 1, false, "Rifle")
                }
            };
            EquipmentSet second = new EquipmentSet
            {
                Id = "second",
                Role = EquipmentSetRole.Principal,
                Order = 2,
                Inventory = new List<InventoryGroup>
                {
                    Group("secondGroup", 1, false, "Pistol")
                }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.InventoryGroupAdded["secondGroup"] = new List<string> { "Rifle" };
            overrides.InventoryGroupOrder["secondGroup"] = new List<string> { "Rifle", "Pistol" };
            EquipmentResolutionContext context = Context(
                new[] { first, second },
                Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            InventoryPlanEntry secondEntry = plan.InventoryEntries
                .First(value => value.GroupId == "secondGroup");
            AssertEqual(2, secondEntry.Alternatives.Count);
            AssertSequence(new[] { "Rifle", "Pistol" },
                secondEntry.OrderedAlternatives.Select(value => value.DefName));
            Assert(!secondEntry.Deactivated, "group keeps its own base alternative active");
            InventoryAlternativeState baseAlternative = secondEntry.Alternatives
                .First(value => value.DefName == "Pistol");
            InventoryAlternativeState addedExtra = secondEntry.Alternatives
                .First(value => value.DefName == "Rifle");
            Assert(baseAlternative.Active, "base alternative stays active");
            Assert(!addedExtra.Active,
                "added extra ordered first stays inactive when claimed by an earlier group");
            Assert(secondEntry.DefName == "Pistol",
                "group top def skips the inactive added extra left first by the order override");
        }

        private static void TestEquipmentInventoryOrder()
        {
            List<string> merged = EquipmentInventoryOrder.Merge(
                new[] { "g1", "g2", "Removed" },
                new[] { "g2", "c1" },
                new[] { "g9", "g2" },
                new[] { "g1", "g2", "c1", "g9" });
            AssertEqual(4, merged.Count);
            Assert(merged[0] == "g1", "saved first position is preserved");
            Assert(merged[1] == "g2", "saved existing position is preserved");
            Assert(merged[2] == "c1", "override-only group is appended before sets");
            Assert(merged[3] == "g9", "new set group is appended last");
            Assert(!merged.Contains("Removed"), "inactive group is pruned");

            List<string> afterRemoval = EquipmentInventoryOrder.Merge(
                new[] { "g1", "g2", "c1", "g9" },
                new[] { "c1" },
                new[] { "g9" },
                new[] { "g1", "c1", "g9" });
            Assert(!afterRemoval.Contains("g2"), "removed group is pruned");
            Assert(afterRemoval[0] == "g1", "remaining saved positions survive");

            List<InventoryPlanEntry> entries = new List<InventoryPlanEntry>
            {
                new InventoryPlanEntry { GroupId = "g1", DefName = "Food", FromSets = 1 },
                new InventoryPlanEntry { GroupId = "c1", DefName = "Drug", Delta = 1 }
            };
            List<InventoryPlanEntry> ordered = EquipmentInventoryOrder.OrderEntries(
                entries, new[] { "c1", "g1" });
            Assert(ordered[0].GroupId == "c1", "plan entries follow saved order");
            Assert(ordered[1].GroupId == "g1", "plan entries preserve the rest");
        }

        private static void TestEquipmentResolverForced()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet mandatory = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule> { Rule(torso, "MandatoryArmor") }
            };
            EquipmentOverrides overrides = new EquipmentOverrides();
            overrides.ForcedApparel[torso] = "ForcedCoat";
            EquipmentResolutionContext context = Context(
                new[] { mandatory },
                new[] { "MandatoryArmor", "ForcedCoat" },
                Footprints(Footprint("MandatoryArmor", torso), Footprint("ForcedCoat", torso)),
                overrides: overrides);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[torso].DefName == "ForcedCoat", "forced wins");
            Assert(plan.ByCell[torso].Source == EquipmentSelectionSource.Forced, "forced source");
            AssertEqual(0, plan.MandatoryUncovered.Count);
        }

        private static void TestEquipmentResolverMandatoryCoverage()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet mandatory = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule> { Rule(torso, "MissingArmor") }
            };
            EquipmentResolutionContext context = Context(
                new[] { mandatory },
                new[] { "MissingArmor" },
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal));

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            AssertEqual(1, plan.MandatoryUncovered.Count);
            Assert(plan.MandatoryUncovered[0] == torso, "mandatory cell uncovered");
        }

        private static void TestEquipmentResolverCoverageRepair()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet mandatory = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule> { Rule(torso, "UnavailableArmor", "FallbackArmor") }
            };
            EquipmentResolutionContext context = Context(
                new[] { mandatory },
                new[] { "UnavailableArmor", "FallbackArmor" },
                Footprints(Footprint("UnavailableArmor", torso), Footprint("FallbackArmor", torso)),
                isApparelAvailable: defName => defName != "UnavailableArmor");

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[torso].DefName == "FallbackArmor", "next alternative repairs coverage");
            AssertEqual(0, plan.MandatoryUncovered.Count);
            Assert(plan.Conflicts.Any(conflict => conflict.Reason == EquipmentConflictReason.Unavailable
                && conflict.DefName == "UnavailableArmor"), "unavailable alternative reported");
        }

        private static void TestEquipmentResolverCoverageUnavailable()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet mandatory = new EquipmentSet
            {
                Id = "mandatory",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule> { Rule(torso, "UnavailableArmor") }
            };
            EquipmentResolutionContext context = Context(
                new[] { mandatory },
                new[] { "UnavailableArmor" },
                Footprints(Footprint("UnavailableArmor", torso)),
                isApparelAvailable: _ => false);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            AssertEqual(0, plan.Selections.Count);
            AssertEqual(1, plan.MandatoryUncovered.Count);
            Assert(plan.Conflicts.Any(conflict => conflict.Reason == EquipmentConflictReason.Unavailable), "unavailable conflict");
            Assert(plan.Conflicts.Any(conflict => conflict.Reason == EquipmentConflictReason.MandatoryUncovered), "uncovered conflict");
        }

        private static void TestEquipmentResolverPrincipalFallback()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet principal = new EquipmentSet
            {
                Id = "principal",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule> { Rule(torso, "CasualCoat") }
            };
            EquipmentResolutionContext context = Context(
                new[] { principal },
                new[] { "CasualCoat" },
                Footprints(Footprint("CasualCoat", torso)),
                emergencyActive: true);

            EquipmentPlan plan = EquipmentResolver.Resolve(context);

            Assert(plan.ByCell[torso].DefName == "CasualCoat", "principal fallback");
            Assert(plan.ByCell[torso].Source == EquipmentSelectionSource.Principal, "principal source");
        }
        private static void TestApparelSlotKeyIdentity()
        {
            ApparelSlotKey torsoShell = new ApparelSlotKey("Human", "Torso", "Shell");
            ApparelSlotKey same = new ApparelSlotKey("Human", "Torso", "Shell");
            ApparelSlotKey otherLayer = new ApparelSlotKey("Human", "Torso", "Middle");
            ApparelSlotKey otherBody = new ApparelSlotKey("Mech", "Torso", "Shell");

            Assert(torsoShell == same, "slot key equality");
            Assert(torsoShell != otherLayer, "slot key layer differs");
            Assert(torsoShell != otherBody, "slot key body differs");
            Assert(torsoShell.IsValid, "valid slot key");
            Assert(!new ApparelSlotKey("", "Torso", "Shell").IsValid, "invalid slot key");
        }

        private static void TestApparelFootprintNormalize()
        {
            ApparelFootprint footprint = new ApparelFootprint
            {
                DefName = " Robe ",
                Cells = new List<ApparelSlotKey>
                {
                    new ApparelSlotKey("Human", "Torso", "Shell"),
                    new ApparelSlotKey("Human", "Torso", "Shell"),
                    new ApparelSlotKey("", "Torso", "Shell")
                }
            };

            footprint.Normalize();

            Assert(footprint.DefName == "Robe", "footprint def trimmed");
            AssertEqual(1, footprint.Cells.Count);
            Assert(footprint.Cells[0] == new ApparelSlotKey("Human", "Torso", "Shell"), "footprint cell retained");
        }

        private static void TestCellRuleNormalize()
        {
            CellRule rule = new CellRule
            {
                Cell = new ApparelSlotKey("Human", "Torso", "Shell"),
                Alternatives = new List<CellAlternative>
                {
                    null,
                    new CellAlternative { DefName = "Robe", Priority = 2 },
                    new CellAlternative { DefName = "Duster", Priority = 1 },
                    new CellAlternative { DefName = " Robe ", Priority = 0 },
                    new CellAlternative { DefName = "", Priority = 3 }
                }
            };

            rule.Normalize();

            AssertEqual(2, rule.Alternatives.Count);
            AssertSequence(new[] { "Robe", "Duster" }, rule.Alternatives.Select(alternative => alternative.DefName));
            AssertEqual(0, rule.Alternatives[0].Priority);
            AssertEqual(1, rule.Alternatives[1].Priority);
        }

        private static void TestEquipmentSetNormalize()
        {
            ApparelSlotKey torsoShell = new ApparelSlotKey("Human", "Torso", "Shell");
            EquipmentSet set = new EquipmentSet
            {
                Id = "",
                Name = " ",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule>
                {
                    null,
                    new CellRule { Cell = torsoShell, Alternatives = new List<CellAlternative> { new CellAlternative { DefName = "Robe" } } },
                    new CellRule { Cell = torsoShell, Alternatives = new List<CellAlternative> { new CellAlternative { DefName = "Duster" } } },
                    new CellRule { Cell = default, Alternatives = new List<CellAlternative>() }
                },
                Inventory = new List<InventoryGroup>
                {
                    new InventoryGroup
                    {
                        Id = "",
                        Count = 8,
                        Alternatives = new List<InventoryAlternative>
                        {
                            new InventoryAlternative { DefName = " Food ", Priority = 1 },
                            new InventoryAlternative { DefName = "Food", Priority = 0 },
                            new InventoryAlternative { DefName = "", Priority = 2 }
                        }
                    },
                    new InventoryGroup { Id = "empty", Count = 3 }
                }
            };

            set.Normalize();

            Assert(!string.IsNullOrEmpty(set.Id), "set id generated");
            Assert(set.Name == "new set", "set default name");
            AssertEqual(1, set.Cells.Count);
            AssertEqual(2, set.Cells[0].Alternatives.Count);
            AssertSequence(new[] { "Robe", "Duster" }, set.Cells[0].Alternatives.Select(alternative => alternative.DefName));
            AssertEqual(1, set.Inventory.Count);
            Assert(set.Inventory[0].Alternatives[0].DefName == "Food", "inventory alternative trimmed");
            AssertEqual(8, set.Inventory[0].Count);
            Assert(set.Inventory[0].Alternatives.Count == 1, "alternative deduplicated");
            AssertEqual(0, set.Inventory[0].Alternatives[0].Priority);
        }

        private static void TestEquipmentSetJsonStoreRoundtrip()
        {
            string directory = Path.Combine(Path.GetTempPath(), "OrderedWork-EquipmentSetTests", Guid.NewGuid().ToString("N"));
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(directory);
                ApparelSlotKey torso = TorsoShell();
                EquipmentSet set = new EquipmentSet
                {
                    Name = "Royal",
                    Role = EquipmentSetRole.Mandatory,
                    Order = 1,
                    Cells = new List<CellRule> { Rule(torso, "RoyalArmor") },
                    Inventory = new List<InventoryGroup>
                    {
                        Group("hand", 1, true, "Rifle"),
                        Group("food", 4, false, "Food")
                    }
                };

                Assert(store.Save(set), "set saved");
                EquipmentSet loaded = store.TryLoadById(set.Id);
                Assert(loaded != null, "set loaded");
                Assert(loaded.Name == "Royal", "set name roundtrip");
                AssertEqual((int)EquipmentSet.CurrentSchemaVersion, loaded.SchemaVersion);
                AssertEqual(2, loaded.Inventory.Count);
                Assert(loaded.HandGroup != null && loaded.HandGroup.PrimaryDefName == "Rifle",
                    "hand group roundtrip");
                AssertEqual(1, loaded.Cells.Count);

                Assert(store.Delete(set.Id), "set deleted");
                AssertEqual(0, store.LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }
        private static void TestEquipmentSetJsonStoreRejectsSchemaOne()
        {
            string directory = Path.Combine(Path.GetTempPath(), "OrderedWork-EquipmentSetTests", Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(directory);
                string json = "{\n  \"SchemaVersion\": 1,\n  \"Id\": \"legacy\",\n  \"Name\": \"Legacy set\"\n}";
                File.WriteAllText(store.PathFor("legacy"), json);

                EquipmentSet? loaded = store.TryLoadById("legacy");
                Assert(loaded == null, "schema 1 set is rejected");
                AssertEqual(0, store.LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static void TestEquipmentSetJsonStoreRejectsSchemaTwo()
        {
            string directory = Path.Combine(Path.GetTempPath(), "OrderedWork-EquipmentSetTests", Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(directory);
                string json = "{\n  \"SchemaVersion\": 2,\n  \"Id\": \"legacy2\",\n  \"Name\": \"Legacy v2\"\n}";
                File.WriteAllText(store.PathFor("legacy2"), json);

                Assert(store.TryLoadById("legacy2") == null, "schema 2 set is rejected");
                AssertEqual(0, store.LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static void TestEquipmentSetNamingUnique()
        {
            Assert(EquipmentSetNaming.UniqueName("Alpha", Array.Empty<string>()) == "Alpha", "unique base name kept");
            Assert(EquipmentSetNaming.UniqueName("Alpha", new[] { "Alpha" }) == "Alpha 2", "duplicate gets suffix 2");
            Assert(EquipmentSetNaming.UniqueName("Alpha", new[] { "alpha", "Alpha 2" }) == "Alpha 3",
                "suffix skips case-insensitive matches");
            Assert(EquipmentSetNaming.UniqueName("  ", Array.Empty<string>()) == "Equipment set",
                "blank name gets the fallback");
        }

        private static void TestEquipmentSetMovesExecutionEntry()
        {
            EquipmentSet set = new EquipmentSet
            {
                Cells = new List<CellRule> { Rule(TorsoShell(), "Duster") },
                Inventory = new List<InventoryGroup> { Group("meal", 1, false, "Meal") }
            };
            set.Normalize();
            string groupKey = set.ExecutionOrder.First(entry => entry.Kind == EquipmentEntryKind.InventoryGroup).Key;
            Assert(EquipmentSetEditing.MoveExecutionEntry(set, groupKey, 0), "move execution entry");
            Assert(set.ExecutionOrder[0].Kind == EquipmentEntryKind.InventoryGroup, "group moved first");
            Assert(!EquipmentSetEditing.MoveExecutionEntry(set, groupKey, 0), "same entry position is no-op");
        }

        private static void TestEquipmentSetMovesInventoryEntry()
        {
            EquipmentSet set = new EquipmentSet
            {
                Inventory = new List<InventoryGroup>
                {
                    Group("food", 1, false, "Food"),
                    Group("drug", 1, false, "Drug")
                },
                ExecutionOrder = new List<EquipmentEntry>
                {
                    new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "food" },
                    new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "drug" }
                }
            };
            string foodKey = set.ExecutionOrder[0].Key;

            Assert(EquipmentSetEditing.MoveExecutionEntry(set, foodKey, 1),
                "move inventory execution entry");
            Assert(set.ExecutionOrder[0].GroupId == "drug", "target card/list order follows execution");
            Assert(set.ExecutionOrder[1].GroupId == "food", "dragged inventory entry keeps its identity");
        }

        private static void TestEquipmentSetEditingAddsFootprint()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet();
            ApparelFootprint footprint = Footprint("Robe", torso, legs);

            Assert(EquipmentSetEditing.AddByFootprint(set, footprint), "add changes set");
            AssertEqual(2, set.Cells.Count);
            Assert(set.Cells.All(rule => rule.Alternatives.Count == 1 && rule.Alternatives[0].DefName == "Robe"), "robe added to each cell");
            Assert(!EquipmentSetEditing.AddByFootprint(set, footprint), "duplicate add is a no-op");
            AssertEqual(2, set.Cells.Count);
        }

        private static void TestEquipmentSetEditingRemovesSharedCells()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet();
            set.Cells.Add(new CellRule
            {
                Cell = torso,
                Alternatives = new List<CellAlternative>
                {
                    new CellAlternative { DefName = "Duster", Priority = 0 },
                    new CellAlternative { DefName = "Parka", Priority = 1 }
                }
            });
            set.Cells.Add(new CellRule
            {
                Cell = legs,
                Alternatives = new List<CellAlternative>
                {
                    new CellAlternative { DefName = "Duster", Priority = 0 }
                }
            });
            set.Cells.Add(new CellRule
            {
                Cell = new ApparelSlotKey("Human", "Head", "Shell"),
                Alternatives = new List<CellAlternative>
                {
                    new CellAlternative { DefName = "Helmet", Priority = 0 },
                    new CellAlternative { DefName = "Duster", Priority = 1 }
                }
            });

            AssertEqual(2, EquipmentSetEditing.RemoveTargetAndSharedItems(set, torso));
            AssertEqual(1, set.Cells.Count);
            AssertEqual(1, set.Cells[0].Alternatives.Count);
            Assert(set.Cells[0].Alternatives[0].DefName == "Helmet", "non-matching item survives");
        }

        private static void TestEquipmentSetEditingGroupsByPrimary()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet();
            set.Cells.Add(new CellRule
            {
                Cell = torso,
                Alternatives = new List<CellAlternative> { new CellAlternative { DefName = "Duster", Priority = 0 } }
            });
            set.Cells.Add(new CellRule
            {
                Cell = legs,
                Alternatives = new List<CellAlternative> { new CellAlternative { DefName = "Helmet", Priority = 0 } }
            });
            set.Cells.Add(new CellRule
            {
                Cell = new ApparelSlotKey("Human", "Head", "Shell"),
                Alternatives = new List<CellAlternative> { new CellAlternative { DefName = "Duster", Priority = 0 } }
            });

            Assert(EquipmentSetEditing.GroupByPrimary(set), "group changes order");
            Assert(set.Cells[0].Cell == torso && set.Cells[1].Cell == new ApparelSlotKey("Human", "Head", "Shell"), "duster group is stable");
            Assert(set.Cells[2].Cell == legs, "helmet follows");
        }

        private static void TestEquipmentSetEditingMovesWeaponAlternative()
        {
            EquipmentSet set = new EquipmentSet
            {
                Inventory = new List<InventoryGroup>
                {
                    Group("hand", 1, true, "Rifle", "Knife", "Bow")
                }
            };
            set.Normalize();
            InventoryGroup hand = set.Inventory[0];

            Assert(EquipmentSetEditing.MoveGroupAlternative(hand, "Bow", 0), "move hand alternative");
            AssertSequence(new[] { "Bow", "Rifle", "Knife" },
                hand.Alternatives.Select(alternative => alternative.DefName));
            Assert(hand.PrimaryDefName == "Bow", "primary follows the move");
            Assert(!EquipmentSetEditing.MoveGroupAlternative(hand, "Bow", 0), "same position is a no-op");
            Assert(!EquipmentSetEditing.MoveGroupAlternative(hand, "Missing", 0), "unknown alternative is a no-op");
        }

        private static void TestEquipmentSetEditingDetectsGroupedByPrimary()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "UpperHead", "Overhead");
            EquipmentSet set = new EquipmentSet();
            set.Cells.Add(new CellRule
            {
                Cell = torso,
                Alternatives = new List<CellAlternative> { new CellAlternative { DefName = "Duster", Priority = 0 } }
            });
            set.Cells.Add(new CellRule
            {
                Cell = legs,
                Alternatives = new List<CellAlternative> { new CellAlternative { DefName = "Helmet", Priority = 0 } }
            });
            set.Cells.Add(new CellRule
            {
                Cell = head,
                Alternatives = new List<CellAlternative> { new CellAlternative { DefName = "Duster", Priority = 0 } }
            });

            Assert(!EquipmentSetEditing.IsGroupedByPrimary(set), "ungrouped order detected");
            Assert(EquipmentSetEditing.GroupByPrimary(set), "group changes cells");
            Assert(EquipmentSetEditing.IsGroupedByPrimary(set), "grouped order detected");
            Assert(!EquipmentSetEditing.GroupByPrimary(set), "second group is a no-op");
        }

        private static void TestEquipmentSetEditingMovesExecutionGroup()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "UpperHead", "Overhead");
            EquipmentSet set = new EquipmentSet();
            set.Cells.Add(Rule(torso, "Duster"));
            set.Cells.Add(Rule(legs, "Pants"));
            set.Cells.Add(Rule(head, "Duster"));
            set.Normalize();

            Assert(set.ExecutionOrder.Count == 3, "three execution entries");
            string? dusterKey = set.ExecutionOrder[0].Key;
            Assert(EquipmentSetEditing.MoveExecutionGroup(set, dusterKey, 1), "group move runs");
            Assert(set.ExecutionOrder[0].Cell == torso && set.ExecutionOrder[1].Cell == head
                && set.ExecutionOrder[2].Cell == legs, "Duster group stays together before Pants");
            Assert(EquipmentSetEditing.MoveExecutionGroup(set, set.ExecutionOrder[0].Key, 1),
                "dragging inside the group reorders the cell");
            Assert(set.ExecutionOrder[0].Cell == head && set.ExecutionOrder[1].Cell == torso,
                "internal group order changed");
        }

        private static void TestEquipmentSetEditingMovesExecutionCell()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet();
            EquipmentSetEditing.AddByFootprint(set, Footprint("First", torso));
            EquipmentSetEditing.AddByFootprint(set, Footprint("Second", legs));
            string legsKey = set.ExecutionOrder.First(entry =>
                entry.Kind == EquipmentEntryKind.ApparelCell && entry.Cell == legs).Key;

            Assert(EquipmentSetEditing.MoveExecutionEntry(set, legsKey, 0), "move cell execution entry");
            Assert(set.ExecutionOrder[0].Cell == legs, "moved cell entry is first");
            Assert(!EquipmentSetEditing.MoveExecutionEntry(set, legsKey, 0), "same entry position is a no-op");
        }

        private static void TestEquipmentSetEditingMovesAlternative()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet set = new EquipmentSet();
            ApparelFootprint first = Footprint("First", torso);
            ApparelFootprint second = Footprint("Second", torso);
            EquipmentSetEditing.AddByFootprint(set, first);
            EquipmentSetEditing.AddByFootprint(set, second);

            Assert(EquipmentSetEditing.MoveAlternative(set.Cells[0], "Second", 0), "move changes priority");
            Assert(set.Cells[0].Alternatives[0].DefName == "Second", "moved item is first");
            AssertEqual(0, set.Cells[0].Alternatives[0].Priority);
            Assert(!EquipmentSetEditing.MoveAlternative(set.Cells[0], "Second", 0), "same position is a no-op");
        }

        private static void TestEquipmentSetEditingRemovesFootprint()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet();
            ApparelFootprint footprint = Footprint("Robe", torso, legs);
            EquipmentSetEditing.AddByFootprint(set, footprint);

            Assert(EquipmentSetEditing.RemoveByFootprint(set, "Robe", footprint), "remove changes set");
            AssertEqual(0, set.Cells.Count);
            Assert(!EquipmentSetEditing.RemoveByFootprint(set, "Robe", footprint), "second remove is a no-op");
        }

        private static void TestEquipmentSetExecutionOrder()
        {
            ApparelSlotKey torso = TorsoShell();
            EquipmentSet set = new EquipmentSet
            {
                Cells = new List<CellRule> { Rule(torso, "Duster") },
                Inventory = new List<InventoryGroup>
                {
                    Group("hand", 1, true, "Rifle"),
                    Group("meal", 2, false, "Meal")
                }
            };
            set.Normalize();

            AssertEqual(3, set.ExecutionOrder.Count);
            Assert(set.ExecutionOrder[0].Kind == EquipmentEntryKind.ApparelCell, "cell is first");
            Assert(set.ExecutionOrder[1].Kind == EquipmentEntryKind.InventoryGroup, "hand group follows");
            Assert(set.ExecutionOrder[1].GroupId == "hand", "hand group entry is group-level");
            Assert(set.ExecutionOrder[2].GroupId == "meal", "inventory group follows");
        }

        private static void TestEquipmentViewLayout()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "UpperHead", "Overhead");
            EquipmentViewLayout layout = EquipmentViewLayout.Build(
                new[] { torso, legs, head, torso },
                cell => cell.ApparelLayerDefName == "Overhead" ? "Head" : "Outer",
                cell => cell.BodyPartGroupDefName);

            AssertEqual(2, layout.Tabs.Count);
            AssertEqual(3, layout.Cells.Count);
            Assert(layout.TryGetCell(torso, out EquipmentViewCell torsoCell) && torsoCell != null, "torso cell exists");
            Assert(torsoCell.TabId == "Outer", "torso tab");
            Assert(torsoCell.RowId == "Torso", "torso row");

            Assert(layout.RenameTab("Outer", "Cuerpo"), "rename tab");
            Assert(layout.RenameRow("Outer", "Torso", "Torso principal"), "rename row");
            Assert(layout.MoveTab("Head", 0), "move tab");
            Assert(layout.MoveRow("Outer", "Legs", 0), "move row");

            Assert(layout.TryGetCell(torso, out EquipmentViewCell after) && after != null, "cell survives rename/reorder");
            Assert(after.Key == torso, "slot identity stable");
            Assert(after.TabId == "Outer" && after.RowId == "Torso", "placement identity stable");
            Assert(layout.Tabs[0].Id == "Head", "tab order applied");
            Assert(layout.Tabs.First(tab => tab.Id == "Outer").Rows[0].Id == "Legs", "row order applied");
        }
        private static void TestEquipmentAssignmentRules()
        {
            List<string> ids = EquipmentAssignmentRules.NormalizeSetIds(
                new[] { "B", " A ", "A", "", null });
            AssertSequence(new[] { "B", "A" }, ids);

            Assert(EquipmentAssignmentRules.IsValidOverride("inventoryGroup", "", "group-a"),
                "inventory group override is keyed by group id");
            Assert(!EquipmentAssignmentRules.IsValidOverride("inventoryGroup", "Food"),
                "inventory group override needs a group id");
            Assert(EquipmentAssignmentRules.IsValidOverride("inventory", "Food"), "legacy inventory kind is validated by def");
            Assert(EquipmentAssignmentRules.IsValidOverride("primary_equipment", "Rifle"),
                "primary override is validated by def");
            Assert(EquipmentAssignmentRules.OverrideKey("inventoryGroup", "group-a") == "inventoryGroup|group-a", "override key");
        }
        private static void TestEquipmentPreWorkRules()
        {
            Assert(EquipmentPreWorkRules.ShouldPrepare("DoBill", "DoBill", false, false, false), "bill is dressable");
            Assert(EquipmentPreWorkRules.ShouldPrepare("Mine", "Mine", false, false, false), "mine is dressable");
            Assert(EquipmentPreWorkRules.ShouldPrepare("ChopTree", "ChopTree", false, false, false), "chop tree is dressable");
            Assert(EquipmentPreWorkRules.ShouldPrepare("PlantsCut", "HarvestDesignated", false, false, false), "plant cutting is dressable");
            Assert(EquipmentPreWorkRules.ShouldPrepare("Haul", "Haul", false, false, false), "haul worktype is allowed");
            Assert(!EquipmentPreWorkRules.ShouldPrepare("Mine", "Mine", true, false, false), "player forced is excluded");
            Assert(EquipmentPreWorkRules.ShouldPrepare("Mine", "Mine", false, true, false), "queued work is dressable");
            Assert(!EquipmentPreWorkRules.ShouldPrepare("Mine", "Wear", false, false, false), "dress job is excluded");
            Assert(!EquipmentPreWorkRules.ShouldPrepare("", "Mine", false, false, false), "missing work giver is excluded");

            // WorkGiverDef.emergency is vanilla's "(E)" marker in the Work tab.
            Assert(!EquipmentPreWorkRules.ShouldPrepare("FightFires", "BeatFire", false, false, true),
                "emergency work giver is excluded");
            Assert(!EquipmentPreWorkRules.ShouldPrepare("DoctorTendEmergency", "TendPatient", false, false, true),
                "urgent tend is excluded");
            Assert(EquipmentPreWorkRules.ShouldPrepare("DoctorTendToHumanlikes", "TendPatient", false, false, false),
                "routine tend is dressable");
            Assert(!EquipmentPreWorkRules.ShouldPrepare("FightFires", "BeatFire", true, false, true),
                "forced emergency giver is still excluded");
        }

        private static void TestWorkDestinationRules()
        {
            WorkDestinationCell pawnCell = WorkDestinationCell.Of(5, 5);
            WorkDestination table = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Building(WorkDestinationCell.Of(10, 10),
                    WorkDestinationCell.Of(11, 10)),
                WorkDestinationTarget.None, pawnCell);
            Assert(table.Source == WorkDestinationSource.Building,
                "a worktable/building resolves to its InteractionCell");
            Assert(table.Cell == WorkDestinationCell.Of(11, 10),
                "building InteractionCell is the destination cell");

            WorkDestination bedPosition = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Building(WorkDestinationCell.Of(20, 20),
                    WorkDestinationCell.Invalid),
                WorkDestinationTarget.None, pawnCell);
            Assert(bedPosition.Source == WorkDestinationSource.Building
                && bedPosition.Cell == WorkDestinationCell.Of(20, 20),
                "a building without an InteractionCell falls back to its position");

            WorkDestination frameFallback = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Building(WorkDestinationCell.Of(22, 24),
                    WorkDestinationCell.Invalid),
                WorkDestinationTarget.None, pawnCell);
            Assert(frameFallback.Source == WorkDestinationSource.Building
                && frameFallback.Cell == WorkDestinationCell.Of(22, 24),
                "a frame/blueprint building with an unsafe InteractionCell falls back to its position");

            WorkDestination unspawnedBuilding = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Building(WorkDestinationCell.Invalid,
                    WorkDestinationCell.Invalid),
                WorkDestinationTarget.Thing(WorkDestinationCell.Of(7, 8)), pawnCell);
            Assert(unspawnedBuilding.Source == WorkDestinationSource.Thing
                && unspawnedBuilding.Cell == WorkDestinationCell.Of(7, 8),
                "an unspawned building target is skipped in favor of the next target");

            WorkDestination bedTarget = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Unit(WorkDestinationCell.Of(30, 30),
                    WorkDestinationCell.Of(31, 30)),
                WorkDestinationTarget.Building(WorkDestinationCell.Of(40, 40),
                    WorkDestinationCell.Of(41, 40)), pawnCell);
            Assert(bedTarget.Source == WorkDestinationSource.Building
                && bedTarget.Cell == WorkDestinationCell.Of(41, 40),
                "a bed/building target wins over the unit target with its InteractionCell");

            WorkDestination patientInBed = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Unit(WorkDestinationCell.Of(30, 30),
                    WorkDestinationCell.Of(31, 30)),
                WorkDestinationTarget.Thing(WorkDestinationCell.Of(35, 35)), pawnCell);
            Assert(patientInBed.Source == WorkDestinationSource.UnitBed
                && patientInBed.Cell == WorkDestinationCell.Of(31, 30),
                "a target patient resolves to the bed cell when applicable");

            WorkDestination patient = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Unit(WorkDestinationCell.Of(30, 30),
                    WorkDestinationCell.Invalid),
                WorkDestinationTarget.Thing(WorkDestinationCell.Of(35, 35)), pawnCell);
            Assert(patient.Source == WorkDestinationSource.Unit
                && patient.Cell == WorkDestinationCell.Of(30, 30),
                "a target pawn/unit resolves to its own position");

            WorkDestination workArea = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Cell(12, 13), WorkDestinationTarget.None, pawnCell);
            Assert(workArea.Source == WorkDestinationSource.TargetCell
                && workArea.Cell == WorkDestinationCell.Of(12, 13),
                "a work-area/giver target cell resolves to the target cell");

            WorkDestination targetBCell = WorkDestinationRules.Resolve(
                WorkDestinationTarget.None, WorkDestinationTarget.Cell(14, 15), pawnCell);
            Assert(targetBCell.Source == WorkDestinationSource.TargetCell
                && targetBCell.Cell == WorkDestinationCell.Of(14, 15),
                "targetB cell is used when targetA has no destination");

            WorkDestination thing = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Thing(WorkDestinationCell.Of(7, 8)),
                WorkDestinationTarget.None, pawnCell);
            Assert(thing.Source == WorkDestinationSource.Thing
                && thing.Cell == WorkDestinationCell.Of(7, 8),
                "a thing target resolves to its spawned position");

            WorkDestination self = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Self(), WorkDestinationTarget.None, pawnCell);
            Assert(self.Source == WorkDestinationSource.PawnFallback
                && self.Cell == pawnCell,
                "a self target falls back to the pawn position");

            WorkDestination fallback = WorkDestinationRules.Resolve(
                WorkDestinationTarget.None,
                WorkDestinationTarget.Thing(WorkDestinationCell.Invalid), pawnCell);
            Assert(fallback.Source == WorkDestinationSource.PawnFallback
                && fallback.Cell == pawnCell,
                "missing/unspawned targets fall back to the pawn position");
        }

        private static void TestAnchorStationRules()
        {
            List<string> doctor = new List<string> { "Doctor" };
            List<string> cook = new List<string> { "Cook" };
            Assert(AnchorStationRules.MatchesWorkType(null, "Doctor"),
                "an empty WorkType list matches all WorkTypes");
            Assert(AnchorStationRules.MatchesWorkType(new List<string>(), "Doctor"),
                "an empty WorkType list matches all WorkTypes");
            Assert(AnchorStationRules.MatchesWorkType(doctor, "Doctor"),
                "an anchor matches its configured WorkType");
            Assert(!AnchorStationRules.MatchesWorkType(cook, "Doctor"),
                "an anchor for another WorkType does not match");
            Assert(AnchorStationRules.MatchesWorkType(cook, ""),
                "no active/ended WorkType context matches every anchor");
            Assert(AnchorStationRules.IsAnchorInVision(false, 50f, 3f, 16f),
                "an anchor near the work destination is eligible when the pawn is far");
            Assert(AnchorStationRules.IsAnchorInVision(false, 50f, 16f, 16f),
                "destination reference uses the vision boundary inclusive");
            Assert(!AnchorStationRules.IsAnchorInVision(false, 50f, 17f, 16f),
                "an anchor beyond both pawn and destination range is rejected");
            Assert(AnchorStationRules.IsAnchorInVision(false, 10f, 99f, 16f),
                "an anchor near the pawn stays eligible");
            Assert(AnchorStationRules.IsAnchorInVision(true, 99f, 99f, 16f),
                "whole-map search skips the vision filter");
            Assert(!AnchorStationRules.IsAnchorInVision(false, 50f, -1f, 16f),
                "missing destination distance never qualifies an anchor");
        }

        private static void TestAnchorRouteCorridorAndRelease()
        {
            WorkDestinationCell start = WorkDestinationCell.Of(0, 0);
            WorkDestinationCell mid = WorkDestinationCell.Of(4, 0);
            WorkDestinationCell end = WorkDestinationCell.Of(8, 0);
            List<WorkDestinationCell> route = new List<WorkDestinationCell>
            {
                start, mid, end, WorkDestinationCell.Invalid
            };
            HashSet<WorkDestinationCell> corridor =
                AnchorStationRules.RouteCorridorCells(route, 1);
            Assert(corridor.Contains(start) && corridor.Contains(mid)
                    && corridor.Contains(end),
                "every valid route node joins the corridor");
            Assert(corridor.Contains(WorkDestinationCell.Of(4, 1))
                    && corridor.Contains(WorkDestinationCell.Of(4, -1))
                    && corridor.Contains(WorkDestinationCell.Of(3, 0))
                    && corridor.Contains(WorkDestinationCell.Of(5, 0)),
                "corridor includes adjacent cells around the route");
            Assert(!corridor.Contains(WorkDestinationCell.Of(4, 2))
                    && !corridor.Contains(WorkDestinationCell.Of(2, 2)),
                "corridor excludes cells beyond its radius");
            HashSet<WorkDestinationCell> nodesOnly =
                AnchorStationRules.RouteCorridorCells(route, 0);
            AssertEqual(3, nodesOnly.Count);
            Assert(!nodesOnly.Contains(WorkDestinationCell.Of(4, 1)),
                "radius zero keeps only the route nodes");
            AssertEqual(1, AnchorStationRules.RouteCorridorCells(
                new[] { WorkDestinationCell.Of(2, 2) }, -2).Count);
            AssertEqual(0, AnchorStationRules.RouteCorridorCells(null, 1).Count);
            AssertEqual(0, AnchorStationRules.RouteCorridorCells(
                new[] { WorkDestinationCell.Invalid }, 1).Count);

            List<string> doctor = new List<string> { "Doctor" };
            Assert(AnchorStationRules.MatchesWorkType(doctor, "Doctor")
                    && AnchorStationRules.IsAnchorInVision(false, 60f, 3f, 16f),
                "a doctor anchor near the work objective qualifies for search");
            Assert(AnchorStationRules.UseAnchorForRelease(false, true, true, true, true),
                "a compatible reachable anchor near the objective releases surplus there");
            Assert(!AnchorStationRules.UseAnchorForRelease(false, true, true, true, false),
                "an objective anchor without a drop cell falls back to local release");
            Assert(!AnchorStationRules.UseAnchorForRelease(false, false, true, true, true),
                "an incompatible objective anchor is not a release station");
            Assert(!AnchorStationRules.UseAnchorForRelease(false, true, false, true, true),
                "an unreachable objective anchor falls back to local release");
            Assert(!AnchorStationRules.UseAnchorForRelease(true, true, true, true, true),
                "PUAH keeps mark/handoff instead of anchor routing");
        }

        private static void TestAnchorReleaseDestinationSelection()
        {
            List<string> activeDoctor = new List<string> { "Doctor" };
            List<string> endedCook = new List<string> { "Cook" };
            Assert(AnchorStationRules.UseAnchorForRelease(false, true, true, true, true),
                "a compatible reachable anchor near the route/destination with a drop cell is used");
            Assert(!AnchorStationRules.UseAnchorForRelease(true, true, true, true, true),
                "PUAH keeps mark/handoff and never routes to an anchor");
            Assert(!AnchorStationRules.UseAnchorForRelease(false, false, true, true, true),
                "an anchor without the active/ended WorkType is not a release station");
            Assert(!AnchorStationRules.UseAnchorForRelease(false, true, false, true, true),
                "an unreachable anchor is not a release station");
            Assert(!AnchorStationRules.UseAnchorForRelease(false, true, true, false, true),
                "an anchor away from route/destination is not a release station");
            Assert(!AnchorStationRules.UseAnchorForRelease(false, true, true, true, false),
                "an anchor with no free drop cell falls back to the pawn cell");
            Assert(AnchorStationRules.UseAnchorForRelease(false,
                    AnchorStationRules.MatchesWorkType(activeDoctor, "Doctor"),
                    true, true, true),
                "release filters by the active WorkType");
            Assert(AnchorStationRules.UseAnchorForRelease(false,
                    AnchorStationRules.MatchesWorkType(endedCook, "Cook"),
                    true, true, true),
                "release filters by the ended WorkType");
            Assert(AnchorStationRules.UseAnchorForRelease(false,
                    AnchorStationRules.MatchesWorkType(null, "Cook"),
                    true, true, true),
                "an all-WorkTypes anchor is a valid release station");
        }

        private static void TestDoctorPatientAnchorEligibility()
        {
            WorkDestinationCell pawnCell = WorkDestinationCell.Of(0, 0);
            WorkDestinationCell patientCell = WorkDestinationCell.Of(40, 20);
            WorkDestinationTarget patient = WorkDestinationTarget.Unit(patientCell,
                WorkDestinationCell.Of(41, 20));
            WorkDestinationTarget medicine = WorkDestinationTarget.Thing(
                WorkDestinationCell.Of(43, 20));
            WorkDestination destination = WorkDestinationRules.Resolve(patient, medicine,
                pawnCell);
            Assert(destination.Source == WorkDestinationSource.UnitBed
                && destination.Cell == WorkDestinationCell.Of(41, 20),
                "a routine tend job targets the patient's bed cell instead of the doctor");

            WorkDestination noBed = WorkDestinationRules.Resolve(
                WorkDestinationTarget.Unit(patientCell, WorkDestinationCell.Invalid),
                medicine, pawnCell);
            Assert(noBed.Source == WorkDestinationSource.Unit
                && noBed.Cell == patientCell,
                "a patient outside a bed resolves to the patient position");

            List<string> doctorAnchor = new List<string> { "Doctor" };
            List<string> cookAnchor = new List<string> { "Cook" };
            Assert(AnchorStationRules.MatchesWorkType(doctorAnchor, "Doctor")
                && AnchorStationRules.IsAnchorInVision(false, 45f, 2f, 16f),
                "an anchor with medicine near the patient is eligible for a far doctor");
            Assert(!AnchorStationRules.MatchesWorkType(cookAnchor, "Doctor"),
                "an anchor assigned to another WorkType is not eligible for Doctor");

            Assert(!EquipmentPreWorkRules.ShouldPrepare("DoctorTendEmergency",
                    "TendPatient", false, false, true),
                "true emergency givers still skip pre-work");
            Assert(!EquipmentPreWorkRules.ShouldPrepare("FightFires", "BeatFire",
                    false, false, true),
                "other true emergency givers still skip pre-work");
            Assert(EquipmentPreWorkRules.ShouldPrepare("DoctorTendToHumanlikes",
                    "TendPatient", false, false, false),
                "routine Doctor tending remains dressable");
            Assert(EquipmentPreWorkRules.ShouldPrepare("DoctorTendEmergency",
                    "TendPatient", false, false, false),
                "only the WorkGiverDef emergency flag gates pre-work, not the def name");
        }

        private static void TestEquipmentPlanJobRules()
        {
            Assert(EquipmentPlanJobRules.IsPlanJobDefName("Wear"), "vanilla Wear is a plan job");
            Assert(EquipmentPlanJobRules.IsPlanJobDefName("Equip"), "vanilla Equip is a plan job");
            Assert(EquipmentPlanJobRules.IsPlanJobDefName("TakeInventory"), "TakeInventory is a plan job");
            Assert(EquipmentPlanJobRules.IsPlanJobDefName("TakeCountToInventory"),
                "TakeCountToInventory is a plan job");
            Assert(EquipmentPlanJobRules.IsPlanJobDefName("OrderedWork_TakeFromContainer"),
                "container take is a plan job");
            Assert(EquipmentPlanJobRules.IsPlanJobDefName("OrderedWork_EquipmentIntent"),
                "deferred equipment intent is a plan job");
            Assert(EquipmentPlanJobRules.IsPlanJobDefName("OrderedWork_WearFromOutfitStand_Drop"),
                "outfit stand wear is a plan job");
            Assert(EquipmentPlanJobRules.IsPlanJobDefName("OrderedWork_EquipFromInventory"),
                "inventory equip is a plan job");
            Assert(!EquipmentPlanJobRules.IsPlanJobDefName("Mine"), "work jobs are not plan jobs");
            Assert(!EquipmentPlanJobRules.IsPlanJobDefName(""), "blank def is not a plan job");
            Assert(!EquipmentPlanJobRules.IsPlanJobDefName(null), "null def is not a plan job");

            Assert(EquipmentPlanJobRules.HasPendingPlan(false, false, false, false) == false,
                "no current or queued plan job means no pending plan");
            Assert(EquipmentPlanJobRules.HasPendingPlan(true, false, false, false),
                "a tracked current job is a pending plan");
            Assert(EquipmentPlanJobRules.HasPendingPlan(false, true, false, false),
                "a tracked queued job is a pending plan");
            Assert(EquipmentPlanJobRules.HasPendingPlan(false, false, true, false),
                "an untracked current plan job is a pending plan");
            Assert(EquipmentPlanJobRules.HasPendingPlan(false, false, false, true),
                "an untracked queued plan job is a pending plan");
            Assert(!EquipmentPreWorkRules.ShouldPrepare("Mine",
                    "OrderedWork_TakeFromContainer", false, false, false),
                "a container take job never runs pre-work planning");
            Assert(!EquipmentPreWorkRules.ShouldPrepare("Mine",
                    "OrderedWork_EquipmentIntent", false, false, false),
                "an equipment intent never runs pre-work planning");
        }

        private static void TestEquipmentCycleRules()
        {
            string doctor = EquipmentCycleRules.NoOpSignature("Doctor", "abc");
            AssertEqual("Doctor|abc", doctor);
            AssertEqual("-|abc", EquipmentCycleRules.NoOpSignature(null, "abc"));
            AssertEqual("-|abc", EquipmentCycleRules.NoOpSignature("  ", "abc"));

            Assert(EquipmentCycleRules.IsNoOpCovered("Doctor|abc", "Doctor|abc", 100, 700),
                "same signature inside the backoff is covered");
            Assert(!EquipmentCycleRules.IsNoOpCovered("Doctor|abc", "Doctor|abc", 700, 700),
                "same signature at the backoff deadline rebuilds");
            Assert(!EquipmentCycleRules.IsNoOpCovered("Doctor|abc", "Cook|abc", 100, 700),
                "a new WorkType is never covered");
            Assert(!EquipmentCycleRules.IsNoOpCovered("Doctor|abc", "Doctor|def", 100, 700),
                "a changed equipment state is never covered");
            Assert(!EquipmentCycleRules.IsNoOpCovered(null, "Doctor|abc", 100, 700),
                "a missing remembered signature never covers a plan");

            Assert(EquipmentCycleRules.StartsNewCycle("Doctor", "Cook", "abc", "abc"),
                "direct WorkType swap starts a new cycle");
            Assert(EquipmentCycleRules.StartsNewCycle("Doctor", "Doctor", "abc", "def"),
                "equipment state change starts a new cycle");
            Assert(!EquipmentCycleRules.StartsNewCycle("Doctor", "Doctor", "abc", "abc"),
                "same WorkType and state keeps the setup");

            Assert(EquipmentCycleRules.Decide(true, false, true, false)
                    == EquipmentCycleDecision.DeferToPendingPlan,
                "pending plan jobs defer every source");
            Assert(EquipmentCycleRules.Decide(true, true, true, false)
                    == EquipmentCycleDecision.DeferToPendingPlan,
                "pending plan jobs defer even manual intent until they finish");
            Assert(EquipmentCycleRules.Decide(false, true, false, true)
                    == EquipmentCycleDecision.StartPlan,
                "manual action starts a new cycle even inside a no-op backoff");
            Assert(EquipmentCycleRules.Decide(false, false, true, true)
                    == EquipmentCycleDecision.StartPlan,
                "a new WorkType or state starts a new cycle");
            Assert(EquipmentCycleRules.Decide(false, false, false, true)
                    == EquipmentCycleDecision.SkipNoOp,
                "the same no-op signature inside the backoff is skipped");
            Assert(EquipmentCycleRules.Decide(false, false, false, false)
                    == EquipmentCycleDecision.StartPlan,
                "backoff elapsed or no remembered no-op starts a plan");

            AssertEqual(EquipmentCycleRules.NoOpBackoffTicks, 600);
            AssertEqual(100 + 600, EquipmentCycleRules.NoOpBackoffUntil(100, 600));
            AssertEqual(100, EquipmentCycleRules.NoOpBackoffUntil(100, -5));

            string first = EquipmentCycleRules.HashState(new[] { "w:Parka:1", "p:Rifle:2" });
            string reordered = EquipmentCycleRules.HashState(new[] { "p:Rifle:2", "w:Parka:1" });
            string changed = EquipmentCycleRules.HashState(new[] { "w:Parka:1", "p:Rifle:3" });
            AssertEqual(first, reordered);
            Assert(first != changed, "equipment state hash changes with a different item");
            AssertEqual("empty", EquipmentCycleRules.HashState(null));
            AssertEqual("empty", EquipmentCycleRules.HashState(new[] { " ", "" }));
        }

        private static void TestEquipmentWornAndPendingNoDowngrade()
        {
            Assert(!EquipmentPendingWearRules.WornBlocksCandidate(1, 0, 4, 0, false, false),
                "a higher-priority candidate replaces lower-priority worn gear");
            Assert(EquipmentPendingWearRules.WornBlocksCandidate(4, 0, 1, 0, false, false),
                "a lower-priority candidate never downgrades better worn gear");
            Assert(!EquipmentPendingWearRules.WornBlocksCandidate(3, 1, 3, 2, false, false),
                "an earlier set order replaces later worn gear");
            Assert(EquipmentPendingWearRules.WornBlocksCandidate(3, 2, 3, 1, false, false),
                "a later set order does not replace earlier worn gear");
            Assert(!EquipmentPendingWearRules.WornBlocksCandidate(3, 0, 3, 0, true, true),
                "a better same-Def candidate upgrades worn gear");
            Assert(EquipmentPendingWearRules.WornBlocksCandidate(3, 0, 3, 0, true, false),
                "a worse or equal same-Def candidate keeps worn gear");
            Assert(!EquipmentPendingWearRules.WornBlocksCandidate(3, 0, 3, 0, false, false),
                "a different Def at equal priority follows plan order");

            Assert(EquipmentPendingWearRules.PendingBlocksCandidate(true, false,
                    1, 0, 1, 0, 0),
                "an equal-quality pending wear target owns the slot");
            Assert(EquipmentPendingWearRules.PendingBlocksCandidate(true, false,
                    1, 0, 1, 0, -2),
                "a better pending target blocks a worse candidate");
            Assert(!EquipmentPendingWearRules.PendingBlocksCandidate(true, false,
                    1, 0, 1, 0, 2),
                "a worse pending target allows a better candidate");
            Assert(EquipmentPendingWearRules.PendingBlocksCandidate(false, true,
                    4, 0, 1, 0, 2),
                "an overlapping higher-priority pending target blocks the candidate");
            Assert(!EquipmentPendingWearRules.PendingBlocksCandidate(false, true,
                    1, 0, 4, 0, 2),
                "an overlapping lower-priority pending target yields to a better candidate");
            Assert(!EquipmentPendingWearRules.PendingBlocksCandidate(false, false,
                    1, 0, 1, 0, 0),
                "a non-overlapping pending target does not block");
        }

        private static void TestEquipmentPendingWearRules()
        {
            Assert(EquipmentPendingWearRules.BlocksSlot(true, false),
                "the same Def pending on the slot blocks a second piece");
            Assert(EquipmentPendingWearRules.BlocksSlot(false, true),
                "a pending piece whose footprint overlaps the slot blocks it");
            Assert(!EquipmentPendingWearRules.BlocksSlot(false, false),
                "a pending piece on another slot does not block");

            Assert(EquipmentPendingWearRules.PendingMatchesOrBeats(0, 0, 0, 0, true, 0),
                "an equal pending piece matches the candidate");
            Assert(EquipmentPendingWearRules.PendingMatchesOrBeats(0, 0, 0, 0, true, -2),
                "a better pending quality beats the candidate");
            Assert(!EquipmentPendingWearRules.PendingMatchesOrBeats(0, 0, 0, 0, true, 2),
                "a worse pending quality does not beat a better candidate on paper");
            Assert(EquipmentPendingWearRules.PendingMatchesOrBeats(1, 0, 0, 0, true, 2),
                "a higher pending tag priority beats a better candidate");
            Assert(!EquipmentPendingWearRules.PendingMatchesOrBeats(0, 0, 1, 0, true, 0),
                "a lower pending tag priority does not beat a higher candidate tag");
            Assert(EquipmentPendingWearRules.PendingMatchesOrBeats(0, 1, 0, 0, false, -1),
                "a lower pending set order beats a different Def at the same rank");
            Assert(!EquipmentPendingWearRules.PendingMatchesOrBeats(0, 0, 0, 1, false, -1),
                "a different Def at lower pending order does not beat the candidate");
        }

        private static void TestDirectNextWorkTypeCycleRules()
        {
            Assert(PendingWorkRestoreRules.ResolveWorkStart("Doctor", "Cook")
                    == PendingWorkRestoreWorkDecision.CancelReplace,
                "a different queued WorkType replaces the pending restore");
            Assert(PendingWorkRestoreRules.IsDifferentWorkSession(
                    "Doctor", "Cook", 1, 1),
                "a different queued WorkType starts a new work session");
            Assert(EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork(
                    PendingWorkRestoreRules.IsDifferentWorkSession(
                        "Doctor", "Cook", 1, 1), false),
                "a direct WorkType transfer releases surplus without a normal restore");
            Assert(EquipmentCycleRules.StartsNewCycle(
                    "Doctor", "Cook", "state", "state"),
                "a direct WorkType transfer starts a new dressing cycle");
            Assert(EquipmentCycleRules.Decide(false, false, true, false)
                    == EquipmentCycleDecision.StartPlan,
                "the next WorkType begins dressing immediately when no plan is pending");
            Assert(EquipmentCycleRules.Decide(true, false, true, false)
                    == EquipmentCycleDecision.DeferToPendingPlan,
                "pending equipment jobs still defer a second plan");
            Assert(PendingWorkRestoreRules.ResolveWorkStart("Doctor", "Doctor")
                    == PendingWorkRestoreWorkDecision.CancelKeepSetup,
                "the same WorkType keeps its work setup");
            Assert(!EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork(false, false),
                "the same session without surplus skips cleanup");
        }

        private static void TestPendingWorkRestoreRules()
        {
            AssertEqual(400, PendingWorkRestoreRules.GraceUntil(100));
            Assert(!PendingWorkRestoreRules.GraceElapsed(399, 400),
                "restore waits through the 300-tick grace");
            Assert(PendingWorkRestoreRules.GraceElapsed(400, 400),
                "restore runs at the end of the grace");

            Assert(PendingWorkRestoreRules.ResolveWorkStart("Mine", "Mine")
                    == PendingWorkRestoreWorkDecision.CancelKeepSetup,
                "same WorkType keeps the work setup");
            Assert(PendingWorkRestoreRules.ResolveWorkStart("Mine", "Cooking")
                    == PendingWorkRestoreWorkDecision.CancelReplace,
                "different WorkType replaces the setup through pre-work");
            Assert(PendingWorkRestoreRules.ResolveWorkStart("Mine", null)
                    == PendingWorkRestoreWorkDecision.Restore,
                "no next work restores the normal plan");
            Assert(PendingWorkRestoreRules.ResolveWorkStart(null, "Mine")
                    == PendingWorkRestoreWorkDecision.Restore,
                "missing pending work type does not cancel a restore");
            Assert(PendingWorkRestoreRules.ResolveWorkStart(" Mine ", "Mine")
                    == PendingWorkRestoreWorkDecision.CancelKeepSetup,
                "trimmed same WorkType keeps the setup");
            Assert(PendingWorkRestoreRules.ResolveWorkStart("Mine", " Cooking ")
                    == PendingWorkRestoreWorkDecision.CancelReplace,
                "trimmed different WorkType replaces the setup");
            Assert(PendingWorkRestoreRules.ResolveWorkStart("   ", "Mine")
                    == PendingWorkRestoreWorkDecision.Restore,
                "blank pending WorkType restores instead of cancelling");
            Assert(PendingWorkRestoreRules.ResolveWorkStart("Mine", "   ")
                    == PendingWorkRestoreWorkDecision.Restore,
                "blank next WorkType restores instead of cancelling");
            Assert(!PendingWorkRestoreRules.IsDifferentWorkSession("Mine", "Mine", 2, 2),
                "same WorkType on the same map keeps the session");
            Assert(PendingWorkRestoreRules.IsDifferentWorkSession("Mine", "Cooking", 2, 2),
                "different WorkType starts a new work session");
            Assert(PendingWorkRestoreRules.IsDifferentWorkSession("Mine", "Mine", 2, 3),
                "map change starts a new work session");
            Assert(!PendingWorkRestoreRules.IsDifferentWorkSession("Mine", null, 2, 2),
                "missing next WorkType does not report a transition");
            Assert(!PendingWorkRestoreRules.IsDifferentWorkSession(null, "Mine", 2, 2),
                "missing pending WorkType does not report a transition");

            Assert(!PendingWorkRestoreRules.ShouldDiscardSession(2, 2, true, true),
                "same map with a live anchor keeps the session");
            Assert(PendingWorkRestoreRules.ShouldDiscardSession(2, 3, true, true),
                "map change discards the session");
            Assert(PendingWorkRestoreRules.ShouldDiscardSession(2, 2, true, false),
                "missing recorded anchor discards the session");
            Assert(!PendingWorkRestoreRules.ShouldDiscardSession(2, 2, false, false),
                "a session without an anchor is valid on the same map");
            Assert(PendingWorkRestoreRules.ShouldDiscardSession(-1, 0, false, false),
                "an unset session map discards instead of carrying clothes across maps");

            Assert(!PendingWorkRestoreRules.BlocksMutation(false, false, false, false, false),
                "safe idle state allows restoration");
            Assert(PendingWorkRestoreRules.BlocksMutation(true, false, false, false, false),
                "sleeping blocks automatic undressing");
            Assert(PendingWorkRestoreRules.BlocksMutation(false, true, false, false, false),
                "downed blocks mutation");
            Assert(PendingWorkRestoreRules.BlocksMutation(false, false, true, false, false),
                "drafted blocks mutation");
            Assert(PendingWorkRestoreRules.BlocksMutation(false, false, false, true, false),
                "mental state blocks mutation");
            Assert(PendingWorkRestoreRules.BlocksMutation(false, false, false, false, true),
                "short need job blocks mutation");

            Assert(PendingWorkRestoreRules.IsSleepJobName("LayDown"), "LayDown is sleeping");
            Assert(PendingWorkRestoreRules.IsEatingJobName("Ingest"), "Ingest is eating");
            Assert(PendingWorkRestoreRules.IsIdleJobName("Wait"), "Wait is idle");
            Assert(PendingWorkRestoreRules.IsIdleJobName(null), "missing job is idle");
            Assert(!PendingWorkRestoreRules.IsIdleJobName("Ingest"), "eating is not idle");

            AssertEqual(1, PendingWorkRestoreRules.SurplusToRelease(3, 0, 2));
            AssertEqual(0, PendingWorkRestoreRules.SurplusToRelease(2, 0, 3));
            AssertEqual(2, PendingWorkRestoreRules.SurplusToRelease(2, 1, 1));
            AssertEqual(1, PendingWorkRestoreRules.SurplusToRelease(1, 1, 1));
            AssertEqual(0, PendingWorkRestoreRules.SurplusToRelease(-1, 0, 2));
        }

        private static void TestPreWorkInventoryReleaseRules()
        {
            EquipmentPlan plan = new EquipmentPlan();
            InventoryPlanEntry food = new InventoryPlanEntry
            {
                GroupId = "food",
                Target = 2,
                Carried = 2,
                Equipped = 0
            };
            food.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Meal",
                Priority = 0,
                Active = true
            });
            plan.InventoryEntries.Add(food);
            plan.Selections.Add(new EquipmentSelection
            {
                DefName = "Parka",
                Source = EquipmentSelectionSource.Forced
            });

            Assert(!InventoryCleanupRules.HasSurplus(plan,
                    new[] { "Meal", "Parka" }, null),
                "required group and selection items are kept");
            Assert(!InventoryCleanupRules.HasSurplus(plan,
                    new[] { "Meal", "Parka", "Bandage" },
                    new[] { "Bandage" }),
                "explicit extra required def is kept");
            Assert(InventoryCleanupRules.HasSurplus(plan,
                    new[] { "Meal", "Parka", "OldParka" }, null),
                "non-required carried def is surplus");
            Assert(InventoryCleanupRules.HasSurplus(plan,
                    new[] { "Meal", "Parka", "Bandage" }, null),
                "carried def outside explicit extras is surplus");
            food.Carried = 3;
            Assert(InventoryCleanupRules.HasSurplus(plan,
                    new[] { "Meal", "Parka" }, null),
                "required stack above target is surplus");
            Assert(InventoryCleanupRules.HasSurplus(null,
                    new[] { "Parka" }, null),
                "a carried def with no plan is surplus");
            Assert(!InventoryCleanupRules.HasSurplus(null,
                    new[] { " ", "" }, null),
                "blank carried names are not surplus");
            Assert(!InventoryCleanupRules.HasSurplus(null, null, null),
                "missing carried list has no surplus");

            Assert(!EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork(false, false),
                "same session with no surplus skips cleanup");
            Assert(EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork(true, false),
                "different work session runs local release");
            Assert(EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork(false, true),
                "surplus inventory runs local release");
            Assert(EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork(true, true),
                "transition with surplus runs local release");
        }

        private static void TestInventoryUpgradeReleaseCount()
        {
            AssertEqual(1, InventoryCleanupRules.ReleaseCountForUpgrade(2, 0, 2, 1));
            AssertEqual(2, InventoryCleanupRules.ReleaseCountForUpgrade(2, 0, 2, 2));
            AssertEqual(0, InventoryCleanupRules.ReleaseCountForUpgrade(2, 0, 2, 0));
            AssertEqual(0, InventoryCleanupRules.ReleaseCountForUpgrade(1, 0, 2, 1));
            AssertEqual(1, InventoryCleanupRules.ReleaseCountForUpgrade(3, 0, 2, 1));
            AssertEqual(0, InventoryCleanupRules.ReleaseCountForUpgrade(-1, 0, 2, 1));
            AssertEqual(0, InventoryCleanupRules.ReleaseCountForUpgrade(2, 0, 2, -1));
        }

        private static void TestInventoryCleanupRequiredDefs()
        {
            EquipmentPlan plan = new EquipmentPlan();
            InventoryPlanEntry food = new InventoryPlanEntry
            {
                GroupId = "food",
                Target = 2,
                Count = 2
            };
            food.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Meal",
                Priority = 0,
                Active = true
            });
            food.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Pemmican",
                Priority = 1,
                Active = true
            });
            food.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Berries",
                Priority = 2,
                Active = false
            });
            plan.InventoryEntries.Add(food);
            InventoryPlanEntry zeroTarget = new InventoryPlanEntry
            {
                GroupId = "zero",
                Target = 0
            };
            zeroTarget.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Chocolate",
                Active = true
            });
            plan.InventoryEntries.Add(zeroTarget);
            InventoryPlanEntry deactivated = new InventoryPlanEntry
            {
                GroupId = "off",
                Target = 1,
                Deactivated = true
            };
            deactivated.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Beer",
                Active = true
            });
            plan.InventoryEntries.Add(deactivated);
            plan.Selections.Add(new EquipmentSelection
            {
                DefName = "Parka",
                Source = EquipmentSelectionSource.Forced
            });
            plan.PrimaryEquipmentDefName = "Rifle";
            plan.PrimaryEquipmentAlternatives.Add("Club");

            HashSet<string> required = InventoryCleanupRules.RequiredDefs(plan);

            Assert(required.Contains("Meal"), "active alternatives stay required");
            Assert(required.Contains("Pemmican"), "every active alternative stays required");
            Assert(!required.Contains("Berries"), "inactive alternative is not required");
            Assert(!required.Contains("Chocolate"), "zero-target group contributes no required def");
            Assert(!required.Contains("Beer"), "deactivated group contributes no required def");
            Assert(required.Contains("Parka"), "forced/player selection stays required");
            Assert(required.Contains("Rifle"), "primary stays required");
            Assert(required.Contains("Club"), "primary alternative stays required");
            AssertEqual(5, required.Count);
        }

        private static void TestInventoryCleanupExtraRequiredDefs()
        {
            EquipmentPlan plan = new EquipmentPlan();
            plan.PrimaryEquipmentDefName = "Rifle";

            HashSet<string> required = InventoryCleanupRules.RequiredDefs(plan,
                new[] { "Bandage", " ", "" });
            Assert(required.Contains("Rifle"), "plan primary stays required");
            Assert(required.Contains("Bandage"), "explicit extra required def stays");
            Assert(!required.Contains(" "), "blank extras are ignored");
            Assert(!required.Contains("Pickaxe"),
                "ended WorkType def is dropped unless explicitly required");

            HashSet<string> explicitExtra = InventoryCleanupRules.RequiredDefs(plan,
                new[] { "Pickaxe" });
            Assert(explicitExtra.Contains("Pickaxe"),
                "explicit extra required def stays required");
            AssertEqual(0, InventoryCleanupRules.RequiredDefs(null).Count);
            AssertEqual(0, InventoryCleanupRules.RequiredDefs(null, new[] { "Bandage" }).Count);
        }

        private static void TestInventoryCleanupSurplusDefs()
        {
            HashSet<string> required = new HashSet<string>(StringComparer.Ordinal)
            {
                "Meal",
                "Rifle"
            };
            List<string> surplus = InventoryCleanupRules.SurplusDefNames(
                new[] { "Meal", "Parka", "Rifle", "Parka", null, "", "Meal" },
                required);
            AssertSequence(new[] { "Parka" }, surplus);
            Assert(InventoryCleanupRules.Keeps("Meal", required),
                "required def is kept");
            Assert(!InventoryCleanupRules.Keeps("Parka", required),
                "non-required def is dropped");
            Assert(!InventoryCleanupRules.Keeps(null, required),
                "missing def is never kept");
            Assert(!InventoryCleanupRules.Keeps("Meal", null),
                "missing required set keeps nothing");
            Assert(InventoryCleanupRules.SurplusDefNames(null, required).Count == 0,
                "missing carried list has no surplus");
        }

        private static void TestEquipmentContainerRules()
        {
            // Vanilla extraction gates: the building that owns the inventory must be
            // spawned on the pawn map, player owned, not forbidden for the pawn and
            // allow removing its contents (IApparelSource/IThingHolder removal).
            Assert(EquipmentContainerRules.CanExtractFromBuilding(true, true, true, false, true),
                "player building on the pawn map with removal enabled is usable");
            Assert(!EquipmentContainerRules.CanExtractFromBuilding(false, true, true, false, true),
                "despawned building is not usable");
            Assert(!EquipmentContainerRules.CanExtractFromBuilding(true, false, true, false, true),
                "building on another map is not usable");
            Assert(!EquipmentContainerRules.CanExtractFromBuilding(true, true, false, false, true),
                "non-player building is not usable");
            Assert(!EquipmentContainerRules.CanExtractFromBuilding(true, true, true, true, true),
                "forbidden building is not usable");
            Assert(!EquipmentContainerRules.CanExtractFromBuilding(true, true, true, false, false),
                "building with removal disabled is not usable");

            // Vanilla storage models: spawned cells (shelves/storage), pawn inventory,
            // outfit stands (Building_OutfitStand) and any other IThingHolder building.
            Assert(EquipmentContainerRules.Classify(true, false, false, false) == EquipmentItemSource.Ground,
                "spawned item stays on the ground source even inside a shelf cell");
            Assert(EquipmentContainerRules.Classify(true, true, false, false) == EquipmentItemSource.Ground,
                "spawned source wins over a stale inventory flag");
            Assert(EquipmentContainerRules.Classify(false, true, false, false) == EquipmentItemSource.Inventory,
                "unspawned item held by the pawn is inventory");
            Assert(EquipmentContainerRules.Classify(false, false, true, true) == EquipmentItemSource.OutfitStand,
                "outfit stand wins when the holder is both apparel source and outfit stand");
            Assert(EquipmentContainerRules.Classify(false, false, false, true) == EquipmentItemSource.OutfitStand,
                "outfit stand holder is recognized without the apparel source flag");
            Assert(EquipmentContainerRules.Classify(false, false, true, false) == EquipmentItemSource.ApparelSource,
                "generic apparel source holder is classified as apparel source");
            Assert(EquipmentContainerRules.Classify(false, false, false, false) == EquipmentItemSource.Container,
                "other IThingHolder holders are generic containers");

            Assert(EquipmentContainerRules.IsHeldSource(EquipmentItemSource.Container),
                "container source is held");
            Assert(EquipmentContainerRules.IsHeldSource(EquipmentItemSource.OutfitStand),
                "outfit stand is held");
            Assert(EquipmentContainerRules.IsHeldSource(EquipmentItemSource.ApparelSource),
                "apparel source is held");
            Assert(!EquipmentContainerRules.IsHeldSource(EquipmentItemSource.Ground),
                "ground source is spawned");
            Assert(!EquipmentContainerRules.IsHeldSource(EquipmentItemSource.Inventory),
                "inventory source is carried, not held by a building");

            // Job shape: vanilla JobDriver_Equip/Wear handle spawned items and
            // Building_OutfitStand; other holders need take-then-use.
            Assert(!EquipmentContainerRules.NeedsTakeStepBeforeEquip(EquipmentItemSource.Ground),
                "spawned weapons equip directly");
            Assert(!EquipmentContainerRules.NeedsTakeStepBeforeEquip(EquipmentItemSource.Inventory),
                "inventory weapons equip from inventory");
            Assert(!EquipmentContainerRules.NeedsTakeStepBeforeEquip(EquipmentItemSource.OutfitStand),
                "vanilla JobDriver_Equip handles an outfit stand weapon");
            Assert(EquipmentContainerRules.NeedsTakeStepBeforeEquip(EquipmentItemSource.ApparelSource),
                "generic apparel source weapon needs take then equip");
            Assert(EquipmentContainerRules.NeedsTakeStepBeforeEquip(EquipmentItemSource.Container),
                "generic container weapon needs take then equip");
            // Vanilla JobDriver_Wear handles any held apparel whose ParentHolder is
            // a Thing IApparelSource (outfit stand, kid stand, DLC/mod source); only
            // other ThingOwner containers need take-then-wear from inventory.
            Assert(EquipmentContainerRules.UsesVanillaWearJob(EquipmentItemSource.OutfitStand),
                "vanilla JobDriver_Wear handles an outfit stand apparel");
            Assert(EquipmentContainerRules.UsesVanillaWearJob(EquipmentItemSource.ApparelSource),
                "vanilla JobDriver_Wear handles a generic IApparelSource apparel");
            Assert(!EquipmentContainerRules.UsesVanillaWearJob(EquipmentItemSource.Ground),
                "ground apparel keeps the OrderedWork ground wear job");
            Assert(!EquipmentContainerRules.UsesVanillaWearJob(EquipmentItemSource.Inventory),
                "inventory apparel keeps the OrderedWork inventory wear job");
            Assert(!EquipmentContainerRules.UsesVanillaWearJob(EquipmentItemSource.Container),
                "generic container apparel cannot use vanilla Wear directly");
            Assert(EquipmentContainerRules.NeedsTakeStepBeforeWear(EquipmentItemSource.Container),
                "generic container apparel needs take then inventory wear");
            Assert(!EquipmentContainerRules.NeedsTakeStepBeforeWear(EquipmentItemSource.OutfitStand),
                "outfit stand apparel needs no take step");
            Assert(!EquipmentContainerRules.NeedsTakeStepBeforeWear(EquipmentItemSource.ApparelSource),
                "apparel source needs no take step");
            Assert(!EquipmentContainerRules.NeedsTakeStepBeforeWear(EquipmentItemSource.Ground),
                "ground apparel needs no take step");
            Assert(!EquipmentContainerRules.NeedsTakeStepBeforeWear(EquipmentItemSource.Inventory),
                "inventory apparel needs no take step");
        }

        private static void TestOutfitStandSwapRules()
        {
            // Vanilla building/outfit-stand investigation: only the explicit
            // UseOutfitStand action (Swap outfit float menu / gizmo) exchanges
            // worn apparel and the held weapon with the stand. Automatic wear,
            // explicit per-item Wear and explicit Equip never move the replaced
            // item onto the stand; replaced apparel drops on the ground.
            Assert(OutfitStandSwapRules.MovesWornApparelToStand(
                OutfitStandSwapAction.ExplicitSwapOutfit),
                "explicit Swap outfit moves worn apparel to the stand");
            Assert(OutfitStandSwapRules.MovesWornWeaponToStand(
                OutfitStandSwapAction.ExplicitSwapOutfit),
                "explicit Swap outfit moves the worn weapon to the stand");
            Assert(!OutfitStandSwapRules.MovesWornApparelToStand(
                OutfitStandSwapAction.AutomaticWear),
                "automatic wear never swaps old apparel onto the stand");
            Assert(!OutfitStandSwapRules.MovesWornApparelToStand(
                OutfitStandSwapAction.ExplicitWear),
                "explicit Wear never swaps old apparel onto the stand");
            Assert(!OutfitStandSwapRules.MovesWornApparelToStand(
                OutfitStandSwapAction.ExplicitEquip),
                "explicit Equip never swaps old apparel onto the stand");
            Assert(!OutfitStandSwapRules.MovesWornWeaponToStand(
                OutfitStandSwapAction.AutomaticWear),
                "automatic equip never swaps old weapon onto the stand");
            Assert(!OutfitStandSwapRules.MovesWornWeaponToStand(
                OutfitStandSwapAction.ExplicitWear),
                "explicit Wear never swaps old weapon onto the stand");
            Assert(!OutfitStandSwapRules.MovesWornWeaponToStand(
                OutfitStandSwapAction.ExplicitEquip),
                "explicit Equip never swaps old weapon onto the stand");
            Assert(OutfitStandSwapRules.DropsReplacedApparel(
                OutfitStandSwapAction.AutomaticWear),
                "automatic wear drops replaced apparel like vanilla Wear");
            Assert(OutfitStandSwapRules.DropsReplacedApparel(
                OutfitStandSwapAction.ExplicitWear),
                "explicit wear drops replaced apparel like vanilla Wear");
            Assert(!OutfitStandSwapRules.DropsReplacedApparel(
                OutfitStandSwapAction.ExplicitSwapOutfit),
                "explicit Swap outfit stores old apparel on the stand instead of dropping");
            Assert(OutfitStandSwapRules.Resolve(true, false)
                    == OutfitStandSwapAction.ExplicitWear,
                "explicit wear resolves to ExplicitWear");
            Assert(OutfitStandSwapRules.Resolve(false, false)
                    == OutfitStandSwapAction.AutomaticWear,
                "automatic wear resolves to AutomaticWear");
            Assert(OutfitStandSwapRules.Resolve(false, true)
                    == OutfitStandSwapAction.ExplicitSwapOutfit,
                "swap outfit flag always resolves to ExplicitSwapOutfit");
            Assert(OutfitStandSwapRules.Resolve(true, true)
                    == OutfitStandSwapAction.ExplicitSwapOutfit,
                "explicit swap wins over explicit wear");
        }

        private static void TestEquipmentRouteRules()
        {
            // Concrete job ordering: a job that travels to a container building
            // (take from container, wear from stand/container) must measure the
            // container cell, never the unspawned held item; a spawned item
            // routes to its own cell and an unspawned item with no container has
            // no usable route cell.
            Assert(EquipmentRouteRules.TryResolveRouteTarget(true, false, out bool useContainer),
                "spawned container resolves the route cell for a held item");
            Assert(useContainer,
                "container cell wins over the unspawned item");
            Assert(EquipmentRouteRules.TryResolveRouteTarget(true, true, out useContainer),
                "spawned container still resolves the route cell when the item is spawned");
            Assert(useContainer,
                "container cell is preferred over the item cell");
            Assert(EquipmentRouteRules.TryResolveRouteTarget(false, true, out useContainer),
                "spawned item resolves its own route cell");
            Assert(!useContainer,
                "spawned item does not use a container cell");
            Assert(!EquipmentRouteRules.TryResolveRouteTarget(false, false, out useContainer),
                "unspawned item without a spawned container has no route cell");
            Assert(!useContainer,
                "no container cell is used when the container is not spawned");
        }

        private static void TestVanillaWearRouteRules()
        {
            // L6 cure: vanilla JobDefOf.Wear for unspawned apparel held by a
            // spawned building (outfit stand / apparel source / container) is a
            // travel job to the container cell. Spawned ground Wear stays a
            // free-cell job and unspawned apparel without a spawned container
            // keeps no route target.
            Assert(EquipmentRouteRules.VanillaWearTravelsToContainer(false, true),
                "unspawned apparel in a spawned container is a travel Wear job");
            Assert(!EquipmentRouteRules.VanillaWearTravelsToContainer(true, true),
                "spawned ground Wear is not a container travel job");
            Assert(!EquipmentRouteRules.VanillaWearTravelsToContainer(false, false),
                "unspawned apparel without a spawned container is not a travel job");
            Assert(!EquipmentRouteRules.VanillaWearTravelsToContainer(true, false),
                "spawned apparel never travels to a container");
        }

        private static void TestPrimaryControlRules()
        {
            // Off + Sidearms not loaded: no automatic primary, explicit still allowed.
            PrimaryControlState off = PrimaryControlRules.Resolve(
                PrimaryControlMode.Off, false);
            Assert(off.Mode == PrimaryControlMode.Off
                    && off.Owner == PrimaryControlOwner.Off,
                "Off without Sidearms resolves Off/Off");
            Assert(!off.AllowAutomaticPrimary && off.AutomaticOff,
                "Off disables automatic primary");
            Assert(!off.Conflict && !off.Warning && off.Info,
                "Off without Sidearms is informational, never a conflict");
            Assert(!off.SidearmsOwnsPrimary && !off.OrderedWorkOwnsPrimary,
                "Off leaves primary ownership to neither mod");

            // Off + Sidearms loaded: Ordered Work still off, no ownership transfer.
            PrimaryControlState offLoaded = PrimaryControlRules.Resolve(
                PrimaryControlMode.Off, true);
            Assert(offLoaded.Mode == PrimaryControlMode.Off
                    && offLoaded.Owner == PrimaryControlOwner.Off,
                "Off with Sidearms loaded stays Off");
            Assert(!offLoaded.AllowAutomaticPrimary && offLoaded.SidearmsLoaded,
                "Off with Sidearms loaded keeps automatic primary off");
            Assert(!offLoaded.Conflict && !offLoaded.Warning && offLoaded.Info,
                "Off cannot conflict with Sidearms");
            Assert(!offLoaded.SidearmsOwnsPrimary && !offLoaded.OrderedWorkOwnsPrimary,
                "Off does not yield ownership to Sidearms");

            // Secondary + Sidearms not loaded: Ordered Work acts normally.
            PrimaryControlState secondary = PrimaryControlRules.Resolve(
                PrimaryControlMode.Secondary, false);
            Assert(secondary.Mode == PrimaryControlMode.Secondary
                    && secondary.Owner == PrimaryControlOwner.OrderedWork,
                "Secondary without Sidearms resolves to Ordered Work");
            Assert(secondary.OrderedWorkOwnsPrimary && secondary.AllowAutomaticPrimary,
                "Secondary without Sidearms lets Ordered Work plan primary");
            Assert(!secondary.Conflict && !secondary.Warning && !secondary.Info,
                "Secondary without Sidearms is the normal unremarkable state");
            Assert(!secondary.SidearmsOwnsPrimary,
                "Sidearms does not own the hand when it is not loaded");

            // Secondary + Sidearms loaded: Sidearms owns primary choice.
            PrimaryControlState secondaryLoaded = PrimaryControlRules.Resolve(
                PrimaryControlMode.Secondary, true);
            Assert(secondaryLoaded.Mode == PrimaryControlMode.Secondary
                    && secondaryLoaded.Owner == PrimaryControlOwner.Sidearms,
                "Secondary with Sidearms loaded yields to Sidearms");
            Assert(secondaryLoaded.SidearmsOwnsPrimary
                    && !secondaryLoaded.OrderedWorkOwnsPrimary,
                "Sidearms owns the primary choice in Secondary mode");
            Assert(!secondaryLoaded.AllowAutomaticPrimary,
                "Secondary with Sidearms disables Ordered Work automatic primary");
            Assert(!secondaryLoaded.Conflict && !secondaryLoaded.Warning
                    && secondaryLoaded.Info,
                "Secondary with Sidearms is informational, not a conflict");

            // Primary + Sidearms not loaded: Ordered Work normal.
            PrimaryControlState primary = PrimaryControlRules.Resolve(
                PrimaryControlMode.Primary, false);
            Assert(primary.Mode == PrimaryControlMode.Primary
                    && primary.Owner == PrimaryControlOwner.OrderedWork,
                "Primary without Sidearms resolves to Ordered Work");
            Assert(primary.OrderedWorkOwnsPrimary && primary.AllowAutomaticPrimary,
                "Primary without Sidearms lets Ordered Work plan primary");
            Assert(!primary.Conflict && !primary.Warning && !primary.Info,
                "Primary without Sidearms has no conflict or warning");

            // Primary + Sidearms loaded: Ordered Work owns + conflict warning.
            PrimaryControlState primaryLoaded = PrimaryControlRules.Resolve(
                PrimaryControlMode.Primary, true);
            Assert(primaryLoaded.Mode == PrimaryControlMode.Primary
                    && primaryLoaded.Owner == PrimaryControlOwner.OrderedWork,
                "Primary with Sidearms keeps Ordered Work ownership");
            Assert(primaryLoaded.OrderedWorkOwnsPrimary
                    && primaryLoaded.AllowAutomaticPrimary,
                "Primary with Sidearms keeps automatic Ordered Work primary");
            Assert(primaryLoaded.Conflict && primaryLoaded.Warning,
                "Primary with Sidearms loaded raises the conflict warning");
            Assert(!primaryLoaded.Info && !primaryLoaded.SidearmsOwnsPrimary
                    && primaryLoaded.SidearmsLoaded,
                "Primary with Sidearms is a warning, not an info line");
        }

        private static void TestPrimaryControlPlanningGate()
        {
            PrimaryControlState off = PrimaryControlRules.Resolve(
                PrimaryControlMode.Off, false);
            Assert(!off.ShouldPlanPrimary(false),
                "automatic flow skips primary in Off mode");
            Assert(off.ShouldPlanPrimary(true),
                "explicit intent still plans primary in Off mode");

            PrimaryControlState offLoaded = PrimaryControlRules.Resolve(
                PrimaryControlMode.Off, true);
            Assert(!offLoaded.ShouldPlanPrimary(false),
                "automatic flow skips primary in Off mode with Sidearms loaded");
            Assert(offLoaded.ShouldPlanPrimary(true),
                "explicit intent still plans primary in Off mode with Sidearms loaded");

            PrimaryControlState secondary = PrimaryControlRules.Resolve(
                PrimaryControlMode.Secondary, false);
            Assert(secondary.ShouldPlanPrimary(false),
                "automatic flow plans primary in Secondary mode without Sidearms");
            Assert(secondary.ShouldPlanPrimary(true),
                "explicit intent plans primary in Secondary mode without Sidearms");

            PrimaryControlState secondaryLoaded = PrimaryControlRules.Resolve(
                PrimaryControlMode.Secondary, true);
            Assert(!secondaryLoaded.ShouldPlanPrimary(false),
                "automatic flow yields primary to Sidearms in Secondary mode");
            Assert(!secondaryLoaded.ShouldPlanPrimary(true),
                "explicit intent still yields primary to Sidearms in Secondary mode");

            PrimaryControlState primary = PrimaryControlRules.Resolve(
                PrimaryControlMode.Primary, false);
            Assert(primary.ShouldPlanPrimary(false) && primary.ShouldPlanPrimary(true),
                "Primary mode plans primary automatically and explicitly without Sidearms");

            PrimaryControlState primaryLoaded = PrimaryControlRules.Resolve(
                PrimaryControlMode.Primary, true);
            Assert(primaryLoaded.ShouldPlanPrimary(false),
                "automatic flow plans primary in Primary mode with Sidearms loaded");
            Assert(primaryLoaded.ShouldPlanPrimary(true),
                "explicit intent plans primary in Primary mode with Sidearms loaded");
        }

        private static void TestHuntingWeaponModeRules()
        {
            AssertEqual(0, (int)HuntingWeaponMode.Vanilla);
            AssertEqual(1, (int)HuntingWeaponMode.SearchRanged);
            AssertEqual(2, (int)HuntingWeaponMode.MeleeFallback);
            Assert(HuntingStateRules.MigrateLegacyMode(true)
                    == HuntingWeaponMode.MeleeFallback,
                "legacy melee/unarmed hunting on migrates to MeleeFallback");
            Assert(HuntingStateRules.MigrateLegacyMode(false)
                    == HuntingWeaponMode.SearchRanged,
                "legacy melee/unarmed hunting off migrates to SearchRanged");
            Assert(HuntingStateRules.NormalizeMode((int)HuntingWeaponMode.Vanilla)
                    == HuntingWeaponMode.Vanilla,
                "normalize keeps Vanilla");
            Assert(HuntingStateRules.NormalizeMode((int)HuntingWeaponMode.SearchRanged)
                    == HuntingWeaponMode.SearchRanged,
                "normalize keeps SearchRanged");
            Assert(HuntingStateRules.NormalizeMode((int)HuntingWeaponMode.MeleeFallback)
                    == HuntingWeaponMode.MeleeFallback,
                "normalize keeps MeleeFallback");
            Assert(HuntingStateRules.NormalizeMode(-1)
                    == HuntingWeaponMode.SearchRanged,
                "negative persisted hunting mode defaults to SearchRanged");
            Assert(HuntingStateRules.NormalizeMode(99)
                    == HuntingWeaponMode.SearchRanged,
                "unknown persisted hunting mode defaults to SearchRanged");
            Assert(HuntingStateRules.IsHuntingWorkType("Hunting"),
                "Hunting work type name is recognized");
            Assert(!HuntingStateRules.IsHuntingWorkType("Cook"),
                "another work type is not hunting");
            Assert(HuntingStateRules.IsHuntingJob("Hunting", "Hunt")
                    && HuntingStateRules.IsHuntingJob(null, "Hunt")
                    && HuntingStateRules.IsHuntingJob("Hunting", null),
                "hunt jobs are recognized by work type or job def name");
            Assert(!HuntingStateRules.IsHuntingJob("Cook", "Cook"),
                "non-hunting jobs are ignored");
        }

        private static void TestHuntingWeaponSuitability()
        {
            HuntingWeaponMetadata rifle = new HuntingWeaponMetadata(true, true, 25f,
                false, false, false, false, false, false);
            Assert(HuntingWeaponRules.IsUsableRangedHuntingWeapon(rifle),
                "a normal ranged weapon with a damaging projectile is usable");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(false, true, 25f,
                        false, false, false, false, false, false)),
                "melee or non-ranged weapons are rejected");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(true, false, 25f,
                        false, false, false, false, false, false)),
                "ranged weapons without a projectile are rejected");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(true, true, 0f,
                        false, false, false, false, false, false)),
                "weapons without effective range are rejected");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(true, true, 25f,
                        true, false, false, false, false, false)),
                "explosive weapons are rejected");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(true, true, 25f,
                        false, true, false, false, false, false)),
                "throwable grenades are rejected");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(true, true, 25f,
                        false, false, true, false, false, false)),
                "launchers are rejected");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(true, true, 25f,
                        false, false, false, true, false, false)),
                "single-use weapons are rejected");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(true, true, 25f,
                        false, false, false, false, true, false)),
                "reloadable weapons are rejected conservatively");
            Assert(!HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    new HuntingWeaponMetadata(true, true, 25f,
                        false, false, false, false, false, true)),
                "conditional or effect weapons are rejected conservatively");
        }

        private static void TestHuntingWeaponSelection()
        {
            HuntingWeaponMetadata longRange = new HuntingWeaponMetadata(true, true, 30f,
                false, false, false, false, false, false);
            HuntingWeaponMetadata midRange = new HuntingWeaponMetadata(true, true, 20f,
                false, false, false, false, false, false);
            HuntingWeaponMetadata special = new HuntingWeaponMetadata(true, true, 50f,
                true, false, false, false, false, false);
            List<HuntingWeaponCandidate> candidates = new List<HuntingWeaponCandidate>
            {
                new HuntingWeaponCandidate("Rifle", midRange, 10f, 2),
                new HuntingWeaponCandidate("Grenade", special, 100f, 5),
                new HuntingWeaponCandidate("Sniper", longRange, 1f, 1)
            };
            Assert(HuntingWeaponRules.SelectBest(candidates)?.DefName == "Sniper",
                "SelectBest alias returns the greatest-range candidate");
            Assert(HuntingWeaponRules.SelectBest(null) == null,
                "SelectBest returns null for null candidates");
            Assert(HuntingWeaponRules.TrySelectBest(candidates, out HuntingWeaponCandidate best),
                "selection finds a usable ranged weapon");
            AssertEqual("Sniper", best.DefName);
            Assert(!HuntingWeaponRules.TrySelectBest(new[]
                {
                    new HuntingWeaponCandidate("Grenade", special, 100f, 5)
                }, out _),
                "selection rejects a set with only unusable weapons");
            Assert(!HuntingWeaponRules.TrySelectBest(null, out _),
                "selection tolerates null candidates");

            List<HuntingWeaponCandidate> sameRange = new List<HuntingWeaponCandidate>
            {
                new HuntingWeaponCandidate("Low", longRange, 4f, 5),
                new HuntingWeaponCandidate("High", longRange, 9f, 1)
            };
            Assert(HuntingWeaponRules.TrySelectBest(sameRange, out HuntingWeaponCandidate scoreBest),
                "same range still selects a candidate");
            AssertEqual("High", scoreBest.DefName);

            List<HuntingWeaponCandidate> sameRangeAndScore = new List<HuntingWeaponCandidate>
            {
                new HuntingWeaponCandidate("Normal", longRange, 9f, 2),
                new HuntingWeaponCandidate("Masterwork", longRange, 9f, 5)
            };
            Assert(HuntingWeaponRules.TrySelectBest(sameRangeAndScore, out HuntingWeaponCandidate qualityBest),
                "same range and score still selects a candidate");
            AssertEqual("Masterwork", qualityBest.DefName);
        }

        private static void TestHuntingStateRules()
        {
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.Vanilla, false, true, false)
                    == HuntingDecision.Vanilla,
                "Vanilla never fetches a hunting weapon");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.Vanilla, true, false, false)
                    == HuntingDecision.Vanilla,
                "Vanilla keeps vanilla behavior even when armed");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.SearchRanged, true, false, false)
                    == HuntingDecision.ContinueNormal,
                "an already equipped usable ranged weapon continues normal planning");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.MeleeFallback, true, true, false)
                    == HuntingDecision.ContinueNormal,
                "MeleeFallback also keeps an already equipped usable ranged weapon");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.SearchRanged, false, true, false)
                    == HuntingDecision.EquipRanged,
                "SearchRanged equips a found valid ranged weapon");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.MeleeFallback, false, true, false)
                    == HuntingDecision.EquipRanged,
                "MeleeFallback equips a found valid ranged weapon first");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.SearchRanged, false, false, false)
                    == HuntingDecision.CancelHunt,
                "SearchRanged cancels the hunt when no valid ranged weapon exists");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.MeleeFallback, false, false, false)
                    == HuntingDecision.AllowMeleeFallback,
                "MeleeFallback allows melee or unarmed hunting when no ranged weapon exists");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.SearchRanged, false, false, true)
                    == HuntingDecision.AllowForcedHunt,
                "a forced hunt is respected in SearchRanged without a ranged weapon");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.MeleeFallback, false, false, true)
                    == HuntingDecision.AllowForcedHunt,
                "a forced hunt is respected in MeleeFallback without a ranged weapon");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.SearchRanged, false, true, true)
                    == HuntingDecision.EquipRanged,
                "a forced hunt equips a found ranged weapon first");
            Assert(HuntingStateRules.Decide(HuntingWeaponMode.SearchRanged, true, false, true)
                    == HuntingDecision.ContinueNormal,
                "a forced hunt with usable ranged continues normal planning");
        }

        private static void TestHuntingBackoffRules()
        {
            AssertEqual(700, HuntingStateRules.BackoffUntil(100, 600));
            AssertEqual(100, HuntingStateRules.BackoffUntil(100, -5));
            Assert(HuntingStateRules.IsBackoffActive(100, 700),
                "backoff is active before its deadline");
            Assert(!HuntingStateRules.IsBackoffActive(700, 700),
                "backoff expires at its deadline");
            Assert(HuntingStateRules.IsBackoffCovered("hunt-a|w-1", "hunt-a|w-1", 100, 700),
                "same hunt and weapon signature stays covered during backoff");
            Assert(!HuntingStateRules.IsBackoffCovered("hunt-a|w-1", "hunt-b|w-1", 100, 700),
                "a new hunt designation clears the backoff");
            Assert(!HuntingStateRules.IsBackoffCovered("hunt-a|w-1", "hunt-a|w-2", 100, 700),
                "a weapon availability change clears the backoff");
            Assert(!HuntingStateRules.IsBackoffCovered("hunt-a|w-1", "hunt-a|w-1", 700, 700),
                "backoff expires for the same signature");
            Assert(HuntingStateRules.IsThrottled(100, 200, 300),
                "negative search is throttled inside its interval");
            Assert(!HuntingStateRules.IsThrottled(100, 400, 300),
                "negative search throttle expires at its interval");
            Assert(!HuntingStateRules.IsThrottled(-1, 100, 300),
                "no negative search tick means not throttled");
            Assert(HuntingStateRules.IsNegativeSearchThrottled("sig", "sig", 100, 200, 300),
                "same signature inside the negative search throttle skips scanning");
            Assert(!HuntingStateRules.IsNegativeSearchThrottled("sig", "other", 100, 200, 300),
                "a changed signature bypasses the negative search throttle");
            Assert(!HuntingStateRules.IsNegativeSearchThrottled(null, "sig", 100, 200, 300),
                "missing negative signature never throttles");
            AssertEqual("hunt|weapons", HuntingStateRules.AttemptSignature("hunt", "weapons"));
            AssertEqual("|weapons", HuntingStateRules.AttemptSignature(null, "weapons"));
            Assert(HuntingStateRules.ShouldSearch(false, false),
                "search runs when neither backoff nor throttle is active");
            Assert(!HuntingStateRules.ShouldSearch(true, false),
                "backoff blocks searching");
            Assert(!HuntingStateRules.ShouldSearch(false, true),
                "negative throttle blocks searching");
        }

        private static void TestPrimaryControlLegacyMigration()
        {
            Assert(PrimaryControlRules.MigrateLegacyMode(false, true)
                    == PrimaryControlMode.Off,
                "legacy auto off migrates to Off even with defer on");
            Assert(PrimaryControlRules.MigrateLegacyMode(false, false)
                    == PrimaryControlMode.Off,
                "legacy auto off migrates to Off");
            Assert(PrimaryControlRules.MigrateLegacyMode(true, true)
                    == PrimaryControlMode.Secondary,
                "legacy auto on + defer on migrates to Secondary");
            Assert(PrimaryControlRules.MigrateLegacyMode(true, false)
                    == PrimaryControlMode.Primary,
                "legacy auto on + defer off migrates to Primary");
            Assert(PrimaryControlRules.NormalizeMode((int)PrimaryControlMode.Off)
                    == PrimaryControlMode.Off,
                "normalize keeps Off");
            Assert(PrimaryControlRules.NormalizeMode((int)PrimaryControlMode.Secondary)
                    == PrimaryControlMode.Secondary,
                "normalize keeps Secondary");
            Assert(PrimaryControlRules.NormalizeMode((int)PrimaryControlMode.Primary)
                    == PrimaryControlMode.Primary,
                "normalize keeps Primary");
            Assert(PrimaryControlRules.NormalizeMode(99)
                    == PrimaryControlMode.Secondary,
                "unknown persisted mode falls back to Secondary");
        }

        private static void TestEquipmentJobDefStoreFlags()
        {
            string[] wearDefs =
            {
                EquipmentJobDefs.WearFromInventoryDrop,
                EquipmentJobDefs.WearFromInventoryStore,
                EquipmentJobDefs.WearFromGroundDrop,
                EquipmentJobDefs.WearFromGroundStore,
                EquipmentJobDefs.WearFromOutfitStandDrop,
                EquipmentJobDefs.WearFromOutfitStandStore
            };
            foreach (string defName in wearDefs)
            {
                bool expectStore = defName.EndsWith("_Store", StringComparison.Ordinal);
                Assert(EquipmentJobDefs.IsStoreDefName(defName) == expectStore,
                    "store flag follows the _Store suffix for " + defName);
            }
            Assert(!EquipmentJobDefs.IsStoreDefName(null), "null def name is not a store");
            Assert(!EquipmentJobDefs.IsStoreDefName("OrderedWork_RemoveAllWorn_Store"),
                "remove-all-worn is not a replaced-apparel store");
        }

        private static void TestEquipmentEditorContextStartsEmpty()
        {
            EquipmentEditorContext context = new EquipmentEditorContext();
            Assert(context.Kind == EquipmentEditorContextKind.None, "starts with no context");
            Assert(context.GlobalEntryKey == null, "starts without a global entry");
            Assert(context.AddedGlobal, "starts in the global added scope");
            Assert(!context.IsCell && !context.IsWeapon && !context.IsInventory, "no exclusive flag is active");
        }

        private static void TestEquipmentEditorContextCellClearsPickers()
        {
            EquipmentEditorContext context = new EquipmentEditorContext();
            context.SelectWeapon("Rifle");
            Assert(context.IsWeapon, "weapon context active");

            context.SelectCell(true);
            Assert(context.IsCell, "cell takes over the context");
            Assert(context.GlobalEntryKey == null, "cell selection clears the stale global entry");
            Assert(!context.AddedGlobal, "cell selection switches added to local");
            Assert(!context.IsWeapon, "cell selection clears the weapon picker");

            context.SelectInventory("Meal");
            Assert(context.IsInventory, "inventory context active");

            context.SelectCell(true);
            Assert(context.IsCell && !context.IsInventory, "selecting a cell clears the inventory context");

            context.SelectCell(false);
            Assert(context.Kind == EquipmentEditorContextKind.None, "empty cell selection returns to no context");
            Assert(context.GlobalEntryKey == null, "empty cell selection clears the global entry");
            Assert(context.AddedGlobal, "empty cell selection returns added to global");
            Assert(!context.IsInventory, "empty cell selection clears the inventory picker");
        }

        private static void TestEquipmentEditorContextModesExclusive()
        {
            EquipmentEditorContext context = new EquipmentEditorContext();
            context.SelectWeapon("Rifle");
            context.SelectInventory("Meal");
            Assert(context.IsInventory && !context.IsWeapon, "inventory replaces weapon");

            context.SelectWeapon("Knife");
            Assert(context.IsWeapon && !context.IsInventory, "weapon replaces inventory");
            Assert(context.GlobalEntryKey == "Knife", "weapon keeps its entry key");

            context.SelectGlobalEntry(EquipmentEditorContextKind.Cell, null);
            Assert(context.IsCell && !context.IsWeapon && !context.IsInventory, "global cell entry selects the cell context");
            Assert(context.GlobalEntryKey == null, "global cell entry has no global key");

            context.SelectGlobalEntry(EquipmentEditorContextKind.Weapon, "Bow");
            Assert(context.IsWeapon && context.GlobalEntryKey == "Bow", "global weapon entry keeps its key");

            context.SelectGlobalEntry(EquipmentEditorContextKind.Inventory, "Food");
            Assert(context.IsInventory && context.GlobalEntryKey == "Food", "global inventory entry keeps its key");
        }

        private static void TestEquipmentEditorContextTogglesAndReset()
        {
            EquipmentEditorContext context = new EquipmentEditorContext();
            Assert(context.ToggleWeapon("Rifle"), "toggle weapon turns the picker on");
            Assert(context.IsWeapon && context.GlobalEntryKey == "Rifle" && !context.AddedGlobal, "weapon toggle state");
            Assert(!context.ToggleWeapon("Ignored"), "toggle weapon turns the picker off");
            Assert(context.Kind == EquipmentEditorContextKind.None && context.GlobalEntryKey == null && context.AddedGlobal,
                "weapon toggle off clears the context");

            Assert(context.ToggleInventory(), "toggle inventory turns the picker on");
            Assert(context.IsInventory && !context.AddedGlobal && context.GlobalEntryKey == null, "inventory toggle state");
            Assert(!context.ToggleInventory(), "toggle inventory turns the picker off");
            Assert(context.Kind == EquipmentEditorContextKind.None && context.AddedGlobal, "inventory toggle off clears the context");

            context.SelectInventory("Meal");
            context.ResetForTabChange();
            Assert(context.Kind == EquipmentEditorContextKind.None && context.GlobalEntryKey == null,
                "tab change clears the exclusive context");

            context.SelectWeapon("Rifle");
            context.Reset();
            Assert(context.Kind == EquipmentEditorContextKind.None && context.GlobalEntryKey == null && context.AddedGlobal,
                "reset returns to the empty state");
        }

        private static void TestEquipmentWeightCalculatorSumsExpectedGear()
        {
            Dictionary<string, float> masses = new Dictionary<string, float>(StringComparer.Ordinal)
            {
                { "Duster", 2f },
                { "Parka", 99f },
                { "Rifle", 3.5f },
                { "Knife", 1f },
                { "Food", 0.5f }
            };

            float total = EquipmentWeightCalculator.ExpectedWeight(
                new[] { "Duster" },
                "Rifle",
                new List<InventoryGroup> { Group("food", 4, false, "Food") },
                name => masses.TryGetValue(name, out float mass) ? mass : 0f);

            Assert(Math.Abs(total - 7.5f) < 0.001f,
                "effective apparel, first weapon and inventory expected count must sum to 7.5");
        }

        private static void TestEquipmentWeightCalculatorIgnoresUnknown()
        {
            Assert(Math.Abs(EquipmentWeightCalculator.ExpectedWeight(
                Array.Empty<string>(), null, null, _ => 0f)) < 0.001f, "empty gear is zero");
            Assert(Math.Abs(EquipmentWeightCalculator.ExpectedWeight(
                null, null, null, _ => 1f)) < 0.001f, "null gear is zero");
        }

        private static void TestEquipmentTagSharedCoverage()
        {
            ApparelSlotKey torso = new ApparelSlotKey("Human", "Torso", "Shell");
            EquipmentSet first = new EquipmentSet
            {
                Id = "first",
                Name = "First",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Coat" } } }
                }
            };
            EquipmentSet second = new EquipmentSet
            {
                Id = "second",
                Name = "Second",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Coat" } } }
                }
            };
            EquipmentSelection selection = new EquipmentSelection
            {
                DefName = "Coat", SetId = "first", Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentPlan plan = new EquipmentPlan();
            plan.Selections.Add(selection);
            plan.ByCell[torso] = selection;

            List<EquipmentTagState> states = EquipmentTagAnalysis.Analyze(
                new[] { first, second }, plan);
            Assert(states[0].Status == EquipmentTagStatus.Complete, "owner is complete");
            AssertEqual(1, states[0].OwnerCells);
            AssertEqual(0, states[0].SharedCells);
            Assert(states[1].Status == EquipmentTagStatus.Complete, "shared tag is complete");
            AssertEqual(0, states[1].OwnerCells);
            AssertEqual(1, states[1].SharedCells);
        }
        private static void TestEquipmentTagForeignSelection()
        {
            ApparelSlotKey torso = new ApparelSlotKey("Human", "Torso", "Shell");
            EquipmentSet tag = new EquipmentSet
            {
                Id = "tag",
                Name = "Tag",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Coat" } } }
                }
            };
            EquipmentSelection foreign = new EquipmentSelection
            {
                DefName = "Armor", SetId = "other", Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentPlan plan = new EquipmentPlan();
            plan.Selections.Add(foreign);
            plan.ByCell[torso] = foreign;
            List<EquipmentTagState> states = EquipmentTagAnalysis.Analyze(
                new[] { tag }, plan, new Dictionary<ApparelSlotKey, string>());
            Assert(states[0].Status == EquipmentTagStatus.Inactive,
                "a different Def in the same cell is not pending for this tag");
        }

        private static void TestEquipmentTagEmergencyPaused()
        {
            ApparelSlotKey torso = new ApparelSlotKey("Human", "Torso", "Shell");
            EquipmentSet tag = new EquipmentSet
            {
                Id = "emergency",
                Name = "Emergency",
                Role = EquipmentSetRole.Emergency,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Coat" } } }
                }
            };
            EquipmentSelection selection = new EquipmentSelection
            {
                DefName = "Coat", SetId = "emergency", Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentPlan plan = new EquipmentPlan();
            plan.Selections.Add(selection);
            plan.ByCell[torso] = selection;
            List<EquipmentTagState> states = EquipmentTagAnalysis.Analyze(
                new[] { tag }, plan, new Dictionary<ApparelSlotKey, string>(), false);
            Assert(states[0].Status == EquipmentTagStatus.Paused, "inactive emergency is paused");
            states = EquipmentTagAnalysis.Analyze(
                new[] { tag }, plan, new Dictionary<ApparelSlotKey, string>(), true);
            Assert(states[0].Status == EquipmentTagStatus.Pending, "drafted emergency is pending");

            EquipmentPlan empty = new EquipmentPlan();
            states = EquipmentTagAnalysis.Analyze(
                new[] { tag }, empty, new Dictionary<ApparelSlotKey, string>(), false);
            Assert(states[0].Status == EquipmentTagStatus.Paused, "inactive emergency is paused");
            states = EquipmentTagAnalysis.Analyze(
                new[] { tag }, empty, new Dictionary<ApparelSlotKey, string>(), true);
            Assert(states[0].Status == EquipmentTagStatus.Inactive, "active emergency without a plan is inactive");

            EquipmentSet emptyTag = new EquipmentSet
            {
                Id = "empty",
                Name = "Empty",
                Role = EquipmentSetRole.Emergency,
                Cells = new List<CellRule>()
            };
            states = EquipmentTagAnalysis.Analyze(
                new[] { emptyTag }, empty, new Dictionary<ApparelSlotKey, string>(), false);
            Assert(states[0].Status == EquipmentTagStatus.Inactive, "emergency without pieces stays inactive");

            EquipmentSelection mandatory = new EquipmentSelection
            {
                DefName = "Armor", SetId = "mandatory",
                Source = EquipmentSelectionSource.Mandatory,
                Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentPlan blocked = new EquipmentPlan();
            blocked.Selections.Add(mandatory);
            blocked.ByCell[torso] = mandatory;
            EquipmentSet mandatorySet = new EquipmentSet
            {
                Id = "mandatory", Name = "Mandatory", Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Armor" } } }
                }
            };
            states = EquipmentTagAnalysis.Analyze(
                new[] { mandatorySet, tag }, blocked,
                new Dictionary<ApparelSlotKey, string>(), false);
            Assert(states[1].Status == EquipmentTagStatus.Inactive,
                "paused must not claim cells blocked by a higher function");
        }
        private static void TestEquipmentTagPending()
        {
            ApparelSlotKey torso = new ApparelSlotKey("Human", "Torso", "Shell");
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            EquipmentSet tag = new EquipmentSet
            {
                Id = "tag",
                Name = "Tag",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Coat" } } },
                    new CellRule { Cell = head, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Helmet" } } }
                }
            };
            EquipmentPlan plan = new EquipmentPlan();
            EquipmentSelection coat = new EquipmentSelection
            {
                DefName = "Coat", SetId = "tag", Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentSelection helmet = new EquipmentSelection
            {
                DefName = "Helmet", SetId = "tag", Cells = new List<ApparelSlotKey> { head }
            };
            plan.Selections.Add(coat);
            plan.Selections.Add(helmet);
            plan.ByCell[torso] = coat;
            plan.ByCell[head] = helmet;

            Dictionary<ApparelSlotKey, string> worn =
                new Dictionary<ApparelSlotKey, string>();
            List<EquipmentTagState> states = EquipmentTagAnalysis.Analyze(
                new[] { tag }, plan, worn);
            Assert(states[0].Status == EquipmentTagStatus.Pending, "planned but unworn is pending");
            AssertEqual(0, states[0].WornCells);
            AssertEqual(2, states[0].PendingCells);

            worn[torso] = "Coat";
            states = EquipmentTagAnalysis.Analyze(new[] { tag }, plan, worn);
            Assert(states[0].Status == EquipmentTagStatus.Pending, "one worn and one missing is pending");
            AssertEqual(1, states[0].WornCells);
            AssertEqual(1, states[0].PendingCells);

            worn[head] = "Helmet";
            states = EquipmentTagAnalysis.Analyze(new[] { tag }, plan, worn);
            Assert(states[0].Status == EquipmentTagStatus.Complete, "both worn is complete");

            EquipmentSet alternatives = new EquipmentSet
            {
                Id = "alt",
                Name = "Alternatives",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                    {
                        new CellAlternative { DefName = "Coat" },
                        new CellAlternative { DefName = "Vest", Priority = 1 }
                    } }
                }
            };
            EquipmentSelection plannedCoat = new EquipmentSelection
            {
                DefName = "Coat", SetId = "alt", Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentPlan alternativePlan = new EquipmentPlan();
            alternativePlan.Selections.Add(plannedCoat);
            alternativePlan.ByCell[torso] = plannedCoat;
            Dictionary<ApparelSlotKey, string> lowerWorn =
                new Dictionary<ApparelSlotKey, string> { [torso] = "Vest" };
            states = EquipmentTagAnalysis.Analyze(new[] { alternatives },
                alternativePlan, lowerWorn);
            Assert(states[0].Status == EquipmentTagStatus.Pending,
                "a lower worn alternative is pending, not complete");

            EquipmentSelection forcedCoat = new EquipmentSelection
            {
                DefName = "Coat",
                Source = EquipmentSelectionSource.Forced,
                Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentPlan forcedPlan = new EquipmentPlan();
            forcedPlan.Selections.Add(forcedCoat);
            forcedPlan.ByCell[torso] = forcedCoat;
            states = EquipmentTagAnalysis.Analyze(new[] { tag }, forcedPlan,
                new Dictionary<ApparelSlotKey, string>());
            Assert(states[0].Status == EquipmentTagStatus.Contributing,
                "forced alternative contributes without being worn");
            AssertEqual(1, states[0].ForcedCells);
            AssertEqual(0, states[0].PendingCells);
        }
        private static void TestEquipmentPrimaryCoverageActual()
        {
            EquipmentSet tag = new EquipmentSet
            {
                Id = "tag",
                Name = "Tag",
                Role = EquipmentSetRole.Mandatory,
                Inventory = new List<InventoryGroup>
                {
                    Group("hand", 1, true, "Rifle", "Shotgun")
                }
            };
            EquipmentPlan plan = new EquipmentPlan
            {
                PrimaryOwnerSetId = "tag",
                PrimaryEquipmentDefName = "Rifle"
            };
            List<EquipmentTagState> states = EquipmentTagAnalysis.Analyze(
                new[] { tag }, plan, null, true, "Rifle");
            Assert(states[0].PrimaryCoverage == EquipmentTagCoverage.Complete,
                "planned and equipped primary is complete");
            states = EquipmentTagAnalysis.Analyze(new[] { tag }, plan, null, true, "Shotgun");
            Assert(states[0].PrimaryCoverage == EquipmentTagCoverage.Pending,
                "different listed primary is pending");
            states = EquipmentTagAnalysis.Analyze(new[] { tag }, plan, null, true, null);
            Assert(states[0].PrimaryCoverage == EquipmentTagCoverage.Pending,
                "planned primary is pending until equipped");
        }
        private static void TestEquipmentInventoryPlanMath()
        {
            InventoryPlanEntry entry = new InventoryPlanEntry
            {
                DefName = "Meal",
                FromSets = 2,
                Delta = 1,
                Target = 3,
                Carried = 1,
                Equipped = 1
            };
            Assert(entry.HasDemand, "sets and override create demand");
            AssertEqual(2, entry.Available);
            AssertEqual(1, entry.Missing);

            InventoryPlanEntry forbidden = new InventoryPlanEntry
            {
                DefName = "Meal",
                Forbidden = true,
                Target = 0
            };
            Assert(forbidden.HasDemand, "forbidden row remains visible");
            AssertEqual(0, forbidden.Missing);
        }

        private static void TestEquipmentInventoryPlanEquipped()
        {
            InventoryPlanEntry entry = new InventoryPlanEntry
            {
                DefName = "Rifle",
                Target = 1,
                Equipped = 1
            };
            Assert(!entry.HasDemand, "equipped alone is a ghost, not demand");
            AssertEqual(1, entry.Available);
            AssertEqual(0, entry.Missing);

            entry.FromSets = 3;
            entry.Target = 3;
            AssertEqual(2, entry.Missing);
        }
        private static void TestEquipmentTagStatus()
        {
            ApparelSlotKey torso = new ApparelSlotKey("Human", "Torso", "Shell");
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            EquipmentSet tag = new EquipmentSet
            {
                Id = "tag",
                Name = "Tag",
                Role = EquipmentSetRole.Mandatory,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Coat" } } },
                    new CellRule { Cell = head, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Helmet" } } }
                }
            };
            EquipmentPlan plan = new EquipmentPlan();
            EquipmentSelection coat = new EquipmentSelection
            {
                DefName = "Coat", SetId = "tag", Cells = new List<ApparelSlotKey> { torso }
            };
            plan.Selections.Add(coat);
            plan.ByCell[torso] = coat;

            List<EquipmentTagState> states = EquipmentTagAnalysis.Analyze(new[] { tag }, plan);
            AssertEqual(1, states.Count);
            Assert(states[0].Status == EquipmentTagStatus.Contributing, "one of two cells is contributing");
            AssertEqual(2, states[0].DesiredCells);
            AssertEqual(1, states[0].FilledCells);

            EquipmentSelection helmet = new EquipmentSelection
            {
                DefName = "Helmet", SetId = "tag", Cells = new List<ApparelSlotKey> { head }
            };
            plan.Selections.Add(helmet);
            plan.ByCell[head] = helmet;
            states = EquipmentTagAnalysis.Analyze(new[] { tag }, plan);
            Assert(states[0].Status == EquipmentTagStatus.Complete, "both cells complete the tag");

            plan.Selections.Clear();
            plan.ByCell.Clear();
            states = EquipmentTagAnalysis.Analyze(new[] { tag }, plan);
            Assert(states[0].Status == EquipmentTagStatus.Inactive, "no cells is inactive");
        }

        private static void TestEquipmentTagStatusHigherLayer()
        {
            ApparelSlotKey torso = new ApparelSlotKey("Human", "Torso", "Shell");
            EquipmentSet lower = new EquipmentSet
            {
                Id = "lower",
                Name = "Lower",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    new CellRule { Cell = torso, Alternatives = new List<CellAlternative>
                        { new CellAlternative { DefName = "Coat" } } }
                }
            };
            EquipmentSelection higher = new EquipmentSelection
            {
                DefName = "Armor", SetId = "higher", Cells = new List<ApparelSlotKey> { torso }
            };
            EquipmentPlan plan = new EquipmentPlan();
            plan.Selections.Add(higher);
            plan.ByCell[torso] = higher;

            List<EquipmentTagState> states = EquipmentTagAnalysis.Analyze(new[] { lower }, plan);
            Assert(states[0].Status == EquipmentTagStatus.Inactive,
                "a higher tag's cell does not complete a lower tag");
        }
        private static void TestInventoryGroupNormalize()
        {
            EquipmentSet set = new EquipmentSet
            {
                Inventory = new List<InventoryGroup>
                {
                    Group("g1", 2, false, "Food", "Food", "Meds"),
                    Group("g2", 3, false, "Food", "Drug"),
                    Group("g3", 1, false, ""),
                    Group("g4", 1, false, "Food")
                }
            };

            set.Normalize();

            AssertEqual(2, set.Inventory.Count);
            AssertSequence(new[] { "Food", "Meds" },
                set.Inventory[0].Alternatives.Select(alternative => alternative.DefName));
            AssertSequence(new[] { "Food", "Meds" },
                set.Inventory[0].Alternatives.OrderBy(alternative => alternative.Priority)
                    .Select(alternative => alternative.DefName));
            AssertEqual(0, set.Inventory[0].Alternatives[0].Priority);
            AssertEqual(1, set.Inventory[0].Alternatives[1].Priority);
            Assert(set.Inventory[1].Id == "g2", "second group keeps its identity");
            AssertSequence(new[] { "Drug" },
                set.Inventory[1].Alternatives.Select(alternative => alternative.DefName));
        }

        private static void TestInventoryGroupHandMark()
        {
            EquipmentInventoryRules.IsHandEquippable = defName =>
                defName == "Rifle" || defName == "Knife" || defName == "Bow";
            try
            {
                EquipmentSet set = new EquipmentSet
                {
                    Inventory = new List<InventoryGroup>
                    {
                        Group("bad", 1, true, "Food"),
                        Group("good", 1, true, "Rifle", "Knife"),
                        Group("extra", 1, true, "Bow")
                    }
                };

                set.Normalize();

                AssertEqual(3, set.Inventory.Count);
                Assert(!set.Inventory[0].EquipInHand, "non-equippable hand group loses the mark");
                Assert(set.Inventory[1].EquipInHand, "first valid hand group keeps the mark");
                Assert(!set.Inventory[2].EquipInHand, "only one hand group survives");

                EquipmentSet scratch = new EquipmentSet();
                InventoryGroup food = new InventoryGroup
                {
                    Id = "food",
                    Count = 1,
                    Alternatives = new List<InventoryAlternative>
                    {
                        new InventoryAlternative { DefName = "Food" }
                    }
                };
                scratch.Inventory.Add(food);
                Assert(!EquipmentSetEditing.SetEquipInHand(scratch, food, true),
                    "toggling hand mark on non-equippable group is blocked");
            }
            finally
            {
                EquipmentInventoryRules.IsHandEquippable = _ => true;
            }
        }

        private static void TestInventoryGroupOrMath()
        {
            List<InventoryAlternativeState> alternatives = new List<InventoryAlternativeState>
            {
                new InventoryAlternativeState { DefName = "Food", Priority = 0, Active = true, Carried = 2, Equipped = 1 },
                new InventoryAlternativeState { DefName = "Meds", Priority = 1, Active = true, Carried = 1 },
                new InventoryAlternativeState { DefName = "Drug", Priority = 2, Active = false, Carried = 9 }
            };

            AssertEqual(5, EquipmentInventoryRules.Demand(5, 0));
            AssertEqual(4, EquipmentInventoryRules.Available(alternatives));
            AssertEqual(1, EquipmentInventoryRules.Missing(5, 4));
            AssertEqual(0, EquipmentInventoryRules.Missing(4, 4));
            AssertEqual(0, EquipmentInventoryRules.Demand(2, -5));

            InventoryPlanEntry entry = new InventoryPlanEntry
            {
                GroupId = "g",
                Count = 5,
                FromSets = 5,
                Target = 5,
                Carried = 3,
                Equipped = 1,
                Alternatives = alternatives
            };
            AssertEqual(4, entry.Available);
            AssertEqual(1, entry.Missing);
        }

        private static void TestInventoryGroupDuplicateClaim()
        {
            EquipmentSet first = new EquipmentSet
            {
                Id = "first",
                Role = EquipmentSetRole.Mandatory,
                Inventory = new List<InventoryGroup>
                {
                    Group("a", 1, false, "Food", "Meds")
                }
            };
            EquipmentSet second = new EquipmentSet
            {
                Id = "second",
                Role = EquipmentSetRole.Principal,
                Inventory = new List<InventoryGroup>
                {
                    Group("b", 2, false, "Meds"),
                    Group("c", 1, false, "Meds", "Water")
                }
            };

            EquipmentPlan plan = EquipmentResolver.Resolve(Context(
                new[] { first, second }, Array.Empty<string>(),
                new Dictionary<string, ApparelFootprint>(StringComparer.Ordinal)));

            AssertEqual(3, plan.InventoryEntries.Count);
            Assert(plan.InventoryEntries[0].Alternatives.All(alternative => alternative.Active),
                "first group keeps its alternatives");
            Assert(plan.InventoryEntries[1].Deactivated, "group left without active alternative is deactivated");
            Assert(!plan.InventoryEntries[1].Alternatives[0].Active,
                "duplicate def is deactivated but kept");
            AssertEqual(1, plan.InventoryEntries[1].Alternatives.Count);
            Assert(!plan.InventoryEntries[2].Deactivated, "group with a free alternative stays active");
            Assert(!plan.InventoryEntries[2].Alternatives[0].Active, "claimed def is deactivated");
            Assert(plan.InventoryEntries[2].Alternatives[1].Active, "unclaimed def stays active");
            Assert(plan.InventoryEntries[2].DefName == "Water", "entry label follows the active alternative");
        }

        private static void TestEquipmentSetSchemaTwoJsonRejected()
        {
            string directory = Path.Combine(Path.GetTempPath(), "OrderedWork-EquipmentSetTests", Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(directory);
                string json = "{\n"
                    + "  \"SchemaVersion\": 2,\n"
                    + "  \"Id\": \"legacy2\",\n"
                    + "  \"Name\": \"Legacy v2\",\n"
                    + "  \"PrimaryEquipmentAlternatives\": [\"Rifle\"],\n"
                    + "  \"Inventory\": [{\"DefName\": \"Food\", \"Expected\": 4}],\n"
                    + "  \"ExecutionOrder\": [{\"Kind\": 1}, {\"Kind\": 2, \"DefName\": \"Food\"}]\n"
                    + "}";
                File.WriteAllText(store.PathFor("legacy2"), json);

                EquipmentSet? loaded = store.TryLoadById("legacy2");
                Assert(loaded == null, "schema 2 legacy JSON is rejected");
                AssertEqual(0, store.LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static void TestInventoryGroupPickPriority()
        {
            InventoryGroup group = Group("g", 2, false, "Food", "Meds", "Drug");

            InventoryAlternative? first = EquipmentInventoryRules.PickAlternative(group,
                defName => defName == "Food" || defName == "Meds");
            Assert(first != null && first.DefName == "Food", "highest local priority wins");
            Assert(EquipmentInventoryRules.PickAlternative(group,
                defName => defName == "Meds")?.DefName == "Meds", "falls back to the next available alternative");
            Assert(EquipmentInventoryRules.PickAlternative(group, _ => false) == null,
                "no available alternative returns null");
        }

        private static void TestInventoryGroupUpgrade()
        {
            InventoryPlanEntry entry = new InventoryPlanEntry
            {
                GroupId = "g",
                Count = 1,
                FromSets = 1,
                Target = 1,
                Alternatives = new List<InventoryAlternativeState>
                {
                    new InventoryAlternativeState { DefName = "Food", Priority = 0, Active = true },
                    new InventoryAlternativeState { DefName = "Meds", Priority = 1, Active = true }
                }
            };

            Assert(EquipmentInventoryRules.PickUpgradeDef(entry, new[] { "Meds" },
                defName => defName == "Food") == "Food",
                "carried worse alternative upgrades to an available better one");
            Assert(EquipmentInventoryRules.PickUpgradeDef(entry, new[] { "Food" },
                defName => true) == null, "best carried alternative does not upgrade");
            Assert(EquipmentInventoryRules.PickUpgradeDef(entry, new[] { "Meds" },
                defName => defName == "Meds") == null, "unavailable better alternative keeps the carried one");
        }

        private static void TestInventoryGroupWeightRange()
        {
            Dictionary<string, float> masses = new Dictionary<string, float>(StringComparer.Ordinal)
            {
                { "Food", 0.5f },
                { "Meal", 1.5f },
                { "Pod", 1.0f }
            };
            List<InventoryGroupWeight> weights = EquipmentWeightCalculator.GroupWeights(
                new List<InventoryGroup> { Group("g", 2, false, "Food", "Meal", "Pod") },
                name => masses.TryGetValue(name, out float mass) ? mass : 0f);

            AssertEqual(1, weights.Count);
            Assert(Math.Abs(weights[0].Min - 1f) < 0.001f, "min is count x lightest alternative");
            Assert(Math.Abs(weights[0].Max - 3f) < 0.001f, "max is count x heaviest alternative");
            Assert(Math.Abs(weights[0].Average - 2f) < 0.001f, "average is count x mean alternative");
        }

        private static void TestEquipmentSetPrimaryClearsOthers()
        {
            EquipmentInventoryRules.IsHandEquippable = defName =>
                defName == "Rifle" || defName == "Knife" || defName == "Bow";
            try
            {
                EquipmentSet set = new EquipmentSet();
                InventoryGroup? rifle = EquipmentSetEditing.AddInventoryGroup(set, "Rifle", 1, true);
                InventoryGroup? bow = EquipmentSetEditing.AddInventoryGroup(set, "Bow", 1);
                InventoryGroup? meds = EquipmentSetEditing.AddInventoryGroup(set, "Meds", 1);
                Assert(rifle != null && bow != null && meds != null, "groups created");
                Assert(!bow!.EquipInHand, "second group is not primary by default");

                Assert(EquipmentSetEditing.SetPrimary(set, bow, true),
                    "set primary changes the mark");
                Assert(bow.EquipInHand, "target group becomes primary");
                Assert(!rifle!.EquipInHand, "previous primary is cleared first");

                Assert(!EquipmentSetEditing.SetPrimary(set, meds!, true),
                    "non-hand-equippable group cannot be primary");
                Assert(bow.EquipInHand && !meds!.EquipInHand,
                    "rejected primary leaves the current primary untouched");

                Assert(EquipmentSetEditing.SetPrimary(set, bow, false),
                    "clearing the primary toggles it off");
                Assert(!bow.EquipInHand, "primary cleared");
                Assert(!EquipmentSetEditing.SetPrimary(set, bow, false),
                    "clearing an unmarked group is a no-op");
            }
            finally
            {
                EquipmentInventoryRules.IsHandEquippable = _ => true;
            }
        }

        private static void TestInventoryGroupEditing()
        {
            EquipmentInventoryRules.IsHandEquippable = defName =>
                defName == "Rifle" || defName == "Knife" || defName == "Bow";
            try
            {
                EquipmentSet set = new EquipmentSet();
                InventoryGroup? food = EquipmentSetEditing.AddInventoryGroup(set, "Food", 2);
                Assert(food != null, "first group created");
                AssertEqual(2, food!.Count);
                Assert(set.ExecutionOrder.Any(entry => entry.Kind == EquipmentEntryKind.InventoryGroup
                    && entry.GroupId == food.Id), "group adds one execution entry");
                Assert(EquipmentSetEditing.AddInventoryGroup(set, "Food") == null,
                    "duplicate def in the same set is rejected");
                Assert(!EquipmentSetEditing.AddGroupAlternative(set, food, "Food"),
                    "duplicate alternative is rejected");
                Assert(EquipmentSetEditing.AddGroupAlternative(set, food, "Meds"),
                    "non-hand group accepts any def");

                InventoryGroup? hand = EquipmentSetEditing.AddInventoryGroup(set, "Rifle", 1, true);
                Assert(hand != null && hand.EquipInHand, "hand group created");
                Assert(!EquipmentSetEditing.AddGroupAlternative(set, hand!, "Meds"),
                    "hand group rejects non-hand-equippable defs");
                Assert(EquipmentSetEditing.AddInventoryGroup(set, "Knife", 1, true) == null,
                    "second hand group is rejected");
                InventoryGroup? spare = EquipmentSetEditing.AddInventoryGroup(set, "Bow", 1);
                Assert(spare != null, "non-hand group with another hand-equippable def is allowed");
                Assert(!EquipmentSetEditing.SetEquipInHand(set, spare, true),
                    "marking a second hand group is blocked");

                Assert(EquipmentSetEditing.RemoveGroupAlternative(set, hand, "Rifle"),
                    "removing the last alternative removes the group");
                Assert(!set.Inventory.Contains(hand), "empty hand group is deleted");
                Assert(set.ExecutionOrder.All(entry => entry.GroupId != hand!.Id),
                    "deleted group loses its execution entry");
                Assert(EquipmentSetEditing.RemoveInventoryGroup(set, spare!.Id),
                    "group removal works");
            }
            finally
            {
                EquipmentInventoryRules.IsHandEquippable = _ => true;
            }
        }

        private static void TestInventoryEmptyGroupCleanup()
        {
            EquipmentSet set = new EquipmentSet();
            InventoryGroup? draft = EquipmentSetEditing.AddEmptyInventoryGroup(set);
            Assert(draft != null, "empty draft group created");
            Assert(EquipmentSetEditing.IsEmptyInventoryGroup(draft),
                "group without alternatives is empty");
            Assert(!EquipmentSetEditing.IsEmptyInventoryGroup(null),
                "null group is not reported as an empty group");
            Assert(set.ExecutionOrder.Any(entry => entry.Kind == EquipmentEntryKind.InventoryGroup
                    && entry.GroupId == draft!.Id),
                "empty draft keeps its execution entry");

            Assert(!EquipmentSetEditing.RemoveEmptyInventoryGroups(set, draft!.Id),
                "the selected empty draft survives the cleanup");
            Assert(set.Inventory.Contains(draft), "kept draft stays in the set");

            Assert(EquipmentSetEditing.RemoveEmptyInventoryGroups(set, null),
                "deselected empty draft is removed");
            Assert(!set.Inventory.Contains(draft), "empty group is deleted");
            Assert(set.ExecutionOrder.All(entry => entry.GroupId != draft.Id),
                "deleted empty group loses its execution entry");
            Assert(!EquipmentSetEditing.RemoveEmptyInventoryGroups(set, null),
                "cleanup is a no-op without empty groups");
            Assert(!EquipmentSetEditing.RemoveEmptyInventoryGroups(null, null),
                "null set is tolerated");
        }

        private static void TestInventoryEmptyGroupCleanupKeepsFilledGroups()
        {
            EquipmentSet set = new EquipmentSet();
            InventoryGroup? food = EquipmentSetEditing.AddInventoryGroup(set, "Food", 2);
            Assert(food != null, "filled group created");
            Assert(!EquipmentSetEditing.IsEmptyInventoryGroup(food),
                "group with alternatives is not empty");
            Assert(!EquipmentSetEditing.RemoveEmptyInventoryGroups(set, null),
                "non-empty group is never removed");
            AssertEqual(1, set.Inventory.Count);
            Assert(set.Inventory.Contains(food!), "filled group stays in the set");

            InventoryGroup? draft = EquipmentSetEditing.AddEmptyInventoryGroup(set);
            Assert(draft != null, "empty draft created");
            Assert(EquipmentSetEditing.AddGroupAlternative(set, draft!, "Meds"),
                "filling the draft adds its first alternative");
            Assert(!EquipmentSetEditing.IsEmptyInventoryGroup(draft),
                "filled draft is no longer empty");
            Assert(!EquipmentSetEditing.RemoveEmptyInventoryGroups(set, null),
                "filled draft is kept");
            AssertEqual(2, set.Inventory.Count);

            Assert(EquipmentSetEditing.ChangeGroupCount(set, food!, -2),
                "stepping the count down to 0 is accepted");
            Assert(!set.Inventory.Contains(food!),
                "count 0 removes the group as before");
            Assert(set.ExecutionOrder.All(entry => entry.GroupId != food!.Id),
                "count 0 removal drops the execution entry");
        }

        private static void TestInventoryLocalRowsSetOverrides()
        {
            List<InventoryAlternative> baseline = new List<InventoryAlternative>
            {
                new InventoryAlternative { DefName = "A", Priority = 0 },
                new InventoryAlternative { DefName = "B", Priority = 1 },
                new InventoryAlternative { DefName = "C", Priority = 2 }
            };
            List<InventoryLocalPlanState> planStates = new List<InventoryLocalPlanState>
            {
                new InventoryLocalPlanState
                {
                    DefName = "C",
                    Disabled = false,
                    Extra = true,
                    Available = 2,
                    Expected = 1,
                    Priority = 0
                },
                new InventoryLocalPlanState
                {
                    DefName = "D",
                    Disabled = true,
                    Extra = false,
                    Available = 0,
                    Expected = 0,
                    Priority = 2
                }
            };
            Dictionary<string, int> currentCounts = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "A", 4 }
            };

            List<InventoryLocalRow> rows = EquipmentInventoryViewRules.BuildSetLocalRows(
                baseline, new[] { "D", "A" }, new[] { "B" }, new[] { "C", "A", "D" },
                planStates, currentCounts);

            AssertSequence(new[] { "C", "A", "D" }, rows.Select(row => row.DefName));
            InventoryLocalRow c = rows[0];
            Assert(!c.Added && !c.Removed && !c.Disabled, "C keeps clean flags");
            Assert(c.Extra && c.Available == 2 && c.Expected == 1 && c.Priority == 0,
                "C copies the plan state");
            InventoryLocalRow a = rows[1];
            Assert(!a.Added && !a.Removed && !a.Disabled, "A is base even when also listed as added");
            Assert(a.Available == 4 && a.Expected == 0, "A falls back to the current count");
            InventoryLocalRow d = rows[2];
            Assert(d.Added && !d.Removed && d.Disabled, "D is an added extra copied from plan state");
            Assert(!d.Extra && d.Available == 0 && d.Expected == 0 && d.Priority == 2,
                "D copies the remaining plan fields");

            List<InventoryLocalRow> reordered = EquipmentInventoryViewRules.BuildSetLocalRows(
                baseline, Array.Empty<string>(), Array.Empty<string>(), new[] { "B", "A" },
                null, null);
            AssertSequence(new[] { "B", "A", "C" }, reordered.Select(row => row.DefName));
            Assert(reordered.All(row => !row.Added && !row.Removed),
                "Reordering alone does not mark rows added or removed");

            List<InventoryLocalRow> emptied = EquipmentInventoryViewRules.BuildSetLocalRows(
                new[] { baseline[0] }, null, new[] { "A" }, null, null, null);
            AssertEqual(0, emptied.Count);
            AssertEqual(0, EquipmentInventoryViewRules.BuildSetLocalRows(
                null, null, null, null, null, null).Count);
        }

        private static void TestInventoryLocalRowsOwned()
        {
            List<InventoryLocalPlanState> planStates = new List<InventoryLocalPlanState>
            {
                new InventoryLocalPlanState
                {
                    DefName = "P1",
                    Extra = true,
                    Available = 5,
                    Expected = 2,
                    Priority = 0
                },
                new InventoryLocalPlanState
                {
                    DefName = "P2",
                    Disabled = true,
                    Available = 1,
                    Priority = 1
                }
            };
            Dictionary<string, int> currentCounts = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "X", 3 }
            };

            List<InventoryLocalRow> rows = EquipmentInventoryViewRules.BuildOwnedLocalRows(
                new[] { "X", "P2", "X", "" }, planStates, currentCounts);

            AssertSequence(new[] { "X", "P2", "P1" }, rows.Select(row => row.DefName));
            Assert(rows[0].Available == 3 && rows[0].Expected == 0 && !rows[0].Disabled,
                "Owned base def falls back to the current count and deduplicates");
            Assert(rows[1].Disabled && rows[1].Available == 1 && rows[1].Priority == 1,
                "Owned base def present in the plan copies its state");
            Assert(rows[2].Extra && rows[2].Available == 5 && rows[2].Expected == 2
                && rows[2].Priority == 0, "Plan-only alternative appends with its state");
            Assert(rows.All(row => !row.Added && !row.Removed),
                "Owned rows are never marked added or removed");

            List<InventoryLocalRow> solo = EquipmentInventoryViewRules.BuildOwnedLocalRows(
                new[] { "Solo" }, null, null);
            AssertSequence(new[] { "Solo" }, solo.Select(row => row.DefName));
            AssertEqual(0, solo[0].Available);
            AssertEqual(0, EquipmentInventoryViewRules.BuildOwnedLocalRows(null, null, null).Count);
        }

        private static void TestInventoryLocalRowStatePrecedence()
        {
            Assert(EquipmentInventoryViewRules.ClassifyLocalRow(
                    removed: true, deactivated: false, expected: 5, available: 5,
                    added: true, cleanProtected: true) == InventoryLocalRowState.Deactivated,
                "Removed deactivates before every other state");
            Assert(EquipmentInventoryViewRules.ClassifyLocalRow(
                    removed: false, deactivated: true, expected: 5, available: 5,
                    added: true, cleanProtected: true) == InventoryLocalRowState.Deactivated,
                "Deactivated by another group wins before every other state");
            Assert(EquipmentInventoryViewRules.ClassifyLocalRow(
                    removed: false, deactivated: false, expected: 1, available: 0,
                    added: true, cleanProtected: false) == InventoryLocalRowState.Active,
                "Expected demand lights active before added extra");
            Assert(EquipmentInventoryViewRules.ClassifyLocalRow(
                    removed: false, deactivated: false, expected: 0, available: 2,
                    added: true, cleanProtected: true) == InventoryLocalRowState.Active,
                "Clean-protected excess lights active before added extra");
            Assert(EquipmentInventoryViewRules.ClassifyLocalRow(
                    removed: false, deactivated: false, expected: 0, available: 2,
                    added: true, cleanProtected: false) == InventoryLocalRowState.AddedExtra,
                "Unprotected excess does not light active and falls through to added extra");
            Assert(EquipmentInventoryViewRules.ClassifyLocalRow(
                    removed: false, deactivated: false, expected: 0, available: 2,
                    added: false, cleanProtected: false) == InventoryLocalRowState.Default,
                "Unprotected excess on a base row stays default");
            Assert(EquipmentInventoryViewRules.ClassifyLocalRow(
                    removed: false, deactivated: false, expected: 0, available: 0,
                    added: true, cleanProtected: true) == InventoryLocalRowState.AddedExtra,
                "Clean protection requires an available copy");
            Assert(EquipmentInventoryViewRules.ClassifyLocalRow(
                    removed: false, deactivated: false, expected: 0, available: 0,
                    added: false, cleanProtected: false) == InventoryLocalRowState.Default,
                "Plain row is default");
        }

        private static void TestInventoryOverrideReasonClassification()
        {
            InventoryOverrideReasonInput draft = new InventoryOverrideReasonInput
            {
                IsDraft = true,
                HasDef = true,
                ItemOverride = 3,
                GroupId = "g",
                HasCustomPawnGroup = true,
                GroupCountOverride = 2,
                SourceSetCount = 1,
                HasSetGroup = true,
                PrimaryLocked = true,
                ForcedApparel = true
            };
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(draft)
                    == InventoryOverrideReason.None, "Draft cards have no override reasons");
            InventoryOverrideReasonInput missingDef = new InventoryOverrideReasonInput
            {
                HasDef = false,
                ItemOverride = 1,
                PrimaryLocked = true
            };
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(missingDef)
                    == InventoryOverrideReason.None, "Cards without a def have no override reasons");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    ItemOverride = -1
                }) == InventoryOverrideReason.CountOverride, "Count override is classified");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    GroupCountOverride = 2,
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = new List<InventoryAlternative>
                    {
                        new InventoryAlternative { DefName = "A", Priority = 0 }
                    }
                }) == InventoryOverrideReason.SetOverride, "Group count override is classified");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    HasCustomPawnGroup = true,
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = new List<InventoryAlternative>
                    {
                        new InventoryAlternative { DefName = "A", Priority = 0 }
                    },
                    GroupAddedDefs = new List<string> { "B" }
                }) == InventoryOverrideReason.CustomPawnGroup,
                "Custom pawn group is classified and suppresses list override");

            List<InventoryAlternative> baseline = new List<InventoryAlternative>
            {
                new InventoryAlternative { DefName = "A", Priority = 0 },
                new InventoryAlternative { DefName = "B", Priority = 1 }
            };
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = baseline,
                    GroupAddedDefs = new List<string> { "C" }
                }) == InventoryOverrideReason.ListOverride, "Added def is a list override");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = baseline,
                    GroupRemovedDefs = new List<string> { "A" }
                }) == InventoryOverrideReason.ListOverride, "Removed def is a list override");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = baseline,
                    GroupOrderDefs = new List<string> { "B", "A" }
                }) == InventoryOverrideReason.ListOverride, "Order override is a list override");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = baseline,
                    GroupOrderDefs = new List<string> { "A", "B" }
                }) == InventoryOverrideReason.None, "No-op order override is not an override");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    SourceSetCount = 0,
                    HasSetGroup = true,
                    SetGroupAlternatives = baseline,
                    GroupAddedDefs = new List<string> { "C" }
                }) == InventoryOverrideReason.None,
                "List override requires source sets on the card");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    SourceSetCount = 1,
                    HasSetGroup = false,
                    GroupAddedDefs = new List<string> { "C" }
                }) == InventoryOverrideReason.None,
                "List override requires a set group");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = "g",
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = null,
                    GroupAddedDefs = new List<string> { "C" }
                }) == InventoryOverrideReason.ListOverride,
                "An empty set list plus an added def is still a list override");
            Assert(EquipmentInventoryViewRules.ClassifyOverrideReasons(new InventoryOverrideReasonInput
                {
                    GroupId = " ",
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = baseline,
                    GroupAddedDefs = new List<string> { "C" }
                }) == InventoryOverrideReason.None, "Blank group id ignores group overrides");

            InventoryOverrideReason combined = EquipmentInventoryViewRules.ClassifyOverrideReasons(
                new InventoryOverrideReasonInput
                {
                    ItemOverride = 1,
                    GroupId = "g",
                    GroupCountOverride = 1,
                    SourceSetCount = 1,
                    HasSetGroup = true,
                    SetGroupAlternatives = baseline,
                    GroupAddedDefs = new List<string> { "C" },
                    PrimaryLocked = true,
                    ForcedApparel = true
                });
            Assert(combined == (InventoryOverrideReason.CountOverride
                    | InventoryOverrideReason.SetOverride
                    | InventoryOverrideReason.ListOverride
                    | InventoryOverrideReason.PrimaryLock
                    | InventoryOverrideReason.ForcedApparel),
                "Independent override reasons combine into one set");
            AssertSequence(new[]
                {
                    ((int)InventoryOverrideReason.CountOverride).ToString(),
                    ((int)InventoryOverrideReason.CustomPawnGroup).ToString(),
                    ((int)InventoryOverrideReason.SetOverride).ToString(),
                    ((int)InventoryOverrideReason.ListOverride).ToString(),
                    ((int)InventoryOverrideReason.PrimaryLock).ToString(),
                    ((int)InventoryOverrideReason.ForcedApparel).ToString()
                },
                EquipmentInventoryViewRules.OrderedOverrideReasons(
                        InventoryOverrideReason.CountOverride
                        | InventoryOverrideReason.CustomPawnGroup
                        | InventoryOverrideReason.SetOverride
                        | InventoryOverrideReason.ListOverride
                        | InventoryOverrideReason.PrimaryLock
                        | InventoryOverrideReason.ForcedApparel)
                    .Select(reason => ((int)reason).ToString()));
            AssertEqual(0, EquipmentInventoryViewRules.OrderedOverrideReasons(
                InventoryOverrideReason.None).Count);
        }

        private static void TestRequiredCardBorderClassification()
        {
            Assert(EquipmentInventoryViewRules.ClassifyRequiredCard(
                    false, false, false, InventoryOverrideReason.None)
                == RequiredCardBorderState.Default, "Pure card is default");
            Assert(EquipmentInventoryViewRules.ClassifyRequiredCard(
                    true, true, true, InventoryOverrideReason.CountOverride)
                == RequiredCardBorderState.Default, "Draft card is default");
            Assert(EquipmentInventoryViewRules.ClassifyRequiredCard(
                    false, true, true, InventoryOverrideReason.CountOverride)
                == RequiredCardBorderState.Deactivated,
                "Deactivated beats equipped primary and overrides");
            Assert(EquipmentInventoryViewRules.ClassifyRequiredCard(
                    false, false, true, InventoryOverrideReason.ListOverride)
                == RequiredCardBorderState.EquippedPrimary,
                "Equipped primary beats overrides");
            Assert(EquipmentInventoryViewRules.ClassifyRequiredCard(
                    false, false, false, InventoryOverrideReason.ForcedApparel)
                == RequiredCardBorderState.Override, "Any override reason is red");
            Assert(EquipmentInventoryViewRules.ClassifyRequiredCard(
                    false, false, false, InventoryOverrideReason.None)
                == RequiredCardBorderState.Default, "No reason keeps the default border");
        }

        private static void TestPersonalCardBorderClassification()
        {
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    true, true, true, true, true, false)
                == PersonalCardBorderState.EquippedLocked, "Primary locked wins");
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    true, false, true, false, true, false)
                == PersonalCardBorderState.EquippedUnlocked, "Primary unlocked wins");
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    false, true, false, false, true, false)
                == PersonalCardBorderState.LockedNotEquipped,
                "Locked not equipped beats extra");
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    false, true, true, false, true, false)
                == PersonalCardBorderState.Carried, "Carried resets locked-not-equipped");
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    false, true, false, true, true, false)
                == PersonalCardBorderState.Extra,
                "Locked def already equipped as primary does not count as locked-not-equipped");
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    false, false, true, false, true, false)
                == PersonalCardBorderState.Carried, "Carried beats extra");
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    false, false, false, false, true, false)
                == PersonalCardBorderState.Extra, "Unprotected def is extra when Clean has requirements");
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    false, false, false, false, true, true)
                == PersonalCardBorderState.Default, "Clean-protected def stays default");
            Assert(EquipmentInventoryViewRules.ClassifyPersonalCard(
                    false, false, false, false, false, false)
                == PersonalCardBorderState.Default, "No Clean requirement means default");
        }

        private static void TestInventoryViewRuleEnumContract()
        {
            AssertEnumContract<InventoryLocalRowState>(
                new[] { "Default", "AddedExtra", "Active", "Deactivated" },
                new[] { 0, 1, 2, 3 });
            AssertEnumContract<InventoryOverrideReason>(
                new[]
                {
                    "None", "CountOverride", "CustomPawnGroup", "SetOverride",
                    "ListOverride", "PrimaryLock", "ForcedApparel"
                },
                new[] { 0, 1, 2, 4, 8, 16, 32 });
            Assert(Attribute.IsDefined(typeof(InventoryOverrideReason), typeof(FlagsAttribute)),
                "InventoryOverrideReason remains a flags enum");
            AssertEnumContract<RequiredCardBorderState>(
                new[] { "Default", "Override", "EquippedPrimary", "Deactivated" },
                new[] { 0, 1, 2, 3 });
            AssertEnumContract<PersonalCardBorderState>(
                new[]
                {
                    "Default", "Extra", "Carried", "LockedNotEquipped",
                    "EquippedUnlocked", "EquippedLocked"
                },
                new[] { 0, 1, 2, 3, 4, 5 });
        }

        private static void AssertEnumContract<T>(string[] expectedNames, int[] expectedValues)
            where T : struct, Enum
        {
            AssertEqual(expectedNames.Length, expectedValues.Length);
            AssertEqual(expectedNames.Length, Enum.GetNames(typeof(T)).Length);
            AssertEqual(expectedValues.Length, Enum.GetValues(typeof(T)).Length);
            HashSet<int> seen = new HashSet<int>();
            for (int i = 0; i < expectedNames.Length; i++)
            {
                object parsed = Enum.Parse(typeof(T), expectedNames[i]);
                AssertEqual(expectedValues[i], Convert.ToInt32(parsed));
                Assert(seen.Add(expectedValues[i]), "Enum values are unique");
                Assert(parsed.ToString() == expectedNames[i],
                    expectedNames[i] + " roundtrips by name");
            }
        }

        private static void TestInventoryViewReorderMath()
        {
            AssertEqual(2, EquipmentInventoryViewRules.MoveTargetIndex(0, 2, false, 4));
            AssertEqual(1, EquipmentInventoryViewRules.MoveTargetIndex(0, 2, true, 4));
            AssertEqual(1, EquipmentInventoryViewRules.MoveTargetIndex(3, 1, true, 4));
            AssertEqual(2, EquipmentInventoryViewRules.MoveTargetIndex(3, 1, false, 4));
            AssertEqual(1, EquipmentInventoryViewRules.MoveTargetIndex(1, 1, true, 4));
            AssertEqual(1, EquipmentInventoryViewRules.MoveTargetIndex(1, 1, false, 4));
            AssertEqual(3, EquipmentInventoryViewRules.MoveTargetIndex(2, 3, false, 4));
            AssertEqual(0, EquipmentInventoryViewRules.MoveTargetIndex(3, 0, true, 4));
            AssertEqual(2, EquipmentInventoryViewRules.MoveTargetIndex(0, 3, true, 4));
            AssertEqual(-1, EquipmentInventoryViewRules.MoveTargetIndex(0, 0, true, 0));
            AssertEqual(-1, EquipmentInventoryViewRules.MoveTargetIndex(-1, 1, true, 4));
            AssertEqual(-1, EquipmentInventoryViewRules.MoveTargetIndex(4, 1, true, 4));
            AssertEqual(-1, EquipmentInventoryViewRules.MoveTargetIndex(1, -1, true, 4));
            AssertEqual(-1, EquipmentInventoryViewRules.MoveTargetIndex(1, 4, true, 4));
        }

        private static void TestInventoryViewMoveItem()
        {
            List<string> nothing = null;
            Assert(!EquipmentInventoryViewRules.MoveItem(nothing, 0, 1),
                "Null list is a no-op");

            List<string> items = new List<string> { "A", "B", "C", "D" };
            Assert(!EquipmentInventoryViewRules.MoveItem(items, -1, 1),
                "Negative source is a no-op");
            Assert(!EquipmentInventoryViewRules.MoveItem(items, 4, 1),
                "Source past the end is a no-op");
            Assert(EquipmentInventoryViewRules.MoveItem(items, 0, 2), "Move down");
            AssertSequence(new[] { "B", "C", "A", "D" }, items);
            Assert(EquipmentInventoryViewRules.MoveItem(items, 3, 1), "Move up");
            AssertSequence(new[] { "B", "D", "C", "A" }, items);
            Assert(!EquipmentInventoryViewRules.MoveItem(items, 2, 2),
                "Same index is a no-op");
            AssertSequence(new[] { "B", "D", "C", "A" }, items);
            Assert(!EquipmentInventoryViewRules.MoveItem(items, 0, -5),
                "Target clamps onto the source and becomes a no-op");
            AssertSequence(new[] { "B", "D", "C", "A" }, items);
            Assert(EquipmentInventoryViewRules.MoveItem(items, 1, 99),
                "Target clamps to the last index");
            AssertSequence(new[] { "B", "C", "A", "D" }, items);
            Assert(EquipmentInventoryViewRules.MoveItem(items, 2, 5),
                "Forgiving target clamps to the list end");
            AssertSequence(new[] { "B", "C", "D", "A" }, items);
        }

        private static void TestInventoryViewStepCount()
        {
            AssertEqual(5, EquipmentInventoryViewRules.StepCount(2, 3, 0));
            AssertEqual(1, EquipmentInventoryViewRules.StepCount(2, -1, 0));
            AssertEqual(0, EquipmentInventoryViewRules.StepCount(1, -10, 0));
            AssertEqual(0, EquipmentInventoryViewRules.StepCount(0, -1, 0));
            AssertEqual(11, EquipmentInventoryViewRules.StepCount(1, 10, -3));
            AssertEqual(-3, EquipmentInventoryViewRules.StepCount(0, -10, -3));
            AssertEqual(-3, EquipmentInventoryViewRules.StepCount(-2, -5, -3));
            AssertEqual(2, EquipmentInventoryViewRules.StepCount(0, 2, -3));
            AssertEqual(2, EquipmentInventoryViewRules.StepCount(-3, 5, -3));
        }

        private static void TestInventoryViewPlanStates()
        {
            AssertEqual(0, EquipmentInventoryViewRules.BuildPlanStates(null).Count);

            InventoryPlanEntry entry = new InventoryPlanEntry { GroupId = "g", Target = 3 };
            entry.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "A", Priority = 0, Active = true, Carried = 1, Equipped = 1
            });
            entry.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "B", Priority = 1, Active = false, Carried = 5
            });
            entry.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "C", Priority = 2, Active = true, Carried = 4
            });
            entry.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "D", Priority = 3, Active = true
            });

            List<InventoryLocalPlanState> states = EquipmentInventoryViewRules.BuildPlanStates(entry);
            AssertSequence(new[] { "A", "B", "C", "D" }, states.Select(state => state.DefName));
            Assert(!states[0].Disabled && states[0].Available == 2
                && states[0].Expected == 2 && !states[0].Extra,
                "First active alternative consumes its full availability");
            Assert(states[1].Disabled && !states[1].Extra && states[1].Expected == 0
                && states[1].Available == 5,
                "Deactivated alternative keeps availability but consumes no demand");
            Assert(!states[2].Disabled && states[2].Available == 4
                && states[2].Expected == 1 && states[2].Extra,
                "Remaining demand is filled first and surplus availability marks extra");
            Assert(!states[3].Disabled && states[3].Available == 0
                && states[3].Expected == 0 && !states[3].Extra,
                "Zero availability consumes nothing");

            List<InventoryLocalRow> rows = EquipmentInventoryViewRules.BuildOwnedLocalRows(
                new[] { "A", "B", "C", "D" }, states, null);
            AssertSequence(new[] { "A", "B", "C", "D" }, rows.Select(row => row.DefName));
            Assert(rows[1].Disabled && !rows[1].Extra,
                "Disabled plan state flows into the local row");
            Assert(rows[2].Extra && rows[2].Expected == 1,
                "Extra plan state flows into the local row");

            entry.Alternatives.Reverse();
            List<InventoryLocalPlanState> ordered = EquipmentInventoryViewRules.BuildPlanStates(entry);
            AssertSequence(new[] { "A", "B", "C", "D" }, ordered.Select(state => state.DefName));
            AssertEqual(2, ordered[0].Expected);
            Assert(ordered[2].Extra, "Allocation follows the alternative priority, not list order");
        }

        private static void TestInventoryViewR3Regressions()
        {
            AssertEqual(0, EquipmentInventoryViewRules.MoveTargetIndex(0, 0, true, 1));
            AssertEqual(0, EquipmentInventoryViewRules.MoveTargetIndex(0, 0, false, 1));
            AssertEqual(0, EquipmentInventoryViewRules.MoveTargetIndex(0, 0, true, 4));
            AssertEqual(3, EquipmentInventoryViewRules.MoveTargetIndex(0, 3, false, 4));
            AssertEqual(3, EquipmentInventoryViewRules.MoveTargetIndex(3, 3, true, 4));
            AssertEqual(3, EquipmentInventoryViewRules.MoveTargetIndex(3, 3, false, 4));
            AssertEqual(-1, EquipmentInventoryViewRules.MoveTargetIndex(0, 0, true, -1));

            List<string> empty = new List<string>();
            Assert(!EquipmentInventoryViewRules.MoveItem(empty, 0, 0),
                "Empty list is a no-op");
            Assert(!EquipmentInventoryViewRules.MoveItem(empty, -1, 0),
                "Empty list rejects a negative source");
            AssertEqual(0, empty.Count);

            List<string> items = new List<string> { "A", "B", "C" };
            Assert(EquipmentInventoryViewRules.MoveItem(items, 2, -5),
                "Negative target clamps to the front and moves");
            AssertSequence(new[] { "C", "A", "B" }, items);
            Assert(EquipmentInventoryViewRules.MoveItem(items, 0, 99),
                "Target past the end clamps to the last index and moves");
            AssertSequence(new[] { "A", "B", "C" }, items);
            Assert(!EquipmentInventoryViewRules.MoveItem(items, 3, 0),
                "Source past the end leaves the list unchanged");
            AssertSequence(new[] { "A", "B", "C" }, items);

            AssertEqual(0, EquipmentInventoryViewRules.BuildPlanStates(null).Count);
            InventoryPlanEntry nullAlternatives = new InventoryPlanEntry { Target = 2 };
            nullAlternatives.Alternatives = null;
            AssertEqual(0, EquipmentInventoryViewRules.BuildPlanStates(nullAlternatives).Count);

            InventoryPlanEntry negativeTarget = new InventoryPlanEntry { GroupId = "g", Target = -4 };
            negativeTarget.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "A", Priority = 0, Active = true, Carried = 3
            });
            negativeTarget.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "B", Priority = 1, Active = true, Carried = 1
            });
            List<InventoryLocalPlanState> clamped = EquipmentInventoryViewRules.BuildPlanStates(negativeTarget);
            AssertSequence(new[] { "A", "B" }, clamped.Select(state => state.DefName));
            Assert(clamped.All(state => state.Expected == 0),
                "Negative target consumes no demand");
            Assert(clamped[0].Available == 3 && clamped[0].Extra
                && clamped[1].Available == 1 && clamped[1].Extra,
                "Negative target leaves every active availability as extra");

            InventoryPlanEntry duplicateFirst = new InventoryPlanEntry { GroupId = "g", Target = 1 };
            duplicateFirst.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Dup", Priority = 0, Active = true, Carried = 1
            });
            duplicateFirst.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Dup", Priority = 0, Active = true, Carried = 5
            });
            duplicateFirst.Alternatives.Add(new InventoryAlternativeState
            {
                DefName = "Later", Priority = 2, Active = true, Carried = 4
            });
            List<InventoryLocalPlanState> duplicated =
                EquipmentInventoryViewRules.BuildPlanStates(duplicateFirst);
            AssertSequence(new[] { "Dup", "Dup", "Later" },
                duplicated.Select(state => state.DefName));
            Assert(duplicated[0].Expected == 1 && !duplicated[0].Extra,
                "First equal-priority duplicate consumes the whole target");
            Assert(duplicated[1].Expected == 0 && duplicated[1].Extra
                && duplicated[1].Available == 5,
                "Second equal-priority duplicate consumes nothing and stays extra");
            Assert(duplicated[2].Expected == 0 && duplicated[2].Extra
                && duplicated[2].Available == 4,
                "Lower priority alternative consumes nothing after the target is filled");

            List<InventoryLocalPlanState> ownedStates = new List<InventoryLocalPlanState>
            {
                new InventoryLocalPlanState
                {
                    DefName = "A", Available = 7, Expected = 3, Priority = 1
                },
                null,
                new InventoryLocalPlanState { DefName = " ", Available = 9 },
                new InventoryLocalPlanState
                {
                    DefName = "A", Available = 99, Expected = 98, Priority = 9
                },
                new InventoryLocalPlanState
                {
                    DefName = "C", Extra = true, Available = 4, Expected = 1, Priority = 2
                },
                new InventoryLocalPlanState { DefName = "C", Available = 50 }
            };
            Dictionary<string, int> ownedCounts = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "B", 2 }
            };
            List<InventoryLocalRow> owned = EquipmentInventoryViewRules.BuildOwnedLocalRows(
                new[] { "B", "", null, "A", "B", "  " }, ownedStates, ownedCounts);
            AssertSequence(new[] { "B", "A", "C" }, owned.Select(row => row.DefName));
            Assert(owned[0].Available == 2 && owned[0].Expected == 0 && !owned[0].Disabled,
                "Base order keeps the first unique def and falls back to the current count");
            Assert(owned[1].Available == 7 && owned[1].Expected == 3
                && owned[1].Priority == 1 && !owned[1].Extra,
                "Duplicate plan state keeps the first state for a base def");
            Assert(owned[2].Extra && owned[2].Available == 4 && owned[2].Expected == 1
                && owned[2].Priority == 2,
                "Plan-only alternative appends once in plan order with its first state");
            Assert(owned.All(row => !row.Added && !row.Removed),
                "Owned rows are never marked added or removed");
        }

        private static void TestDragMidpointBefore()
        {
            Assert(UiDragMidpoint.IsBefore(12f, 10f, 20f),
                "Cursor in the first half of a horizontal slot is before");
            Assert(UiDragMidpoint.IsBefore(3f, 0f, 10f),
                "Cursor above the middle of a vertical row is before");
            Assert(UiDragMidpoint.IsBefore(-7f, -10f, 12f),
                "Negative origin first half stays before");
        }

        private static void TestDragMidpointBoundary()
        {
            Assert(!UiDragMidpoint.IsBefore(20f, 10f, 20f),
                "Cursor exactly on the horizontal midpoint is after");
            Assert(!UiDragMidpoint.IsBefore(28f, 10f, 20f),
                "Cursor in the second half of a horizontal slot is after");
            Assert(!UiDragMidpoint.IsBefore(5f, 0f, 10f),
                "Cursor exactly on the vertical midpoint is after");
            Assert(!UiDragMidpoint.IsBefore(-4f, -10f, 12f),
                "Cursor at the negative origin midpoint is after");
        }

        private static void TestDragGapInsertIndex()
        {
            AssertEqual(0, UiDragGap.InsertIndex(0, true));
            AssertEqual(2, UiDragGap.InsertIndex(2, true));
            AssertEqual(1, UiDragGap.InsertIndex(0, false));
            AssertEqual(3, UiDragGap.InsertIndex(2, false));
        }

        private static void TestDragGapAppendAfterLast()
        {
            // Three visible items (0..2); inserting after the last appends at slot 3.
            AssertEqual(3, UiDragGap.InsertIndex(2, false));
            AssertEqual(2, UiDragGap.InsertIndex(2, true));
        }

        private static void TestDragGapShiftedIndex()
        {
            AssertEqual(0, UiDragGap.ShiftedIndex(0, 2));
            AssertEqual(1, UiDragGap.ShiftedIndex(1, 2));
            AssertEqual(3, UiDragGap.ShiftedIndex(2, 2));
            AssertEqual(4, UiDragGap.ShiftedIndex(3, 2));
            AssertEqual(1, UiDragGap.ShiftedIndex(0, 0));
            AssertEqual(2, UiDragGap.ShiftedIndex(1, 0));
            AssertEqual(0, UiDragGap.ShiftedIndex(0, 3));
            AssertEqual(1, UiDragGap.ShiftedIndex(1, 3));
            AssertEqual(2, UiDragGap.ShiftedIndex(2, 3));
            AssertEqual(4, UiDragGap.ShiftedIndex(3, 3));
        }

        private static void TestDragGapIdle()
        {
            AssertEqual(-1, UiDragGap.NoGap);
            AssertEqual(-1, UiDragGap.InsertIndex(-1, true));
            AssertEqual(-1, UiDragGap.InsertIndex(-1, false));
            AssertEqual(0, UiDragGap.ShiftedIndex(0, UiDragGap.NoGap));
            AssertEqual(2, UiDragGap.ShiftedIndex(2, UiDragGap.NoGap));
        }

        private static void TestDragLiftGapIndex()
        {
            AssertEqual(0, UiDragGap.VisibleGapIndex(0, 2));
            AssertEqual(2, UiDragGap.VisibleGapIndex(3, 2));
            AssertEqual(2, UiDragGap.VisibleGapIndex(2, 2));
            AssertEqual(1, UiDragGap.VisibleGapIndex(2, 1));
            AssertEqual(UiDragGap.NoGap, UiDragGap.VisibleGapIndex(UiDragGap.NoGap, 2));
            AssertEqual(3, UiDragGap.VisibleGapIndex(3, -1));
            AssertEqual(0, UiDragGap.VisibleGapIndex(1, 0));
            AssertEqual(0, UiDragGap.VisibleGapIndex(0, 0));
            AssertEqual(1, UiDragGap.ShiftedIndex(UiDragGap.VisibleIndex(1, 0, 1), 0));
            AssertEqual(2, UiDragGap.ShiftedIndex(UiDragGap.VisibleIndex(2, 0, 1), 0));
        }

        private static void TestDragLiftVisibleIndex()
        {
            Assert(UiDragGap.Hidden(2, 2, 1), "The source index is hidden while lifted");
            Assert(!UiDragGap.Hidden(2, 2, UiDragGap.NoGap),
                "Line mode keeps the source visible");
            Assert(!UiDragGap.Hidden(1, 2, 1), "Other items stay visible");
            AssertEqual(0, UiDragGap.VisibleIndex(0, 2, 1));
            AssertEqual(1, UiDragGap.VisibleIndex(1, 2, 1));
            AssertEqual(2, UiDragGap.VisibleIndex(3, 2, 1));
            AssertEqual(3, UiDragGap.VisibleIndex(3, 2, UiDragGap.NoGap));
        }

        private static void TestDragLiftSlotCount()
        {
            AssertEqual(3, UiDragGap.SlotCount(3, 1, 2));
            AssertEqual(3, UiDragGap.SlotCount(3, 0, 0));
            AssertEqual(3, UiDragGap.SlotCount(3, 3, 0));
            AssertEqual(4, UiDragGap.SlotCount(3, 1, -1));
            AssertEqual(3, UiDragGap.SlotCount(3, UiDragGap.NoGap, 2));
        }

        private static void TestDragGapVisibleCount()
        {
            AssertEqual(0, UiDragGap.VisibleCount(0, UiDragGap.NoGap, -1));
            AssertEqual(4, UiDragGap.VisibleCount(4, UiDragGap.NoGap, 2));
            AssertEqual(4, UiDragGap.VisibleCount(4, UiDragGap.NoGap, -1));
            AssertEqual(3, UiDragGap.VisibleCount(4, 2, 0));
            AssertEqual(3, UiDragGap.VisibleCount(4, 0, 0));
            AssertEqual(3, UiDragGap.VisibleCount(4, 4, 3));
            AssertEqual(4, UiDragGap.VisibleCount(4, 2, -1));
            AssertEqual(4, UiDragGap.VisibleCount(4, 2, 4));
        }

        private static void TestDragGhostGapIndex()
        {
            AssertEqual(UiDragGap.NoGap, UiDragGhost.GapIndex(null, true));
            AssertEqual(UiDragGap.NoGap, UiDragGhost.GapIndex(null, false));

            UiDragState idle = new UiDragState("test-idle");
            AssertEqual(UiDragGap.NoGap, UiDragGhost.GapIndex(idle, true));
            AssertEqual(UiDragGap.NoGap, UiDragGhost.GapIndex(idle, false));
        }

        private static void TestDragCardLayoutLineCount()
        {
            AssertEqual(1, UiDragCardLayout.LineCount(null));
            AssertEqual(1, UiDragCardLayout.LineCount(""));
            AssertEqual(1, UiDragCardLayout.LineCount("Cook"));
            AssertEqual(2, UiDragCardLayout.LineCount("Cook\nMila [8]"));
            AssertEqual(3, UiDragCardLayout.LineCount("A\nB\nC"));
        }

        private static void TestDragCardLayoutWidth()
        {
            AssertEqualFloat(UiDragCardLayout.ExtraWidth(UiDragCardLayout.MinWidth),
                UiDragCardLayout.CardWidth(10f, false));
            AssertEqualFloat(UiDragCardLayout.ExtraWidth(UiDragCardLayout.MinWidth),
                UiDragCardLayout.CardWidth(10f, true));
            AssertEqualFloat(UiDragCardLayout.ExtraWidth(UiDragCardLayout.Padding * 2f + 100f),
                UiDragCardLayout.CardWidth(100f, false));
            AssertEqualFloat(UiDragCardLayout.ExtraWidth(UiDragCardLayout.Padding * 2f
                + UiDragCardLayout.IconSize + UiDragCardLayout.IconGap + 100f),
                UiDragCardLayout.CardWidth(100f, true));
            AssertEqualFloat(UiDragCardLayout.ExtraWidth(UiDragCardLayout.MaxWidth),
                UiDragCardLayout.CardWidth(9999f, true));
            AssertEqualFloat(UiDragCardLayout.ExtraWidth(UiDragCardLayout.MaxWidth),
                UiDragCardLayout.CardWidth(9999f, false));
            Assert(UiDragCardLayout.TextMaxWidth(true) < UiDragCardLayout.TextMaxWidth(false),
                "An icon column narrows the available text width");
            AssertEqualFloat(0f, UiDragCardLayout.ClampTextWidth(-5f, false));
        }

        private static void TestDragCardLayoutExtraSpace()
        {
            AssertEqualFloat(1.1f, UiDragCardLayout.ExtraSpaceFactor);
            AssertEqualFloat(110f, UiDragCardLayout.ExtraWidth(100f));
            AssertEqualFloat(0f, UiDragCardLayout.ExtraWidth(0f));
            AssertEqualFloat(0f, UiDragCardLayout.ExtraWidth(-4f));
            Assert(UiDragCardLayout.CardWidth(100f, false)
                    > UiDragCardLayout.Padding * 2f + 100f,
                "Ghost card width carries the shared extra space");
            Assert(UiDragCardLayout.CardWidth(10f, false)
                    > UiDragCardLayout.MinWidth,
                "Ghost minimum width carries the shared extra space");
        }

        private static void TestDragCardLayoutHeight()
        {
            Assert(UiDragCardLayout.CardHeight(1) >= UiDragCardLayout.MinHeight,
                "A single-line card keeps the minimum height");
            Assert(UiDragCardLayout.CardHeight(2) > UiDragCardLayout.CardHeight(1),
                "A second label line grows the card");
            AssertEqualFloat(UiDragCardLayout.VerticalPadding * 2f + UiDragCardLayout.LineHeight * 3f,
                UiDragCardLayout.CardHeight(3));
            AssertEqualFloat(UiDragCardLayout.CardHeight(1), UiDragCardLayout.CardHeight(0));
        }

        private static void TestDragLaneGhostIndex()
        {
            AssertEqual(UiDragGap.NoGap, UiDragLane.VisibleGhostIndex(-1, 2));
            AssertEqual(0, UiDragLane.VisibleGhostIndex(0, -1));
            AssertEqual(2, UiDragLane.VisibleGhostIndex(2, 2));
            AssertEqual(1, UiDragLane.VisibleGhostIndex(2, 0));
            AssertEqual(3, UiDragLane.VisibleGhostIndex(4, 1));
        }

        private static void TestDragLaneLineMode()
        {
            AssertEqual(0, UiDragLane.SlotFor(0, 1, false));
            AssertEqual(1, UiDragLane.SlotFor(1, 1, false));
            AssertEqual(2, UiDragLane.SlotFor(2, 1, false));
            AssertEqual(3, UiDragLane.SlotCount(3, 1, false));
            AssertEqual(3, UiDragLane.SlotCount(3, UiDragGap.NoGap, false));
        }

        private static void TestDragLaneBodyMode()
        {
            AssertEqual(0, UiDragLane.SlotFor(0, 1, true));
            AssertEqual(2, UiDragLane.SlotFor(1, 1, true));
            AssertEqual(3, UiDragLane.SlotFor(2, 1, true));
            AssertEqual(4, UiDragLane.SlotCount(3, 1, true));
            AssertEqual(3, UiDragLane.SlotCount(3, UiDragGap.NoGap, true));
        }

        private static void TestTintScaleWorstAndBest()
        {
            TintColor worst = WorkTypeTint.Evaluate(0, 20, 0);
            Assert(worst.R < 0.1f && worst.G < 0.1f && worst.B < 0.1f,
                "Zero level and no passion is near-black");
            TintColor best = WorkTypeTint.Evaluate(20, 20, 2);
            AssertEqualFloat(WorkTypeTint.Best.R, best.R);
            AssertEqualFloat(WorkTypeTint.Best.G, best.G);
            AssertEqualFloat(WorkTypeTint.Best.B, best.B);
            Assert(best.R > 0.9f && best.G > 0.75f && best.B < 0.45f,
                "Max level with major passion ends in the yellow/gold family");
            AssertEqualFloat(1f, best.A);
        }

        private static void TestTintScaleSmoothAndOrdered()
        {
            TintColor worst = WorkTypeTint.EvaluateAt(0f);
            TintColor darkRed = WorkTypeTint.EvaluateAt(1f / 3f);
            TintColor orange = WorkTypeTint.EvaluateAt(2f / 3f);
            TintColor gold = WorkTypeTint.EvaluateAt(1f);
            Assert(darkRed.R > worst.R && darkRed.G < 0.2f,
                "The second stop is dark red");
            Assert(orange.R > darkRed.R && orange.G > darkRed.G,
                "The third stop is warmer orange");
            Assert(gold.R >= orange.R && gold.G > orange.G,
                "The best stop moves toward yellow/gold");
            float previous = -1f;
            for (int level = 0; level <= 20; level++)
            {
                float progress = WorkTypeTint.Progress(level, 20, 0);
                Assert(progress >= previous, "Progress is monotonic across skill levels");
                previous = progress;
            }
            Assert(WorkTypeTint.Progress(6, 20, 0) > WorkTypeTint.Progress(5, 20, 0),
                "Adjacent middle levels change continuously instead of snapping at thresholds");
            Assert(WorkTypeTint.Evaluate(6, 20, 0).G != WorkTypeTint.Evaluate(5, 20, 0).G,
                "Adjacent middle levels produce different colors");
        }

        private static void TestTintScaleRangeAndPassion()
        {
            AssertEqualFloat(WorkTypeTint.Progress(5, 20, 0),
                WorkTypeTint.Progress(10, 40, 0));
            AssertEqualFloat(0f, WorkTypeTint.Progress(0, 20, 0));
            AssertEqualFloat(1f, WorkTypeTint.Progress(20, 20, 2));
            Assert(WorkTypeTint.Progress(10, 20, 1) > WorkTypeTint.Progress(10, 20, 0),
                "Minor passion boosts the tint for the same level");
            Assert(WorkTypeTint.Progress(10, 20, 2) > WorkTypeTint.Progress(10, 20, 1),
                "Major passion boosts the tint above minor");
            AssertEqualFloat(WorkTypeTint.Progress(10, 40, 2, 0, 4),
                WorkTypeTint.Progress(5, 20, 1, 0, 2));
            AssertEqualFloat(0f, WorkTypeTint.Progress(4, 20, 0, 5, 2));
            Assert(WorkTypeTint.Progress(15, 20, 0, 5, 2)
                > WorkTypeTint.Progress(10, 20, 0, 5, 2),
                "A shifted min level changes the relative skill position");
        }

        private static void TestTintScaleClampAndDegenerate()
        {
            AssertEqualFloat(0f, WorkTypeTint.Progress(-3, 20, 0));
            AssertEqualFloat(1f, WorkTypeTint.Progress(99, 20, 99));
            float degenerate = WorkTypeTint.Progress(5, 5, 0);
            Assert(!float.IsNaN(degenerate) && degenerate >= 0f && degenerate <= 1f,
                "A degenerate skill range stays normalized");
            AssertEqualFloat(0f, WorkTypeTint.EvaluateAt(-2f).R
                - WorkTypeTint.Worst.R);
            AssertEqualFloat(0f, WorkTypeTint.EvaluateAt(2f).G
                - WorkTypeTint.Best.G);
        }

        private static void TestTintScaleOvercapColor()
        {
            Assert(WorkTypeTint.Overcap.B > WorkTypeTint.Overcap.R
                && WorkTypeTint.Overcap.G > WorkTypeTint.Overcap.R,
                "Overcap is a cyan/white-blue color beyond the gold cap top");
            TintColor capBest = WorkTypeTint.Evaluate(20, 20, 2);
            AssertEqualFloat(WorkTypeTint.Best.R, capBest.R);
            AssertEqualFloat(WorkTypeTint.Best.G, capBest.G);
            Assert(!WorkTypeTint.IsOvercap(20, 20), "Level 20 stays within the reference cap");
            Assert(WorkTypeTint.IsOvercap(21, 20), "Level 21 is above the reference cap");
            TintColor over = WorkTypeTint.Evaluate(21, 20, 2);
            AssertEqualFloat(WorkTypeTint.Overcap.R, over.R);
            AssertEqualFloat(WorkTypeTint.Overcap.G, over.G);
            AssertEqualFloat(WorkTypeTint.Overcap.B, over.B);
            Assert(over.B > capBest.B && over.R < capBest.R,
                "Overcap is visibly distinct from the gold cap top");
            TintColor lowered = WorkTypeTint.Evaluate(16, 15, 0);
            AssertEqualFloat(WorkTypeTint.Overcap.R, lowered.R);
            AssertEqualFloat(WorkTypeTint.Best.G, WorkTypeTint.Evaluate(15, 15, 2).G);
        }

        private static void TestTintReferenceCap()
        {
            AssertEqual(20, WorkTypeTint.ReferenceCap(40));
            AssertEqual(20, WorkTypeTint.ReferenceCap(20));
            AssertEqual(12, WorkTypeTint.ReferenceCap(12));
            AssertEqual(20, WorkTypeTint.ReferenceCap(0));
            AssertEqual(20, WorkTypeTint.ReferenceCap(-5));
            int raisedReference = WorkTypeTint.ReferenceCap(40);
            AssertEqualFloat(WorkTypeTint.Best.R,
                WorkTypeTint.Evaluate(20, raisedReference, 2).R);
            AssertEqualFloat(WorkTypeTint.Overcap.R,
                WorkTypeTint.Evaluate(21, raisedReference, 2).R);
        }

        private static void TestSkillTintDefaultsMatchWorkTypeTint()
        {
            AssertEqual(5, SkillTintRules.StopCount);
            AssertEqual(0, SkillTintRules.MinStop);
            AssertEqual(4, SkillTintRules.MaxStop);
            AssertEqual(0, SkillTintRules.Lowest);
            AssertEqual(1, SkillTintRules.Low);
            AssertEqual(2, SkillTintRules.Mid);
            AssertEqual(3, SkillTintRules.High);
            AssertEqual(4, SkillTintRules.AboveCap);
            TintColor[] expected =
            {
                WorkTypeTint.Worst,
                WorkTypeTint.DarkRed,
                WorkTypeTint.Orange,
                WorkTypeTint.Best,
                WorkTypeTint.Overcap
            };
            SkillTintPalette palette = SkillTintRules.DefaultPalette();
            for (int stop = 0; stop < expected.Length; stop++)
            {
                AssertColor(expected[stop], SkillTintRules.Default(stop));
                AssertColor(expected[stop], palette.Get(stop));
                AssertEqualFloat(1f, SkillTintRules.Default(stop).A);
            }
            for (int level = 0; level <= 22; level += 2)
            {
                for (int passion = 0; passion <= 2; passion++)
                {
                    AssertColor(WorkTypeTint.Evaluate(level, 20, passion),
                        palette.Evaluate(level, 20, passion));
                }
            }
            AssertColor(WorkTypeTint.Evaluate(16, 15, 0),
                palette.Evaluate(16, 15, 0));
            AssertColor(WorkTypeTint.EvaluateAt(0.42f), palette.EvaluateAt(0.42f));
            AssertColor(WorkTypeTint.Evaluate(7, 20, 1),
                WorkTypeTint.Evaluate(7, 20, 1, WorkTypeTint.DefaultMinLevel,
                    WorkTypeTint.DefaultMaxPassion, palette));
            AssertColor(WorkTypeTint.EvaluateAt(0.42f),
                WorkTypeTint.EvaluateAt(0.42f, palette));
            AssertEqual(0, SkillTintRules.ClampStop(-4));
            AssertEqual(4, SkillTintRules.ClampStop(9));
            AssertColor(WorkTypeTint.Worst, SkillTintRules.Default(-1));
            AssertColor(WorkTypeTint.Overcap, SkillTintRules.Default(99));
        }

        private static void TestSkillTintOverridesClampAndDynamic()
        {
            TintColor hostile = new TintColor(2f, -1f, float.NaN, 0.2f);
            TintColor clamped = SkillTintRules.ClampColor(2f, -1f, float.NaN);
            AssertEqualFloat(1f, clamped.R);
            AssertEqualFloat(0f, clamped.G);
            AssertEqualFloat(0f, clamped.B);
            AssertEqualFloat(1f, clamped.A);
            AssertColor(clamped, SkillTintRules.Resolve(SkillTintRules.Mid, true, hostile));
            AssertColor(SkillTintRules.Default(SkillTintRules.AboveCap),
                SkillTintRules.Resolve(99, false, hostile));
            AssertColor(SkillTintRules.Default(SkillTintRules.Lowest),
                SkillTintRules.Resolve(-3, false, hostile));

            List<SkillTintOverride> overrides = new List<SkillTintOverride>
            {
                new SkillTintOverride(SkillTintRules.Lowest, 0.1f, 0.2f, 0.3f),
                new SkillTintOverride(SkillTintRules.High, 4f, -2f, float.NaN),
                new SkillTintOverride(SkillTintRules.AboveCap, 0.9f, 0.1f, 0.2f)
            };
            SkillTintPalette palette = SkillTintRules.BuildPalette(overrides);
            AssertColor(new TintColor(0.1f, 0.2f, 0.3f, 1f),
                palette.Get(SkillTintRules.Lowest));
            AssertColor(new TintColor(1f, 0f, 0f, 1f),
                palette.Get(SkillTintRules.High));
            AssertColor(new TintColor(0.9f, 0.1f, 0.2f, 1f),
                palette.Get(SkillTintRules.AboveCap));
            AssertColor(WorkTypeTint.Orange, palette.Get(SkillTintRules.Mid));
            AssertColor(palette.Get(SkillTintRules.AboveCap),
                palette.Evaluate(21, 20, 2));
            AssertColor(palette.Get(SkillTintRules.Lowest), palette.EvaluateAt(0f));
            AssertColor(palette.Get(SkillTintRules.High), palette.EvaluateAt(1f));
            AssertColor(palette.Get(SkillTintRules.High),
                palette.Evaluate(20, 20, 2));
            AssertColor(new TintColor(0.9f, 0.1f, 0.2f, 1f),
                WorkTypeTint.Evaluate(25, 20, 2, WorkTypeTint.DefaultMinLevel,
                    WorkTypeTint.DefaultMaxPassion, palette));

            SkillTintPalette alt = SkillTintRules.BuildPalette(new[]
            {
                new SkillTintOverride(SkillTintRules.Mid, 0.2f, 0.8f, 0.4f)
            });
            AssertColor(new TintColor(0.2f, 0.8f, 0.4f, 1f),
                alt.EvaluateAt(2f / 3f));
            Assert(alt.EvaluateAt(0.5f).G
                    != palette.EvaluateAt(0.5f).G,
                "overriding a stop changes the interpolated gradient");
            Assert(alt.Evaluate(10, 20, 0).G
                    != palette.Evaluate(10, 20, 0).G,
                "evaluate uses the active palette");

            SkillTintPalette duplicate = SkillTintRules.BuildPalette(new[]
            {
                new SkillTintOverride(SkillTintRules.Lowest, 1f, 1f, 1f),
                new SkillTintOverride(SkillTintRules.Lowest, 0f, 0f, 0f)
            });
            AssertColor(new TintColor(0f, 0f, 0f, 1f),
                duplicate.Get(SkillTintRules.Lowest));
            SkillTintPalette clampedStop = SkillTintRules.BuildPalette(new[]
            {
                new SkillTintOverride(99, 0.4f, 0.5f, 0.6f)
            });
            AssertColor(new TintColor(0.4f, 0.5f, 0.6f, 1f),
                clampedStop.Get(SkillTintRules.AboveCap));
        }

        private static void TestSplitMergeDragDropRules()
        {
            OrderedWork.SplitMergeDropResolution add = OrderedWork.SplitMergeDragRules.Resolve(
                fromOrigin: true, mergeMode: false, dropInOrigin: false, dropInDest: true,
                hasMergeDropIndex: false);
            Assert(add.AddToDraft && !add.RemoveFromDraft && !add.ReorderMergeDraft,
                "Origin to split destination copies into the draft");
            OrderedWork.SplitMergeDropResolution addReorder = OrderedWork.SplitMergeDragRules.Resolve(
                fromOrigin: true, mergeMode: true, dropInOrigin: false, dropInDest: true,
                hasMergeDropIndex: true);
            Assert(addReorder.AddToDraft && !addReorder.RemoveFromDraft && addReorder.ReorderMergeDraft,
                "Origin to merge destination adds and reorders to the drop slot");
            OrderedWork.SplitMergeDropResolution remove = OrderedWork.SplitMergeDragRules.Resolve(
                fromOrigin: false, mergeMode: true, dropInOrigin: true, dropInDest: false,
                hasMergeDropIndex: true);
            Assert(!remove.AddToDraft && remove.RemoveFromDraft && !remove.ReorderMergeDraft,
                "Destination to origin removes from the draft");
            OrderedWork.SplitMergeDropResolution reorder = OrderedWork.SplitMergeDragRules.Resolve(
                fromOrigin: false, mergeMode: true, dropInOrigin: false, dropInDest: true,
                hasMergeDropIndex: true);
            Assert(!reorder.AddToDraft && !reorder.RemoveFromDraft && reorder.ReorderMergeDraft,
                "Destination to merge destination reorders the draft");
        }

        private static void TestSplitMergeDragDropRulesInvalid()
        {
            OrderedWork.SplitMergeDropResolution splitDest = OrderedWork.SplitMergeDragRules.Resolve(
                fromOrigin: false, mergeMode: false, dropInOrigin: false, dropInDest: true,
                hasMergeDropIndex: true);
            Assert(!splitDest.AddToDraft && !splitDest.RemoveFromDraft && !splitDest.ReorderMergeDraft,
                "Split destination ignores a drag started in the draft");
            OrderedWork.SplitMergeDropResolution noIndex = OrderedWork.SplitMergeDragRules.Resolve(
                fromOrigin: false, mergeMode: true, dropInOrigin: false, dropInDest: true,
                hasMergeDropIndex: false);
            Assert(!noIndex.ReorderMergeDraft, "Merge reorder requires a target slot");
            OrderedWork.SplitMergeDropResolution sameColumn = OrderedWork.SplitMergeDragRules.Resolve(
                fromOrigin: true, mergeMode: false, dropInOrigin: true, dropInDest: false,
                hasMergeDropIndex: false);
            Assert(!sameColumn.AddToDraft && !sameColumn.RemoveFromDraft && !sameColumn.ReorderMergeDraft,
                "Origin to origin leaves the draft unchanged");
        }

        private static void TestPaintGesturePaintsCells()
        {
            UiPaintGesture gesture = new UiPaintGesture("paint-test");
            Assert(!gesture.Active, "a fresh paint gesture is idle");
            Assert(gesture.TryDown(4, UiDragPaintGesture.LeftButton), "left press starts painting");
            Assert(gesture.Active && !gesture.Erase && gesture.LastCell == 4,
                "press records the cell and the paint mode");
            Assert(!gesture.TryDown(5, UiDragPaintGesture.LeftButton),
                "a second press does not restart the gesture");
            Assert(!gesture.TryDrag(4, UiDragPaintGesture.LeftButton),
                "dragging inside the same cell does not repaint it");
            Assert(gesture.TryDrag(5, UiDragPaintGesture.LeftButton),
                "dragging into a new cell paints it");
            AssertEqual(5, gesture.LastCell);
            Assert(gesture.End(), "release ends the active gesture");
            Assert(!gesture.Active && !gesture.End(), "release cleanup is idempotent");
            Assert(gesture.TryDown(0, UiDragPaintGesture.LeftButton),
                "release cleanup allows reusing the helper on another surface");
            Assert(gesture.TryDrag(1, UiDragPaintGesture.LeftButton),
                "the reused gesture paints the next cell");
            gesture.Reset();
            Assert(!gesture.Active, "reset clears the gesture");
        }

        private static void TestPaintGestureEraseAndIgnore()
        {
            UiPaintGesture gesture = new UiPaintGesture("erase-test");
            Assert(!gesture.TryDown(2, 2), "middle button never starts painting");
            Assert(!gesture.Active, "an ignored button leaves the gesture idle");
            Assert(gesture.TryDown(2, UiDragPaintGesture.RightButton), "right press starts erasing");
            Assert(gesture.Active && gesture.Erase, "right press erases");
            Assert(!gesture.TryDrag(3, UiDragPaintGesture.LeftButton),
                "another button never continues the active gesture");
            Assert(gesture.TryDrag(3, UiDragPaintGesture.RightButton),
                "right drag continues erasing");
            AssertEqual(UiDragPaintGesture.RightButton, gesture.Button);
            Assert(!gesture.TryDown(1, UiDragPaintGesture.LeftButton),
                "a new press is ignored while erasing");
            gesture.End();
            Assert(gesture.TryDown(1, UiDragPaintGesture.LeftButton),
                "a fresh left press paints after cleanup");
            Assert(!gesture.Erase, "left press is not an erase");
        }

        private static void TestDragPaintGesture()
        {
            Assert(UiDragPaintGesture.IsPaintButton(UiDragPaintGesture.LeftButton),
                "Left button paints");
            Assert(UiDragPaintGesture.IsPaintButton(UiDragPaintGesture.RightButton),
                "Right button paints (erase)");
            Assert(!UiDragPaintGesture.IsPaintButton(2),
                "Middle button is not a paint gesture");
            Assert(!UiDragPaintGesture.IsErase(UiDragPaintGesture.LeftButton),
                "Left button paints the selected brush");
            Assert(UiDragPaintGesture.IsErase(UiDragPaintGesture.RightButton),
                "Right button erases");
        }

        private static void TestDragReleasePoll()
        {
            Assert(UiDragRelease.ShouldCancel(true, false, true),
                "Active drag is cancelled on Repaint with the button up");
            Assert(!UiDragRelease.ShouldCancel(true, true, true),
                "A held button keeps the drag active");
            Assert(!UiDragRelease.ShouldCancel(true, false, false),
                "MouseUp/input passes keep the drag until Repaint");
            Assert(!UiDragRelease.ShouldCancel(false, false, true),
                "Idle drag state has nothing to cancel");
        }

        private static void TestDragCardGestureRemove()
        {
            Assert(UiDragCardGesture.IsRemove(UiDragCardGesture.RightButton, 1),
                "Right-click removes the card");
            Assert(UiDragCardGesture.IsRemove(UiDragCardGesture.RightButton, 2),
                "Right-click removes the card even after a rapid second click");
            Assert(!UiDragCardGesture.IsRemove(UiDragCardGesture.LeftButton, 2),
                "Double-click no longer removes the card");
            Assert(!UiDragCardGesture.IsRemove(UiDragCardGesture.LeftButton, 1),
                "A single left click does not remove the card");
            Assert(!UiDragCardGesture.IsRemove(2, 1),
                "Middle click does not remove the card");
        }

        private static void TestDragCardGestureDragStart()
        {
            Assert(UiDragCardGesture.IsDragStart(UiDragCardGesture.LeftButton, 1),
                "A plain left press starts the drag");
            Assert(!UiDragCardGesture.IsDragStart(UiDragCardGesture.LeftButton, 2),
                "The second press of a double-click does not start a drag");
            Assert(!UiDragCardGesture.IsDragStart(UiDragCardGesture.RightButton, 1),
                "Right-click never starts a drag");
        }

        private static void TestWorkEditorSelectionToggle()
        {
            WorkEditorState state = new WorkEditorState();
            state.WorkDraft.Add("A");
            state.WorkDraft.Add("B");
            Assert(state.ToggleSelection("A"), "Clicking an unselected work selects it");
            Assert(state.SelectedWorkType == "A", "A is the selected WorkType");
            Assert(!state.ToggleSelection("A"), "Pressing the selected work again deselects it");
            Assert(state.SelectedWorkType == null, "Repeated click clears the selection");
            Assert(state.ToggleSelection("B"), "Clicking another work selects it");
            Assert(state.SelectedWorkType == "B", "B is the selected WorkType");
            Assert(!state.ToggleSelection(null), "Null click changes nothing");
            Assert(state.SelectedWorkType == "B", "Null click keeps the selection");
        }

        private static void TestWorkEditorHoverFollow()
        {
            WorkEditorState state = new WorkEditorState();
            state.WorkDraft.Add("A");
            state.WorkDraft.Add("B");
            Assert(state.MetadataWorkTypeName == null, "No metadata target without selection or hover");
            state.SetHover("B");
            Assert(state.MetadataWorkTypeName == "B", "Stats follow the hovered work while unselected");
            state.ToggleSelection("A");
            Assert(state.MetadataWorkTypeName == "A", "Selected work wins over hover");
            state.SetHover("B");
            Assert(state.MetadataWorkTypeName == "A", "Hover does not move fixed stats");
            state.Deselect();
            Assert(state.MetadataWorkTypeName == "B", "After deselect stats follow hover again");
            state.SetHover(null);
            Assert(state.MetadataWorkTypeName == null, "Clearing hover leaves no metadata target");
            state.SetHover("A");
            state.SetHover(null);
            Assert(state.MetadataWorkTypeName == null, "Leaving the work rows clears the hover target");
        }

        private static void TestWorkEditorDeselect()
        {
            WorkEditorState state = new WorkEditorState();
            state.WorkDraft.Add("A");
            Assert(!state.HasSelection, "Starts without a selection");
            state.ToggleSelection("A");
            Assert(state.HasSelection && state.SelectedWorkType == "A", "Clicking selects the work");
            state.SetHover(null);
            Assert(state.MetadataWorkTypeName == "A", "Selected work stays fixed without hover");
            state.Deselect();
            Assert(!state.HasSelection && state.SelectedWorkType == null, "Deselect clears the selection");
            Assert(state.MetadataWorkTypeName == null, "Deselect without hover leaves no stats target");
            state.Deselect();
            Assert(!state.HasSelection, "Deselect without a selection changes nothing");
            Assert(state.SelectedWorkType == null, "Deselect without a selection keeps it empty");
        }

        private static void TestWorkEditorGiverHover()
        {
            WorkEditorState state = new WorkEditorState();
            state.WorkDraft.Add("A");
            state.WorkDraft.Add("B");
            state.ToggleSelection("A");
            state.SetHover("B");
            state.HoverSelectedGiver();
            Assert(state.HoveredWorkType == "A", "Hovering a giver row targets the selected work");
            Assert(state.MetadataWorkTypeName == "A", "Giver hover keeps the stats on the selected work");
            state.Deselect();
            state.SetHover("B");
            state.HoverSelectedGiver();
            Assert(state.HoveredWorkType == "B", "Giver hover without a selection leaves hover untouched");
            Assert(state.MetadataWorkTypeName == "B", "Giver hover without a selection keeps following hover");
        }

        private static void TestWorkEditorGiversFollowHover()
        {
            WorkEditorState state = new WorkEditorState();
            state.WorkDraft.Add("A");
            state.WorkDraft.Add("B");
            state.SetHover("B");
            Assert(state.MetadataWorkTypeName == "B", "Givers follow the hovered work while unselected");
            state.SetHover(null, true);
            Assert(state.MetadataWorkTypeName == "B", "Entering the giver column keeps the hovered work visible");
            state.HoverSelectedGiver();
            Assert(state.MetadataWorkTypeName == "B", "Giver hover without a selection keeps the hovered work");
            state.SetHover(null);
            Assert(state.MetadataWorkTypeName == null, "Leaving the giver column clears the hovered work");
            state.ToggleSelection("A");
            state.SetHover("B", true);
            Assert(state.MetadataWorkTypeName == "A", "A selected work keeps the givers fixed");
            state.HoverSelectedGiver();
            Assert(state.MetadataWorkTypeName == "A", "Giver hover keeps givers and stats on the selection");
            state.Deselect();
            Assert(state.MetadataWorkTypeName == "A", "Deselecting follows the last giver hover target");
        }

        private static void TestWorkEditorGiversToggleWithoutSelection()
        {
            WorkEditorState state = new WorkEditorState();
            bool initial = state.GiversExpanded;
            state.SetHover("A");
            Assert(!state.HasSelection, "No work is selected in this scenario");
            Assert(state.MetadataWorkTypeName == "A", "Hover provides the displayed work without a selection");
            state.ToggleGivers();
            Assert(state.GiversExpanded == !initial, "Givers toggle works with nothing selected");
            Assert(state.MetadataWorkTypeName == "A", "Givers toggle keeps the hovered work target");
            state.ToggleGivers();
            Assert(state.GiversExpanded == initial, "Givers toggle switches back with nothing selected");
        }

        private static void TestInventoryLocalNavigationRules()
        {
            const string groupKey = "group:a";
            Assert(!EquipmentInventoryLocalNavigation.ShouldCollapseSelection(false, false, groupKey, groupKey),
                "Non-inventory context never collapses to Global");
            Assert(!EquipmentInventoryLocalNavigation.ShouldCollapseSelection(true, true, groupKey, groupKey),
                "Clicking the selected group from Global opens Local instead of keeping Global");
            Assert(!EquipmentInventoryLocalNavigation.ShouldCollapseSelection(true, false, "group:b", groupKey),
                "Clicking another group opens its Local view");
            Assert(EquipmentInventoryLocalNavigation.ShouldCollapseSelection(true, false, groupKey, groupKey),
                "Clicking the selected group while on Local collapses to Global");
        }

        private static void TestWorkEditorRemoveSemantics()
        {
            WorkEditorState state = new WorkEditorState();
            state.WorkDraft.Add("A");
            state.WorkDraft.Add("B");
            state.WorkDraft.Add("C");
            state.ToggleSelection("B");
            Assert(state.RemoveWorkType("A"), "Removing a non-selected work succeeds");
            Assert(state.SelectedWorkType == "B", "Removing a non-selected work keeps the selection");
            Assert(string.Join(",", state.WorkDraft) == "B,C", "Remaining work order is preserved");
            state.SetHover("B");
            Assert(state.RemoveWorkType("B"), "Removing the selected work succeeds");
            Assert(state.SelectedWorkType == null, "Removing the selected work deselects it");
            Assert(state.HoveredWorkType == null, "Removing the selected work clears its hover");
            Assert(!state.RemoveWorkType("missing"), "Missing work is not removed");
            Assert(string.Join(",", state.WorkDraft) == "C", "Unrelated work stays in the list");
        }

        private static void TestWorkEditorAddSelects()
        {
            WorkEditorState state = new WorkEditorState();
            state.WorkDraft.Add("A");
            Assert(state.AddWorkType("B"), "Adding a worktype succeeds");
            Assert(state.SelectedWorkType == "B", "Adding a work selects it");
            Assert(string.Join(",", state.WorkDraft) == "A,B", "Added work appends at the end");
            Assert(state.AddWorkType("A"), "Adding an existing work succeeds");
            Assert(state.SelectedWorkType == "A", "Adding an existing work selects it");
            AssertEqual(2, state.WorkDraft.Count);
            Assert(!state.AddWorkType(null), "Null add is ignored");
            Assert(state.SelectedWorkType == "A", "Null add keeps the selection");
        }

        private static void TestAddTypeRowLayout()
        {
            const float textX = 8f;
            const float available = 200f;
            const float iconSize = UiSpacing.IconSmall;
            const float gap = UiSpacing.Pad;
            // R24 S14: the label rect is the whole text area left of the icon so the
            // label is never elided while there is space; the icon follows the text.
            AssertEqualFloat(available - iconSize - gap,
                AddTypeRowLayout.TextWidth(available, 80f, iconSize, gap));
            AssertEqualFloat(textX + 80f + gap, AddTypeRowLayout.IconX(textX, available, 80f, iconSize, gap));
            AssertEqualFloat(available - iconSize - gap,
                AddTypeRowLayout.TextWidth(available, 400f, iconSize, gap));
            AssertEqualFloat(textX + available - iconSize,
                AddTypeRowLayout.IconX(textX, available, 400f, iconSize, gap));
            AssertEqualFloat(0f, AddTypeRowLayout.TextWidth(available, -10f, iconSize, gap));
            AssertEqualFloat(textX + gap, AddTypeRowLayout.IconX(textX, available, -10f, iconSize, gap));
        }

        private static void TestAddTypeWindowContentRow()
        {
            const float icon = UiSpacing.IconSmall;
            const float gap = UiSpacing.Pad;
            AssertEqualFloat(200f + UiSpacing.EllipsisSlack + AddTypeRowLayout.EllipsisPadding + icon + gap,
                AddTypeRowLayout.ContentWidth(200f, icon, gap));
            AssertEqualFloat(UiSpacing.EllipsisSlack + AddTypeRowLayout.EllipsisPadding + icon + gap,
                AddTypeRowLayout.ContentWidth(-40f, icon, gap));

            AssertEqualFloat(AddTypeRowLayout.MaxWindowWidth,
                AddTypeRowLayout.MaxWindowWidthForScreen(0f));
            AssertEqualFloat(AddTypeRowLayout.MaxWindowWidth,
                AddTypeRowLayout.MaxWindowWidthForScreen(-10f));
            AssertEqualFloat(AddTypeRowLayout.MaxWindowWidth,
                AddTypeRowLayout.MaxWindowWidthForScreen(1920f));
            AssertEqualFloat(600f - AddTypeRowLayout.ScreenMargin * 2f,
                AddTypeRowLayout.MaxWindowWidthForScreen(600f));
            AssertEqualFloat(AddTypeRowLayout.MinWindowWidth,
                AddTypeRowLayout.MaxWindowWidthForScreen(AddTypeRowLayout.MinWindowWidth + 8f));
            // R25 S20: the picker max width is about 30% narrower than the old 900 px cap.
            AssertEqualFloat(630f, AddTypeRowLayout.MaxWindowWidth);
            Assert(AddTypeRowLayout.MinWindowWidth >= 300f
                    && AddTypeRowLayout.MinWindowWidth < 460f,
                "The picker keeps a sensible minimum below the old width");
            AssertEqualFloat(AddTypeRowLayout.MaxWindowWidth,
                AddTypeRowLayout.MaxWindowWidthForScreen(700f));
        }

        private static void TestEllipsisSlackFitting()
        {
            // RimWorld keeps the whole label only when the rect is at least 13 px wider.
            AssertEqualFloat(100f + UiSpacing.EllipsisSlack + 1f, UiSpacing.FitLabelWidth(100f, 300f));
            AssertEqualFloat(50f, UiSpacing.FitLabelWidth(100f, 50f));
            AssertEqualFloat(0f, UiSpacing.FitLabelWidth(0f, 300f));
            AssertEqualFloat(0f, UiSpacing.FitLabelWidth(-5f, 300f));
            AssertEqualFloat(0f, UiSpacing.FitLabelWidth(100f, 0f));
            AssertEqualFloat(0f, UiSpacing.FitLabelWidth(100f, -20f));
            Assert(UiSpacing.FitLabelWidth(100f, 300f) >= 100f + UiSpacing.EllipsisSlack,
                "A fitted label rect leaves the ellipsis slack");
        }

        private static void TestFocusRowNumbers()
        {
            AssertEqual(1, FocusRowNumbers.Priority(0));
            AssertEqual(3, FocusRowNumbers.Priority(2));
            AssertEqual(1, FocusRowNumbers.Priority(-2));
            AssertEqual(4, FocusRowNumbers.Remaining(3, 0));
            AssertEqual(6, FocusRowNumbers.Remaining(3, 2));
            AssertEqual(1, FocusRowNumbers.Remaining(0, 0));
            AssertEqual(1, FocusRowNumbers.Remaining(-4, -1));
        }

        private static void TestScheduleTabMetrics()
        {
            AssertEqualFloat(
                ScheduleTabMetrics.HoursModuleHeight + ScheduleTabMetrics.FocusModuleHeight
                    + ScheduleTabMetrics.ZoneMinHeight + ScheduleTabMetrics.ModuleGap * 2f,
                ScheduleTabMetrics.MinContentHeight);
            Assert(ScheduleTabMetrics.DefaultViewportHeight >= ScheduleTabMetrics.MinContentHeight,
                "The default window fits the whole Schedule tab without scrolling");
            // R26 S25/S27: the hours module lost its separate button row and the
            // default window is derived from the content minimum.
            AssertEqualFloat(136f, ScheduleTabMetrics.HoursModuleHeight);
            AssertEqualFloat(ScheduleTabMetrics.MinContentHeight + ScheduleTabMetrics.ScrollGutter,
                ScheduleTabMetrics.DefaultContentHeight);
            AssertEqualFloat(ScheduleTabMetrics.MinContentHeight,
                ScheduleTabMetrics.DefaultViewportHeight);
            AssertEqualFloat(ScheduleTabMetrics.ZoneMinHeight,
                ScheduleTabMetrics.ZoneModuleHeight(ScheduleTabMetrics.DefaultViewportHeight));
            AssertEqualFloat(ScheduleTabMetrics.ZoneMinHeight,
                ScheduleTabMetrics.ZoneModuleHeight(400f));
            Assert(ScheduleTabMetrics.ZoneMinHeight
                    >= ScheduleTabMetrics.ZoneContentHeight + UiPanel.Padding * 2f,
                "The Zone module holds its content without a scrollbar");
            Assert(ScheduleTabMetrics.FocusModuleHeight >= ScheduleTabMetrics.FocusContentHeight(6, 6),
                "The Focus module fits six priority rows and six action buttons");
            Assert(ScheduleTabMetrics.FocusModuleHeight < ScheduleTabMetrics.FocusContentHeight(8, 6),
                "More than six priority rows scroll inside the list");
            Assert(ScheduleTabMetrics.FocusContentHeight(3, 6) > 0f,
                "The Focus requirement is positive");

            AssertEqualFloat(ScheduleTabMetrics.DefaultContentHeight + ScheduleTabMetrics.WindowChromeHeight,
                ScheduleTabMetrics.DefaultWindowHeight);
            AssertEqualFloat(ScheduleTabMetrics.DefaultContentHeight,
                ScheduleTabMetrics.WindowContentHeight(ScheduleTabMetrics.DefaultWindowHeight));
            AssertEqualFloat(ScheduleTabMetrics.DefaultViewportHeight,
                ScheduleTabMetrics.WindowViewportHeight(ScheduleTabMetrics.DefaultWindowHeight));
            AssertEqualFloat(ScheduleTabMetrics.MinContentWidth + ScheduleTabMetrics.ScrollGutter
                    + ScheduleTabMetrics.WindowChromeWidth,
                ScheduleTabMetrics.MinWindowWidth);
            Assert(ScheduleTabMetrics.WindowViewportWidth(ScheduleTabMetrics.MinWindowWidth)
                    >= ScheduleTabMetrics.MinContentWidth,
                "The minimum window width fits the Schedule tab without horizontal scrolling");
            Assert(ScheduleTabMetrics.WindowViewportWidth(ScheduleTabMetrics.DefaultWindowWidth)
                    >= ScheduleTabMetrics.MinContentWidth,
                "The default window width fits the Schedule tab without horizontal scrolling");
            Assert(ScheduleTabMetrics.DefaultWindowWidth > ScheduleTabMetrics.MinWindowWidth,
                "The panel stays resizable horizontally");
            Assert(ScheduleTabMetrics.DefaultWindowHeight > ScheduleTabMetrics.MinWindowHeight,
                "The panel stays resizable vertically");
            Assert(ScheduleTabMetrics.WindowViewportHeight(ScheduleTabMetrics.MinWindowHeight)
                    < ScheduleTabMetrics.MinContentHeight,
                "Shorter windows scroll the Schedule tab instead of forcing a taller minimum");
        }

        private static void TestFocusPlanningHiddenScheduleLayout()
        {
            Assert(ScheduleTabMetrics.HoursModuleHeightFor(false)
                    < ScheduleTabMetrics.HoursModuleHeightFor(true),
                "Hiding the Focus row shrinks the Schedule hours module");
            AssertEqualFloat(0f, ScheduleTabMetrics.FocusModuleHeightFor(false));
            AssertEqualFloat(ScheduleTabMetrics.FocusModuleHeight,
                ScheduleTabMetrics.FocusModuleHeightFor(true));
            Assert(ScheduleTabMetrics.MinContentHeightFor(false)
                    < ScheduleTabMetrics.MinContentHeightFor(true),
                "Hiding Focus reduces the Schedule tab minimum content height");
            AssertEqualFloat(
                ScheduleTabMetrics.HoursModuleHeightFor(false)
                    + ScheduleTabMetrics.ZoneMinHeight + ScheduleTabMetrics.ModuleGap,
                ScheduleTabMetrics.MinContentHeightFor(false));
            float viewport = ScheduleTabMetrics.DefaultViewportHeight;
            float zoneOn = ScheduleTabMetrics.ZoneModuleHeight(viewport, true);
            float zoneOff = ScheduleTabMetrics.ZoneModuleHeight(viewport, false);
            AssertEqualFloat(ScheduleTabMetrics.ZoneMinHeight, zoneOn);
            Assert(zoneOff > zoneOn, "The Zone module takes the freed Focus space");
            AssertEqualFloat(
                viewport - ScheduleTabMetrics.HoursModuleHeightFor(false)
                    - ScheduleTabMetrics.ModuleGap,
                zoneOff);
            AssertEqualFloat(ScheduleTabMetrics.ZoneMinHeight,
                ScheduleTabMetrics.ZoneModuleHeight(100f, false));
            AssertEqualFloat(ScheduleTabMetrics.MinContentHeightFor(true),
                ScheduleTabMetrics.MinContentHeight);
            AssertEqualFloat(ScheduleTabMetrics.MinContentHeightFor(true)
                    + ScheduleTabMetrics.ScrollGutter,
                ScheduleTabMetrics.DefaultContentHeight);
        }

        private static void TestScheduleHoursTitleRow()
        {
            ScheduleHoursTitleSlots row = ScheduleTabMetrics.HoursTitleRow(860f, 60f);
            Assert(row.TitleWidth >= 60f + UiSpacing.EllipsisSlack,
                "The title keeps its measured width with the ellipsis slack");
            AssertEqualFloat(ScheduleTabMetrics.HoursButtonWidth, row.LoadWidth);
            AssertEqualFloat(ScheduleTabMetrics.HoursButtonWidth, row.SaveWidth);
            Assert(row.LoadX >= row.TitleWidth, "Load starts beside the title");
            Assert(row.LoadX + row.LoadWidth <= row.SaveX, "Load and Save do not overlap");
            Assert(row.SaveX + row.SaveWidth <= row.BrushX, "The brush starts after Save");
            Assert(row.BrushWidth >= ScheduleTabMetrics.HoursBrushMinWidth
                    && row.BrushWidth <= ScheduleTabMetrics.HoursBrushMaxWidth,
                "The brush keeps a usable width and caps at its maximum");
            Assert(row.BrushX + row.BrushWidth <= 860f, "The title row stays inside the module");
            AssertEqualFloat(ScheduleTabMetrics.HoursBrushMaxWidth,
                ScheduleTabMetrics.HoursTitleRow(2000f, 60f).BrushWidth);

            ScheduleHoursTitleSlots narrow = ScheduleTabMetrics.HoursTitleRow(230f, 60f);
            Assert(narrow.LoadWidth > 0f && narrow.SaveWidth > 0f,
                "Buttons stay available when the row narrows");
            Assert(narrow.LoadX + narrow.LoadWidth <= narrow.SaveX,
                "Narrow row keeps Load and Save apart");
            Assert(narrow.SaveX + narrow.SaveWidth <= 230f,
                "Narrow row keeps Save inside the module");
            AssertEqualFloat(0f, narrow.BrushWidth);

            ScheduleHoursTitleSlots tiny = ScheduleTabMetrics.HoursTitleRow(120f, 60f);
            AssertEqualFloat(0f, tiny.LoadWidth);
            AssertEqualFloat(0f, tiny.SaveWidth);
            Assert(tiny.TitleWidth <= 120f, "Tiny row keeps the title inside the module");

            ScheduleHoursTitleSlots empty = ScheduleTabMetrics.HoursTitleRow(0f, 60f);
            AssertEqualFloat(0f, empty.TitleWidth);
            AssertEqualFloat(0f, empty.LoadWidth);
            ScheduleHoursTitleSlots negative = ScheduleTabMetrics.HoursTitleRow(-40f, 60f);
            AssertEqualFloat(0f, negative.TitleWidth);
        }

        private static void TestPresetDialogWindowMetrics()
        {
            AssertEqual(0, PresetDialogMetrics.VisibleRows(0));
            AssertEqual(0, PresetDialogMetrics.VisibleRows(-3));
            AssertEqual(3, PresetDialogMetrics.VisibleRows(3));
            AssertEqual(PresetDialogMetrics.MaxVisibleRows, PresetDialogMetrics.VisibleRows(40));
            AssertEqual(4, PresetDialogMetrics.VisibleRows(40, 4));

            AssertEqualFloat(0f, PresetDialogMetrics.ListContentHeight(0));
            float threeRows = 3f * PresetDialogMetrics.RowHeight + 2f * PresetDialogMetrics.RowGap;
            AssertEqualFloat(threeRows, PresetDialogMetrics.ListContentHeight(3));
            AssertEqualFloat(PresetDialogMetrics.EmptyStateHeight, PresetDialogMetrics.ListBodyHeight(0));
            AssertEqualFloat(threeRows, PresetDialogMetrics.ListBodyHeight(3));
            float cappedRows = PresetDialogMetrics.MaxVisibleRows * PresetDialogMetrics.RowHeight
                + (PresetDialogMetrics.MaxVisibleRows - 1) * PresetDialogMetrics.RowGap;
            AssertEqualFloat(cappedRows, PresetDialogMetrics.ListBodyHeight(40));

            // R27: preset dialogs are ~15% wider so saved-item labels keep a right margin.
            AssertEqualFloat(414f, PresetDialogMetrics.MinWindowWidth);
            AssertEqualFloat(720f, PresetDialogMetrics.MaxWindowWidth);
            AssertEqualFloat(96f, PresetDialogMetrics.LabelColumnWidth);
            const float labelRightPadding = 8f;

            PresetRowAction[] actions = { PresetRowAction.Load, PresetRowAction.Delete };
            float actionsWidth = PresetDialogMetrics.WideActionWidth
                + PresetDialogMetrics.CompactActionWidth + PresetDialogMetrics.Gap;
            AssertEqualFloat(actionsWidth, PresetDialogMetrics.ActionsWidth(actions, PresetDialogMetrics.Gap));

            // Measured window widths stay inside the compact preset bounds.
            const float margin = PresetDialogMetrics.WindowMargin;
            AssertEqualFloat(PresetDialogMetrics.MinWindowWidth,
                PresetDialogMetrics.WindowWidth(10f, margin,
                    PresetDialogMetrics.MinWindowWidth, PresetDialogMetrics.MaxWindowWidth));
            AssertEqualFloat(PresetDialogMetrics.MaxWindowWidth,
                PresetDialogMetrics.WindowWidth(2000f, margin,
                    PresetDialogMetrics.MinWindowWidth, PresetDialogMetrics.MaxWindowWidth));
            PresetDialogSize compact = PresetDialogMetrics.PromptWindowSize(
                200f, 120f, margin, 1920f);
            Assert(compact.Height >= PresetDialogMetrics.MinWindowHeight
                    && compact.Width >= PresetDialogMetrics.MinWindowWidth
                    && compact.Width <= PresetDialogMetrics.MaxWindowWidth,
                "Preset width and height stay inside their compact bounds");

            AssertEqualFloat(PresetDialogMetrics.MaxWindowWidth,
                PresetDialogMetrics.MaxWindowWidthForScreen(0f, PresetDialogMetrics.MaxWindowWidth));
            AssertEqualFloat(500f - PresetDialogMetrics.ScreenMargin * 2f,
                PresetDialogMetrics.MaxWindowWidthForScreen(500f, PresetDialogMetrics.MaxWindowWidth));
            AssertEqualFloat(700f - PresetDialogMetrics.ScreenMargin * 2f,
                PresetDialogMetrics.MaxWindowWidthForScreen(700f, PresetDialogMetrics.MaxWindowWidth));

            PresetDialogSize prompt = PresetDialogMetrics.PromptWindowSize(40f, 80f, margin, 1920f);
            AssertEqualFloat(PresetDialogMetrics.MinWindowWidth, prompt.Width);
            AssertEqualFloat(PresetDialogMetrics.HeaderHeight + PresetDialogMetrics.BodyPadding * 2f
                + 80f + margin * 2f, prompt.Height);
            PresetDialogSize shortPrompt = PresetDialogMetrics.PromptWindowSize(40f, 20f, margin, 1920f);
            AssertEqualFloat(PresetDialogMetrics.MinWindowHeight, shortPrompt.Height);
            PresetDialogSize widePrompt = PresetDialogMetrics.PromptWindowSize(400f, 80f, margin, 1920f);
            AssertEqualFloat(400f + UiSpacing.EllipsisSlack + UiSpacing.EllipsisPadding
                + labelRightPadding
                + PresetDialogMetrics.BodyPadding * 2f + margin * 2f, widePrompt.Width);
            PresetDialogSize maxPrompt = PresetDialogMetrics.PromptWindowSize(1000f, 80f, margin, 1920f);
            AssertEqualFloat(600f, maxPrompt.Width);

            PresetDialogSize empty = PresetDialogMetrics.PickerWindowSize(
                0, PresetDialogMetrics.PickerRowWidth(0f, null), false, 0f, margin, 1920f);
            Assert(empty.Height >= PresetDialogMetrics.MinWindowHeight,
                "An empty list keeps a usable window height");
        }

        private static void TestPresetDialogRowLayout()
        {
            AssertEqualFloat(PresetDialogMetrics.WideActionWidth,
                PresetDialogMetrics.ActionWidth(PresetRowAction.Load));
            AssertEqualFloat(PresetDialogMetrics.WideActionWidth,
                PresetDialogMetrics.ActionWidth(PresetRowAction.Overwrite));
            AssertEqualFloat(PresetDialogMetrics.WideActionWidth,
                PresetDialogMetrics.ActionWidth(PresetRowAction.Assign));
            AssertEqualFloat(PresetDialogMetrics.CompactActionWidth,
                PresetDialogMetrics.ActionWidth(PresetRowAction.Delete));
            AssertEqualFloat(PresetDialogMetrics.CompactActionWidth,
                PresetDialogMetrics.ActionWidth(PresetRowAction.Rename));
            AssertEqualFloat(0f, PresetDialogMetrics.ActionWidth(PresetRowAction.None));

            PresetRowAction[] actions = { PresetRowAction.Load, PresetRowAction.Delete };
            float actionsWidth = PresetDialogMetrics.ActionsWidth(actions, PresetDialogMetrics.Gap);
            PresetRowSlots slots = PresetDialogMetrics.RowSlots(400f, actionsWidth, PresetDialogMetrics.Gap);
            AssertEqualFloat(0f, slots.LabelX);
            AssertEqualFloat(400f - actionsWidth - PresetDialogMetrics.Gap, slots.LabelWidth);
            AssertEqualFloat(slots.LabelWidth + PresetDialogMetrics.Gap, slots.ActionsX);
            AssertEqualFloat(actionsWidth, slots.ActionsWidth);
            AssertEqualFloat(400f, slots.ActionsX + slots.ActionsWidth);

            PresetRowSlots noActions = PresetDialogMetrics.RowSlots(300f, 0f, PresetDialogMetrics.Gap);
            AssertEqualFloat(300f, noActions.LabelWidth);
            AssertEqualFloat(300f, noActions.ActionsX);
            PresetRowSlots tiny = PresetDialogMetrics.RowSlots(80f, actionsWidth, PresetDialogMetrics.Gap);
            AssertEqualFloat(0f, tiny.LabelWidth);
            Assert(tiny.ActionsX >= 0f && tiny.ActionsX + tiny.ActionsWidth <= 80f + 0.001f,
                "Tiny rows keep their action buttons inside the row");
            PresetRowSlots negative = PresetDialogMetrics.RowSlots(-10f, actionsWidth, PresetDialogMetrics.Gap);
            AssertEqualFloat(0f, negative.LabelWidth);
            AssertEqualFloat(0f, negative.ActionsWidth);

            // The row card yields exactly the action width plus the gap so actions stay flush right.
            AssertEqualFloat(slots.ActionsX, slots.LabelWidth + PresetDialogMetrics.Gap);
            AssertEqualFloat(actionsWidth,
                PresetDialogMetrics.ActionWidth(actions[0]) + PresetDialogMetrics.Gap
                    + PresetDialogMetrics.ActionWidth(actions[1]));
        }

        private static void TestPresetDialogActionRow()
        {
            float[] widths = { 92f, 92f, 92f };
            AssertEqualFloat(92f * 3f + 4f * 2f, PresetDialogMetrics.ActionRowWidth(widths, 4f));
            AssertEqualFloat(300f - (92f * 3f + 8f),
                PresetDialogMetrics.ActionRowStart(300f, widths, 4f));
            AssertEqualFloat(0f, PresetDialogMetrics.ActionRowStart(200f, widths, 4f));

            float[] fitted = PresetDialogMetrics.FitActionWidths(widths, 200f, 4f);
            AssertEqual(3, fitted.Length);
            for (int i = 0; i < fitted.Length; i++)
            {
                Assert(fitted[i] > 0f && fitted[i] < 92f, "Each button shrinks but stays usable");
            }
            Assert(PresetDialogMetrics.ActionRowWidth(fitted, 4f) <= 200f + 0.001f,
                "Fitted action buttons stay inside the row");
            AssertEqualFloat(fitted[0], fitted[2]);
            float[] same = PresetDialogMetrics.FitActionWidths(widths, 800f, 4f);
            AssertEqualFloat(92f, same[0]);
            AssertEqual(0, PresetDialogMetrics.FitActionWidths(new float[0], 300f, 4f).Length);
            AssertEqual(0, PresetDialogMetrics.FitActionWidths(null, 300f, 4f).Length);
        }

        private static void TestApplyAllDialogSideBySideLayout()
        {
            float gap = PresetDialogMetrics.Gap;
            float[] widths = PresetDialogMetrics.SideBySideWidths(260f, 2, gap);
            AssertEqual(2, widths.Length);
            AssertEqualFloat((260f - gap) * 0.5f, widths[0]);
            AssertEqualFloat(widths[0], widths[1]);
            AssertEqualFloat(260f, widths[0] + gap + widths[1]);
            Assert(widths[0] > 0f && widths[1] > 0f,
                "Both side-by-side buttons keep usable width");
            float[] single = PresetDialogMetrics.SideBySideWidths(110f, 1, gap);
            AssertEqual(1, single.Length);
            AssertEqualFloat(110f, single[0]);
            float[] tiny = PresetDialogMetrics.SideBySideWidths(gap, 2, gap);
            AssertEqual(2, tiny.Length);
            AssertEqualFloat(0f, tiny[0]);
            AssertEqualFloat(0f, tiny[1]);
            AssertEqual(0, PresetDialogMetrics.SideBySideWidths(260f, 0, gap).Length);
            float[] negative = PresetDialogMetrics.SideBySideWidths(-20f, 2, gap);
            AssertEqualFloat(0f, negative[0]);
            AssertEqualFloat(0f, negative[1]);
        }

        private static void TestPresetDialogSelection()
        {
            AssertEqual(-1, PresetDialogSelection.Clamp(0, 0));
            AssertEqual(0, PresetDialogSelection.Clamp(-2, 3));
            AssertEqual(2, PresetDialogSelection.Clamp(9, 3));
            AssertEqual(1, PresetDialogSelection.Clamp(1, 3));
            AssertEqual(-1, PresetDialogSelection.Move(0, 0, 1));
            AssertEqual(0, PresetDialogSelection.Move(-1, 3, 1));
            AssertEqual(2, PresetDialogSelection.Move(-1, 3, -1));
            AssertEqual(1, PresetDialogSelection.Move(0, 3, 1));
            AssertEqual(0, PresetDialogSelection.Move(0, 3, -1));
            AssertEqual(2, PresetDialogSelection.Move(2, 3, 1));
            AssertEqual(1, PresetDialogSelection.Move(1, 3, 0));
            AssertEqual(-1, PresetDialogSelection.Move(-1, 3, 0));
            Assert(!PresetDialogSelection.IsActivation(0), "Zero clicks do not activate");
            Assert(!PresetDialogSelection.IsActivation(1), "A single click selects instead of activating");
            Assert(PresetDialogSelection.IsActivation(2), "A double click activates the row");
            Assert(PresetDialogSelection.IsActivation(3), "Extra clicks still activate the row");
        }

        private static void TestUiBorderStateSelection()
        {
            AssertEqual((int)UiBorderLayer.Hover, (int)UiBorderPrecedence.Resolve(true, true, true));
            AssertEqual((int)UiBorderLayer.Hover, (int)UiBorderPrecedence.Resolve(true, false, false));
            AssertEqual((int)UiBorderLayer.StateSelected, (int)UiBorderPrecedence.Resolve(false, true, true));
            AssertEqual((int)UiBorderLayer.State, (int)UiBorderPrecedence.Resolve(false, false, true));
            AssertEqual((int)UiBorderLayer.Selected, (int)UiBorderPrecedence.Resolve(false, true, false));
            AssertEqual((int)UiBorderLayer.Default, (int)UiBorderPrecedence.Resolve(false, false, false));
            AssertEqual(UiBorderPrecedence.SelectedThickness,
                UiBorderPrecedence.Thickness(UiBorderLayer.StateSelected));
            AssertEqual(UiBorderPrecedence.StateThickness,
                UiBorderPrecedence.Thickness(UiBorderLayer.State));
            Assert(UiBorderPrecedence.Thickness(UiBorderLayer.StateSelected)
                    > UiBorderPrecedence.Thickness(UiBorderLayer.State),
                "A selected state row keeps the state color with selected thickness");
            Assert(UiBorderPrecedence.UsesStateColor(UiBorderLayer.StateSelected),
                "State+selected draws the state color");
            Assert(!UiBorderPrecedence.UsesStateColor(UiBorderLayer.Selected),
                "Plain selection draws the selection color");
        }

        private static void TestAddTypeWindowWidth()
        {
            const float chrome = 120f;
            AssertEqualFloat(AddTypeRowLayout.MinWindowWidth,
                AddTypeRowLayout.WindowWidth(80f, chrome));
            AssertEqualFloat(AddTypeRowLayout.MinWindowWidth,
                AddTypeRowLayout.WindowWidth(200f, chrome));
            AssertEqualFloat(520f, AddTypeRowLayout.WindowWidth(400f, chrome));
            AssertEqualFloat(AddTypeRowLayout.MaxWindowWidth,
                AddTypeRowLayout.WindowWidth(900f, chrome));
            AssertEqualFloat(AddTypeRowLayout.MinWindowWidth,
                AddTypeRowLayout.WindowWidth(-50f, -20f));
            AssertEqualFloat(480f, AddTypeRowLayout.WindowWidth(400f, 80f, 460f, 760f));
            AssertEqualFloat(460f, AddTypeRowLayout.WindowWidth(100f, 80f, 460f, 400f));
        }

        private static void TestWorkPanelColumnLayout()
        {
            float[] widths = { 940f, 1100f, 1600f };
            for (int i = 0; i < widths.Length; i++)
            {
                WorkPanelMetrics.ColumnWidths(widths[i], out float left, out float middle, out float metadata);
                Assert(left >= WorkPanelMetrics.LeftColumnMin, "Left column respects its minimum");
                Assert(middle >= WorkPanelMetrics.MiddleColumnMin, "Middle column respects its minimum");
                Assert(metadata >= WorkPanelMetrics.MetadataColumnMin, "Metadata column respects its minimum");
                AssertEqualFloat(widths[i], left + middle + metadata + WorkPanelMetrics.ModuleGap * 2f);
            }
            WorkPanelMetrics.ColumnWidths(1100f, out float l, out float m, out float meta);
            AssertEqualFloat(352f, l);
            AssertEqualFloat(363f, m);
            AssertEqualFloat(369f, meta);
            WorkPanelMetrics.ColumnWidths(10000f, out float cappedLeft, out float cappedMiddle, out float wideMeta);
            AssertEqualFloat(WorkPanelMetrics.LeftColumnMax, cappedLeft);
            AssertEqualFloat(WorkPanelMetrics.MiddleColumnMax, cappedMiddle);
            Assert(wideMeta > WorkPanelMetrics.MetadataColumnMin, "Wide layouts give the surplus to metadata");
            AssertEqualFloat(10000f, cappedLeft + cappedMiddle + wideMeta + WorkPanelMetrics.ModuleGap * 2f);
        }

        private static void TestWorkPanelWorkTypesHeader()
        {
            const float minContent = WorkPanelMetrics.LeftColumnMin - WorkPanelMetrics.ModulePadding * 2f;
            AssertEqualFloat(308f, minContent);
            WorkTypesHeaderSlots slots = WorkPanelMetrics.WorkTypesHeader(minContent);
            Assert(slots.TitleWidth > 100f, "Module title keeps usable width beside the preset buttons");
            Assert(slots.TitleWidth + WorkPanelMetrics.ModuleHeaderGap <= slots.LoadX,
                "Title row does not overlap the Load button");
            Assert(slots.LoadX + slots.PresetButtonWidth <= slots.SaveX,
                "Load and Save buttons do not overlap");
            Assert(slots.SaveX + slots.PresetButtonWidth <= minContent,
                "Load/Save buttons stay inside the work types module content");
            Assert(slots.RecommendX >= 0f, "Recommend button starts inside the content");
            Assert(slots.RecommendX + slots.RecommendWidth <= slots.GiversX,
                "Recommend button does not overlap Givers");
            Assert(slots.GiversX + slots.GiversWidth <= slots.AddX,
                "Givers button does not overlap Add");
            Assert(slots.AddX + slots.AddWidth <= slots.ClipboardX,
                "Add button does not overlap Clipboard");
            Assert(slots.ClipboardX + slots.ClipboardWidth <= minContent,
                "Clipboard button stays inside the work types module content");
            AssertEqualFloat(WorkPanelMetrics.ClipboardButtonWidth, slots.ClipboardWidth);
            AssertEqualFloat(WorkPanelMetrics.ModuleHeaderHeight, WorkPanelMetrics.WorkTypesTitleRowHeight);
            AssertEqualFloat(WorkPanelMetrics.ModuleHeaderHeight, WorkPanelMetrics.WorkTypesToolbarHeight);
            AssertEqualFloat(WorkPanelMetrics.WorkTypesHeaderHeight,
                WorkPanelMetrics.WorkTypesTitleRowHeight + WorkPanelMetrics.ModuleHeaderGap
                + WorkPanelMetrics.WorkTypesToolbarHeight);
        }

        private static void TestWorkPanelSectionHeights()
        {
            float contentHeight = 588f;
            float skills = WorkPanelMetrics.SkillsSectionHeight(contentHeight);
            float baseStats = WorkPanelMetrics.BaseStatsHeight(contentHeight);
            Assert(skills >= WorkPanelMetrics.MinSkillsSectionHeight, "Skills section keeps a usable minimum");
            Assert(baseStats > 0f, "Base stats keep the remaining room");
            AssertEqualFloat(contentHeight, skills + baseStats + WorkPanelMetrics.MetadataSectionGap);

            float smallHeight = 120f;
            float smallSkills = WorkPanelMetrics.SkillsSectionHeight(smallHeight);
            float smallBase = WorkPanelMetrics.BaseStatsHeight(smallHeight);
            Assert(smallSkills <= smallHeight, "Skills section never exceeds the module content");
            AssertEqualFloat(0f, smallBase);
            AssertEqualFloat(smallHeight, smallSkills + smallBase + WorkPanelMetrics.MetadataSectionGap);

            float bodyHeight = 500f;
            float expandedStats = WorkPanelMetrics.ExpandedStatsHeight(bodyHeight);
            float expandedList = WorkPanelMetrics.ExpandedListHeight(bodyHeight);
            Assert(expandedStats >= WorkPanelMetrics.MinExpandedStatsHeight
                && expandedStats <= WorkPanelMetrics.MaxExpandedStatsHeight,
                "Expanded specialized stats stay within bounds");
            Assert(expandedList > 0f, "Giver list keeps the remaining room");
            AssertEqualFloat(bodyHeight, expandedStats + expandedList + WorkPanelMetrics.ModuleGap);

            float tinyBody = 80f;
            float tinyStats = WorkPanelMetrics.ExpandedStatsHeight(tinyBody);
            float tinyList = WorkPanelMetrics.ExpandedListHeight(tinyBody);
            Assert(tinyStats <= tinyBody, "Expanded stats never overflow the module content");
            AssertEqualFloat(0f, tinyList);
            AssertEqualFloat(tinyBody, tinyStats + tinyList + WorkPanelMetrics.ModuleGap);
        }

        private static void TestWorkPanelUnableSectionHeight()
        {
            AssertEqualFloat(0f, WorkPanelMetrics.UnableSectionHeight(0));
            AssertEqualFloat(0f, WorkPanelMetrics.UnableSectionHeight(-3));
            float header = UiSpacing.Pad + WorkPanelMetrics.ModuleHeaderHeight + UiSpacing.Pad;
            AssertEqualFloat(header + WorkPanelMetrics.UnableRowHeight,
                WorkPanelMetrics.UnableSectionHeight(1));
            AssertEqualFloat(header + WorkPanelMetrics.UnableRowHeight * 3f,
                WorkPanelMetrics.UnableSectionHeight(3));
            AssertEqualFloat(header + WorkPanelMetrics.UnableRowHeight * 5f,
                WorkPanelMetrics.UnableSectionHeight(5));
            AssertEqualFloat(WorkPanelMetrics.UnableSectionHeight(5),
                WorkPanelMetrics.UnableSectionHeight(6));
            AssertEqualFloat(WorkPanelMetrics.UnableSectionHeight(5),
                WorkPanelMetrics.UnableSectionHeight(50));
            AssertEqual(5, WorkPanelMetrics.MaxUnableVisibleRows);
        }

        private static void TestEquipmentGlobalPreviewResolution()
        {
            List<EquipmentEntry> entries = new List<EquipmentEntry>
            {
                new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "a" },
                new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "b" }
            };
            EquipmentEntry? found = EquipmentGlobalPreviewResolution.Resolve(entries, "group:b");
            Assert(found != null && found.GroupId == "b", "Preview entry resolves by key");
            AssertEqual(2, EquipmentGlobalPreviewResolution.OrderOf(entries, "group:b"));
            EquipmentEntry moved = entries[1];
            entries.RemoveAt(1);
            entries.Insert(0, moved);
            EquipmentEntry? again = EquipmentGlobalPreviewResolution.Resolve(entries, "group:b");
            Assert(ReferenceEquals(again, moved), "Preview follows the same live entry after reorder");
            AssertEqual(1, EquipmentGlobalPreviewResolution.OrderOf(entries, "group:b"));
            Assert(EquipmentGlobalPreviewResolution.Resolve(entries, "group:missing") == null,
                "Unknown key resolves to no preview entry");
            Assert(EquipmentGlobalPreviewResolution.Resolve(null, "group:b") == null,
                "Null list resolves to no preview entry");
            AssertEqual(0, EquipmentGlobalPreviewResolution.OrderOf(null, "group:b"));
        }

        private static void TestEquipmentGlobalGroupSubLabel()
        {
            string sub = EquipmentGlobalPreviewResolution.GroupSubLabel(3, "A2", "Inventory");
            Assert(string.Equals(sub, "#3 · A2 · Inventory", StringComparison.Ordinal),
                "Expected #3 · A2 · Inventory but got " + sub);
            Assert(sub.IndexOf("#3", StringComparison.Ordinal) == 0,
                "Sublabel starts with the live execution position");
            Assert(sub.IndexOf("A2", StringComparison.Ordinal) > 0,
                "Sublabel carries the alternatives badge as text");
            Assert(sub.IndexOf("Inventory", StringComparison.Ordinal) > 0,
                "Sublabel keeps the location");
            string ghost = EquipmentGlobalPreviewResolution.GroupGhostSubLabel(3, "A2", "Inventory");
            Assert(string.Equals(ghost, "#3 · A2 · Inventory", StringComparison.Ordinal),
                "Expected #3 · A2 · Inventory but got " + ghost);
            Assert(ghost.IndexOf("A2", StringComparison.Ordinal) > 0,
                "Ghost sublabel restores the AN alternatives badge between position and location");
            AssertEqual(3, ghost.Split(new[] { " \u00b7 " }, StringSplitOptions.None).Length);
            Assert(ghost.Split(new[] { " \u00b7 " }, StringSplitOptions.None)[1] == "A2",
                "Ghost sublabel places the AN alternatives indicator between position and location");
            string cell = EquipmentGlobalPreviewResolution.CellSubLabel(3, "A2", "Arm · Outer");
            Assert(string.Equals(cell, "#3 · A2 · Arm · Outer", StringComparison.Ordinal),
                "Expected #3 · A2 · Arm · Outer but got " + cell);
        }

        private static void TestScheduleSanitizeToAnything()
        {
            List<string> available = new List<string> { "Anything", "Work", "Sleep" };
            AssertEqual("Work", ScheduleRules.SanitizeSlot("Work", available, "Anything"));
            AssertEqual("Anything", ScheduleRules.SanitizeSlot("", available, "Anything"));
            AssertEqual("Anything", ScheduleRules.SanitizeSlot(null, available, "Anything"));
            AssertEqual("Anything", ScheduleRules.SanitizeSlot("RemovedModAssignment", available, "Anything"));
            AssertEqual("Anything", ScheduleRules.SanitizeSlot("work", available, "Anything"));
        }

        private static void TestScheduleSanitizeFirstAvailable()
        {
            List<string> available = new List<string> { "Work", "Sleep" };
            AssertEqual("Work", ScheduleRules.SanitizeSlot("", available, null));
            AssertEqual("Work", ScheduleRules.SanitizeSlot("RemovedModAssignment", available, ""));
            AssertEqual("Work", ScheduleRules.SanitizeSlot(null, available, "Anything"));
            AssertEqual("Sleep", ScheduleRules.SanitizeSlot("Sleep", available, "Work"));
        }

        private static void TestScheduleSanitizeSlots()
        {
            List<string> available = new List<string> { "Anything", "Work", "Sleep" };
            List<string> slots = ScheduleRules.SanitizeSlots(
                new List<string> { "", "RemovedModAssignment" }, 4, available, "Anything");
            AssertEqual(4, slots.Count);
            Assert(slots.All(slot => slot == "Anything"), "Every missing or unknown hour becomes Anything");
            List<string> kept = ScheduleRules.SanitizeSlots(
                new List<string> { "Work", "Sleep" }, 2, available, "Anything");
            Assert(string.Join(",", kept) == "Work,Sleep", "Valid slots keep their assignment");
        }

        private static void TestSchedulePresetNormalization()
        {
            List<string> available = new List<string> { "Anything", "Work", "Sleep" };
            List<string> normalized = ScheduleRules.NormalizePresetSlots(
                new List<string> { "Work", "", "RemovedModAssignment", "Sleep" }, available, "Anything");
            AssertEqual(24, normalized.Count);
            AssertEqual("Work", normalized[0]);
            AssertEqual("Anything", normalized[1]);
            AssertEqual("Anything", normalized[2]);
            AssertEqual("Sleep", normalized[3]);
            AssertEqual("Anything", normalized[4]);
            AssertEqual("Anything", normalized[23]);

            List<string> truncated = ScheduleRules.NormalizePresetSlots(
                Enumerable.Repeat("Sleep", 30).ToList(), available, "Anything");
            AssertEqual(24, truncated.Count);
            Assert(truncated.All(slot => slot == "Sleep"), "Extra slots are truncated while valid hours survive");

            List<string> empty = ScheduleRules.NormalizePresetSlots(null, available, "Anything");
            AssertEqual(24, empty.Count);
            Assert(empty.All(slot => slot == "Anything"), "A missing slot list normalizes to 24 Anything hours");
        }

        private static void TestScheduleHourGradient()
        {
            ScheduleHourColor midnight = ScheduleRules.HourColor(0f);
            Assert(midnight.B > midnight.R && midnight.B > midnight.G,
                "Midnight is blue/violet (blue dominates red and green)");
            Assert(midnight.B > 0.35f, "Midnight keeps a visible blue/violet channel");
            ScheduleHourColor noon = ScheduleRules.HourColor(12f);
            Assert(noon.R >= noon.G && noon.G > noon.B, "Noon is warm yellow/orange toward yellow");
            Assert(noon.R > 0.8f && noon.G > 0.7f, "Noon is bright");
            ScheduleHourColor morning = ScheduleRules.HourColor(7f);
            Assert(morning.R > morning.G && morning.G > morning.B, "Morning is orange");
            ScheduleHourColor evening = ScheduleRules.HourColor(19f);
            Assert(evening.B > evening.G, "Evening transitions back toward blue/violet");
            for (int hour = 0; hour < 24; hour++)
            {
                ScheduleHourColor color = ScheduleRules.HourColor(hour);
                Assert(color.R >= 0f && color.R <= 1f, "Red stays in range at hour " + hour);
                Assert(color.G >= 0f && color.G <= 1f, "Green stays in range at hour " + hour);
                Assert(color.B >= 0f && color.B <= 1f, "Blue stays in range at hour " + hour);
            }
        }

        private static void TestScheduleHourGradientWrapAndInterpolation()
        {
            ScheduleHourColor midnight = ScheduleRules.HourColor(0f);
            ScheduleHourColor wrapped = ScheduleRules.HourColor(24f);
            AssertEqualFloat(midnight.R, wrapped.R);
            AssertEqualFloat(midnight.G, wrapped.G);
            AssertEqualFloat(midnight.B, wrapped.B);
            ScheduleHourColor before = ScheduleRules.HourColor(-1f);
            ScheduleHourColor late = ScheduleRules.HourColor(23f);
            AssertEqualFloat(before.R, late.R);
            AssertEqualFloat(before.G, late.G);
            AssertEqualFloat(before.B, late.B);
            ScheduleHourColor overflow = ScheduleRules.HourColor(30f);
            ScheduleHourColor six = ScheduleRules.HourColor(6f);
            AssertEqualFloat(overflow.R, six.R);
            AssertEqualFloat(overflow.G, six.G);
            AssertEqualFloat(overflow.B, six.B);

            ScheduleHourColor seven = ScheduleRules.HourColor(7f);
            ScheduleHourColor half = ScheduleRules.HourColor(6.5f);
            AssertBetween(half.R, six.R, seven.R);
            AssertBetween(half.G, six.G, seven.G);
            AssertBetween(half.B, six.B, seven.B);
            AssertEqualFloat((six.R + seven.R) * 0.5f, half.R);
            AssertEqualFloat((six.G + seven.G) * 0.5f, half.G);
            AssertEqualFloat((six.B + seven.B) * 0.5f, half.B);
            ScheduleHourColor nan = ScheduleRules.HourColor(float.NaN);
            AssertEqualFloat(midnight.R, nan.R);
            AssertEqualFloat(midnight.G, nan.G);
            AssertEqualFloat(midnight.B, nan.B);
        }

        private static void TestZoneTargetMatching()
        {
            ZoneTarget target = ZoneTarget.ForArea(3, "Area_3", "Docs");
            Assert(!target.Unrestricted, "Area target is not unrestricted");
            AssertEqual("Docs", target.AreaLabel);
            Assert(target.MatchesArea(3, "other"), "Area id match wins");
            Assert(target.MatchesArea(9, "Area_3"), "Unique load id matches when the numeric id changed");
            Assert(!target.MatchesArea(9, "Area_9"), "Other area does not match");
            ZoneTarget unrestricted = ZoneTarget.UnrestrictedTarget;
            Assert(unrestricted.Unrestricted, "Unrestricted target flag");
            Assert(!unrestricted.MatchesArea(3, "Area_3"), "Unrestricted never matches an area");
        }

        private static void TestZoneBindingUpsert()
        {
            List<ZoneBinding> bindings = new List<ZoneBinding>
            {
                new ZoneBinding { MapUniqueId = 1, AreaId = 10, AreaUniqueId = "A10", AreaLabel = "Old" },
                new ZoneBinding { MapUniqueId = 1, AreaId = 11, AreaUniqueId = "A11", AreaLabel = "Duplicate" },
                new ZoneBinding { MapUniqueId = 2, AreaId = 20, AreaUniqueId = "A20", AreaLabel = "Keep" }
            };
            List<ZoneBinding> updated = ZonePolicyRules.UpsertBinding(
                bindings, 1, ZoneTarget.ForArea(12, "A12", "New"));
            AssertEqual(2, updated.Count);
            ZoneBinding map1 = ZonePolicyRules.FindBinding(updated, 1);
            Assert(map1 != null && map1.AreaId == 12 && map1.AreaUniqueId == "A12"
                && map1.AreaLabel == "New" && !map1.Unrestricted, "Map 1 binding is replaced with the target");
            ZoneBinding map2 = ZonePolicyRules.FindBinding(updated, 2);
            Assert(map2 != null && map2.AreaId == 20 && map2.AreaUniqueId == "A20",
                "Other map binding is preserved");
            ZoneBinding original = ZonePolicyRules.FindBinding(bindings, 1);
            Assert(original != null && original.AreaId == 10, "Input bindings are not mutated");

            List<ZoneBinding> cleared = ZonePolicyRules.UpsertBinding(updated, 1, ZoneTarget.UnrestrictedTarget);
            ZoneBinding clearedMap = ZonePolicyRules.FindBinding(cleared, 1);
            Assert(clearedMap != null && clearedMap.Unrestricted && clearedMap.AreaId == 0
                && clearedMap.AreaUniqueId == "" && clearedMap.AreaLabel == "",
                "Unrestricted target clears area fields");
            Assert(ZonePolicyRules.FindBinding(cleared, 2) != null, "Other map survives unrestricted");

            List<ZoneBinding> single = ZonePolicyRules.UpsertBinding(null, 5, ZoneTarget.UnrestrictedTarget);
            AssertEqual(1, single.Count);
            Assert(ZonePolicyRules.FindBinding(single, 5) != null, "Null list is treated as empty");
        }

        private static void TestZoneBindingMapZero()
        {
            List<ZoneBinding> bindings = new List<ZoneBinding>
            {
                new ZoneBinding
                {
                    MapUniqueId = 0,
                    AreaId = 10,
                    AreaUniqueId = "A10",
                    AreaLabel = "Barn",
                    ZoneKey = "Barn"
                },
                new ZoneBinding
                {
                    MapUniqueId = 1,
                    AreaId = 20,
                    AreaUniqueId = "A20",
                    AreaLabel = "Docs",
                    ZoneKey = "Docs"
                }
            };
            List<ZoneBinding> updated = ZonePolicyRules.UpsertBinding(
                bindings, 0, ZoneTarget.ForArea(12, "A12", "New"));
            AssertEqual(2, updated.Count);
            ZoneBinding map0 = ZonePolicyRules.FindBinding(updated, 0);
            Assert(map0 != null && map0.MapUniqueId == 0 && map0.AreaId == 12
                    && map0.AreaUniqueId == "A12" && map0.AreaLabel == "New"
                    && !map0.Unrestricted,
                "Map 0 binding is replaced with the target");
            ZoneBinding map1 = ZonePolicyRules.FindBinding(updated, 1);
            Assert(map1 != null && map1.MapUniqueId == 1 && map1.AreaId == 20,
                "Other map binding is preserved when upserting map 0");
            Assert(ZonePolicyRules.FindBinding(bindings, 0)!.AreaId == 10,
                "Input map 0 binding is not mutated");

            List<ZoneBinding> cleared = ZonePolicyRules.UpsertBinding(
                updated, 0, ZoneTarget.UnrestrictedTarget);
            ZoneBinding clearedMap0 = ZonePolicyRules.FindBinding(cleared, 0);
            Assert(clearedMap0 != null && clearedMap0.Unrestricted
                    && clearedMap0.AreaId == 0 && clearedMap0.AreaLabel == "",
                "Map 0 binding can be cleared to Unrestricted");
            Assert(ZonePolicyRules.FindBinding(cleared, 1) != null,
                "Map 1 survives clearing map 0");

            List<ZoneBinding> none = ZonePolicyRules.UpsertBinding(
                updated, SafeZoneRules.UnsetMapUniqueId,
                ZoneTarget.ForArea(99, "A99", "Ignored"));
            AssertEqual(2, none.Count);
            Assert(ZonePolicyRules.FindBinding(none, SafeZoneRules.UnsetMapUniqueId) == null,
                "Unset map sentinel never stores a binding");

            List<ZoneBinding> overrides = new List<ZoneBinding>
            {
                ZonePolicyRules.FindBinding(updated, 0)!
            };
            NormalZoneResolution map0Override = SafeZoneRules.ResolveNormalZone(
                true, false, "Home", overrides, 0);
            Assert(map0Override.Kind == NormalZoneResolutionKind.Override
                    && map0Override.Binding != null
                    && map0Override.Binding.MapUniqueId == 0
                    && map0Override.Binding.AreaId == 12,
                "Normal-zone override treats map 0 as a valid unlinked map id");
            NormalZoneResolution linkedMap = SafeZoneRules.ResolveNormalZone(
                true, false, "New", overrides, 2);
            Assert(linkedMap.Kind == NormalZoneResolutionKind.Shared
                    && linkedMap.Binding != null
                    && linkedMap.Binding.MapUniqueId == 2
                    && linkedMap.Binding.AreaLabel == "New",
                "Linked map resolves the shared normal-zone assignment by area name");
        }

        private static void TestZoneBindingResolution()
        {
            List<ZoneBinding> bindings = new List<ZoneBinding>
            {
                new ZoneBinding { MapUniqueId = 1, AreaId = 7, AreaUniqueId = "U7", AreaLabel = "Farm" }
            };
            ZoneTarget saved = ZonePolicyRules.EffectiveTarget(bindings, 1, true, 99, "U99");
            Assert(!saved.Unrestricted && saved.AreaId == 7 && saved.AreaUniqueId == "U7",
                "Saved binding wins over the live area");
            ZoneTarget live = ZonePolicyRules.EffectiveTarget(bindings, 2, true, 99, "U99");
            Assert(!live.Unrestricted && live.AreaId == 99 && live.AreaUniqueId == "U99",
                "Missing binding falls back to the live area");
            ZoneTarget none = ZonePolicyRules.EffectiveTarget(bindings, 2, false, 0, "");
            Assert(none.Unrestricted, "Missing binding and live area means Unrestricted");
            List<ZoneBinding> unrestricted = ZonePolicyRules.UpsertBinding(bindings, 1, ZoneTarget.UnrestrictedTarget);
            ZoneTarget explicitClear = ZonePolicyRules.EffectiveTarget(unrestricted, 1, true, 99, "U99");
            Assert(explicitClear.Unrestricted, "Saved Unrestricted binding wins over a stale live area");
        }

        private static void TestZoneBulkAssignment()
        {
            List<ZonePawnBindings> pawns = new List<ZonePawnBindings>
            {
                new ZonePawnBindings
                {
                    PawnId = "A",
                    Bindings = new List<ZoneBinding>
                    {
                        new ZoneBinding { MapUniqueId = 1, AreaId = 1, AreaUniqueId = "U1", AreaLabel = "Old" },
                        new ZoneBinding { MapUniqueId = 2, AreaId = 9, AreaUniqueId = "U9", AreaLabel = "Other" }
                    }
                },
                new ZonePawnBindings { PawnId = "B" },
                new ZonePawnBindings { PawnId = "A" }
            };
            List<ZonePawnBindings> result = ZonePolicyRules.AssignBulk(
                pawns, 1, ZoneTarget.ForArea(5, "U5", "Farm"));
            AssertEqual(2, result.Count);
            AssertEqual("A", result[0].PawnId);
            AssertEqual("B", result[1].PawnId);
            ZoneBinding a1 = ZonePolicyRules.FindBinding(result[0].Bindings, 1);
            ZoneBinding a2 = ZonePolicyRules.FindBinding(result[0].Bindings, 2);
            ZoneBinding b1 = ZonePolicyRules.FindBinding(result[1].Bindings, 1);
            Assert(a1 != null && a1.AreaId == 5 && a1.AreaLabel == "Farm", "Pawn A receives the bulk target");
            Assert(a2 != null && a2.AreaId == 9, "Pawn A keeps another map binding");
            Assert(b1 != null && b1.AreaId == 5, "Pawn B receives the bulk target");
            ZoneBinding originalA = ZonePolicyRules.FindBinding(pawns[0].Bindings, 1);
            Assert(originalA != null && originalA.AreaId == 1, "Input bindings are not mutated");
            AssertEqual(0, ZonePolicyRules.AssignBulk(null, 1, ZoneTarget.ForArea(5, "U5", "Farm")).Count);
        }

        private static void TestZoneUsageCounts()
        {
            List<ZonePawnUsage> usages = new List<ZonePawnUsage>
            {
                new ZonePawnUsage
                {
                    PawnId = "A",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 1, AreaId = 5, AreaUniqueId = "U5" } }
                },
                new ZonePawnUsage
                {
                    PawnId = "B",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 1, AreaId = 5, AreaUniqueId = "U5" } }
                },
                new ZonePawnUsage
                {
                    PawnId = "C",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 1, AreaId = 5, AreaUniqueId = "U5" } },
                    LiveHasArea = true,
                    LiveAreaId = 5,
                    LiveAreaUniqueId = "U5"
                },
                new ZonePawnUsage
                {
                    PawnId = "D",
                    LiveHasArea = true,
                    LiveAreaId = 5,
                    LiveAreaUniqueId = "U5"
                },
                new ZonePawnUsage
                {
                    PawnId = "E",
                    LiveHasArea = true,
                    LiveAreaId = 6,
                    LiveAreaUniqueId = "U6"
                },
                new ZonePawnUsage
                {
                    PawnId = "F",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 2, AreaId = 5, AreaUniqueId = "U5" } }
                }
            };
            AssertEqual(4, ZonePolicyRules.UsedByCount(usages, 1, ZoneTarget.ForArea(5, "U5", "Farm")));
            AssertEqual(1, ZonePolicyRules.UsedByCount(usages, 1, ZoneTarget.ForArea(6, "U6", "Docs")));
            AssertEqual(1, ZonePolicyRules.UsedByCount(
                new List<ZonePawnUsage> { usages[5] }, 2, ZoneTarget.ForArea(5, "U5", "Farm")));
            AssertEqual(0, ZonePolicyRules.UsedByCount(null, 1, ZoneTarget.ForArea(5, "U5", "Farm")));
        }

        private static void TestZoneAffectedPawns()
        {
            List<ZonePawnUsage> usages = new List<ZonePawnUsage>
            {
                new ZonePawnUsage
                {
                    PawnId = "A",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 1, AreaId = 5, AreaUniqueId = "U5" } }
                },
                new ZonePawnUsage
                {
                    PawnId = "B",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 1, AreaId = 5, AreaUniqueId = "U5" } },
                    LiveHasArea = true,
                    LiveAreaId = 5,
                    LiveAreaUniqueId = "U5"
                },
                new ZonePawnUsage
                {
                    PawnId = "C",
                    LiveHasArea = true,
                    LiveAreaId = 5,
                    LiveAreaUniqueId = "U5"
                },
                new ZonePawnUsage
                {
                    PawnId = "D",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 1, AreaId = 5, AreaUniqueId = "U5" } }
                },
                new ZonePawnUsage
                {
                    PawnId = "E",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 1, AreaId = 6, AreaUniqueId = "U6" } }
                },
                new ZonePawnUsage
                {
                    PawnId = "F",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 1, AreaId = 6, AreaUniqueId = "U6" } },
                    LiveHasArea = true,
                    LiveAreaId = 5,
                    LiveAreaUniqueId = "U5"
                },
                new ZonePawnUsage
                {
                    PawnId = "G",
                    Bindings = new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 2, AreaId = 5, AreaUniqueId = "U5" } }
                }
            };
            List<string> affected = ZonePolicyRules.AffectedPawnIds(usages, 1, ZoneTarget.ForArea(5, "U5", "Farm"));
            AssertSequence(new[] { "A", "B", "C", "D", "F" }, affected);
            List<string> byUnique = ZonePolicyRules.AffectedPawnIds(usages, 1, ZoneTarget.ForArea(99, "U5", "Farm"));
            AssertSequence(new[] { "A", "B", "C", "D", "F" }, byUnique);
            AssertEqual(0, ZonePolicyRules.AffectedPawnIds(null, 1, ZoneTarget.ForArea(5, "U5", "Farm")).Count);
        }

        private static void TestZoneDeleteReassignment()
        {
            List<ZoneBinding> bindings = new List<ZoneBinding>
            {
                new ZoneBinding { MapUniqueId = 1, AreaId = 5, AreaUniqueId = "U5", AreaLabel = "Old" },
                new ZoneBinding { MapUniqueId = 2, AreaId = 5, AreaUniqueId = "U5", AreaLabel = "Other map" },
                new ZoneBinding { MapUniqueId = 1, AreaId = 6, AreaUniqueId = "U6", AreaLabel = "Keep" }
            };
            ZoneTarget deleted = ZoneTarget.ForArea(5, "U5", "Old");
            List<ZoneBinding> reassigned = ZonePolicyRules.ReassignForDelete(
                bindings, 1, deleted, ZoneTarget.ForArea(7, "U7", "Replacement"));
            AssertEqual(3, reassigned.Count);
            ZoneBinding updated = reassigned[0];
            Assert(updated.MapUniqueId == 1 && updated.AreaId == 7 && updated.AreaUniqueId == "U7"
                && updated.AreaLabel == "Replacement", "Matching binding is replaced");
            Assert(reassigned[1].MapUniqueId == 2 && reassigned[1].AreaId == 5, "Other map binding is preserved");
            Assert(reassigned[2].MapUniqueId == 1 && reassigned[2].AreaId == 6, "Non-matching binding is preserved");
            Assert(bindings[0].AreaId == 5, "Input bindings are not mutated");

            List<ZoneBinding> cleared = ZonePolicyRules.ReassignForDelete(
                bindings, 1, deleted, ZoneTarget.UnrestrictedTarget);
            Assert(cleared[0].Unrestricted && cleared[0].AreaId == 0 && cleared[0].AreaUniqueId == ""
                && cleared[0].AreaLabel == "", "Unrestricted replacement clears the deleted area");
            Assert(cleared[1].AreaId == 5 && !cleared[1].Unrestricted, "Other map is untouched by unrestricted delete");

            List<ZoneBinding> byUnique = ZonePolicyRules.ReassignForDelete(
                bindings, 1, ZoneTarget.ForArea(99, "U5", "Old"), ZoneTarget.UnrestrictedTarget);
            Assert(byUnique[0].Unrestricted, "Deleted area matches by unique id when numeric id differs");
            List<ZoneBinding> labelOnly = ZonePolicyRules.ReassignForDelete(
                new List<ZoneBinding>
                {
                    new ZoneBinding { MapUniqueId = 1, AreaId = 0, AreaUniqueId = "", AreaLabel = "Legacy" }
                },
                1, ZoneTarget.ForArea(55, "U55", "Legacy"), ZoneTarget.UnrestrictedTarget);
            Assert(labelOnly.Count == 1 && !labelOnly[0].Unrestricted
                    && labelOnly[0].AreaLabel == "Legacy",
                "Label-only binding is not matched after legacy fallback removal");

            List<ZoneBinding> noMatch = ZonePolicyRules.ReassignForDelete(
                bindings, 1, ZoneTarget.ForArea(55, "U55", "Missing"), ZoneTarget.UnrestrictedTarget);
            AssertEqual(3, noMatch.Count);
            Assert(noMatch[0].AreaId == 5 && noMatch[2].AreaId == 6, "No matching binding leaves values unchanged");
            AssertEqual(0, ZonePolicyRules.ReassignForDelete(null, 1, deleted, ZoneTarget.UnrestrictedTarget).Count);
        }

        private static void TestZoneColorRules()
        {
            AssertEqual("#00FF7F", ZonePolicyRules.NormalizeColorHex("00ff7f"));
            AssertEqual("#22CC77", ZonePolicyRules.NormalizeColorHex("#2c7"));
            AssertEqual(ZonePolicyRules.DefaultZoneColorHex,
                ZonePolicyRules.NormalizeColorHex("not-a-color"));
            Assert(ZonePolicyRules.TryParseZoneColor("#00FF7F",
                out int red, out int green, out int blue), "Valid hex parses");
            AssertEqual(0, red);
            AssertEqual(255, green);
            AssertEqual(127, blue);
            Assert(!ZonePolicyRules.TryParseZoneColor("nope",
                out _, out _, out _), "Invalid hex is rejected");
            Assert(ZonePolicyRules.ColorPalette.Length >= 4, "Palette has enough colors");
            foreach (string hex in ZonePolicyRules.ColorPalette)
            {
                Assert(ZonePolicyRules.TryParseZoneColor(hex, out _, out _, out _),
                    "Palette color is valid: " + hex);
            }
        }

        private static void TestZoneLegacyBindingRemoved()
        {
            ZoneBinding labelOnly = new ZoneBinding
            {
                MapUniqueId = 1,
                AreaId = 0,
                AreaUniqueId = "",
                AreaLabel = "Legacy",
                ZoneKey = ""
            };
            Assert(!labelOnly.MatchesArea(ZoneTarget.ForArea(55, "U55", "Legacy")),
                "Label-only binding no longer matches by legacy label fallback");
            ZoneBinding keyOnly = new ZoneBinding
            {
                MapUniqueId = 1,
                AreaId = 0,
                AreaUniqueId = "",
                AreaLabel = "Legacy",
                ZoneKey = "Legacy"
            };
            Assert(keyOnly.MatchesArea(ZoneTarget.ForArea(0, "", "Legacy", "Legacy")),
                "A logical zone key still matches when identifiers are absent");
            Assert(!keyOnly.MatchesArea(ZoneTarget.ForArea(0, "", "Legacy", "Other")),
                "A different logical key never matches");
            ZoneBinding identity = new ZoneBinding
            {
                MapUniqueId = 1,
                AreaId = 5,
                AreaUniqueId = "U5",
                AreaLabel = "Old",
                ZoneKey = "old"
            };
            Assert(identity.MatchesArea(ZoneTarget.ForArea(5, "U5", "Renamed")),
                "Live area identity still matches after a label change");
        }

        private static void TestZoneKeyMatching()
        {
            ZoneTarget keyed = ZoneTarget.ForArea(3, "U3", "Docs", "docs");
            Assert(!keyed.Unrestricted && keyed.ZoneKey == "docs",
                "Area target keeps its logical zone key");
            ZoneBinding binding = new ZoneBinding
            {
                MapUniqueId = 1,
                AreaId = 99,
                AreaUniqueId = "Other",
                AreaLabel = "Old",
                ZoneKey = "docs"
            };
            Assert(binding.MatchesArea(keyed), "Zone key matches despite changed area identifiers");
            Assert(!binding.MatchesArea(ZoneTarget.ForArea(3, "U3", "Docs", "farm")),
                "Different key and identifiers do not match");

            List<ZoneBinding> upserted = ZonePolicyRules.UpsertBinding(
                new[] { binding }, 1, keyed);
            ZoneBinding stored = ZonePolicyRules.FindBinding(upserted, 1);
            Assert(stored != null && stored.ZoneKey == "docs" && stored.AreaId == 3,
                "Upsert keeps the logical zone key");

            List<ZonePawnUsage> usages = new List<ZonePawnUsage>
            {
                new ZonePawnUsage
                {
                    PawnId = "A",
                    Bindings = new List<ZoneBinding> { binding }
                },
                new ZonePawnUsage
                {
                    PawnId = "B",
                    Bindings = new List<ZoneBinding>
                    {
                        new ZoneBinding { MapUniqueId = 1, AreaId = 4, AreaLabel = "Farm", ZoneKey = "farm" }
                    },
                    LiveHasArea = true,
                    LiveAreaId = 3,
                    LiveAreaUniqueId = "U3"
                },
                new ZonePawnUsage
                {
                    PawnId = "C",
                    Bindings = new List<ZoneBinding>
                    {
                        new ZoneBinding { MapUniqueId = 1, AreaId = 5, AreaLabel = "Farm", ZoneKey = "farm" }
                    }
                }
            };
            AssertEqual(2, ZonePolicyRules.UsedByCount(usages, 1, keyed));
            AssertSequence(new[] { "A", "B" },
                ZonePolicyRules.AffectedPawnIds(usages, 1, keyed));

            List<ZoneBinding> reassigned = ZonePolicyRules.ReassignForDelete(
                new[] { binding }, 1, keyed, ZoneTarget.UnrestrictedTarget);
            Assert(reassigned.Count == 1 && reassigned[0].Unrestricted
                && reassigned[0].ZoneKey == "",
                "Delete reassignment matches a binding by logical key");
            List<ZoneBinding> kept = ZonePolicyRules.ReassignForDelete(
                new[] { binding }, 1, ZoneTarget.ForArea(3, "U3", "Docs", "docs"),
                ZoneTarget.ForArea(6, "U6", "Farm", "farm"));
            Assert(kept.Count == 1 && kept[0].AreaId == 6 && kept[0].ZoneKey == "farm",
                "Delete reassignment writes the replacement logical key");
            ZoneTarget saved = ZonePolicyRules.EffectiveTarget(
                new List<ZoneBinding> { binding }, 1, false, 0, "");
            Assert(saved.ZoneKey == "docs" && saved.AreaId == 99,
                "Effective target exposes the saved logical key");
        }

        private static void TestZoneAreaList()
        {
            ZoneAreaInfo docsArea = new ZoneAreaInfo
            {
                AreaId = 10,
                AreaUniqueId = "A10",
                Label = " docs ",
                ColorHex = "#AABBCC",
                CellCount = 42,
                AreaIsAllowed = true
            };
            ZoneAreaInfo homeArea = new ZoneAreaInfo
            {
                AreaId = 11,
                AreaUniqueId = "A11",
                Label = "Home",
                ColorHex = "#00AA00",
                CellCount = 7,
                AreaIsAllowed = false
            };
            ZoneAreaInfo roofArea = new ZoneAreaInfo
            {
                AreaId = 12,
                AreaUniqueId = "A12",
                Label = "Build roof",
                ColorHex = "#0000AA",
                CellCount = 0,
                AreaIsAllowed = false,
                Kind = ZoneAreaKind.Technical
            };
            List<ZoneAreaInfo> areas = new List<ZoneAreaInfo> { docsArea, homeArea, roofArea };

            List<ZoneListEntry> entries = ZonePolicyRules.BuildZoneList(areas);
            AssertEqual(2, entries.Count);
            ZoneListEntry docs = entries[0];
            AssertEqual("area:A10", docs.Key);
            AssertEqual("docs", docs.Label);
            AssertEqual("#AABBCC", docs.ColorHex);
            AssertEqual(10, docs.AreaId);
            AssertEqual("A10", docs.AreaUniqueId);
            AssertEqual(42, docs.CellCount);
            Assert(docs.AreaIsAllowed, "Matched allowed area is reported");

            ZoneListEntry home = entries[1];
            AssertEqual("Home", home.Label);
            AssertEqual(7, home.CellCount);
            AssertEqual("area:A11", home.Key);
            Assert(!entries.Any(entry => entry.Label == "Build roof"),
                "Technical vanilla areas are never listed");
            Assert(ZonePolicyRules.FindListEntry(entries, "AREA:a10") == docs,
                "Entry lookup resolves by key ignoring case");
            Assert(ZonePolicyRules.FindListEntry(entries, "missing") == null,
                "Unknown entry key has no row");

            AssertEqual(0, ZonePolicyRules.BuildZoneList(null).Count);
        }

        private static void TestZoneAreaLabelRules()
        {
            List<ZoneAreaInfo> mapA = new List<ZoneAreaInfo>
            {
                new ZoneAreaInfo { AreaId = 1, AreaUniqueId = "A1", Label = "Barn",
                    AreaIsAllowed = true, Kind = ZoneAreaKind.Allowed },
                new ZoneAreaInfo { AreaId = 2, AreaUniqueId = "A2", Label = "Home",
                    AreaIsAllowed = false, Kind = ZoneAreaKind.Home },
                new ZoneAreaInfo { AreaId = 3, AreaUniqueId = "A3", Label = "No roof",
                    AreaIsAllowed = false, Kind = ZoneAreaKind.Technical }
            };
            List<ZoneAreaInfo> mapB = new List<ZoneAreaInfo>
            {
                new ZoneAreaInfo { AreaId = 1, AreaUniqueId = "B1", Label = "Farm",
                    AreaIsAllowed = true, Kind = ZoneAreaKind.Allowed }
            };
            Assert(!ZonePolicyRules.IsAreaLabelAvailable(mapA, "Barn", 0, null),
                "Duplicate label on the current map is rejected");
            Assert(!ZonePolicyRules.IsAreaLabelAvailable(mapA, " barn ", 0, null),
                "Duplicate check trims and ignores case");
            Assert(ZonePolicyRules.IsAreaLabelAvailable(mapB, "Barn", 0, null),
                "Same zone name is allowed on a different map");
            Assert(ZonePolicyRules.IsAreaLabelAvailable(mapA, "Barn", 1, "A1"),
                "Renaming keeps the area's own label available");
            Assert(!ZonePolicyRules.IsAreaLabelAvailable(mapA, "No roof", 0, null),
                "Technical area labels still conflict on the same map");
            Assert(ZonePolicyRules.IsAreaLabelAvailable(mapA, "Yard", 0, null),
                "Unused label is available");
            Assert(!ZonePolicyRules.IsValidAreaLabel(""), "Empty label is invalid");
            Assert(!ZonePolicyRules.IsValidAreaLabel("Home"), "Home is reserved");
            Assert(!ZonePolicyRules.IsValidAreaLabel(" home "), "Legacy home key is reserved");
            Assert(ZonePolicyRules.IsValidAreaLabel("Yard"), "Normal label is valid");
        }

        private static void TestZoneDefaultAreaName()
        {
            AssertEqual("Area 1", ZonePolicyRules.NextDefaultAreaName(null));
            AssertEqual("Area 1", ZonePolicyRules.NextDefaultAreaName(new string[0]));
            AssertEqual("Area 3", ZonePolicyRules.NextDefaultAreaName(
                new[] { "Area 1", "Area 2" }));
            AssertEqual("Area 2", ZonePolicyRules.NextDefaultAreaName(
                new[] { "Area 1", "Yard" }));
            AssertEqual("Area 2", ZonePolicyRules.NextDefaultAreaName(
                new[] { "AREA 1", " Area 3 " }));
            AssertEqual("Area 1", ZonePolicyRules.NextDefaultAreaName(
                new[] { "Area 2", "Home", "No roof" }));
            AssertEqual("Área 1", ZonePolicyRules.NextDefaultAreaName(null, "Área {0}"));
            AssertEqual("Área 3", ZonePolicyRules.NextDefaultAreaName(
                new[] { "Área 1", "Área 2" }, "Área {0}"));
            AssertEqual("Área 2", ZonePolicyRules.NextDefaultAreaName(
                new[] { "ÁREA 1", "Yard" }, "Área {0}"));
            AssertEqual("Área 1", ZonePolicyRules.NextDefaultAreaName(
                new[] { "Area 1" }, " Área {0} "));
            AssertEqual("Area 1", ZonePolicyRules.NextDefaultAreaName(
                new[] { "Area 2" }, " "));
            AssertEqual("Area 2", ZonePolicyRules.NextDefaultAreaName(
                new[] { "Area 1" }, "Area"));
        }

        private static void TestZoneCreateAvailability()
        {
            Assert(ZonePolicyRules.CanCreateZoneArea(true, true, "", true),
                "Empty text enables New on a usable map");
            Assert(ZonePolicyRules.CanCreateZoneArea(true, true, "   ", true),
                "Whitespace text behaves as empty and enables New");
            Assert(ZonePolicyRules.CanCreateZoneArea(true, true, "Yard", true),
                "Unused entered text enables New");
            Assert(!ZonePolicyRules.CanCreateZoneArea(true, true, "Yard", false),
                "Duplicate entered text on this map disables New");
            Assert(!ZonePolicyRules.CanCreateZoneArea(false, true, "", true),
                "No map disables New even with empty text");
            Assert(!ZonePolicyRules.CanCreateZoneArea(true, false, "", true),
                "Reached map zone cap disables New even with empty text");
            Assert(!ZonePolicyRules.CanCreateZoneArea(true, false, "Yard", true),
                "Reached map zone cap disables entered text too");
        }

        private static void TestZoneDeleteReassignState()
        {
            Assert(!ZonePolicyRules.CanReassignOnDelete(0),
                "Zero affected pawns disables the reassignment selector");
            Assert(ZonePolicyRules.CanReassignOnDelete(1),
                "One affected pawn enables the reassignment selector");
            Assert(ZonePolicyRules.CanReassignOnDelete(4),
                "Several affected pawns enable the reassignment selector");
        }

        private static void TestZonePermissions()
        {
            Assert(ZonePolicyRules.CanUseAreaActions(ZoneAreaKind.Home),
                "Home supports expand, reduce and invert");
            Assert(!ZonePolicyRules.CanRenameZone(ZoneAreaKind.Home),
                "Home cannot be renamed");
            Assert(!ZonePolicyRules.CanDeleteZone(ZoneAreaKind.Home),
                "Home cannot be deleted");
            Assert(!ZonePolicyRules.CanColorZone(ZoneAreaKind.Home),
                "Home keeps its vanilla color");

            Assert(ZonePolicyRules.CanUseAreaActions(ZoneAreaKind.Allowed),
                "Allowed zones support area actions");
            Assert(ZonePolicyRules.CanRenameZone(ZoneAreaKind.Allowed),
                "Allowed zones can be renamed");
            Assert(ZonePolicyRules.CanDeleteZone(ZoneAreaKind.Allowed),
                "Allowed zones can be deleted");
            Assert(ZonePolicyRules.CanColorZone(ZoneAreaKind.Allowed),
                "Allowed zones can be colored");

            Assert(!ZonePolicyRules.CanUseAreaActions(ZoneAreaKind.Technical),
                "Technical areas never expose zone actions");
            Assert(!ZonePolicyRules.CanRenameZone(ZoneAreaKind.Technical)
                && !ZonePolicyRules.CanDeleteZone(ZoneAreaKind.Technical)
                && !ZonePolicyRules.CanColorZone(ZoneAreaKind.Technical),
                "Technical areas cannot be edited");
        }

        private static void TestZoneEmptyState()
        {
            ZoneListEntry existing = new ZoneListEntry
            {
                Key = "area:A1", CellCount = 0, Kind = ZoneAreaKind.Allowed
            };
            Assert(ZonePolicyRules.IsZoneEmpty(existing),
                "Existing zero-cell area is flagged red");
            ZoneListEntry withCells = new ZoneListEntry
            {
                Key = "area:A2", CellCount = 4, Kind = ZoneAreaKind.Allowed
            };
            Assert(!ZonePolicyRules.IsZoneEmpty(withCells),
                "Existing non-empty area is not flagged red");
            Assert(!ZonePolicyRules.IsZoneEmpty(null),
                "Null entry is not flagged red");
        }

        private static void TestZoneTechnicalFilter()
        {
            Assert(ZonePolicyRules.IsImportantArea(ZoneAreaKind.Allowed),
                "Player allowed areas are important");
            Assert(ZonePolicyRules.IsImportantArea(ZoneAreaKind.Home),
                "Home is important");
            Assert(!ZonePolicyRules.IsImportantArea(ZoneAreaKind.Technical),
                "Technical vanilla areas are not important");
            List<ZoneAreaInfo> areas = new List<ZoneAreaInfo>
            {
                new ZoneAreaInfo { AreaId = 1, AreaUniqueId = "A1", Label = "Area 1",
                    AreaIsAllowed = true, Kind = ZoneAreaKind.Allowed },
                new ZoneAreaInfo { AreaId = 2, AreaUniqueId = "A2", Label = "Home",
                    AreaIsAllowed = false, Kind = ZoneAreaKind.Home },
                new ZoneAreaInfo { AreaId = 3, AreaUniqueId = "A3", Label = "No roof",
                    AreaIsAllowed = false, Kind = ZoneAreaKind.Technical },
                new ZoneAreaInfo { AreaId = 4, AreaUniqueId = "A4", Label = "Pollution clear",
                    AreaIsAllowed = false, Kind = ZoneAreaKind.Technical }
            };
            List<ZoneListEntry> entries = ZonePolicyRules.BuildZoneList(areas);
            AssertEqual(2, entries.Count);
            AssertEqual("Area 1", entries[0].Label);
            AssertEqual("Home", entries[1].Label);
        }

        private static void TestZoneColorSourceLive()
        {
            ZoneAreaInfo live = new ZoneAreaInfo
            {
                AreaId = 5,
                AreaUniqueId = "A5",
                Label = "Barn",
                ColorHex = "#AABBCC",
                CellCount = 3,
                AreaIsAllowed = true,
                Kind = ZoneAreaKind.Allowed
            };
            ZoneListEntry entry = ZonePolicyRules.BuildZoneList(new[] { live })[0];
            AssertEqual("Barn", entry.Label);
            AssertEqual("#AABBCC", entry.ColorHex);

            ZoneColumnCell cell = ZonePolicyRules.ColumnCell(live);
            AssertEqual("Barn", cell.Label);
            AssertEqual("#AABBCC", cell.ColorHex);
            ZoneColumnCell raw = ZonePolicyRules.ColumnCellForArea("Barn", "#00FF7F", 5, "A5");
            AssertEqual("Barn", raw.Label);
            AssertEqual("#00FF7F", raw.ColorHex);
            AssertEqual("Barn", raw.ZoneKey);

            ZoneAreaInfo recolored = new ZoneAreaInfo
            {
                AreaId = 5,
                AreaUniqueId = "A5",
                Label = "Barn",
                ColorHex = "#FF0000",
                CellCount = 3,
                AreaIsAllowed = true,
                Kind = ZoneAreaKind.Allowed
            };
            ZoneListEntry updated = ZonePolicyRules.BuildZoneList(new[] { recolored })[0];
            AssertEqual("#FF0000", updated.ColorHex);
            AssertEqual("#FF0000", ZonePolicyRules.ColumnCell(recolored).ColorHex);
        }

        private static void TestZoneColorFormat()
        {
            AssertEqual("#4FA3FF", ZonePolicyRules.FormatColorHex(0x4F, 0xA3, 0xFF));
            AssertEqual("#0A0B0C", ZonePolicyRules.FormatColorHex(10, 11, 12));
            AssertEqual("#000000", ZonePolicyRules.FormatColorHex(-5, 0, 0));
            AssertEqual("#FFFFFF", ZonePolicyRules.FormatColorHex(255, 300, 999));
            foreach (string hex in ZonePolicyRules.ColorPalette)
            {
                Assert(ZonePolicyRules.TryParseZoneColor(hex,
                    out int red, out int green, out int blue), "Palette color parses");
                AssertEqual(ZonePolicyRules.NormalizeColorHex(hex),
                    ZonePolicyRules.FormatColorHex(red, green, blue));
            }
        }

        private static void TestDetailsZoneRowLayout()
        {
            ZoneManagerMetrics.DetailsZoneRowWidths(400f,
                out float switchWidth, out float actionWidth, out float gap);
            AssertEqualFloat(ZoneManagerMetrics.DetailsZoneActionGap, gap);
            AssertEqualFloat(ZoneManagerMetrics.DetailsZoneActionButtonWidth,
                actionWidth);
            Assert(switchWidth >= 120f,
                "the override switch keeps room for its label");
            AssertEqualFloat(400f, switchWidth + actionWidth + gap);

            ZoneManagerMetrics.DetailsZoneRowWidths(100f,
                out float narrowSwitch, out float narrowAction, out float narrowGap);
            Assert(narrowSwitch > 0f && narrowAction > 0f,
                "a narrow row keeps both controls non-empty");
            Assert(narrowAction < ZoneManagerMetrics.DetailsZoneActionButtonWidth,
                "the Zones button shrinks before overlapping the switch");
            AssertEqualFloat(100f, narrowSwitch + narrowAction + narrowGap);

            ZoneManagerMetrics.DetailsZoneRowWidths(0f,
                out float zeroSwitch, out float zeroAction, out float zeroGap);
            AssertEqualFloat(0f, zeroSwitch);
            AssertEqualFloat(0f, zeroAction);
            AssertEqualFloat(0f, zeroGap);
            ZoneManagerMetrics.DetailsZoneRowWidths(-50f,
                out float negativeSwitch, out float negativeAction, out float negativeGap);
            AssertEqualFloat(0f, negativeSwitch);
            AssertEqualFloat(0f, negativeAction);
            AssertEqualFloat(0f, negativeGap);
        }

        private static void TestWorkControlTopBarZoneControlsLayout()
        {
            WorkControlZoneColumnMetrics.TopBarZoneControlsLayout(900f, 80f, true,
                80f, 104f, 4f, out float zonesX, out float zonesWidth,
                out float visibleX, out float visibleWidth);
            AssertEqualFloat(80f, zonesWidth);
            AssertEqualFloat(104f, visibleWidth);
            AssertEqualFloat(900f - 4f - 80f, zonesX);
            AssertEqualFloat(900f - 4f - 80f, visibleX + visibleWidth + 4f);
            Assert(zonesX + zonesWidth <= 900f - 4f,
                "the visible Equipment slot keeps its gap from the Zones button");
            Assert(visibleX + visibleWidth <= zonesX - 4f,
                "the zone toggle keeps its gap left of the Zones button");

            WorkControlZoneColumnMetrics.TopBarZoneControlsLayout(900f, 80f, false,
                80f, 104f, 4f, out float hiddenZonesX, out float hiddenZonesWidth,
                out float hiddenX, out float hiddenWidth);
            AssertEqualFloat(80f, hiddenZonesWidth);
            AssertEqualFloat(900f, hiddenZonesX);
            AssertEqualFloat(980f, hiddenZonesX + hiddenZonesWidth);
            AssertEqualFloat(104f, hiddenWidth);
            AssertEqualFloat(hiddenZonesX - 4f - 104f, hiddenX);
            Assert(hiddenZonesX + hiddenZonesWidth <= 900f + 80f + 4f,
                "the hidden Equipment slot keeps Zones clear of Recommend");

            WorkControlZoneColumnMetrics.TopBarZoneControlsLayout(900f, 60f, true,
                80f, 104f, 4f, out float narrowZonesX, out float narrowZonesWidth,
                out float narrowX, out float narrowWidth);
            AssertEqualFloat(60f, narrowZonesWidth);
            AssertEqualFloat(900f - 4f - 60f, narrowZonesX);
            AssertEqualFloat(104f, narrowWidth);
            AssertEqualFloat(narrowZonesX - 4f - 104f, narrowX);
            Assert(narrowX + narrowWidth <= narrowZonesX - 4f,
                "a narrow Equipment slot still leaves a gap before Zones");

            WorkControlZoneColumnMetrics.TopBarZoneControlsLayout(0f, 0f, false,
                80f, 104f, 4f, out float emptyZonesX, out float emptyZonesWidth,
                out float emptyX, out float emptyWidth);
            AssertEqualFloat(0f, emptyZonesWidth);
            AssertEqualFloat(0f, emptyZonesX);
            AssertEqualFloat(0f, emptyWidth);
            AssertEqualFloat(0f, emptyX);
        }

        private static void TestZoneManagerMetrics()
        {
            Assert(ZoneManagerMetrics.DefaultWindowWidth < 660f
                && ZoneManagerMetrics.DefaultWindowHeight < 640f,
                "Base window is smaller than the previous 660x640 size");
            Assert(ZoneManagerMetrics.DefaultWindowWidth >= ZoneManagerMetrics.MinWindowWidth
                && ZoneManagerMetrics.DefaultWindowHeight >= ZoneManagerMetrics.MinWindowHeight,
                "Default window fits its minimum size");
            Assert(ZoneManagerMetrics.RowHeight >= 24f && ZoneManagerMetrics.RowGap >= 6f,
                "Zone list rows have breathing room");
            Assert(ZoneManagerMetrics.SafeZoneHeaderHeight
                    >= ZoneManagerMetrics.SafeZoneRowHeight,
                "Safe-zone header row fits the compact controls");
            AssertEqualFloat(UiSpacing.Pad * 2f
                    + ZoneManagerMetrics.SafeZoneHeaderHeight
                    + SafeZoneRules.MaxZones
                        * (ZoneManagerMetrics.SafeZoneRowHeight
                            + ZoneManagerMetrics.SafeZoneRowGap),
                ZoneManagerMetrics.SafeZoneSectionHeight);
            Assert(ZoneManagerMetrics.SafeZoneSectionHeight
                    >= ZoneManagerMetrics.SafeZoneHeaderHeight
                        + SafeZoneRules.MaxZones
                            * (ZoneManagerMetrics.SafeZoneRowHeight
                                + ZoneManagerMetrics.SafeZoneRowGap),
                "Safe-zone section fits the single header/control row and every entry row");
            AssertEqualFloat(ZoneManagerMetrics.SafeZoneSectionHeight,
                ZoneManagerMetrics.SafeZoneSectionHeightFor(SafeZoneRules.MaxZones));
            Assert(ZoneManagerMetrics.SafeZoneSectionHeightFor(0)
                    < ZoneManagerMetrics.SafeZoneSectionHeightFor(3),
                "Safe-zone section grows with its entries");
            AssertEqualFloat(
                ZoneManagerMetrics.SafeZoneSectionHeightFor(2)
                    + ZoneManagerMetrics.SafeZoneRowHeight
                    + ZoneManagerMetrics.SafeZoneRowGap,
                ZoneManagerMetrics.SafeZoneSectionHeightFor(3));
            AssertEqualFloat(ZoneManagerMetrics.RowHeight * 3f
                + ZoneManagerMetrics.RowGap * 2f,
                ZoneManagerMetrics.ListContentHeight(3));
            AssertEqual(1, ZoneManagerMetrics.ActionRowCount(500f));
            AssertEqual(2, ZoneManagerMetrics.ActionRowCount(300f));
            AssertEqualFloat(UiSpacing.ControlHeight,
                ZoneManagerMetrics.ActionsHeight(500f));
            AssertEqualFloat(UiSpacing.ControlHeight * 2f
                + ZoneManagerMetrics.ActionGap,
                ZoneManagerMetrics.ActionsHeight(300f));
        }

        private static void TestSafeZoneHeaderLayoutMetrics()
        {
            const float minHeaderWidth = 432f;
            const float measuredTitle = 120f;
            const float measuredScope = 80f;
            const float addWidth = 84f;
            const float switchWidth = 124f;
            float titlePreferred =
                ZoneManagerMetrics.SafeZoneTitlePreferredWidth(measuredTitle);
            float scopePreferred =
                ZoneManagerMetrics.SafeZoneScopePreferredWidth(measuredScope);
            Assert(titlePreferred >= measuredTitle + UiSpacing.EllipsisSlack,
                "S65: title preferred width keeps the full measured label plus ellipsis slack");
            Assert(scopePreferred > measuredScope + UiSpacing.EllipsisSlack,
                "S65: scope chip preferred width keeps the full text plus horizontal inset");
            Assert(ZoneManagerMetrics.SafeZoneTitleMinWidth > 0f
                    && ZoneManagerMetrics.SafeZoneTitleMinWidth < titlePreferred,
                "S65: title has a minimum width below its preferred width");

            float fixedWidth = addWidth + switchWidth + UiSpacing.Pad * 3f;
            float bothFitHeader = fixedWidth + titlePreferred + scopePreferred;
            SafeZoneHeaderWidths bothFit =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(bothFitHeader,
                    measuredTitle, measuredScope, addWidth, switchWidth);
            AssertEqualFloat(titlePreferred, bothFit.TitleWidth);
            AssertEqualFloat(scopePreferred, bothFit.ScopeControlWidth);
            SafeZoneHeaderWidths extraSpace =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(bothFitHeader + 50f,
                    measuredTitle, measuredScope, addWidth, switchWidth);
            AssertEqualFloat(titlePreferred, extraSpace.TitleWidth);
            Assert(extraSpace.ScopeControlWidth >= scopePreferred,
                "S65: once both fit the title keeps full width and the chip absorbs extra space");
            AssertEqualFloat(bothFitHeader + 50f,
                extraSpace.TitleWidth + extraSpace.ScopeControlWidth
                    + fixedWidth);

            float chipFullHeader = fixedWidth + scopePreferred
                + ZoneManagerMetrics.SafeZoneTitleMinWidth + 20f;
            SafeZoneHeaderWidths chipFull =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(chipFullHeader,
                    measuredTitle, measuredScope, addWidth, switchWidth);
            AssertEqualFloat(scopePreferred, chipFull.ScopeControlWidth);
            Assert(chipFull.TitleWidth < titlePreferred
                    && chipFull.TitleWidth >= ZoneManagerMetrics.SafeZoneTitleMinWidth,
                "S65: a long chip text shrinks the title to its recovered width above minimum");
            SafeZoneHeaderWidths smaller =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(chipFullHeader - 10f,
                    measuredTitle, measuredScope, addWidth, switchWidth);
            Assert(smaller.TitleWidth < chipFull.TitleWidth,
                "S65: title recovers more space as the available header grows");

            float tightHeader = fixedWidth + scopePreferred
                + ZoneManagerMetrics.SafeZoneTitleMinWidth - 30f;
            SafeZoneHeaderWidths tight =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(tightHeader,
                    measuredTitle, measuredScope, addWidth, switchWidth);
            AssertEqualFloat(ZoneManagerMetrics.SafeZoneTitleMinWidth,
                tight.TitleWidth);
            Assert(tight.ScopeControlWidth < scopePreferred
                    && tight.ScopeControlWidth > 0f,
                "S65: title shrinks only down to its minimum before the chip truncates");
            AssertEqualFloat(tightHeader,
                tight.TitleWidth + tight.ScopeControlWidth + fixedWidth);

            SafeZoneHeaderWidths none =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(0f,
                    measuredTitle, measuredScope, addWidth, switchWidth);
            AssertEqualFloat(0f, none.TitleWidth);
            AssertEqualFloat(0f, none.ScopeControlWidth);

            // R45 S66: the title is drawn bold, so its wider measured value must
            // drive both the preferred width and the full-title allocation.
            const float boldMeasuredTitle = 138f;
            float boldTitlePreferred =
                ZoneManagerMetrics.SafeZoneTitlePreferredWidth(boldMeasuredTitle);
            Assert(boldTitlePreferred > titlePreferred,
                "S66: a wider bold measurement grows the title preferred width");
            float boldBothFitHeader = fixedWidth + boldTitlePreferred + scopePreferred;
            SafeZoneHeaderWidths boldFit =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(boldBothFitHeader,
                    boldMeasuredTitle, measuredScope, addWidth, switchWidth);
            AssertEqualFloat(boldTitlePreferred, boldFit.TitleWidth);
            AssertEqualFloat(scopePreferred, boldFit.ScopeControlWidth);
            Assert(boldFit.TitleWidth >= boldMeasuredTitle + UiSpacing.EllipsisSlack,
                "S66: the bold-measured title renders complete when the header has room");
            SafeZoneHeaderWidths boldTight =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(
                    fixedWidth + scopePreferred
                        + ZoneManagerMetrics.SafeZoneTitleMinWidth - 10f,
                    boldMeasuredTitle, measuredScope, addWidth, switchWidth);
            AssertEqualFloat(ZoneManagerMetrics.SafeZoneTitleMinWidth,
                boldTight.TitleWidth);
            Assert(boldTight.ScopeControlWidth < scopePreferred,
                "S66: a wider bold title still yields to the chip only down to minimum");

            float followMeasured = 156f;
            float followWidth = ZoneManagerMetrics.MapRowFollowWidth(
                minHeaderWidth, 44f, followMeasured);
            Assert(followWidth >= followMeasured + UiSpacing.EllipsisSlack,
                "S63: follow map view switch gets its full measured label at min width");
            float mapButtonWidth = ZoneManagerMetrics.MapRowMapButtonWidth(
                minHeaderWidth, 44f, followWidth);
            Assert(mapButtonWidth >= ZoneManagerMetrics.MapSelectorMinWidth,
                "S63: map selector keeps its minimum width beside the follow switch");
            float narrowFollow = ZoneManagerMetrics.MapRowFollowWidth(
                260f, 44f, followMeasured);
            Assert(narrowFollow > 0f
                    && ZoneManagerMetrics.MapRowMapButtonWidth(
                        260f, 44f, narrowFollow) >= ZoneManagerMetrics.MapSelectorMinWidth,
                "S63: narrow map row shrinks the follow switch before the map selector");

            // R48 S78/S79: the map rows no longer reserve a mini link check; the map
            // selector uses the whole width up to the follow switch and the Details
            // map selector uses the full width beside the measured title.
            AssertEqualFloat(minHeaderWidth - 44f - UiSpacing.Pad * 3f - followWidth,
                mapButtonWidth);
            float detailsMap = ZoneManagerMetrics.DetailsMapButtonWidth(400f, 80f);
            AssertEqualFloat(400f - 80f - UiSpacing.Small - UiSpacing.Pad, detailsMap);
            AssertEqualFloat(0f, ZoneManagerMetrics.DetailsMapButtonWidth(100f, 200f));
        }

        private static void TestNormalZoneLinkRules()
        {
            List<ZoneBinding> overrides = new List<ZoneBinding>
            {
                new ZoneBinding { MapUniqueId = 1, AreaLabel = "Barn", ZoneKey = "Barn" }
            };
            Assert(SafeZoneRules.IsNormalZoneLinked(overrides, 2),
                "Normal-zone map without override is linked to the pawn shared zone");
            Assert(!SafeZoneRules.IsNormalZoneLinked(overrides, 1),
                "Normal-zone map with override is unique/unlinked");
            Assert(SafeZoneRules.IsNormalZoneLinked(null, 1),
                "No overrides means every valid map is linked");
            Assert(!SafeZoneRules.IsNormalZoneLinked(overrides, -1),
                "Invalid map id is never linked");
        }

        private static void TestSafeZoneScopeControlRules()
        {
            Assert(SafeZoneRules.ResolveScopeControlState(false, false)
                    == SafeZoneScopeControlState.Unavailable,
                "No map has an unavailable scope control");
            Assert(SafeZoneRules.ResolveScopeControlState(true, false)
                    == SafeZoneScopeControlState.Inherits,
                "Linked map shows the shared state");
            Assert(SafeZoneRules.ResolveScopeControlState(true, true)
                    == SafeZoneScopeControlState.Override,
                "Unlinked map override shows the unique state");
            AssertEqual("Shared", SafeZoneRules.ScopeControlLabel(
                SafeZoneScopeControlState.Inherits, " Shared ", "Unique", "No map"));
            AssertEqual("Unique", SafeZoneRules.ScopeControlLabel(
                SafeZoneScopeControlState.Override, "Shared", "Unique", "No map"));
            Assert(SafeZoneRules.ScopeControlLabel(SafeZoneScopeControlState.Override,
                    "Shared", "Unique", "No map") != "Shared",
                "Override control label never displays the shared label");
            AssertEqual("No map", SafeZoneRules.ScopeControlLabel(
                SafeZoneScopeControlState.Unavailable, "Shared", "Unique", "No map"));
        }

        private static void TestSafeZoneScopeMenuEntries()
        {
            string[] expectedKinds =
            {
                SafeZoneScopeMenuEntryKind.ToggleOverride.ToString(),
                SafeZoneScopeMenuEntryKind.ResetAllOverrides.ToString(),
                SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides.ToString(),
                SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap.ToString(),
                SafeZoneScopeMenuEntryKind.ResetAllMapOverrides.ToString()
            };
            List<SafeZoneScopeMenuEntry> linked = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Inherits, true, true, true, true);
            AssertEqual(5, linked.Count);
            AssertSequence(expectedKinds, linked.Select(entry => entry.Kind.ToString()));
            Assert(linked[0].Kind == SafeZoneScopeMenuEntryKind.ToggleOverride
                    && linked[0].Enabled && !linked[0].Selected,
                "Linked picker first offers unlinking the map (unique override)");
            Assert(linked[1].Kind == SafeZoneScopeMenuEntryKind.ResetAllOverrides
                    && linked[1].Enabled,
                "Combined reset follows the map and pawn override layers");
            Assert(linked[2].Kind == SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides
                    && linked[2].Enabled,
                "Pawn reset is enabled by pawn overrides");
            Assert(linked[3].Kind == SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap
                    && linked[3].Enabled,
                "Map-scoped pawn reset is enabled by overrides on this map");
            Assert(linked[4].Kind == SafeZoneScopeMenuEntryKind.ResetAllMapOverrides
                    && linked[4].Enabled,
                "Map reset is enabled when any map override exists");

            List<SafeZoneScopeMenuEntry> over = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Override, true, true, false, false);
            AssertEqual(5, over.Count);
            AssertSequence(expectedKinds, over.Select(entry => entry.Kind.ToString()));
            Assert(over[0].Kind == SafeZoneScopeMenuEntryKind.ToggleOverride
                    && over[0].Enabled && over[0].Selected,
                "Override picker first offers linking back to the shared config");
            Assert(over[1].Kind == SafeZoneScopeMenuEntryKind.ResetAllOverrides
                    && over[1].Enabled,
                "Override picker still offers resetting all overrides");
            Assert(over[2].Kind == SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides
                    && !over[2].Enabled,
                "Pawn reset stays disabled without pawn overrides");
            Assert(over[3].Kind == SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap
                    && !over[3].Enabled,
                "Map-scoped pawn reset stays disabled without overrides on this map");
            Assert(over[4].Kind == SafeZoneScopeMenuEntryKind.ResetAllMapOverrides
                    && over[4].Enabled,
                "Map reset stays enabled by the active map override");

            List<SafeZoneScopeMenuEntry> noMap = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Unavailable, false, false, false, false);
            AssertEqual(5, noMap.Count);
            AssertSequence(expectedKinds, noMap.Select(entry => entry.Kind.ToString()));
            Assert(!noMap[0].Enabled,
                "Unavailable map override toggle is disabled");
            Assert(!noMap[1].Enabled && !noMap[2].Enabled && !noMap[3].Enabled
                    && !noMap[4].Enabled,
                "All reset actions are disabled without overrides");
        }

        private static void TestSafeZoneScopeResetOptionSet()
        {
            List<SafeZoneScopeMenuEntry> none = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Inherits, true, false, false, false);
            AssertEqual(5, none.Count);
            Assert(none[1].Kind == SafeZoneScopeMenuEntryKind.ResetAllOverrides
                    && !none[1].Enabled,
                "Reset all overrides is disabled with no overrides");
            Assert(none[2].Kind == SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides
                    && !none[2].Enabled,
                "Reset pawns is disabled with no pawn overrides");
            Assert(none[3].Kind == SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap
                    && !none[3].Enabled,
                "Reset pawns on this map is disabled with no map pawn overrides");
            Assert(none[4].Kind == SafeZoneScopeMenuEntryKind.ResetAllMapOverrides
                    && !none[4].Enabled,
                "Reset maps is disabled with no map overrides");

            List<SafeZoneScopeMenuEntry> pawnOnly = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Inherits, true, false, true, false);
            AssertEqual(5, pawnOnly.Count);
            Assert(pawnOnly[1].Kind == SafeZoneScopeMenuEntryKind.ResetAllOverrides
                    && pawnOnly[1].Enabled,
                "Reset all overrides follows a pawn override");
            Assert(pawnOnly[2].Kind == SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides
                    && pawnOnly[2].Enabled,
                "Reset pawns follows a pawn override");
            Assert(pawnOnly[3].Kind == SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap
                    && !pawnOnly[3].Enabled,
                "Reset pawns on this map ignores overrides on other maps");
            Assert(pawnOnly[4].Kind == SafeZoneScopeMenuEntryKind.ResetAllMapOverrides
                    && !pawnOnly[4].Enabled,
                "Reset maps ignores pawn-only overrides");

            List<SafeZoneScopeMenuEntry> mapOnly = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Inherits, true, true, false, true);
            AssertEqual(5, mapOnly.Count);
            Assert(mapOnly[1].Kind == SafeZoneScopeMenuEntryKind.ResetAllOverrides
                    && mapOnly[1].Enabled,
                "Reset all overrides follows a map override");
            Assert(mapOnly[2].Kind == SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides
                    && !mapOnly[2].Enabled,
                "Reset pawns ignores map-only overrides");
            Assert(mapOnly[3].Kind == SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap
                    && mapOnly[3].Enabled,
                "Map-scoped pawn reset follows overrides on this map");
            Assert(mapOnly[4].Kind == SafeZoneScopeMenuEntryKind.ResetAllMapOverrides
                    && mapOnly[4].Enabled,
                "Reset maps follows a map override");

            List<SafeZoneScopeMenuEntry> both = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Override, true, true, true, true);
            AssertEqual(5, both.Count);
            Assert(both[1].Enabled && both[2].Enabled && both[3].Enabled && both[4].Enabled,
                "All reset options are enabled with map and pawn overrides");
            Assert(both[1].Kind == SafeZoneScopeMenuEntryKind.ResetAllOverrides
                    && both[2].Kind == SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides
                    && both[3].Kind == SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap
                    && both[4].Kind == SafeZoneScopeMenuEntryKind.ResetAllMapOverrides,
                "Reset option set never includes reset current map override");
        }

        private static void TestWorkControlZoneColumnMetrics()
        {
            const float leftWidth = 180f;
            const float rowHeight = 42f;
            AssertEqualFloat(0f, WorkControlZoneColumnMetrics.ColumnExtent(false));
            AssertEqualFloat(leftWidth,
                WorkControlZoneColumnMetrics.LaneX(leftWidth, false));
            Assert(WorkControlZoneColumnMetrics.ColumnWidth > 0f,
                "The zone column has a width");
            Assert(WorkControlZoneColumnMetrics.ColumnWidth <= 160f,
                "The zone column stays compact");
            AssertEqualFloat(WorkControlZoneColumnMetrics.ColumnWidth,
                WorkControlZoneColumnMetrics.ColumnExtent(true));
            AssertEqualFloat(leftWidth + WorkControlZoneColumnMetrics.ColumnWidth,
                WorkControlZoneColumnMetrics.LaneX(leftWidth, true));

            Assert(WorkControlZoneColumnMetrics.LabelWidth(
                    WorkControlZoneColumnMetrics.ColumnWidth) > 0f,
                "The label keeps room beside the swatch");
            AssertEqualFloat(0f, WorkControlZoneColumnMetrics.LabelWidth(8f));

            AssertEqualFloat(
                (rowHeight - WorkControlZoneColumnMetrics.CellHeight) * 0.5f,
                WorkControlZoneColumnMetrics.CellY(0, 0f, rowHeight));
            AssertEqualFloat(
                rowHeight + (rowHeight - WorkControlZoneColumnMetrics.CellHeight) * 0.5f,
                WorkControlZoneColumnMetrics.CellY(2, rowHeight, rowHeight));

            Assert(WorkControlZoneColumnMetrics.RowVisible(0, 0f, 200f, rowHeight),
                "First row is visible at the top");
            Assert(!WorkControlZoneColumnMetrics.RowVisible(10, 0f, 200f, rowHeight),
                "Rows below the viewport are skipped");
            Assert(!WorkControlZoneColumnMetrics.RowVisible(0, rowHeight, 200f, rowHeight),
                "Scrolled-out rows are skipped");

            float cellMidY = WorkControlZoneColumnMetrics.CellY(1, 0f, rowHeight)
                + WorkControlZoneColumnMetrics.CellHeight * 0.5f;
            AssertEqual(1, WorkControlZoneColumnMetrics.CellAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, cellMidY,
                0f, 200f, rowHeight, 4));
            float gapY = rowHeight
                + (rowHeight - WorkControlZoneColumnMetrics.CellHeight) * 0.25f;
            AssertEqual(-1, WorkControlZoneColumnMetrics.CellAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, gapY,
                0f, 200f, rowHeight, 4));
            AssertEqual(-1, WorkControlZoneColumnMetrics.CellAt(
                0f, cellMidY, 0f, 200f, rowHeight, 4));
            AssertEqual(-1, WorkControlZoneColumnMetrics.CellAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, rowHeight * 5f,
                0f, 400f, rowHeight, 4));
            AssertEqual(-1, WorkControlZoneColumnMetrics.CellAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, cellMidY,
                0f, 200f, rowHeight, 0));
        }

        private static void TestWorkControlZoneColumnDefault()
        {
            Assert(ZonePolicyRules.DefaultWorkControlZoneColumn,
                "Work Control zone column defaults ON");
            int legacyVersion = 0;
            Assert(ZonePolicyRules.ResolveWorkControlZoneColumn(false, ref legacyVersion),
                "Older configs migrate to the ON default");
            AssertEqual(ZonePolicyRules.WorkControlZoneColumnSettingsVersion, legacyVersion);
            Assert(!ZonePolicyRules.ResolveWorkControlZoneColumn(false, ref legacyVersion),
                "Explicit OFF survives once the settings version is current");
            int currentVersion = ZonePolicyRules.WorkControlZoneColumnSettingsVersion;
            Assert(ZonePolicyRules.ResolveWorkControlZoneColumn(true, ref currentVersion),
                "Explicit ON stays ON");
        }

        private static void TestZoneColumnCell()
        {
            ZoneColumnCell none = ZonePolicyRules.ColumnCell(null);
            Assert(none.Unrestricted, "No area resolves to Unrestricted");
            AssertEqual("", none.Label);
            AssertEqual("", none.ColorHex);

            ZoneAreaInfo defined = new ZoneAreaInfo
            {
                AreaId = 4,
                AreaUniqueId = "Area_4",
                Label = "barn",
                ColorHex = "#4FA3FF",
                AreaIsAllowed = true
            };
            ZoneColumnCell areaCell = ZonePolicyRules.ColumnCell(defined);
            Assert(!areaCell.Unrestricted, "An area is not unrestricted");
            AssertEqual("barn", areaCell.Label);
            AssertEqual("#4FA3FF", areaCell.ColorHex);
            AssertEqual("barn", areaCell.ZoneKey);
            AssertEqual(4, areaCell.AreaId);
            AssertEqual("Area_4", areaCell.AreaUniqueId);

            ZoneAreaInfo areaOnly = new ZoneAreaInfo
            {
                AreaId = 7,
                AreaUniqueId = "Area_7",
                Label = "Yard",
                ColorHex = "#abc",
                AreaIsAllowed = true
            };
            ZoneColumnCell yardCell = ZonePolicyRules.ColumnCell(areaOnly);
            AssertEqual("Yard", yardCell.Label);
            AssertEqual("#AABBCC", yardCell.ColorHex);
            AssertEqual("Yard", yardCell.ZoneKey);
            AssertEqual(7, yardCell.AreaId);

            ZoneColumnCell unattached = ZonePolicyRules.ColumnCell(areaOnly);
            AssertEqual("Yard", unattached.Label);
            AssertEqual("#AABBCC", unattached.ColorHex);
        }

        private static void TestWorkControlZonePaintRowHit()
        {
            const float rowHeight = 42f;
            AssertEqual(-1, WorkControlZoneColumnMetrics.PaintRowAt(
                -1f, 10f, 0f, 200f, rowHeight, 4));
            AssertEqual(-1, WorkControlZoneColumnMetrics.PaintRowAt(
                WorkControlZoneColumnMetrics.ColumnWidth + 1f, 10f, 0f, 200f, rowHeight, 4));
            AssertEqual(0, WorkControlZoneColumnMetrics.PaintRowAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, 1f, 0f, 200f, rowHeight, 4));
            AssertEqual(0, WorkControlZoneColumnMetrics.PaintRowAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, rowHeight - 1f,
                0f, 200f, rowHeight, 4));
            AssertEqual(1, WorkControlZoneColumnMetrics.PaintRowAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, rowHeight + 5f,
                0f, 200f, rowHeight, 4));
            AssertEqual(1, WorkControlZoneColumnMetrics.PaintRowAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, 10f,
                rowHeight, 200f, rowHeight, 4));
            AssertEqual(-1, WorkControlZoneColumnMetrics.PaintRowAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, rowHeight * 5f,
                0f, 400f, rowHeight, 4));
            AssertEqual(-1, WorkControlZoneColumnMetrics.PaintRowAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, -1f, 0f, 200f, rowHeight, 4));
            AssertEqual(-1, WorkControlZoneColumnMetrics.PaintRowAt(
                WorkControlZoneColumnMetrics.ColumnWidth * 0.5f, 10f, 0f, 200f, rowHeight, 0));
        }

        private static void TestWorkControlZonePaintTraversal()
        {
            Assert(WorkControlZoneColumnMetrics.TraversedRows(1, 3, 5)
                    .SequenceEqual(new[] { 1, 2, 3 }),
                "Forward traversal includes every crossed row");
            Assert(WorkControlZoneColumnMetrics.TraversedRows(3, 1, 5)
                    .SequenceEqual(new[] { 1, 2, 3 }),
                "Reverse traversal covers the same rows");
            Assert(WorkControlZoneColumnMetrics.TraversedRows(2, 2, 5)
                    .SequenceEqual(new[] { 2 }),
                "Staying on one row yields only that row");
            Assert(WorkControlZoneColumnMetrics.TraversedRows(5, 1, 3)
                    .SequenceEqual(new[] { 1, 2 }),
                "Traversal clamps to the existing rows");
            AssertEqual(0, WorkControlZoneColumnMetrics.TraversedRows(-1, -1, 5).Count);
            AssertEqual(0, WorkControlZoneColumnMetrics.TraversedRows(0, 2, 0).Count);
            Assert(WorkControlZoneColumnMetrics.TraversedRows(2, 2, 3)
                    .SequenceEqual(new[] { 2 }),
                "Last row stays paintable");
        }

        private static void TestZonePickerSearch()
        {
            Assert(ZonePolicyRules.ZonePickerMatches("Barn", "barn", ""),
                "Empty query matches every option");
            Assert(ZonePolicyRules.ZonePickerMatches("Barn", "barn", "   "),
                "Whitespace query matches every option");
            Assert(ZonePolicyRules.ZonePickerMatches("Barn", "barn", "AR"),
                "Label search ignores case");
            Assert(ZonePolicyRules.ZonePickerMatches("Barn", "barn", "barn"),
                "Key search matches the logical key");
            Assert(ZonePolicyRules.ZonePickerMatches("Yard", "", "yard"),
                "Area-only options match by label");
            Assert(!ZonePolicyRules.ZonePickerMatches("Barn", "barn", "yard"),
                "Non-matching query is rejected");
            Assert(ZonePolicyRules.ZonePickerMatches("Barn", null, null),
                "Null query and key are tolerated");
        }

        private static void TestZonePickerSelection()
        {
            AssertEqual(-1, ZonePolicyRules.ZonePickerSelection(-1, 3, false));
            AssertEqual(-1, ZonePolicyRules.ZonePickerSelection(0, 3, true));
            AssertEqual(1, ZonePolicyRules.ZonePickerSelection(1, 3, false));
            AssertEqual(-1, ZonePolicyRules.ZonePickerSelection(3, 3, false));
            AssertEqual(-1, ZonePolicyRules.ZonePickerSelection(-2, 3, false));
            AssertEqual(-1, ZonePolicyRules.ZonePickerSelection(0, 0, false));
        }

        private static void TestZonePickerWindowHeight()
        {
            float chrome = PresetDialogMetrics.HeaderHeight
                + PresetDialogMetrics.BodyPadding * 2f
                + UiSpacing.ControlHeight + PresetDialogMetrics.Gap;
            AssertEqualFloat(chrome + PresetDialogMetrics.EmptyStateHeight,
                PresetDialogMetrics.PickerWindowHeight(0));
            AssertEqualFloat(chrome + PresetDialogMetrics.EmptyStateHeight,
                PresetDialogMetrics.PickerWindowHeight(-3));
            AssertEqualFloat(chrome + PresetDialogMetrics.RowHeight,
                PresetDialogMetrics.PickerWindowHeight(1));
            float threeRows = 3f * PresetDialogMetrics.RowHeight
                + 2f * PresetDialogMetrics.RowGap;
            AssertEqualFloat(chrome + threeRows, PresetDialogMetrics.PickerWindowHeight(3));
            float tenRows = 10f * PresetDialogMetrics.RowHeight
                + 9f * PresetDialogMetrics.RowGap;
            AssertEqualFloat(chrome + tenRows, PresetDialogMetrics.PickerWindowHeight(10));
            AssertEqualFloat(PresetDialogMetrics.PickerWindowHeight(10),
                PresetDialogMetrics.PickerWindowHeight(11));
            AssertEqualFloat(PresetDialogMetrics.PickerWindowHeight(10),
                PresetDialogMetrics.PickerWindowHeight(40));
        }

        private static void TestPickerWindowMetrics()
        {
            const int rows = 12;
            float listTen = 10f * PresetDialogMetrics.RowHeight
                + 9f * PresetDialogMetrics.RowGap;
            AssertEqualFloat(
                PresetDialogMetrics.HeaderHeight + PresetDialogMetrics.BodyPadding * 2f
                    + listTen,
                PresetDialogMetrics.PickerWindowHeight(rows, false, 0f, 0f));
            AssertEqualFloat(
                PresetDialogMetrics.HeaderHeight + PresetDialogMetrics.BodyPadding * 2f
                    + UiSpacing.ControlHeight + PresetDialogMetrics.Gap + listTen,
                PresetDialogMetrics.PickerWindowHeight(rows, true, 0f, 0f));
            AssertEqualFloat(
                PresetDialogMetrics.HeaderHeight + PresetDialogMetrics.BodyPadding * 2f
                    + PresetDialogMetrics.SaveRowHeight + PresetDialogMetrics.Gap + listTen,
                PresetDialogMetrics.PickerWindowHeight(rows, false,
                    PresetDialogMetrics.SaveRowHeight, 0f));
            AssertEqualFloat(
                PresetDialogMetrics.HeaderHeight + PresetDialogMetrics.BodyPadding * 2f
                    + UiSpacing.ControlHeight + PresetDialogMetrics.Gap
                    + PresetDialogMetrics.SaveRowHeight + PresetDialogMetrics.Gap
                    + PresetDialogMetrics.WindowMargin * 2f + listTen,
                PresetDialogMetrics.PickerWindowHeight(rows, true,
                    PresetDialogMetrics.SaveRowHeight, PresetDialogMetrics.WindowMargin));
            AssertEqualFloat(PresetDialogMetrics.PickerWindowHeight(10, true, 0f, 0f),
                PresetDialogMetrics.PickerWindowHeight(25, true, 0f, 0f));
            AssertEqualFloat(
                PresetDialogMetrics.PickerWindowHeight(rows, true, 0f, 0f) + 36f,
                PresetDialogMetrics.PickerWindowHeight(rows, true, 0f, 18f));

            PresetRowAction[] actions = { PresetRowAction.Load, PresetRowAction.Delete };
            float rowWidth = PresetDialogMetrics.PickerRowWidth(180f, actions);
            Assert(rowWidth > 180f + PresetDialogMetrics.CardInset * 2f,
                "Picker row width keeps the measured label plus actions");
            AssertEqualFloat(PresetDialogMetrics.CardInset * 2f,
                PresetDialogMetrics.PickerRowWidth(0f, null));
            AssertEqualFloat(PresetDialogMetrics.CardInset * 2f
                    + PresetDialogMetrics.WideActionWidth + PresetDialogMetrics.Gap
                    + PresetDialogMetrics.CompactActionWidth + PresetDialogMetrics.Gap,
                PresetDialogMetrics.PickerRowWidth(0f, actions));

            // R36 S37: picker height derives from PickerWindowHeight.
            const float margin = PresetDialogMetrics.WindowMargin;
            PresetDialogSize picker = PresetDialogMetrics.PickerWindowSize(
                rows, PresetDialogMetrics.PickerRowWidth(180f, actions), true, 0f,
                margin, 1920f);
            AssertEqualFloat(
                PresetDialogMetrics.PickerWindowHeight(rows, true, 0f, margin),
                picker.Height);
            PresetDialogSize small = PresetDialogMetrics.PickerWindowSize(
                0, PresetDialogMetrics.PickerRowWidth(0f, null), false, 0f, margin, 480f);
            AssertEqualFloat(PresetDialogMetrics.MinWindowHeight, small.Height);
            AssertEqualFloat(PresetDialogMetrics.MinWindowWidth, small.Width);
            PresetDialogSize capped = PresetDialogMetrics.PickerWindowSize(
                40, 2000f, false, PresetDialogMetrics.SaveRowHeight, margin, 1920f);
            AssertEqualFloat(PresetDialogMetrics.MaxWindowWidth, capped.Width);
            AssertEqualFloat(PresetDialogMetrics.PickerWindowHeight(40, false,
                PresetDialogMetrics.SaveRowHeight, margin), capped.Height);
        }

        private static void TestMigratedPickerMetrics()
        {
            const float customRowHeight = 44f;
            const float customRowGap = UiSpacing.Pad;
            float customTenRows = 10f * customRowHeight + 9f * customRowGap;
            AssertEqualFloat(customTenRows,
                PresetDialogMetrics.ListBodyHeight(15, PresetDialogMetrics.MaxVisibleRows,
                    customRowHeight, customRowGap));
            AssertEqualFloat(PresetDialogMetrics.PickerWindowHeight(10, true, 0f, 0f,
                    customRowHeight, customRowGap),
                PresetDialogMetrics.PickerWindowHeight(20, true, 0f, 0f,
                    customRowHeight, customRowGap));
            AssertEqualFloat(customRowHeight * 3f + customRowGap * 2f,
                PresetDialogMetrics.ListContentHeight(3, customRowHeight, customRowGap));
            PresetDialogSize custom = PresetDialogMetrics.PickerWindowSize(
                25, PresetDialogMetrics.PickerRowWidth(160f, null), true, 0f, 18f,
                1920f, customRowHeight, customRowGap);
            AssertEqualFloat(PresetDialogMetrics.PickerWindowHeight(25, true, 0f, 18f,
                customRowHeight, customRowGap), custom.Height);

            // Searchless filter picker (Dialog_SkillFilter) without row actions.
            PresetDialogSize filter = PresetDialogMetrics.PickerWindowSize(
                4, PresetDialogMetrics.PickerRowWidth(120f, null), false, 0f, 18f,
                1920f);
            AssertEqualFloat(PresetDialogMetrics.PickerWindowHeight(4, false, 0f, 18f),
                filter.Height);
            Assert(filter.Width >= PresetDialogMetrics.MinWindowWidth,
                "Filter picker keeps the shared minimum width");

            // Searchable pickers (WorkType, pawns, anchors, inventory) cap height
            // at ten rows and reserve the scrollbar gutter only when overflowing.
            PresetDialogSize overflowed = PresetDialogMetrics.PickerWindowSize(
                11, PresetDialogMetrics.PickerRowWidth(400f, null), true, 0f, 18f,
                1920f);
            float expectedWidth = PresetDialogMetrics.PickerRowWidth(400f, null)
                + PresetDialogMetrics.BodyPadding * 2f
                + PresetDialogMetrics.ScrollbarGutter + 36f;
            AssertEqualFloat(expectedWidth, overflowed.Width);
            AssertEqualFloat(PresetDialogMetrics.PickerWindowHeight(10, true, 0f, 18f),
                overflowed.Height);
            PresetDialogSize fits = PresetDialogMetrics.PickerWindowSize(
                3, PresetDialogMetrics.PickerRowWidth(400f, null), true, 0f, 18f,
                1920f);
            AssertEqualFloat(PresetDialogMetrics.PickerRowWidth(400f, null)
                    + PresetDialogMetrics.BodyPadding * 2f + 36f,
                fits.Width);
        }

        private static void TestInlineRenameKeys()
        {
            AssertEqual(1, (int)UiPresetDialog.InlineEditKey(true, true, true, false));
            AssertEqual(2, (int)UiPresetDialog.InlineEditKey(true, true, false, true));
            AssertEqual(1, (int)UiPresetDialog.InlineEditKey(true, true, true, true));
            AssertEqual(0, (int)UiPresetDialog.InlineEditKey(true, false, true, true));
            AssertEqual(0, (int)UiPresetDialog.InlineEditKey(false, true, true, true));
            AssertEqual(0, (int)UiPresetDialog.InlineEditKey(true, true, false, false));

            Assert(UiPresetDialog.CancelKeyCancelsInlineEdit(true, true),
                "Esc cancels an active focused rename");
            Assert(!UiPresetDialog.CancelKeyCancelsInlineEdit(true, false),
                "Esc keeps normal window cancel when the rename field lost focus");
            Assert(!UiPresetDialog.CancelKeyCancelsInlineEdit(false, true),
                "Esc keeps normal window cancel without a rename");

            Assert(UiSearchField.ShouldHandleCancel(true, ""),
                "Search field clears focus when no named field owns it");
            Assert(UiSearchField.ShouldHandleCancel(true, null),
                "Search field handles Esc without a focused control name");
            Assert(!UiSearchField.ShouldHandleCancel(true,
                    "OrderedWork.ZoneManager.RenameField"),
                "Search field yields Esc to the focused rename field");
            Assert(!UiSearchField.ShouldHandleCancel(false, ""),
                "Search field ignores non-cancel keys");
        }

        private static void TestSafeZonePawnMapOverrideHierarchy()
        {
            List<string> global = new List<string> { "Home", "Barn" };
            List<string> mapOverride = new List<string> { "Docs" };
            List<string> pawnOwn = new List<string> { "Farm" };
            AssertSequence(new[] { "Farm" },
                SafeZoneRules.EffectiveNames(true, pawnOwn, true, mapOverride, global));
            AssertSequence(new[] { "Docs" },
                SafeZoneRules.EffectiveNames(false, pawnOwn, true, mapOverride, global));
            AssertSequence(new[] { "Home", "Barn" },
                SafeZoneRules.EffectiveNames(false, pawnOwn, false, null, global));
            AssertEqual(0, SafeZoneRules.EffectiveNames(true, new List<string>(),
                true, mapOverride, global).Count);
            AssertSequence(new[] { "Docs" },
                SafeZoneRules.MapEffectiveNames(true, mapOverride, global));
            AssertSequence(new[] { "Home", "Barn" },
                SafeZoneRules.MapEffectiveNames(false, mapOverride, global));

            Assert(SafeZoneRules.EffectivePawnEnabled(true, true, false, true,
                    SafeZoneEnabledOverride.Inherit) == false,
                "R47 S73: an unlinked map ignores its active map enabled default over global");
            Assert(SafeZoneRules.EffectivePawnEnabled(false, true, true, true,
                    SafeZoneEnabledOverride.Inherit),
                "R47 S73: an unlinked map enabled default applies from global off");
            Assert(!SafeZoneRules.EffectivePawnEnabled(true, true, false, true,
                    SafeZoneEnabledOverride.Inherit),
                "Per-map entry with Inherit enable follows the effective map");
            Assert(SafeZoneRules.EffectivePawnEnabled(true, false, false, true,
                    SafeZoneEnabledOverride.Inherit),
                "Linked map with Inherit per-map enable uses global on");
            Assert(!SafeZoneRules.EffectivePawnEnabled(true, true, false, false,
                    SafeZoneEnabledOverride.On),
                "No per-map entry inherits the effective map off instead of a pawn-wide on");
            Assert(SafeZoneRules.EffectivePawnEnabled(true, false, false, false,
                    SafeZoneEnabledOverride.Off),
                "No per-map entry inherits the shared global on instead of a pawn-wide off");
            Assert(!SafeZoneRules.EffectivePawnEnabled(false, false, false, false,
                    SafeZoneEnabledOverride.On),
                "A pawn without a per-map entry never enables safe zones when the shared default is off");
            Assert(!SafeZoneRules.EffectivePawnEnabled(true, true, false, true,
                    SafeZoneEnabledOverride.Off),
                "Pawn-map Off still disables on any map");
            Assert(SafeZoneRules.EnabledOverrideFor(true) == SafeZoneEnabledOverride.On
                    && SafeZoneRules.EnabledOverrideFor(false) == SafeZoneEnabledOverride.Off,
                "Override toggle copies effective enable into On or Off");
        }

        private static void TestSafeZoneLegacyNormalizationRemoved()
        {
            AssertEqual(10, PawnWorkOrder.CurrentPolicySchemaVersion);
            AssertSequence(new[] { "Home" },
                SafeZoneRules.EffectiveNames((IEnumerable<string>?)null));
            AssertEqual(0, SafeZoneRules.EffectiveNames(new List<string>()).Count);
            Assert(SafeZoneRules.EffectivePawnEnabled(false, false, false, false,
                    SafeZoneEnabledOverride.On) == false,
                "R48 S77: no pawn-wide fallback enable override survives");
            Assert(SafeZoneRules.EffectiveNames(false, new[] { "Legacy" },
                    false, null, new[] { "Home" }).SequenceEqual(new[] { "Home" }),
                "R48 S77: a pawn without a per-map list ignores any pawn-wide list input");
            List<ZoneBinding> overrides = new List<ZoneBinding>
            {
                new ZoneBinding { MapUniqueId = 1, AreaLabel = "Barn", ZoneKey = "Barn" }
            };
            Assert(SafeZoneRules.ResolveNormalZone(true, false, "Barn", overrides, 2).Kind
                    == NormalZoneResolutionKind.Shared,
                "R48 S77: linked maps resolve only the shared normal zone, no principal-map fallback");
        }

        private static void TestNormalZoneInheritanceRules()
        {
            List<ZoneBinding> overrides = new List<ZoneBinding>
            {
                new ZoneBinding
                {
                    MapUniqueId = 2,
                    AreaId = 20,
                    AreaUniqueId = "A20",
                    AreaLabel = "Docs",
                    ZoneKey = "Docs"
                }
            };
            NormalZoneResolution shared = SafeZoneRules.ResolveNormalZone(
                true, false, "Barn", overrides, 1);
            Assert(shared.Kind == NormalZoneResolutionKind.Shared
                    && shared.HasResolution && shared.IsShared
                    && !shared.IsOverride,
                "Linked map without override resolves the shared assignment");
            AssertEqual(1, shared.Binding!.MapUniqueId);
            AssertEqual(0, shared.Binding!.AreaId);
            AssertEqual("", shared.Binding!.AreaUniqueId);
            AssertEqual("Barn", shared.Binding!.AreaLabel);
            AssertEqual("Barn", shared.Binding!.ZoneKey);
            Assert(!shared.Binding!.Unrestricted,
                "Shared binding resolves by area name on the target map");
            AssertEqual("Barn", SafeZoneRules.NormalZoneAreaName(shared.Binding));

            NormalZoneResolution overrideResolved = SafeZoneRules.ResolveNormalZone(
                true, false, "Barn", overrides, 2);
            Assert(overrideResolved.Kind == NormalZoneResolutionKind.Override
                    && overrideResolved.IsOverride
                    && overrideResolved.Binding!.AreaId == 20,
                "Unlinked map explicit override wins over the shared assignment");

            NormalZoneResolution explicitClear = SafeZoneRules.ResolveNormalZone(
                true, false, "Barn",
                new List<ZoneBinding> { new ZoneBinding { MapUniqueId = 2, Unrestricted = true } }, 2);
            Assert(explicitClear.Kind == NormalZoneResolutionKind.Override
                    && explicitClear.Unrestricted && !explicitClear.IsShared,
                "Explicit unrestricted override clears the shared zone on that map");

            NormalZoneResolution sharedClear = SafeZoneRules.ResolveNormalZone(
                true, true, "", overrides, 3);
            Assert(sharedClear.Kind == NormalZoneResolutionKind.Shared
                    && sharedClear.Unrestricted
                    && sharedClear.Binding!.MapUniqueId == 3,
                "Explicit shared Unrestricted resolves unrestricted on linked maps");

            NormalZoneResolution none = SafeZoneRules.ResolveNormalZone(
                false, false, "", null, 4);
            Assert(none.Kind == NormalZoneResolutionKind.None
                    && !none.HasResolution && none.Binding == null,
                "No shared binding and no override leaves live vanilla restrictions");
            NormalZoneResolution emptyShared = SafeZoneRules.ResolveNormalZone(
                true, false, "  ", null, 4);
            Assert(emptyShared.Kind == NormalZoneResolutionKind.None,
                "Blank shared area name resolves none");
            NormalZoneResolution invalidMap = SafeZoneRules.ResolveNormalZone(
                true, false, "Barn", overrides, -1);
            Assert(invalidMap.Kind == NormalZoneResolutionKind.None
                    && !invalidMap.HasResolution,
                "Invalid map id has no resolution");
            NormalZoneResolution mapZero = SafeZoneRules.ResolveNormalZone(
                true, false, "Barn",
                new List<ZoneBinding>
                {
                    new ZoneBinding { MapUniqueId = 0, AreaId = 10, AreaLabel = "Yard", ZoneKey = "Yard" }
                }, 0);
            Assert(mapZero.Kind == NormalZoneResolutionKind.Override
                    && mapZero.Binding!.MapUniqueId == 0,
                "Map id 0 is a valid override key");
            AssertEqual("LabelOnly", SafeZoneRules.NormalZoneAreaName(
                new ZoneBinding { AreaLabel = " LabelOnly " }));
            AssertEqual("Home", SafeZoneRules.NormalizeSharedAreaName("home"));
            AssertEqual("", SafeZoneRules.NormalizeSharedAreaName(null));
        }

        private static void TestNormalZoneResetAndScopeRules()
        {
            List<ZoneBinding> bindings = new List<ZoneBinding>
            {
                new ZoneBinding { MapUniqueId = 1, AreaId = 10, AreaLabel = "Barn", ZoneKey = "Barn" },
                new ZoneBinding { MapUniqueId = 2, Unrestricted = true },
                new ZoneBinding { MapUniqueId = 3, AreaId = 30, AreaLabel = "Docs", ZoneKey = "Docs" }
            };
            Assert(SafeZoneRules.HasNormalZoneOverrides(bindings),
                "Any per-map binding is an override");
            Assert(!SafeZoneRules.HasNormalZoneOverrides(null)
                    && !SafeZoneRules.HasNormalZoneOverrides(new List<ZoneBinding>()),
                "No bindings means no overrides");
            Assert(SafeZoneRules.HasNormalZoneOverrideForMap(bindings, 2)
                    && SafeZoneRules.HasNormalZoneOverrideForMap(bindings, 3),
                "Matches each unlinked override map");
            Assert(!SafeZoneRules.HasNormalZoneOverrideForMap(bindings, 4),
                "Linked map without an entry has no override");
            Assert(!SafeZoneRules.HasNormalZoneOverrideForMap(bindings, -1),
                "Invalid map id has no override");

            List<ZoneBinding> oneCleared = SafeZoneRules.RemoveNormalZoneOverride(bindings, 2);
            AssertEqual(2, oneCleared.Count);
            Assert(oneCleared[0].MapUniqueId == 1 && oneCleared[1].MapUniqueId == 3,
                "Relinking removes only that map override");
            Assert(!ReferenceEquals(oneCleared[0], bindings[0]),
                "Relinked override list contains independent copies");
            AssertEqual(3, SafeZoneRules.RemoveNormalZoneOverride(bindings, -1).Count);

            List<ZoneBinding> cleared = SafeZoneRules.RemoveAllNormalZoneOverrides(bindings);
            AssertEqual(0, cleared.Count);
            AssertEqual(0, SafeZoneRules.RemoveAllNormalZoneOverrides(null).Count);

            List<ZoneBinding> unlinkedNone = SafeZoneRules.UpsertNormalZoneOverride(
                bindings, 4, true, "Docs");
            ZoneBinding map4 = ZonePolicyRules.FindBinding(unlinkedNone, 4)!;
            Assert(map4 != null && map4.Unrestricted && map4.AreaLabel == "",
                "Unlink base explicit none stores an explicit unrestricted override");
            List<ZoneBinding> unlinkedArea = SafeZoneRules.UpsertNormalZoneOverride(
                unlinkedNone, 4, false, " Barn ");
            ZoneBinding replaced = ZonePolicyRules.FindBinding(unlinkedArea, 4)!;
            Assert(replaced != null && !replaced.Unrestricted
                    && replaced.AreaLabel == "Barn" && replaced.ZoneKey == "Barn"
                    && SafeZoneRules.HasNormalZoneOverrides(unlinkedArea),
                "Override assignment replaces the map entry with the area name");
            List<ZoneBinding> blankArea = SafeZoneRules.UpsertNormalZoneOverride(
                unlinkedArea, 4, false, " ");
            Assert(ZonePolicyRules.FindBinding(blankArea, 4)!.Unrestricted,
                "Blank override area name degrades to explicit none");

            ZoneBinding fromSharedArea = SafeZoneRules.CreateNormalZoneOverrideFromInherited(
                true, false, " Barn ", 5)!;
            Assert(fromSharedArea.MapUniqueId == 5 && !fromSharedArea.Unrestricted
                    && fromSharedArea.AreaLabel == "Barn"
                    && fromSharedArea.ZoneKey == "Barn",
                "Unlink copies the inherited shared area name as the override base");
            ZoneBinding fromSharedNone = SafeZoneRules.CreateNormalZoneOverrideFromInherited(
                true, true, "", 5)!;
            Assert(fromSharedNone.MapUniqueId == 5 && fromSharedNone.Unrestricted,
                "Unlink copies an explicit shared none as explicit none");
            ZoneBinding fromNoShared = SafeZoneRules.CreateNormalZoneOverrideFromInherited(
                false, false, "", 6)!;
            Assert(fromNoShared.MapUniqueId == 6 && fromNoShared.Unrestricted,
                "Unlink without a shared binding bases the override on explicit none");
            Assert(SafeZoneRules.CreateNormalZoneOverrideFromInherited(
                    true, false, "Barn", -1) == null,
                "Unlink refuses an invalid map id");

            List<SafeZoneScopeMenuEntry> withMapReset = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Inherits, true, true, true, true);
            AssertEqual(5, withMapReset.Count);
            Assert(withMapReset[2].Kind == SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides
                    && withMapReset[2].Enabled,
                "All-pawn reset remains available before map reset");
            Assert(withMapReset[3].Kind == SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap
                    && withMapReset[3].Enabled,
                "Map-scoped pawn reset is offered when enabled and overrides exist");
            Assert(withMapReset[4].Kind == SafeZoneScopeMenuEntryKind.ResetAllMapOverrides
                    && withMapReset[4].Enabled,
                "Map reset stays last after map-scoped pawn reset");

            List<SafeZoneScopeMenuEntry> noMapPawnOverrides = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Override, false, false, false, false);
            AssertEqual(5, noMapPawnOverrides.Count);
            Assert(noMapPawnOverrides[3].Kind == SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap
                    && !noMapPawnOverrides[3].Enabled,
                "Map-scoped pawn reset is disabled without map overrides");

            List<SafeZoneScopeMenuEntry> allDisabled = SafeZoneRules.BuildScopeMenuEntries(
                SafeZoneScopeControlState.Inherits, false, false, false, false);
            AssertEqual(5, allDisabled.Count);
            Assert(allDisabled[4].Kind == SafeZoneScopeMenuEntryKind.ResetAllMapOverrides
                    && !allDisabled[4].Enabled,
                "Every reset stays listed in order and disabled with nothing to reset");
        }

        private static void TestNormalZoneApplyAllRules()
        {
            Assert(SafeZoneRules.ResolveNormalZoneApplyAllScope(false, false)
                    == NormalZoneApplyAllScope.Shared,
                "A linked map (no map override) applies to the shared pawn normal zone");
            Assert(SafeZoneRules.ResolveNormalZoneApplyAllScope(true, false)
                    == NormalZoneApplyAllScope.MapOverride,
                "An unlinked map applies only to that map's per-pawn overrides");
            Assert(SafeZoneRules.ResolveNormalZoneApplyAllScope(false, true)
                    == NormalZoneApplyAllScope.MapOverride,
                "The explicit unlink/override action forces the map-override scope");
            Assert(SafeZoneRules.ResolveNormalZoneApplyAllScope(true, true)
                    == NormalZoneApplyAllScope.MapOverride,
                "Forcing the override on an already unlinked map stays map-only");

            NormalZoneApplyAllPlan sharedPlan = SafeZoneRules.ResolveNormalZoneApplyAll(
                false, false, " Barn ");
            Assert(sharedPlan.Scope == NormalZoneApplyAllScope.Shared
                    && sharedPlan.TouchesSharedConfig,
                "Linked map apply-to-all touches the shared pawn normal zone");
            Assert(!sharedPlan.Unrestricted && sharedPlan.AreaName == "Barn",
                "Assigned zone name is trimmed and kept as the shared area name");

            NormalZoneApplyAllPlan sharedNone = SafeZoneRules.ResolveNormalZoneApplyAll(
                false, false, "   ");
            Assert(sharedNone.Scope == NormalZoneApplyAllScope.Shared
                    && sharedNone.TouchesSharedConfig && sharedNone.Unrestricted
                    && sharedNone.AreaName == "",
                "Assigning none sets an explicit shared Unrestricted assignment");
            Assert(SafeZoneRules.ResolveNormalZoneApplyAll(false, false, null).Unrestricted,
                "Null zone name means none");

            NormalZoneApplyAllPlan unlinkedPlan = SafeZoneRules.ResolveNormalZoneApplyAll(
                true, false, "Docs");
            Assert(unlinkedPlan.Scope == NormalZoneApplyAllScope.MapOverride
                    && !unlinkedPlan.TouchesSharedConfig
                    && unlinkedPlan.AreaName == "Docs" && !unlinkedPlan.Unrestricted,
                "Unlinked map apply-to-all writes only per-map overrides and never shared config");

            NormalZoneApplyAllPlan forcedPlan = SafeZoneRules.ResolveNormalZoneApplyAll(
                false, true, "Home");
            Assert(forcedPlan.Scope == NormalZoneApplyAllScope.MapOverride
                    && !forcedPlan.TouchesSharedConfig
                    && forcedPlan.AreaName == "Home",
                "Unlink/override apply-to-all keeps linked maps' shared config untouched");
            AssertEqual("Home", SafeZoneRules.ResolveNormalZoneApplyAll(
                false, true, "home").AreaName);
            Assert(SafeZoneRules.ResolveNormalZoneApplyAll(false, true, " ").Unrestricted,
                "Unlink/override apply-to-all with none writes explicit per-map unrestricted");
        }

        private static void TestNormalZoneUnlinkOverrideRules()
        {
            // The explicit action creates a per-map override for each affected pawn
            // on the map while the pawn's shared assignment stays untouched.
            List<ZoneBinding> shared = new List<ZoneBinding>();
            NormalZoneApplyAllPlan plan = SafeZoneRules.ResolveNormalZoneApplyAll(
                false, true, " Barn ");
            Assert(plan.Scope == NormalZoneApplyAllScope.MapOverride
                    && !plan.TouchesSharedConfig,
                "Unlink/override action always targets per-map overrides");
            List<ZoneBinding> updated = SafeZoneRules.UpsertNormalZoneOverride(
                shared, 2, plan.Unrestricted, plan.AreaName);
            ZoneBinding created = ZonePolicyRules.FindBinding(updated, 2)!;
            Assert(created != null && !created.Unrestricted
                    && created.AreaLabel == "Barn" && created.ZoneKey == "Barn",
                "Unlink/override creates a per-map override with the assigned zone on that map");
            Assert(shared.Count == 0,
                "Creating the per-map override leaves other maps and shared input untouched");
            Assert(SafeZoneRules.IsNormalZoneLinked(updated, 3),
                "Only the targeted map is unlinked; other maps stay linked");
            Assert(!SafeZoneRules.IsNormalZoneLinked(updated, 2),
                "The targeted map is unlinked for the pawn");

            NormalZoneApplyAllPlan nonePlan = SafeZoneRules.ResolveNormalZoneApplyAll(
                false, true, "");
            List<ZoneBinding> cleared = SafeZoneRules.UpsertNormalZoneOverride(
                updated, 2, nonePlan.Unrestricted, nonePlan.AreaName);
            ZoneBinding clearedBinding = ZonePolicyRules.FindBinding(cleared, 2)!;
            Assert(clearedBinding != null && clearedBinding.Unrestricted
                    && clearedBinding.AreaLabel == "",
                "Unlink/override with none stores an explicit per-map unrestricted override");

            List<ZoneBinding> replaced = SafeZoneRules.UpsertNormalZoneOverride(
                cleared, 2, false, "Docs");
            AssertEqual("Docs", ZonePolicyRules.FindBinding(replaced, 2)!.AreaLabel);
            Assert(SafeZoneRules.ResolveNormalZone(true, false, "Home", replaced, 2).Kind
                    == NormalZoneResolutionKind.Override,
                "The per-map override wins over the untouched shared assignment on that map");
            Assert(SafeZoneRules.ResolveNormalZone(true, false, "Home", replaced, 3).Kind
                    == NormalZoneResolutionKind.Shared,
                "Other linked maps keep resolving the shared normal zone");
        }

        private static void TestPawnZoneSwitchRules()
        {
            Assert(!SafeZoneRules.ResolvePawnSafeZoneOwnSwitch(false, false)
                    && !SafeZoneRules.ResolvePawnSafeZoneOwnSwitch(false, true),
                "No map never turns the safe-zone own switch on");
            Assert(!SafeZoneRules.ResolvePawnSafeZoneOwnSwitch(true, false)
                    && SafeZoneRules.ResolvePawnSafeZoneOwnSwitch(true, true),
                "Safe-zone own switch mirrors the per-map pawn override");
            Assert(SafeZoneRules.TogglePawnSafeZoneMode(false) == SafeZoneMode.Own
                    && SafeZoneRules.TogglePawnSafeZoneMode(true) == SafeZoneMode.Inherit,
                "Toggling the safe-zone own switch flips between inherit and own");
            Assert(!SafeZoneRules.ResolveNormalZoneOverrideSwitch(false, true)
                    && !SafeZoneRules.ResolveNormalZoneOverrideSwitch(false, false),
                "No map never turns the normal-zone override switch on");
            Assert(!SafeZoneRules.ResolveNormalZoneOverrideSwitch(true, true)
                    && SafeZoneRules.ResolveNormalZoneOverrideSwitch(true, false),
                "Normal-zone override switch is on only while the map is unlinked");
            AssertEqual("Own override: On", SafeZoneRules.FormatSwitchLabel(
                "Own override: {0}", true, "On", "Off"));
            AssertEqual("Own override: Off", SafeZoneRules.FormatSwitchLabel(
                "Own override: {0}", false, "On", "Off"));
            AssertEqual("On", SafeZoneRules.FormatSwitchLabel("", true, "On", "Off"));
        }

        private static void TestNormalZoneApplyAllModeRules()
        {
            Assert(SafeZoneRules.ResolveNormalZoneApplyAllMode(false)
                    == NormalZoneApplyAllMode.SharedLinked,
                "A linked map opens the apply-to-all dialog in shared-linked mode");
            Assert(SafeZoneRules.ResolveNormalZoneApplyAllMode(true)
                    == NormalZoneApplyAllMode.MapOverrideOnly,
                "An unlinked map opens the apply-to-all dialog in map-only mode");
            Assert(SafeZoneRules.ApplyAllNormalZoneAffectsLinkedMaps(false)
                    && !SafeZoneRules.ApplyAllNormalZoneAffectsLinkedMaps(true),
                "Only the linked map primary assign changes linked maps");
            Assert(SafeZoneRules.ResolveNormalZoneApplyAllScope(false, true)
                    == NormalZoneApplyAllScope.MapOverride,
                "The explicit unlink-and-assign-here action always uses map overrides");
        }

        private static void TestSafeZoneWeights()
        {
            SafeZoneWeights defaults = SafeZoneWeights.Default;
            AssertEqual(40, defaults.Danger);
            AssertEqual(25, defaults.Temperature);
            AssertEqual(15, defaults.Environment);
            AssertEqual(20, defaults.Distance);
            AssertEqual(15, defaults.Comfort);
            AssertEqual(115, defaults.Total);
            SafeZoneWeights clamped = SafeZoneWeights.Clamped(-10, 140, 25, 99);
            AssertEqual(0, clamped.Danger);
            AssertEqual(100, clamped.Temperature);
            AssertEqual(25, clamped.Environment);
            AssertEqual(99, clamped.Distance);
            AssertEqual(15, clamped.Comfort);
            SafeZoneWeights clampedComfort = SafeZoneWeights.Clamped(10, 20, 30, 40, 150);
            AssertEqual(100, clampedComfort.Comfort);
            AssertEqual(0, SafeZoneWeights.Clamped(10, 20, 30, 40, -5).Comfort);
            AssertEqual(100, SafeZoneWeights.Clamp(100));
            AssertEqual(0, SafeZoneWeights.Clamp(-1));
        }

        private static void TestSafeZoneWeightedScore()
        {
            SafeZoneWeights weights = SafeZoneWeights.Default;
            AssertEqualFloat(1f, SafeZoneRules.WeightedScore(1f, 1f, 1f, 1f, weights));
            AssertEqualFloat(0.4f, SafeZoneRules.WeightedScore(1f, 0f, 0f, 0f, weights));
            AssertEqualFloat(0.6f, SafeZoneRules.WeightedScore(0f, 1f, 1f, 1f, weights));
            AssertEqualFloat(1f, SafeZoneRules.WeightedScore(2f, 2f, 2f, 2f, weights));
            AssertEqualFloat(0f, SafeZoneRules.WeightedScore(-1f, -1f, -1f, -1f, weights));
            SafeZoneWeights zero = new SafeZoneWeights { Danger = 0, Temperature = 0, Environment = 0, Distance = 0 };
            AssertEqualFloat(0f, SafeZoneRules.WeightedScore(1f, 1f, 1f, 1f, zero));
            SafeZoneCandidate candidate = new SafeZoneCandidate
            {
                Key = "docs",
                Danger = 1f,
                Temperature = 0f,
                Environment = 0f,
                Distance = 0f,
                Comfort = 1f,
                ExternalBonus = 0.2f
            };
            AssertEqualFloat(55f / 115f + 0.2f, SafeZoneRules.WeightedScore(candidate, weights));
            candidate.Comfort = 0f;
            AssertEqualFloat(40f / 115f + 0.2f, SafeZoneRules.WeightedScore(candidate, weights));
        }

        private static void TestSafeZoneComfortScore()
        {
            AssertEqualFloat(1f, SafeZoneRules.ComfortScore(120, 12, 24, 24, 6));
            AssertEqualFloat(0.5f, SafeZoneRules.ComfortScore(60, 6, 12, 12, 3));
            AssertEqualFloat(0.3f, SafeZoneRules.ComfortScore(120, 0, 0, 0, 0));
            AssertEqualFloat(0.15f, SafeZoneRules.ComfortScore(60, 0, 0, 0, 0));
            AssertEqualFloat(0f, SafeZoneRules.ComfortScore(-1, -1, -1, -1, -1));
            Assert(SafeZoneRules.ComfortScore(240, 0, 0, 0, 0)
                    >= SafeZoneRules.ComfortScore(60, 0, 0, 0, 0),
                "A bigger area never scores lower than a smaller one");
            Assert(SafeZoneRules.ComfortScore(60, 6, 12, 12, 3)
                    > SafeZoneRules.ComfortScore(60, 0, 0, 0, 0),
                "More contents raise the comfort score of an equal area");
            AssertEqualFloat(0f, SafeZoneRules.FoodScore(0));
            AssertEqualFloat(0.5f, SafeZoneRules.FoodScore(12));
            AssertEqualFloat(1f, SafeZoneRules.FoodScore(24));
            AssertEqualFloat(1f, SafeZoneRules.FoodScore(99));
            AssertEqualFloat(0f, SafeZoneRules.FoodScore(-1));
            AssertEqualFloat(0f, SafeZoneRules.FoodScore(12, 0f));

            SafeZoneWeights defaults = SafeZoneWeights.Default;
            AssertEqualFloat(1f, SafeZoneRules.WeightedScore(1f, 1f, 1f, 1f, 1f, defaults));
            AssertEqualFloat(40f / 115f,
                SafeZoneRules.WeightedScore(1f, 0f, 0f, 0f, 0f, defaults));
            AssertEqualFloat(15f / 115f,
                SafeZoneRules.WeightedScore(0f, 0f, 0f, 0f, 1f, defaults));
            SafeZoneWeights comfortOnly = new SafeZoneWeights
            {
                Danger = 0, Temperature = 0, Environment = 0, Distance = 0, Comfort = 100
            };
            AssertEqualFloat(0.5f,
                SafeZoneRules.WeightedScore(0f, 0f, 0f, 0f, 0.5f, comfortOnly));
            SafeZoneWeights zero = new SafeZoneWeights
            {
                Danger = 0, Temperature = 0, Environment = 0, Distance = 0, Comfort = 0
            };
            AssertEqualFloat(0f, SafeZoneRules.WeightedScore(1f, 1f, 1f, 1f, 1f, zero));
        }

        private static void TestSafeZoneComfortTieBreak()
        {
            SafeZoneWeights scoreOnly = new SafeZoneWeights
            {
                Danger = 100, Temperature = 0, Environment = 0, Distance = 0, Comfort = 0
            };
            SafeZoneCandidate less = SafeCandidate("less", 1f, 1f, 1f, 1f);
            less.Comfort = 0.2f;
            less.Food = 0f;
            SafeZoneCandidate richer = SafeCandidate("richer", 1f, 1f, 1f, 1f);
            richer.Comfort = 0.8f;
            richer.Food = 0.1f;
            SafeZoneDecision decision = SafeZoneRules.Select(null,
                new[] { less, richer }, scoreOnly);
            AssertEqual("richer", decision.Key);
            Assert(decision.HasSelection, "Richer area breaks an equal-distance tie");

            SafeZoneCandidate lean = SafeCandidate("lean", 1f, 1f, 1f, 1f);
            lean.Comfort = 0.5f;
            lean.Food = 0.2f;
            SafeZoneCandidate foodie = SafeCandidate("foodie", 1f, 1f, 1f, 1f);
            foodie.Comfort = 0.5f;
            foodie.Food = 0.9f;
            SafeZoneDecision food = SafeZoneRules.Select(null,
                new[] { lean, foodie }, scoreOnly);
            AssertEqual("foodie", food.Key);
            Assert(food.HasSelection, "Food breaks a richness tie");

            // S43: food outranks comfort on an equal-score tie.
            SafeZoneCandidate comfortHeavy = SafeCandidate("comfortHeavy", 1f, 1f, 1f, 1f);
            comfortHeavy.Comfort = 0.9f;
            comfortHeavy.Food = 0.1f;
            SafeZoneCandidate foodHeavy = SafeCandidate("foodHeavy", 1f, 1f, 1f, 1f);
            foodHeavy.Comfort = 0.1f;
            foodHeavy.Food = 0.9f;
            SafeZoneDecision foodFirst = SafeZoneRules.Select(null,
                new[] { comfortHeavy, foodHeavy }, scoreOnly);
            AssertEqual("foodHeavy", foodFirst.Key);
            Assert(foodFirst.HasSelection,
                "Food breaks an equal-score tie before comfort");

            SafeZoneCandidate comfortA = SafeCandidate("comfortA", 1f, 1f, 1f, 1f);
            comfortA.Comfort = 0.8f;
            comfortA.Food = 0.5f;
            SafeZoneCandidate comfortB = SafeCandidate("comfortB", 1f, 1f, 1f, 1f);
            comfortB.Comfort = 0.2f;
            comfortB.Food = 0.5f;
            SafeZoneDecision comfortSecond = SafeZoneRules.Select(null,
                new[] { comfortB, comfortA }, scoreOnly);
            AssertEqual("comfortA", comfortSecond.Key);
            Assert(comfortSecond.HasSelection,
                "Comfort breaks a food tie before list order");

            SafeZoneCandidate first = SafeCandidate("first", 1f, 1f, 1f, 1f);
            first.Comfort = 0.5f;
            first.Food = 0.5f;
            SafeZoneCandidate second = SafeCandidate("second", 1f, 1f, 1f, 1f);
            second.Comfort = 0.5f;
            second.Food = 0.5f;
            SafeZoneDecision order = SafeZoneRules.Select(null,
                new[] { first, second }, scoreOnly);
            AssertEqual("first", order.Key);
            Assert(order.HasSelection, "Fully equal candidates keep list order");
        }

        private static void TestSafeZoneEnemyInsideRules()
        {
            SafeZoneCandidate enemy = SafeCandidate("enemy", 1f, 1f, 1f, 1f);
            enemy.Comfort = 1f;
            enemy.EnemyInside = true;
            SafeZoneCandidate safe = SafeCandidate("safe", 0.8f, 0.8f, 0.8f, 0.8f);
            safe.Comfort = 0.8f;
            AssertEqualFloat(0.25f,
                SafeZoneRules.WeightedScore(enemy, SafeZoneWeights.Default));
            Assert(!SafeZoneRules.IsSafe(enemy, SafeZoneWeights.Default),
                "An enemy inside disqualifies the area");
            Assert(SafeZoneRules.IsSafe(safe, SafeZoneWeights.Default),
                "A clear area with good components stays safe");
            SafeZoneDecision decision = SafeZoneRules.Select(null,
                new[] { enemy, safe }, SafeZoneWeights.Default);
            AssertEqual("safe", decision.Key);
            Assert(decision.Safe && !decision.Fallback,
                "Selection avoids an area with enemies inside");
            AssertEqualFloat(0.25f,
                SafeZoneRules.WeightedScore(1f, 1f, 1f, 1f, 1f,
                    SafeZoneWeights.Default, 0f, true));
        }

        private static void TestSafeZoneCalmRestoreRules()
        {
            Assert(!SafeZoneRules.IsCalmTransition(false, true, false),
                "An uninitialized map is not a calm transition");
            Assert(SafeZoneRules.IsCalmTransition(true, true, false),
                "Threat present dropping to zero is a calm transition");
            Assert(!SafeZoneRules.IsCalmTransition(true, true, true),
                "Ongoing threat is not a calm transition");
            Assert(!SafeZoneRules.IsCalmTransition(true, false, false),
                "Already calm is not a calm transition");
            Assert(!SafeZoneRules.IsCalmTransition(true, false, true),
                "Threat starting is not a calm transition");

            Assert(SafeZoneRules.ShouldRememberPreviousArea(false),
                "First safe assignment remembers the previous area");
            Assert(!SafeZoneRules.ShouldRememberPreviousArea(true),
                "Later safe assignments keep the original remembered area");
            Assert(SafeZoneRules.ShouldRestoreRememberedArea(true, false),
                "A remembered pawn restores on a calm map");
            Assert(!SafeZoneRules.ShouldRestoreRememberedArea(true, true),
                "A remembered pawn waits while a threat is present");
            Assert(!SafeZoneRules.ShouldRestoreRememberedArea(false, false),
                "A pawn without memory is not restored");

            Assert(SafeZoneRules.ResolveRestoreTarget(true, true)
                    == SafeZoneRestoreTarget.Area,
                "A live remembered area restores that area");
            Assert(SafeZoneRules.ResolveRestoreTarget(false, false)
                    == SafeZoneRestoreTarget.Unrestricted,
                "No previous area restores unrestricted");
            Assert(SafeZoneRules.ResolveRestoreTarget(true, false)
                    == SafeZoneRestoreTarget.MissingArea,
                "A deleted remembered area behaves like vanilla deletion");
        }

        private static void TestSafeZoneMasterSwitch()
        {
            Assert(!SafeZoneRules.IsEnabled(false),
                "Master switch off disables safe zones by default");
            Assert(SafeZoneRules.IsEnabled(true),
                "Master switch on enables safe zones");
            Assert(!SafeZoneRules.IsEnabled(true, false),
                "A future per-pawn off toggle disables the pawn");
            Assert(SafeZoneRules.IsEnabled(true, true),
                "Master and pawn enabled allow safe zones");
            Assert(!SafeZoneRules.IsEnabled(false, true),
                "Master off overrides an enabled pawn toggle");
            Assert(!SafeZoneRules.ShouldRestoreForDraft(false, true, true),
                "Master switch off blocks draft restore");
        }

        private static void TestSafeZoneEnabledOverrideRules()
        {
            Assert(SafeZoneRules.IsEnabled(true, SafeZoneEnabledOverride.Inherit),
                "Inherit defaults on when the global default is on");
            Assert(!SafeZoneRules.IsEnabled(false, SafeZoneEnabledOverride.Inherit),
                "Inherit follows the global default when it is off");
            Assert(SafeZoneRules.IsEnabled(false, SafeZoneEnabledOverride.On),
                "Explicit On enables even when the global default is off");
            Assert(!SafeZoneRules.IsEnabled(true, SafeZoneEnabledOverride.Off),
                "Explicit Off disables even when the global default is on");
            Assert(SafeZoneRules.IsEnabled(true, SafeZoneEnabledOverride.On),
                "Explicit On stays enabled when the global default is on");
            Assert(!SafeZoneRules.IsEnabled(false, SafeZoneEnabledOverride.Off),
                "Explicit Off stays disabled when the global default is off");
            Assert(SafeZoneRules.NormalizeEnabledOverride((SafeZoneEnabledOverride)99)
                    == SafeZoneEnabledOverride.Inherit,
                "Invalid override values normalize to Inherit");
            Assert(SafeZoneRules.NormalizeEnabledOverride(SafeZoneEnabledOverride.On)
                    == SafeZoneEnabledOverride.On,
                "Normalization keeps On");
            Assert(SafeZoneRules.NormalizeEnabledOverride(SafeZoneEnabledOverride.Off)
                    == SafeZoneEnabledOverride.Off,
                "Normalization keeps Off");
        }

        private static void TestSafeZoneOverridePersistence()
        {
            SafeZoneEnabledOverride on = SafeZoneEnabledOverride.On;
            SafeZoneEnabledOverride off = SafeZoneEnabledOverride.Off;
            Assert(SafeZoneRules.IsEnabled(true, on) && SafeZoneRules.IsEnabled(false, on),
                "Explicit On keeps its effective value when the global default toggles");
            Assert(!SafeZoneRules.IsEnabled(true, off) && !SafeZoneRules.IsEnabled(false, off),
                "Explicit Off keeps its effective value when the global default toggles");
            Assert(SafeZoneRules.IsEnabled(true, SafeZoneEnabledOverride.Inherit)
                    && !SafeZoneRules.IsEnabled(false, SafeZoneEnabledOverride.Inherit),
                "Inherit follows the global default across toggles");
            Assert(SafeZoneRules.NormalizeEnabledOverride(on) == on
                    && SafeZoneRules.NormalizeEnabledOverride(off) == off,
                "Explicit overrides are never rewritten by a global toggle");
        }

        private static void TestSafeZoneDraftRestoreRules()
        {
            Assert(SafeZoneRules.ShouldRestoreForDraft(true, true, true),
                "Drafted remembered pawn restores its pre-safe zone immediately");
            Assert(!SafeZoneRules.ShouldRestoreForDraft(true, false, true),
                "Undrafted pawn is not draft-restored");
            Assert(!SafeZoneRules.ShouldRestoreForDraft(true, true, false),
                "Pawn without remembered safe mode is not draft-restored");
            Assert(!SafeZoneRules.ShouldRestoreForDraft(false, true, true),
                "Master off blocks draft restore");
            Assert(SafeZoneRules.ShouldClearMemoryAfterRestore(false),
                "Calm restore clears the memory");
            Assert(!SafeZoneRules.ShouldClearMemoryAfterRestore(true),
                "Draft restore keeps the memory for undraft");            Assert(SafeZoneRules.ShouldReactivateAfterDraft(true, false, true, true),
                "Undraft re-evaluates safe mode when a threat is present");
            Assert(!SafeZoneRules.ShouldReactivateAfterDraft(false, false, true, true),
                "Master off blocks undraft reactivation");
            Assert(!SafeZoneRules.ShouldReactivateAfterDraft(true, true, true, true),
                "Drafted pawn does not reactivate");
            Assert(!SafeZoneRules.ShouldReactivateAfterDraft(true, false, false, true),
                "Pawn without memory does not reactivate");
            Assert(!SafeZoneRules.ShouldReactivateAfterDraft(true, false, true, false),
                "Calm map does not reactivate safe mode");
        }

        private static void TestSafeZoneScoreHelpers()
        {
            AssertEqualFloat(1f, SafeZoneRules.DangerScore(0f));
            AssertEqualFloat(0.5f, SafeZoneRules.DangerScore(SafeZoneRules.DefaultDangerCapacity * 0.5f));
            AssertEqualFloat(0f, SafeZoneRules.DangerScore(SafeZoneRules.DefaultDangerCapacity));
            AssertEqualFloat(0f, SafeZoneRules.DangerScore(float.NaN));
            AssertEqualFloat(1f, SafeZoneRules.TemperatureScore(20f, 16f, 26f));
            AssertEqualFloat(0.5f, SafeZoneRules.TemperatureScore(33.5f, 16f, 26f));
            AssertEqualFloat(0f, SafeZoneRules.TemperatureScore(41f, 16f, 26f));
            AssertEqualFloat(1f, SafeZoneRules.DistanceScore(0f));
            AssertEqualFloat(0.5f, SafeZoneRules.DistanceScore(30f));
            AssertEqualFloat(0f, SafeZoneRules.DistanceScore(60f));
            AssertEqualFloat(0f, SafeZoneRules.DistanceScore(60.1f));
            AssertEqualFloat(1f, SafeZoneRules.DistanceScore(0f, 10f));
            AssertEqualFloat(0f, SafeZoneRules.DistanceScore(10f, 10f));
            AssertEqualFloat(1f, SafeZoneRules.EnvironmentScore(1f, 1f, 1f));
            AssertEqualFloat(0.4f, SafeZoneRules.EnvironmentScore(1f, 0f, 0f));
        }

        private static SafeZoneCandidate SafeCandidate(string key, float danger, float temperature,
            float environment, float distance)
        {
            return new SafeZoneCandidate
            {
                Key = key,
                Danger = danger,
                Temperature = temperature,
                Environment = environment,
                Distance = distance
            };
        }

        private static void TestSafeZoneSelectionKeepsSafeCurrent()
        {
            List<SafeZoneCandidate> candidates = new List<SafeZoneCandidate>
            {
                SafeCandidate("home", 1f, 1f, 1f, 1f),
                SafeCandidate("other", 1f, 1f, 1f, 1f)
            };
            SafeZoneDecision decision = SafeZoneRules.Select("HOME", candidates, SafeZoneWeights.Default);
            Assert(decision.HasSelection, "Current safe zone is selected");
            AssertEqual("home", decision.Key);
            Assert(!decision.Changed, "Keeping the current zone is not a change");
            Assert(decision.Safe, "Current zone reports safe");
            Assert(!decision.Fallback, "Safe current zone is not a fallback");
        }

        private static void TestSafeZoneSelectionBestAndTieBreak()
        {
            List<SafeZoneCandidate> candidates = new List<SafeZoneCandidate>
            {
                SafeCandidate("first", 1f, 0f, 0f, 1f),
                SafeCandidate("second", 1f, 0f, 0f, 1f),
                SafeCandidate("weak", 0f, 0f, 0f, 0f)
            };
            SafeZoneDecision tie = SafeZoneRules.Select(null, candidates, SafeZoneWeights.Default);
            Assert(tie.HasSelection && tie.Key == "first",
                "Equal scores keep the earlier list entry");
            Assert(tie.Changed && tie.Safe && !tie.Fallback,
                "First safe candidate is chosen without fallback");

            List<SafeZoneCandidate> unsafeCurrent = new List<SafeZoneCandidate>
            {
                SafeCandidate("home", 0f, 0f, 0f, 0f),
                SafeCandidate("better", 1f, 1f, 1f, 1f),
                SafeCandidate("second", 1f, 1f, 1f, 1f)
            };
            SafeZoneDecision changed = SafeZoneRules.Select("home", unsafeCurrent,
                SafeZoneWeights.Default);
            AssertEqual("better", changed.Key);
            Assert(changed.Changed && changed.Safe && !changed.Fallback,
                "Unsafe current zone is replaced by the best safe candidate");
        }

        private static void TestSafeZoneSelectionFallback()
        {
            List<SafeZoneCandidate> allUnsafe = new List<SafeZoneCandidate>
            {
                SafeCandidate("low", 0f, 0f, 0f, 0f),
                SafeCandidate("medium", 0f, 1f, 1f, 0f),
                SafeCandidate("same", 0f, 1f, 1f, 0f)
            };
            SafeZoneDecision best = SafeZoneRules.Select(null, allUnsafe, SafeZoneWeights.Default);
            AssertEqual("medium", best.Key);
            Assert(best.HasSelection && best.Fallback && !best.Safe,
                "No safe candidate falls back to the highest score");

            SafeZoneDecision keep = SafeZoneRules.Select("low", allUnsafe, SafeZoneWeights.Default,
                SafeZoneRules.DefaultSafeThreshold, SafeZoneFallbackPolicy.KeepCurrent);
            AssertEqual("low", keep.Key);
            Assert(keep.Fallback && !keep.Safe && !keep.Changed,
                "Keep-current fallback keeps the current zone when none is safe");

            SafeZoneDecision empty = SafeZoneRules.Select("home", new List<SafeZoneCandidate>(),
                SafeZoneWeights.Default);
            Assert(!empty.HasSelection, "An empty candidate list selects nothing");
        }

        private static void TestSafeZoneGuards()
        {
            Assert(SafeZoneRules.CanAutoAssign(true, false, false, false, true, true, false),
                "Undrafted free colonist spawned on a map is eligible");
            Assert(!SafeZoneRules.CanAutoAssign(true, false, true, false, true, true, false),
                "Drafted pawn is not eligible");
            Assert(!SafeZoneRules.CanAutoAssign(false, true, false, false, true, true, false),
                "Prisoner is not eligible");
            Assert(SafeZoneRules.CanAutoAssign(true, false, false, true, true, true, false),
                "Mental state still gets the safe-zone area assigned");
            Assert(SafeZoneRules.CanAutoAssign(true, false, false, false, true, true, false, true, false),
                "Downed pawn still gets the safe-zone area assigned");
            Assert(SafeZoneRules.CanAutoAssign(true, false, false, false, true, true, false, false, true),
                "Incapable pawn still gets the safe-zone area assigned");
            Assert(!SafeZoneRules.CanAutoAssign(true, false, false, false, false, true, false),
                "Unspawned pawn is not eligible");
            Assert(!SafeZoneRules.CanAutoAssign(true, false, false, false, true, false, false),
                "Pawn without a map is not eligible");
            Assert(!SafeZoneRules.CanAutoAssign(true, false, false, false, true, true, true),
                "World or caravan pawn is not eligible");
            Assert(!SafeZoneRules.CanAutoAssign(false, false, false, false, true, true, false),
                "Non-colonist is not eligible");
        }

        private static void TestSafeZoneLinkedMapScopes()
        {
            Assert(SafeZoneRules.UseMapOverride(true),
                "Any map with an override uses it");
            Assert(!SafeZoneRules.UseMapOverride(false),
                "A linked map without override uses the shared config");
            List<string> shared = new List<string> { "Home", "Barn" };
            List<string> map = new List<string> { "Docs" };
            AssertSequence(new[] { "Docs" },
                SafeZoneRules.MapEffectiveNames(true, map, shared));
            AssertSequence(new[] { "Home", "Barn" },
                SafeZoneRules.MapEffectiveNames(false, map, shared));
            Assert(SafeZoneRules.IsEnabled(false, true, true,
                    SafeZoneEnabledOverride.Inherit),
                "An unlinked map's enabled override beats global off");
            Assert(!SafeZoneRules.IsEnabled(true, true, false,
                    SafeZoneEnabledOverride.Inherit),
                "An unlinked map's disabled override beats global on");
            Assert(SafeZoneRules.CanToggleMapOverride(true),
                "R47 S73: every concrete map can link/unlink its override");
            Assert(!SafeZoneRules.CanToggleMapOverride(false),
                "No map cannot toggle an override");
            Assert(SafeZoneRules.ResolveScopeControlState(true, true)
                    == SafeZoneScopeControlState.Override,
                "A map with an override shows its unique state");
            Assert(SafeZoneRules.ResolveScopeControlState(true, false)
                    == SafeZoneScopeControlState.Inherits,
                "A linked map without an override shows the shared state");
        }

        private static void TestSafeZoneLayeredOverrides()
        {
            List<string> global = new List<string> { "Home", "Barn" };
            List<string> map = new List<string> { "Docs" };
            List<string> pawnMap = new List<string> { "Farm" };
            AssertSequence(new[] { "Farm" },
                SafeZoneRules.EffectiveNames(true, pawnMap, true, map, global));
            AssertSequence(new[] { "Docs" },
                SafeZoneRules.EffectiveNames(false, pawnMap, true, map, global));
            AssertSequence(new[] { "Home", "Barn" },
                SafeZoneRules.EffectiveNames(false, null, false, map, global));
            AssertEqual(0, SafeZoneRules.EffectiveNames(true, new List<string>(),
                true, map, global).Count);
            AssertEqual(0, SafeZoneRules.EffectiveNames(false, null,
                true, new List<string>(), global).Count);
            AssertEqual(0, SafeZoneRules.EffectiveNames(false, null,
                false, null, new List<string>()).Count);

            AssertSequence(new[] { "Docs" },
                SafeZoneRules.MapEffectiveNames(true, map, global));
            AssertSequence(new[] { "Home", "Barn" },
                SafeZoneRules.MapEffectiveNames(false, map, global));
            AssertSequence(new[] { "Docs" }, SafeZoneRules.CopyNamesForOverride(map));
            AssertSequence(new[] { "Home" }, SafeZoneRules.CopyNamesForOverride(null));
            AssertEqual(0, SafeZoneRules.CopyNamesForOverride(new List<string>()).Count);

            Assert(SafeZoneRules.IsEnabled(false, true, true,
                SafeZoneEnabledOverride.Inherit),
                "Map enabled default overrides global off");
            Assert(!SafeZoneRules.IsEnabled(true, true, false,
                SafeZoneEnabledOverride.Inherit),
                "Map disabled default overrides global on");
            Assert(!SafeZoneRules.IsEnabled(false, false, false,
                SafeZoneEnabledOverride.Inherit),
                "Absent map override uses global off");
            Assert(SafeZoneRules.IsEnabled(true, false, false,
                SafeZoneEnabledOverride.Inherit),
                "Absent map override uses global on");
            Assert(SafeZoneRules.IsEnabled(false, true, false,
                SafeZoneEnabledOverride.On),
                "Pawn On overrides map and global off");
            Assert(!SafeZoneRules.IsEnabled(true, true, true,
                SafeZoneEnabledOverride.Off),
                "Pawn Off overrides map and global on");
        }

        private static void TestSafeZoneEditScope()
        {
            Assert(SafeZoneRules.ResolveEditScope(true) == SafeZoneEditScope.MapOverride,
                "Unlinked map edits its isolated override");
            Assert(SafeZoneRules.ResolveEditScope(false) == SafeZoneEditScope.GlobalDefault,
                "R47 S73: a linked map edits the shared global config, no auto-isolation");
        }

        private static void TestPawnZoneClipboardSnapshot()
        {
            ZoneBinding first = new ZoneBinding
            {
                MapUniqueId = 1,
                AreaId = 10,
                AreaUniqueId = " area-1 ",
                AreaLabel = " Docs ",
                ZoneKey = " docs "
            };
            ZoneBinding unrestricted = new ZoneBinding
            {
                MapUniqueId = 2,
                AreaId = 5,
                AreaUniqueId = "old-area",
                AreaLabel = "Old",
                ZoneKey = "old",
                Unrestricted = true
            };
            ZoneBinding duplicate = new ZoneBinding
            {
                MapUniqueId = 1,
                AreaId = 11,
                AreaUniqueId = "area-2",
                AreaLabel = " Barn",
                ZoneKey = ""
            };
            ZoneBinding invalid = new ZoneBinding { MapUniqueId = -1, AreaId = 9 };
            List<ZoneBinding> bindings = SafeZoneRules.CopyClipboardBindings(
                new[] { first, unrestricted, duplicate, invalid, null });
            AssertEqual(2, bindings.Count);
            AssertEqual(11, bindings[0].AreaId);
            AssertEqual("area-2", bindings[0].AreaUniqueId);
            AssertEqual("Barn", bindings[0].AreaLabel);
            Assert(!bindings[0].Unrestricted, "Duplicate map binding is replaced by the last one");
            Assert(!ReferenceEquals(first, bindings[0]),
                "Clipboard binding is an independent copy");
            Assert(bindings[1].Unrestricted, "Unrestricted binding stays unrestricted");
            AssertEqual(0, bindings[1].AreaId);
            AssertEqual("", bindings[1].AreaUniqueId);
            AssertEqual("", bindings[1].AreaLabel);
            AssertEqual("", bindings[1].ZoneKey);

            SafeZoneClipboardList crowded = new SafeZoneClipboardList
            {
                MapUniqueId = 1,
                Names = new List<string> { " home ", "Docs", "DOCS", "", "a", "b", "c" }
            };
            SafeZoneClipboardList empty = new SafeZoneClipboardList
            {
                MapUniqueId = 2,
                Names = new List<string>(),
                EnabledOverride = SafeZoneEnabledOverride.Off
            };
            SafeZoneClipboardList replacement = new SafeZoneClipboardList
            {
                MapUniqueId = 1,
                Names = new List<string> { "Barn" },
                EnabledOverride = SafeZoneEnabledOverride.On
            };
            SafeZoneClipboardList invalidList = new SafeZoneClipboardList
            {
                MapUniqueId = -1,
                Names = new List<string> { "x" }
            };
            List<SafeZoneClipboardList> lists = SafeZoneRules.CopyClipboardSafeLists(
                new[] { crowded, empty, replacement, invalidList, null });
            replacement.Names.Add("Injected");
            AssertEqual(2, lists.Count);
            AssertEqual(1, lists[0].MapUniqueId);
            AssertSequence(new[] { "Barn" }, lists[0].Names);
            Assert(lists[0].EnabledOverride == SafeZoneEnabledOverride.On,
                "Per-map enable override is copied with the safe-zone list");
            AssertEqual(2, lists[1].MapUniqueId);
            AssertEqual(0, lists[1].Names.Count);
            Assert(lists[1].EnabledOverride == SafeZoneEnabledOverride.Off,
                "Explicit Off enable override survives clipboard copy");

            PawnZoneClipboardSnapshot snapshot = SafeZoneRules.CopyClipboardSnapshot(
                " Alice ", true, false, " Barn ", bindings, lists);
            AssertEqual("Alice", snapshot.SourceLabel);
            Assert(snapshot.HasSharedNormalZone && !snapshot.SharedNormalZoneUnrestricted
                    && snapshot.SharedNormalZoneArea == "Barn",
                "Shared normal-zone area name is copied trimmed");
            AssertEqual(2, snapshot.Bindings.Count);
            AssertEqual(2, snapshot.SafeLists.Count);
            PawnZoneClipboardSnapshot sharedNone = SafeZoneRules.CopyClipboardSnapshot(
                "Bob", true, true, "Ignored", null, null);
            Assert(sharedNone.HasSharedNormalZone && sharedNone.SharedNormalZoneUnrestricted
                    && sharedNone.SharedNormalZoneArea == "",
                "Explicit shared none stays distinct from no shared binding");
            PawnZoneClipboardSnapshot noShared = SafeZoneRules.CopyClipboardSnapshot(
                "Cid", false, false, "Barn", null, null);
            Assert(!noShared.HasSharedNormalZone && !noShared.SharedNormalZoneUnrestricted
                    && noShared.SharedNormalZoneArea == "",
                "No shared binding drops any area name");
            PawnZoneClipboardSnapshot blankShared = SafeZoneRules.CopyClipboardSnapshot(
                "Dan", true, false, "   ", null, null);
            Assert(!blankShared.HasSharedNormalZone
                    && !blankShared.SharedNormalZoneUnrestricted,
                "Blank shared area name normalizes to no shared binding");
            PawnZoneClipboardSnapshot emptySnapshot = SafeZoneRules.CopyClipboardSnapshot(
                null, false, false, null, null, null);
            AssertEqual("", emptySnapshot.SourceLabel);
            AssertEqual(0, emptySnapshot.Bindings.Count);
            AssertEqual(0, emptySnapshot.SafeLists.Count);
            Assert(!emptySnapshot.HasSharedNormalZone,
                "Empty snapshot has no shared normal-zone assignment");
            Assert(snapshot.SafeLists[0].EnabledOverride == SafeZoneEnabledOverride.On
                    && snapshot.SafeLists[1].EnabledOverride == SafeZoneEnabledOverride.Off,
                "Snapshot keeps each map enable override");
        }

        private static void TestSafeZoneFollowMapView()
        {
            Assert(!SafeZoneRules.ShouldFollowMapView(false, 1, 2, true),
                "OFF never moves the map view");
            Assert(SafeZoneRules.ShouldFollowMapView(true, 1, 2, true),
                "ON moves when the panel map differs from the current map");
            Assert(!SafeZoneRules.ShouldFollowMapView(true, 2, 2, true),
                "ON does not move when already viewing the panel map");
            Assert(!SafeZoneRules.ShouldFollowMapView(true, 1, 2, false),
                "No panel map selected never moves");
            Assert(!SafeZoneRules.ShouldFollowMapView(true, 1,
                    SafeZoneRules.UnsetMapUniqueId, true),
                "Unset panel map never moves");
            Assert(SafeZoneRules.ShouldFollowMapView(true,
                    SafeZoneRules.UnsetMapUniqueId, 2, true),
                "No current map still allows jumping to the panel map");
            Assert(SafeZoneRules.CanToggleMapOverride(true),
                "A concrete map can toggle its override");
            Assert(!SafeZoneRules.CanToggleMapOverride(false),
                "No map selected cannot toggle an override");
        }

        private static void TestSafeZoneMapZeroSentinel()
        {
            AssertEqual(-1, SafeZoneRules.UnsetMapUniqueId);
            List<ZoneBinding> bindings = SafeZoneRules.CopyClipboardBindings(
                new[]
                {
                    new ZoneBinding { MapUniqueId = 0, AreaId = 4 },
                    new ZoneBinding { MapUniqueId = -1, AreaId = 9 }
                });
            AssertEqual(1, bindings.Count);
            AssertEqual(0, bindings[0].MapUniqueId);
            List<SafeZoneClipboardList> lists = SafeZoneRules.CopyClipboardSafeLists(
                new[]
                {
                    new SafeZoneClipboardList
                    {
                        MapUniqueId = 0,
                        Names = new List<string> { "Home" }
                    },
                    new SafeZoneClipboardList
                    {
                        MapUniqueId = -1,
                        Names = new List<string> { "Ignored" }
                    }
                });
            AssertEqual(1, lists.Count);
            AssertEqual(0, lists[0].MapUniqueId);
        }

        private static void TestSafeZoneLinkedMapOverrideRules()
        {
            Assert(SafeZoneRules.UseMapOverride(true),
                "A map with an override always uses it");
            Assert(!SafeZoneRules.UseMapOverride(false),
                "A linked map without override uses shared config");

            List<string> global = new List<string> { "Home", "Barn" };
            List<string> map = new List<string> { "Docs" };
            AssertSequence(new[] { "Docs" },
                SafeZoneRules.MapEffectiveNames(true, map, global));
            AssertSequence(new[] { "Home", "Barn" },
                SafeZoneRules.MapEffectiveNames(false, map, global));
            Assert(SafeZoneRules.ResolveEditScope(true)
                    == SafeZoneEditScope.MapOverride,
                "R47 S73: any unlinked map edits its own config");
            Assert(!SafeZoneRules.IsEnabled(true, true, false,
                    SafeZoneEnabledOverride.Inherit),
                "An unlinked map override disabled default wins over global on");
            Assert(SafeZoneRules.IsEnabled(false, true, true,
                    SafeZoneEnabledOverride.Inherit),
                "An unlinked map override enabled default wins over global off");
            Assert(!SafeZoneRules.IsEnabled(true, true, false,
                    SafeZoneEnabledOverride.Inherit),
                "Unlinked map override disabled default stays disabled");
            Assert(SafeZoneRules.IsEnabled(true, false, false,
                    SafeZoneEnabledOverride.Inherit),
                "Linked map ignores absent override and uses global on");
            Assert(!SafeZoneRules.IsEnabled(false, false, true,
                    SafeZoneEnabledOverride.Inherit),
                "Linked map ignores absent override and uses global off");
        }

        private static void TestSafeZoneAggregatedCandidates()
        {
            List<SafeZoneZoneSource> sources = new List<SafeZoneZoneSource>
            {
                new SafeZoneZoneSource
                {
                    Name = "home",
                    Label = "Hogar",
                    MapLabel = "Colony"
                },
                new SafeZoneZoneSource
                {
                    Name = "Barn",
                    Label = "Barn",
                    MapLabel = "Colony"
                },
                new SafeZoneZoneSource
                {
                    Name = "Docs",
                    Label = "Docs",
                    MapLabel = "Colony"
                },
                new SafeZoneZoneSource
                {
                    Name = "Home",
                    Label = "Home",
                    MapLabel = "Outpost"
                },
                new SafeZoneZoneSource
                {
                    Name = "barn",
                    Label = "barn",
                    MapLabel = "Outpost"
                },
                new SafeZoneZoneSource
                {
                    Name = "Farm",
                    Label = "Farm",
                    MapLabel = "Outpost"
                },
                new SafeZoneZoneSource
                {
                    Name = " barn ",
                    Label = "Barn",
                    MapLabel = "Colony"
                },
                new SafeZoneZoneSource
                {
                    Name = "",
                    Label = "Blank",
                    MapLabel = "Ignored"
                },
                new SafeZoneZoneSource
                {
                    Name = "Docs",
                    Label = "Docs",
                    MapLabel = "Outpost"
                },
                null!
            };
            List<SafeZoneZoneName> names = SafeZoneRules.AggregateZoneNames(
                sources, new[] { "docs" });
            AssertEqual(3, names.Count);
            AssertSequence(new[] { "Home", "Barn", "Farm" },
                names.Select(entry => entry.Name));
            AssertEqual("Hogar", names[0].Label);
            AssertSequence(new[] { "Colony", "Outpost" }, names[0].MapLabels);
            AssertEqual("Barn", names[1].Label);
            AssertSequence(new[] { "Colony", "Outpost" }, names[1].MapLabels);
            AssertEqual("Farm", names[2].Label);
            AssertSequence(new[] { "Outpost" }, names[2].MapLabels);
            AssertEqual(0, SafeZoneRules.AggregateZoneNames(null).Count);
            AssertEqual(0, SafeZoneRules.AggregateZoneNames(sources,
                new[] { "Home", "Barn", "Farm", "Docs" }).Count);
        }

        private static void TestSafeZoneSwitchScopeRules()
        {
            Assert(SafeZoneRules.ResolveEnabledSwitchScope(true)
                    == SafeZoneEditScope.MapOverride,
                "Unlinked map edits its override enabled default");
            Assert(SafeZoneRules.ResolveEnabledSwitchScope(false)
                    == SafeZoneEditScope.GlobalDefault,
                "R47 S73: a linked map edits the shared global default on switch edit");
        }

        private static void TestSafeZoneCandidatePickerFormatting()
        {
            AssertEqual("Barn", SafeZoneRules.CandidateRowLabel(" Barn ", "barn"));
            AssertEqual("barn", SafeZoneRules.CandidateRowLabel("  ", "barn"));
            AssertEqual("", SafeZoneRules.CandidateRowLabel(null, null));

            List<string> labels = new List<string>
            {
                "Colony", " Outpost ", "colony", "", null!, "Farm"
            };
            AssertEqual("Colony, Outpost, Farm",
                SafeZoneRules.CandidateMapsDetail(labels));
            AssertEqual("", SafeZoneRules.CandidateMapsDetail(null));
            AssertEqual("Colony, Outpost, Farm",
                SafeZoneRules.CandidateMapsTooltip(labels));
            AssertEqual("Colony, Outpost\nFarm, Docs",
                SafeZoneRules.CandidateMapsTooltip(
                    new[] { "Colony", "Outpost", "Farm", "Docs" }, 2));
            AssertEqual("Colony\nOutpost",
                SafeZoneRules.CandidateMapsTooltip(new[] { "Colony", "Outpost" }, 1));
            AssertEqual("", SafeZoneRules.CandidateMapsTooltip(new[] { " ", "" }));

            AssertEqual("Barn\nMaps with this zone:\nColony, Outpost, Farm\nDocs",
                SafeZoneRules.CandidateTooltip("Barn", "barn", "Maps with this zone:",
                    new[] { "Colony", "Outpost", "Farm", "Docs" }));
            AssertEqual("Barn\nColony, Outpost",
                SafeZoneRules.CandidateTooltip("Barn", "barn", "",
                    new[] { "Colony", "Outpost" }));
            AssertEqual("Barn",
                SafeZoneRules.CandidateTooltip("Barn", "barn", "Maps with this zone:",
                    new string[0]));

            Assert(SafeZoneRules.CandidateMatchesSearch("", "Barn", "barn", labels),
                "Empty search matches every candidate");
            Assert(SafeZoneRules.CandidateMatchesSearch("bar", "Barn", "barn", labels),
                "Search matches the zone label case-insensitively");
            Assert(SafeZoneRules.CandidateMatchesSearch("barn", "", "barn", labels),
                "Search matches the stored name");
            Assert(SafeZoneRules.CandidateMatchesSearch("outp", "Barn", "barn", labels),
                "Search matches a map label containing the zone");
            Assert(!SafeZoneRules.CandidateMatchesSearch("docs", "Barn", "barn", labels),
                "Search rejects zones without a matching label, name or map");

            PresetDialogSize tenRows = PresetDialogMetrics.PickerWindowSize(10, 200f,
                true, 0f, 18f, 1920f, 44f, UiSpacing.Pad);
            PresetDialogSize twentyRows = PresetDialogMetrics.PickerWindowSize(20, 200f,
                true, 0f, 18f, 1920f, 44f, UiSpacing.Pad);
            AssertEqualFloat(tenRows.Height, twentyRows.Height);
        }

        private static void TestZoneListSelectionToggle()
        {
            Assert(ZoneListSelection.SameKey(" barn ", "BARN"),
                "Zone keys match trimmed and case-insensitively");
            Assert(!ZoneListSelection.SameKey(null, "barn"),
                "Null keys never match");
            Assert(!ZoneListSelection.SameKey("", ""),
                "Empty keys never match");
            Assert(string.Equals(ZoneListSelection.Toggle(null, "barn"), "barn",
                    StringComparison.Ordinal),
                "Clicking a row selects it");
            Assert(string.Equals(ZoneListSelection.Toggle("barn", "docs"), "docs",
                    StringComparison.Ordinal),
                "Clicking another row moves the selection");
            Assert(ZoneListSelection.Toggle("barn", "barn") == null,
                "Clicking the selected row again clears the selection");
            Assert(ZoneListSelection.Toggle("barn", " BARN ") == null,
                "Clearing ignores key case and whitespace");
            Assert(string.Equals(ZoneListSelection.Toggle("barn", "  "), "barn",
                    StringComparison.Ordinal),
                "A blank click key keeps the current selection");
        }

        private static void TestSafeZoneLegacyFreeNormalization()
        {
            AssertSequence(new[] { "Home", "Docs" },
                SafeZoneRules.CopyNamesForOverride(new[] { " home ", "Docs", "DOCS" }));
            AssertSequence(new[] { "Home" }, SafeZoneRules.CopyNamesForOverride(null));
            AssertEqual(0, SafeZoneRules.CopyNamesForOverride(new List<string>()).Count);
            // R48 S77: stored names are plain logical names; no legacy definition
            // key is resolved through a label map anymore.
            AssertSequence(new[] { "docs", "Farm" },
                SafeZoneRules.NormalizeNames(new[] { " docs ", "Farm", "FARM", "" }));
            AssertSequence(new[] { "Home" },
                SafeZoneRules.EffectiveNames(new[] { "home" }));
            AssertSequence(new[] { "Home" },
                SafeZoneRules.EffectiveNames((IEnumerable<string>?)null));
            AssertEqual(0, SafeZoneRules.EffectiveNames(new List<string>()).Count);
        }

        private static void TestSafeZoneEffectiveList()
        {
            List<string> global = new List<string> { " Home ", "Barn", "Farm" };
            List<string> mapOverride = new List<string> { "Docs" };
            List<string> pawnOwn = new List<string> { "own", " OWN ", "den" };
            AssertSequence(new[] { "Home", "Barn", "Farm" },
                SafeZoneRules.EffectiveNames(false, pawnOwn, false, mapOverride, global));
            AssertSequence(new[] { "Docs" },
                SafeZoneRules.EffectiveNames(false, pawnOwn, true, mapOverride, global));
            AssertSequence(new[] { "own", "den" },
                SafeZoneRules.EffectiveNames(true, pawnOwn, true, mapOverride, global));
            AssertSequence(Array.Empty<string>(),
                SafeZoneRules.EffectiveNames(true, null, true, mapOverride, global));
        }

        private static void TestSafeZoneKeyNormalization()
        {
            List<string> names = SafeZoneRules.NormalizeNames(new[]
            {
                " a ", "A", "", null, "home", "b", "c", "d", "e", "f"
            });
            AssertSequence(new[] { "a", "Home", "b", "c", "d" }, names);
            AssertEqual(SafeZoneRules.MaxZones, names.Count);
        }

        private static void TestSafeZoneHomeDefault()
        {
            Assert(SafeZoneRules.IsHomeKey("home"), "Home key matches");
            Assert(SafeZoneRules.IsHomeKey(" HOME "), "Home key trims and ignores case");
            Assert(SafeZoneRules.IsHomeKey(SafeZoneRules.HomeName), "Home name matches Home");
            AssertEqual("Home", SafeZoneRules.HomeName);
            Assert(!SafeZoneRules.IsHomeKey("home-2"), "Only Home matches the reserved key");
            Assert(!SafeZoneRules.IsHomeKey(null), "Null is not Home");
            List<string> defaults = SafeZoneRules.DefaultNames();
            AssertSequence(new[] { "Home" }, defaults);
            AssertSequence(new[] { "Home" }, SafeZoneRules.EffectiveNames((IEnumerable<string>?)null));
            AssertSequence(new[] { "Docs" },
                SafeZoneRules.EffectiveNames(new[] { " Docs " }));
            AssertEqual(0, SafeZoneRules.EffectiveNames(new List<string>()).Count);
            AssertSequence(new[] { "Home" },
                SafeZoneRules.EffectiveNames(new[] { "home" }));
        }

        private static void TestSafeZoneNameResolution()
        {
            Assert(SafeZoneRules.MatchesAreaName("Barn", " barn ", false),
                "Allowed area label matches trimmed case-insensitively");
            Assert(SafeZoneRules.MatchesAreaName("Home", "Home", true),
                "Home name matches the Home area");
            Assert(SafeZoneRules.MatchesAreaName("home", "Hogar", true),
                "Reserved Home name matches the Home area regardless of its label");
            Assert(!SafeZoneRules.MatchesAreaName("Barn", "Farm", false),
                "Different area labels do not match");
            Assert(!SafeZoneRules.MatchesAreaName("Home", "Barn", false),
                "Home name does not match an allowed area");
            Assert(!SafeZoneRules.MatchesAreaName("", "Barn", false),
                "Empty names never match");
            Assert(!SafeZoneRules.MatchesAreaName(null, "Barn", false),
                "Null names never match");
        }

        private static void TestSafeZoneRenameName()
        {
            AssertSequence(new[] { "Home", "Barn" },
                SafeZoneRules.RenameName(new[] { "Home", "Docs" }, "docs", "Barn"));
            AssertSequence(new[] { "Home", "Barn" },
                SafeZoneRules.RenameName(new[] { "Home", "Barn", "Yard" }, "Yard", "Barn"));
            AssertSequence(new[] { "Home" },
                SafeZoneRules.RenameName(new[] { "Home" }, "missing", "Barn"));
            AssertSequence(Array.Empty<string>(),
                SafeZoneRules.RenameName(null, "Docs", "Barn"));
        }

        private static void TestSafeZoneEntryState()
        {
            Assert(SafeZoneRules.ResolveEntryState(true, 4) == SafeZoneEntryState.Ok,
                "Resolved zone with cells is OK");
            Assert(SafeZoneRules.ResolveEntryState(false, 0)
                    == SafeZoneEntryState.MissingZone,
                "Missing area on this map reports the zone missing");
            Assert(SafeZoneRules.ResolveEntryState(true, 0)
                    == SafeZoneEntryState.NoSpace,
                "Empty area reports no space");
        }

        private static void TestSafeZoneToggle()
        {
            List<string> names = new List<string>
            {
                SafeZoneRules.HomeName,
                "Docs"
            };
            Assert(SafeZoneRules.ContainsName(names, "docs"),
                "Contains name ignores case and trims");
            Assert(!SafeZoneRules.ContainsName(names, "Farm"),
                "Unknown name is not in the list");
            List<string> removed = SafeZoneRules.ToggleName(names, "docs");
            AssertSequence(new[] { "Home" }, removed);
            List<string> added = SafeZoneRules.ToggleName(removed, "Farm");
            AssertSequence(new[] { "Home", "Farm" }, added);
            List<string> full = new List<string>();
            for (int i = 0; i < SafeZoneRules.MaxZones; i++)
            {
                full.Add("z" + i);
            }
            List<string> capped = SafeZoneRules.ToggleName(full, "overflow");
            AssertEqual(SafeZoneRules.MaxZones, capped.Count);
            Assert(!SafeZoneRules.ContainsName(capped, "overflow"),
                "Toggle does not exceed the five-zone cap");
        }

        private static void TestSafeZoneLogCategory()
        {
            int bit = (int)OrderedWorkLogCategory.SafeZone;
            Assert(bit > 0 && (bit & (bit - 1)) == 0,
                "SafeZone log category is a dedicated bit");
            Assert((bit & (int)OrderedWorkLogCategory.All) == bit,
                "All includes the SafeZone category");
            Assert((bit & (int)OrderedWorkLogCategory.Equipment) == 0,
                "SafeZone does not overlap Equipment");
        }

        private static void TestEquipmentLogCategoriesSplit()
        {
            int lifecycle = 64;
            int safeZone = 128;
            int search = 256;
            int verbose = 512;
            Assert(((int)OrderedWorkLogCategory.Equipment & lifecycle) == lifecycle,
                "Equipment keeps bit 64 for lifecycle logging");
            Assert(((int)OrderedWorkLogCategory.SafeZone & safeZone) == safeZone,
                "SafeZone keeps bit 128");
            int searchBit = (int)OrderedWorkLogCategory.All & search;
            int verboseBit = (int)OrderedWorkLogCategory.All & verbose;
            Assert(searchBit == search,
                "All includes the EquipmentSearch bit");
            Assert(verboseBit == verbose,
                "All includes the EquipmentVerbose bit");
            Assert((search & verbose) == 0 && (search & lifecycle) == 0
                && (verbose & lifecycle) == 0,
                "New equipment log bits are distinct from each other and lifecycle");
        }

        private static void TestEquipmentLogRouting()
        {
            Assert(OrderedWorkLogRouting.EquipmentCategory(OrderedWorkLogScope.Summary)
                    == OrderedWorkLogCategory.Equipment,
                "Summary scope maps to the lifecycle bit");
            Assert(OrderedWorkLogRouting.EquipmentCategory(OrderedWorkLogScope.Search)
                    == OrderedWorkLogCategory.EquipmentSearch,
                "Search scope maps to EquipmentSearch");
            Assert(OrderedWorkLogRouting.EquipmentCategory(OrderedWorkLogScope.Verbose)
                    == OrderedWorkLogCategory.EquipmentVerbose,
                "Verbose scope maps to EquipmentVerbose");
            Assert(OrderedWorkLogRouting.IsEnabled((int)OrderedWorkLogCategory.Equipment,
                    OrderedWorkLogCategory.Equipment),
                "Lifecycle scope matches the legacy Equipment bit");
            Assert(!OrderedWorkLogRouting.IsEnabled((int)OrderedWorkLogCategory.Equipment,
                    OrderedWorkLogCategory.EquipmentSearch),
                "Lifecycle bit does not enable search summaries");
            Assert(!OrderedWorkLogRouting.IsEnabled((int)OrderedWorkLogCategory.EquipmentSearch,
                    OrderedWorkLogCategory.EquipmentVerbose),
                "Search summaries do not enable verbose diagnostics");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][Plan] override=None") == OrderedWorkLogCategory.EquipmentVerbose,
                "Legacy plan tag routes to verbose diagnostics");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PreWork] activeSet id=base") == OrderedWorkLogCategory.EquipmentVerbose,
                "Legacy activeSet tag routes to verbose diagnostics");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][WearJob] start Bob") == OrderedWorkLogCategory.EquipmentVerbose,
                "Legacy wear job traces route to verbose diagnostics");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][EquipWeapon] start Bob") == OrderedWorkLogCategory.EquipmentVerbose,
                "Legacy equip weapon traces route to verbose diagnostics");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][SidearmLock] skip auto switch pawn=Bob")
                    == OrderedWorkLogCategory.EquipmentVerbose,
                "Legacy sidearm skip traces route to verbose diagnostics");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PreWork] queued workType=Doctor") == OrderedWorkLogCategory.Equipment,
                "Lifecycle decisions remain in the summary scope");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PreWork] begin pawn=Bob") == OrderedWorkLogCategory.EquipmentVerbose,
                "PreWork begin diagnostics route to verbose");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PreWork] allowed pawn=Bob") == OrderedWorkLogCategory.EquipmentVerbose,
                "PreWork allowed diagnostics route to verbose");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PreWork] no jobs pawn=Bob") == OrderedWorkLogCategory.EquipmentVerbose,
                "PreWork no-jobs diagnostics route to verbose");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PreWork] wait pawn=Bob") == OrderedWorkLogCategory.EquipmentVerbose,
                "PreWork wait diagnostics route to verbose");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PostWork] record pawn=Bob") == OrderedWorkLogCategory.EquipmentVerbose,
                "PostWork record diagnostics route to verbose");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PostWork] cancel pawn=Bob") == OrderedWorkLogCategory.EquipmentVerbose,
                "PostWork cancel diagnostics route to verbose");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][Autonomy] trigger=work-type Doctor") == OrderedWorkLogCategory.EquipmentVerbose,
                "Autonomy trigger diagnostics route to verbose");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PostWork] restore pawn=Bob jobs=1") == OrderedWorkLogCategory.Equipment,
                "Actionable post-work restore stays in the lifecycle scope");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][PostWork] discard pawn=Bob") == OrderedWorkLogCategory.Equipment,
                "Post-work discard stays in the lifecycle scope");
            Assert(OrderedWorkLogRouting.LegacyEquipmentLogCategory(
                    "[OrderedWork][Autonomy] queued 1 job(s) for Bob") == OrderedWorkLogCategory.Equipment,
                "Actionable autonomy queued summary stays in the lifecycle scope");
        }

        private static void TestPendingWorkRestoreSummaryPredicate()
        {
            Assert(!PendingWorkRestoreRules.ShouldLogRestoreSummary(0),
                "A restore that clears pending with no queued jobs is not a lifecycle summary");
            Assert(PendingWorkRestoreRules.ShouldLogRestoreSummary(1),
                "A restore that queues one job logs a lifecycle summary");
            Assert(PendingWorkRestoreRules.ShouldLogRestoreSummary(3),
                "A restore that queues cleanup plus dress jobs logs a lifecycle summary");
        }

        private static void TestSafeZoneLogVerboseGating()
        {
            int safeZone = (int)OrderedWorkLogCategory.SafeZone;
            int verbose = (int)OrderedWorkLogCategory.EquipmentVerbose;
            Assert(!OrderedWorkLogRouting.SafeZoneVerboseEnabled(safeZone),
                "Safe-zone summary alone keeps per-pawn details off");
            Assert(!OrderedWorkLogRouting.SafeZoneVerboseEnabled(verbose),
                "Verbose alone does not enable safe-zone details without the SafeZone scope");
            Assert(OrderedWorkLogRouting.SafeZoneVerboseEnabled(safeZone | verbose),
                "Safe-zone verbose details require both SafeZone and verbose scopes");
            Assert(OrderedWorkLogRouting.SafeZoneSummaryEnabled(safeZone),
                "Safe-zone summary uses the existing SafeZone bit");
            Assert(!OrderedWorkLogRouting.SafeZoneSummaryEnabled(verbose),
                "Safe-zone summary is not enabled by the verbose bit");
        }

        private static void TestLogThrottle()
        {
            OrderedWorkLogThrottle throttle = new OrderedWorkLogThrottle();
            Assert(throttle.Allow("pawn:Bob|work:Doctor", 100, 600),
                "First key emits a summary line");
            Assert(!throttle.Allow("pawn:Bob|work:Doctor", 200, 600),
                "Repeated same key inside the interval is deduped");
            Assert(!throttle.Allow("pawn:Bob|work:Doctor", 699, 600),
                "Repeated same key just inside the interval is deduped");
            Assert(throttle.Allow("pawn:Bob|work:Doctor", 700, 600),
                "Same key emits again after the interval");
            Assert(throttle.Allow("pawn:Bob|work:Doctor", 701, 600) == false,
                "Same key immediately after re-emitting is deduped");
            Assert(throttle.Allow("pawn:Bob|work:Cook", 702, 600),
                "A state or work-type key change emits immediately");
            Assert(throttle.Allow("pawn:Bob|work:Doctor", 703, 600),
                "Changing back to the previous key emits immediately");
            Assert(throttle.Allow("pawn:Bob|work:Doctor", 50, 600),
                "A tick reset allows the same key again");
            Assert(throttle.Allow(null, 60, 10),
                "Null key is normalized and emitted as a new key");
            Assert(!throttle.Allow("", 61, 10),
                "Null and empty keys normalize to the same throttled key");
        }

        private static void TestSafeZoneAssignmentDecision()
        {
            Assert(!SafeZoneRules.ShouldAssign(false, false, false, true),
                "No selected candidate never assigns");
            Assert(!SafeZoneRules.ShouldAssign(true, true, true, false),
                "A safe current zone is a no-op without a threat");
            Assert(!SafeZoneRules.ShouldAssign(true, true, true, true),
                "A still-safe current zone is kept even during a threat");
            Assert(!SafeZoneRules.ShouldAssign(true, true, false, false),
                "An unsafe current safe zone does not move without a real threat need");
            Assert(SafeZoneRules.ShouldAssign(true, true, false, true),
                "An unsafe current safe zone falls back when a real threat need exists");
            Assert(!SafeZoneRules.ShouldAssign(true, false, false, false),
                "No current safe zone is not assigned without a threat need");
            Assert(SafeZoneRules.ShouldAssign(true, false, false, true),
                "No current safe zone is assigned when a threat need exists");
        }

        private static void TestSafeZoneSelectionStableAfterSwitch()
        {
            List<SafeZoneCandidate> candidates = new List<SafeZoneCandidate>
            {
                SafeCandidate("home", 0f, 0f, 0f, 0f),
                SafeCandidate("barn", 1f, 1f, 1f, 1f)
            };
            SafeZoneDecision moved = SafeZoneRules.Select("home", candidates,
                SafeZoneWeights.Default);
            AssertEqual("barn", moved.Key);
            Assert(moved.Changed && moved.Safe && !moved.Fallback,
                "Unsafe current zone moves to the safe candidate");
            Assert(moved.CurrentMatched && !moved.CurrentSafe,
                "Decision reports the unsafe current zone");
            SafeZoneDecision restored = SafeZoneRules.Select("barn", candidates,
                SafeZoneWeights.Default);
            AssertEqual("barn", restored.Key);
            Assert(!restored.Changed && restored.Safe && restored.CurrentMatched
                && restored.CurrentSafe,
                "A safe current zone stays stable on the next evaluation");
            Assert(!SafeZoneRules.ShouldAssign(restored.HasSelection, restored.CurrentMatched,
                    restored.CurrentSafe, false),
                "Stable safe selection is a no-op");
        }

        private static void TestSafeZoneActiveThreatRules()
        {
            Assert(SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    false, false, false, false, false, false),
                "Visible awake hostile pawns are active threats");
            Assert(SafeZoneRules.IsActiveThreat(true, false, true, false, true,
                    false, false, false, false, false, false),
                "Visible awake manhunter pawns are active threats");
            Assert(!SafeZoneRules.IsActiveThreat(true, false, false, false, true,
                    false, false, false, false, false, false),
                "Neutral pawns are never active threats");
            Assert(!SafeZoneRules.IsActiveThreat(true, true, false, true, true,
                    false, false, false, false, false, false),
                "Dead hostile pawns are not active threats");
            Assert(!SafeZoneRules.IsActiveThreat(true, true, false, false, false,
                    false, false, false, false, false, false),
                "Unspawned hostile pawns are not active threats");
            Assert(!SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    true, false, false, false, false, false),
                "Downed hostile pawns are not active threats");
            Assert(!SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    false, true, false, false, false, false),
                "Sleeping hostile pawns are not active threats");
            Assert(!SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    false, false, true, false, false, false),
                "Unconscious hostile pawns are not active threats");
            Assert(!SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    false, false, false, true, false, false),
                "Dormant or inactive hostile pawns are not active threats");

            Assert(!SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    false, false, false, false, true, false),
                "Invisible undetected hostile pawns are ignored");
            Assert(SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    false, false, false, false, true, true),
                "Invisible detected hostile pawns are active threats");
            Assert(SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    false, false, false, false, false, false),
                "Visible hostile pawns are active threats even without detection");
            Assert(SafeZoneRules.IsActiveThreat(true, true, false, false, true,
                    false, false, false, false, false, true),
                "Visible detected hostile pawns are active threats");

            Assert(SafeZoneRules.IsThreatVisible(false, false),
                "Visible threats stay visible without detection");
            Assert(SafeZoneRules.IsThreatVisible(false, true),
                "Visible detected threats stay visible");
            Assert(SafeZoneRules.IsThreatVisible(true, true),
                "Detected invisible threats become visible");
            Assert(!SafeZoneRules.IsThreatVisible(true, false),
                "Invisible undetected threats stay hidden");
        }

        private static void TestSafeZoneThreatCellRules()
        {
            Assert(SafeZoneRules.IsThreatCellInSafeZone(true, true),
                "Inside an area on a standable cell is a valid threat cell");
            Assert(!SafeZoneRules.IsThreatCellInSafeZone(false, true),
                "Outside the area is not a valid threat cell");
            Assert(!SafeZoneRules.IsThreatCellInSafeZone(true, false),
                "Inside a wall or non-standable cell is not a valid threat cell");
            Assert(!SafeZoneRules.IsThreatCellInSafeZone(false, false),
                "Outside on a non-standable cell is not a valid threat cell");

            Assert(SafeZoneRules.HasThreatNeed(1, true),
                "Resolved safe-zone areas with an active in-area threat create a threat need");
            Assert(!SafeZoneRules.HasThreatNeed(0, true),
                "No active in-area threat means no threat need");
            Assert(!SafeZoneRules.HasThreatNeed(3, false),
                "No resolved safe-zone candidate areas never create a false alarm");
            Assert(!SafeZoneRules.HasThreatNeed(-1, true),
                "Negative in-area counts do not create a threat need");
        }

        private static void TestSafeZonePerPawnSelectionPreserved()
        {
            SafeZoneWeights weights = SafeZoneWeights.Default;
            SafeZoneCandidate coldArea = SafeCandidate("cold", 1f,
                SafeZoneRules.TemperatureScore(5f, 0f, 10f), 1f,
                SafeZoneRules.DistanceScore(4f));
            coldArea.Comfort = 0.5f;
            SafeZoneCandidate warmArea = SafeCandidate("warm", 1f,
                SafeZoneRules.TemperatureScore(24f, 0f, 10f), 1f,
                SafeZoneRules.DistanceScore(4f));
            warmArea.Comfort = 0.5f;
            SafeZoneDecision coldPawn = SafeZoneRules.Select("",
                new[] { coldArea, warmArea }, weights);
            AssertEqual("cold", coldPawn.Key);

            SafeZoneCandidate coldForWarmPawn = SafeCandidate("cold", 1f,
                SafeZoneRules.TemperatureScore(5f, 20f, 30f), 1f,
                SafeZoneRules.DistanceScore(20f));
            coldForWarmPawn.Comfort = 0.5f;
            SafeZoneCandidate warmForWarmPawn = SafeCandidate("warm", 1f,
                SafeZoneRules.TemperatureScore(24f, 20f, 30f), 1f,
                SafeZoneRules.DistanceScore(2f));
            warmForWarmPawn.Comfort = 0.5f;
            SafeZoneDecision warmPawn = SafeZoneRules.Select("",
                new[] { coldForWarmPawn, warmForWarmPawn }, weights);
            AssertEqual("warm", warmPawn.Key);
            Assert(coldPawn.Safe && warmPawn.Safe,
                "Per-pawn distance and temperature still drive safe selection");
        }

        private static void TestSafeZoneThreatRules()
        {
            Assert(!SafeZoneRules.IsRealThreat(true, false, false, false, true),
                "Neutral or ambient animals are not threats");
            Assert(!SafeZoneRules.IsRealThreat(false, true, false, false, true),
                "Non-pawn attack targets and fires are not threats");
            Assert(SafeZoneRules.IsRealThreat(true, true, false, false, true),
                "Hostile enemy pawns are threats");
            Assert(SafeZoneRules.IsRealThreat(true, false, true, false, true),
                "Manhunter pawns are threats");
            Assert(!SafeZoneRules.IsRealThreat(true, true, false, true, true),
                "Dead threats are ignored");
            Assert(!SafeZoneRules.IsRealThreat(true, true, false, false, false),
                "Unspawned threats are ignored");

            Assert(!SafeZoneRules.HasThreatNeed(0),
                "Calm maps have no threat need");
            Assert(!SafeZoneRules.HasThreatNeed(-1),
                "Negative threat counts have no threat need");
            Assert(SafeZoneRules.HasThreatNeed(1),
                "At least one real hostile or manhunter creates a threat need");

            Assert(SafeZoneRules.IsThreatSnapshotFresh(100, 100),
                "Snapshot built this tick is fresh");
            Assert(SafeZoneRules.IsThreatSnapshotFresh(100,
                    SafeZoneRules.ThreatSnapshotMaxAgeTicks + 99),
                "Snapshot just under the TTL is fresh");
            Assert(!SafeZoneRules.IsThreatSnapshotFresh(100,
                    SafeZoneRules.ThreatSnapshotMaxAgeTicks + 100),
                "Snapshot at the TTL expires");
            Assert(!SafeZoneRules.IsThreatSnapshotFresh(-1, 100),
                "Unbuilt snapshot is stale");
            Assert(!SafeZoneRules.IsThreatSnapshotFresh(200, 100),
                "Ticks moving backwards invalidate the snapshot");
            Assert(!SafeZoneRules.IsThreatSnapshotFresh(100, 101, 0),
                "Zero TTL never keeps a snapshot fresh");
        }

        private static void TestSettingsTabMapping()
        {
            AssertEqual(6, SettingsTabs.Count);
            AssertEqual(0, SettingsTabs.DefaultTab);
            AssertEqual(0, (int)SettingsModuleTab.General);
            AssertEqual(1, (int)SettingsModuleTab.ClothingEquipment);
            AssertEqual(2, (int)SettingsModuleTab.WorkType);
            AssertEqual(3, (int)SettingsModuleTab.SchedulerFocus);
            AssertEqual(4, (int)SettingsModuleTab.ZonesSafeZones);
            AssertEqual(5, (int)SettingsModuleTab.AdvancedDiagnostics);
            AssertSequence(new[]
            {
                "OrderedWork.Config.SettingsTab.General",
                "OrderedWork.Config.SettingsTab.ClothingEquipment",
                "OrderedWork.Config.SettingsTab.WorkType",
                "OrderedWork.Config.SettingsTab.SchedulerFocus",
                "OrderedWork.Config.SettingsTab.ZonesSafeZones",
                "OrderedWork.Config.SettingsTab.AdvancedDiagnostics"
            }, SettingsTabs.LabelKeys);
            AssertSequence(new[]
            {
                "General",
                "Equipment",
                "WorkType",
                "Focus",
                "Zones",
                "Advanced"
            }, SettingsTabs.LabelFallbacks);
            AssertEqual("Advanced", SettingsTabs.LabelFallback(42));
            AssertSequence(new[]
            {
                "general-core",
                "general-auto-import",
                "general-work-control",
                "general-profiles",
                "general-danger"
            }, SettingsTabs.SectionKeys((int)SettingsModuleTab.General));
            AssertSequence(new[]
            {
                "general-equipment",
                "equipment-quality-colors",
                "equipment-global-tags"
            }, SettingsTabs.SectionKeys((int)SettingsModuleTab.ClothingEquipment));
            AssertSequence(new[]
            {
                "work-order",
                "work-type-clothing-tags",
                "recommendation-pins",
                "recommendation-weights",
                "split-merge-order",
                "skill-capacity-colors"
            }, SettingsTabs.SectionKeys((int)SettingsModuleTab.WorkType));
            AssertSequence(new[] { "scheduler-focus" },
                SettingsTabs.SectionKeys((int)SettingsModuleTab.SchedulerFocus));
            AssertSequence(new[] { "general-safezones" },
                SettingsTabs.SectionKeys((int)SettingsModuleTab.ZonesSafeZones));
            AssertSequence(new[] { "general-diagnostics" },
                SettingsTabs.SectionKeys((int)SettingsModuleTab.AdvancedDiagnostics));
            string[] allSections = SettingsTabs.AllSectionKeys();
            AssertEqual(17, allSections.Length);
            AssertEqual(allSections.Length,
                allSections.Distinct(StringComparer.Ordinal).Count());
            AssertEqual(0, SettingsTabs.ClampTab(-5));
            AssertEqual(5, SettingsTabs.ClampTab(99));
            AssertEqual("OrderedWork.Config.SettingsTab.AdvancedDiagnostics",
                SettingsTabs.LabelKey(42));
        }

        private static void TestFocusPlanningSettingGate()
        {
            Assert(HourFocusStack.DefaultFocusPlanningEnabled,
                "Focus planning defaults on");
            Assert(HourFocusStack.ResolveFocusPlanningEnabled(null),
                "Missing settings resolve focus planning on for backwards compatibility");
            Assert(HourFocusStack.ResolveFocusPlanningEnabled(true),
                "Enabled settings keep focus planning on");
            Assert(!HourFocusStack.ResolveFocusPlanningEnabled(false),
                "Disabled settings turn focus planning off");
        }

        private static void TestSettingsTabScrollState()
        {
            SettingsTabScrollState state = new SettingsTabScrollState();
            AssertEqualFloat(200f, state.ResolveContentHeight(0, 200f));
            state.StoreContentHeight(0, 500f);
            state.StoreContentHeight(1, 900f);
            AssertEqualFloat(500f, state.ResolveContentHeight(0, 200f));
            AssertEqualFloat(900f, state.ResolveContentHeight(1, 200f));
            AssertEqualFloat(200f, state.ResolveContentHeight(2, 200f));
            AssertEqualFloat(650f, state.ResolveContentHeight(2, 650f));
            state.StoreScroll(0, 12f, 340f);
            state.StoreScroll(1, 8f, 90f);
            AssertEqualFloat(12f, state.ScrollX(0));
            AssertEqualFloat(340f, state.ScrollY(0));
            AssertEqualFloat(8f, state.ScrollX(1));
            AssertEqualFloat(90f, state.ScrollY(1));
            AssertEqualFloat(0f, state.ScrollX(2));
            AssertEqualFloat(0f, state.ScrollY(2));
            state.StoreScroll(99, 1f, 77f);
            AssertEqualFloat(1f, state.ScrollX(5));
            AssertEqualFloat(77f, state.ScrollY(5));
            state.StoreContentHeight(-3, 123f);
            AssertEqualFloat(123f, state.ResolveContentHeight(0, 50f));
            AssertEqualFloat(777f, state.ResolveContentHeight(99, 777f));
        }

        private static void TestZoneFeatureGateRules()
        {
            Assert(ZoneFeatureRules.DefaultZoneSystemEnabled,
                "The zones system defaults on");
            Assert(ZoneFeatureRules.DefaultSafeZoneModuleEnabled,
                "The safe-zone root switch defaults on");
            Assert(ZoneFeatureRules.ResolveZoneSystemEnabled(null),
                "Absent zoneSystemEnabled resolves on for backwards compatibility");
            Assert(ZoneFeatureRules.ResolveZoneSystemEnabled(true),
                "Stored zoneSystemEnabled true stays on");
            Assert(!ZoneFeatureRules.ResolveZoneSystemEnabled(false),
                "Stored zoneSystemEnabled false turns the system off");
            Assert(ZoneFeatureRules.ResolveSafeZoneModuleEnabled(null),
                "Absent safeZoneModuleEnabled resolves on for backwards compatibility");
            Assert(ZoneFeatureRules.ResolveSafeZoneModuleEnabled(true),
                "Stored safeZoneModuleEnabled true stays on");
            Assert(!ZoneFeatureRules.ResolveSafeZoneModuleEnabled(false),
                "Stored safeZoneModuleEnabled false turns the submodule off");
            Assert(ZoneFeatureRules.ResolveSafeZoneFeatureEnabled(null, null),
                "Absent root switches resolve the safe-zone feature on");
            Assert(ZoneFeatureRules.IsSafeZoneFeatureEnabled(true, true),
                "Safe-zone feature requires both roots on and is on when both are");
            Assert(!ZoneFeatureRules.IsSafeZoneFeatureEnabled(true, false),
                "Safe-zone root off disables the feature while zones stay on");
            Assert(!ZoneFeatureRules.IsSafeZoneFeatureEnabled(false, true),
                "Zones system off disables the safe-zone feature");
            Assert(!ZoneFeatureRules.ResolveSafeZoneFeatureEnabled(false, true),
                "Stored zones off beats safe-zone module on");
            bool explicitOn = SafeZoneRules.IsEnabled(false,
                SafeZoneEnabledOverride.On);
            Assert(explicitOn,
                "The existing safe-zone default/override chain can enable on its own");
            Assert(ZoneFeatureRules.IsSafeZoneEnabled(true, true, explicitOn),
                "Both root gates on keep the existing safe-zone chain effective");
            Assert(!ZoneFeatureRules.IsSafeZoneEnabled(false, true, explicitOn),
                "Zones system off beats a per-pawn explicit On");
            Assert(!ZoneFeatureRules.IsSafeZoneEnabled(true, false, explicitOn),
                "Safe-zone root off beats a per-pawn explicit On");
            Assert(!ZoneFeatureRules.IsSafeZoneEnabled(true, true,
                    SafeZoneRules.IsEnabled(false, SafeZoneEnabledOverride.Inherit)),
                "The inheriting default stays beneath the root gates");
        }

        private static void TestZoneFeatureUiAndReleaseRules()
        {
            Assert(ZoneFeatureRules.ShowZoneEntryPoints(true),
                "Zones entry points show while the system is on");
            Assert(!ZoneFeatureRules.ShowZoneEntryPoints(false),
                "Zones entry points hide while the system is off");
            Assert(ZoneFeatureRules.ShowWorkControlZoneColumn(true, true),
                "The zone column shows when zones and the setting are on");
            Assert(!ZoneFeatureRules.ShowWorkControlZoneColumn(false, true),
                "Zones off hides the column regardless of workControlZoneColumn");
            Assert(!ZoneFeatureRules.ShowWorkControlZoneColumn(true, false),
                "The explicit column setting off still hides the column");
            Assert(ZoneFeatureRules.ShowZoneModule(true),
                "The Schedule Zone module shows while zones are on");
            Assert(!ZoneFeatureRules.ShowZoneModule(false),
                "The Schedule Zone module hides while zones are off");
            Assert(ZoneFeatureRules.ShowSafeZoneUi(true, true),
                "Safe-zone UI shows only while both roots are on");
            Assert(!ZoneFeatureRules.ShowSafeZoneUi(true, false),
                "Safe-zone root off hides safe-zone UI while normal zones stay");
            Assert(!ZoneFeatureRules.ShowSafeZoneUi(false, true),
                "Zones off hides safe-zone UI");
            Assert(ZoneFeatureRules.ShouldApplyNormalZone(true),
                "Normal zones apply while the system is on");
            Assert(!ZoneFeatureRules.ShouldApplyNormalZone(false),
                "Normal zones do not apply while the system is off");
            Assert(!ZoneFeatureRules.ShouldReleaseManagedNormalZone(true, true,
                    false, true),
                "Managed restrictions are kept while zones are on");
            Assert(ZoneFeatureRules.ShouldReleaseManagedNormalZone(false, true,
                    false, true),
                "A matching stored normal-zone target is released when zones are off");
            Assert(!ZoneFeatureRules.ShouldReleaseManagedNormalZone(false, true,
                    false, false),
                "A manual vanilla restriction that does not match the binding is kept");
            Assert(!ZoneFeatureRules.ShouldReleaseManagedNormalZone(false, false,
                    false, true),
                "A pawn without a saved binding is never released");
            Assert(!ZoneFeatureRules.ShouldReleaseManagedNormalZone(false, true,
                    true, true),
                "An explicit Unrestricted binding does not clear a live restriction");
            Assert(ZoneFeatureRules.ShouldApplySafeZone(true, true),
                "Safe zones apply only while both roots are on");
            Assert(!ZoneFeatureRules.ShouldApplySafeZone(true, false),
                "Safe-zone root off suspends safe-zone application");
            Assert(!ZoneFeatureRules.ShouldApplySafeZone(false, true),
                "Zones off suspends safe-zone application");
            Assert(ZoneFeatureRules.ShouldReleaseSafeZone(true, false),
                "Safe-zone root off releases active safe assignments");
            Assert(!ZoneFeatureRules.ShouldReleaseSafeZone(true, true),
                "Safe zones stay active while both roots are on");
            Assert(ZoneFeatureRules.ShouldReleaseSafeZoneRestriction(false, true,
                false), "An active safe memory is released when the feature is off");
            Assert(ZoneFeatureRules.ShouldReleaseSafeZoneRestriction(false, false,
                true), "A live safe-zone area is released when the feature is off");
            Assert(!ZoneFeatureRules.ShouldReleaseSafeZoneRestriction(false, false,
                false), "Unrelated live restrictions are not released");
            Assert(!ZoneFeatureRules.ShouldReleaseSafeZoneRestriction(true, true,
                true), "Nothing is released while the feature is on");
        }

        private static void TestZoneHiddenScheduleLayout()
        {
            AssertEqualFloat(ScheduleTabMetrics.HoursModuleHeightNoFocus,
                ScheduleTabMetrics.MinContentHeightFor(false, false));
            AssertEqualFloat(ScheduleTabMetrics.HoursModuleHeight
                    + ScheduleTabMetrics.FocusModuleHeight
                    + ScheduleTabMetrics.ModuleGap,
                ScheduleTabMetrics.MinContentHeightFor(true, false));
            Assert(ScheduleTabMetrics.MinContentHeightFor(false, false)
                    < ScheduleTabMetrics.MinContentHeightFor(false, true),
                "Hiding the Zone module shrinks the Focus-off minimum height");
            Assert(ScheduleTabMetrics.MinContentHeightFor(true, false)
                    < ScheduleTabMetrics.MinContentHeightFor(true, true),
                "Hiding the Zone module shrinks the Focus-on minimum height");
            Assert(ScheduleTabMetrics.MinContentHeightFor(false, false)
                    < ScheduleTabMetrics.MinContentHeightFor(true, false),
                "Focus still stacks on top of hours when zones are off");
            AssertEqualFloat(0f,
                ScheduleTabMetrics.ZoneModuleHeight(544f, true, false));
            AssertEqualFloat(0f,
                ScheduleTabMetrics.ZoneModuleHeight(544f, false, false));
            AssertEqualFloat(ScheduleTabMetrics.ZoneMinHeight,
                ScheduleTabMetrics.ZoneModuleHeight(524f, true, true));
            AssertEqualFloat(ScheduleTabMetrics.MinContentHeightFor(true, true),
                ScheduleTabMetrics.MinContentHeight);
            AssertEqualFloat(136f + 212f + 8f,
                ScheduleTabMetrics.MinContentHeightFor(true, false));
        }

        private static void TestZoneManagerHiddenSafeZoneLayout()
        {
            AssertEqualFloat(0f,
                ZoneManagerMetrics.SafeZoneSectionHeightFor(3, false));
            AssertEqualFloat(ZoneManagerMetrics.SafeZoneSectionHeightFor(3),
                ZoneManagerMetrics.SafeZoneSectionHeightFor(3, true));
            float gap = ZoneManagerMetrics.RowGap;
            float safeHeight = ZoneManagerMetrics.SafeZoneSectionHeightFor(3, true);
            AssertEqualFloat(600f,
                ZoneManagerMetrics.ZoneListBottom(600f, safeHeight, gap, false));
            Assert(ZoneManagerMetrics.ZoneListBottom(600f, safeHeight, gap, false)
                    == 600f,
                "Hidden safe zones leave no gap at the Zone Manager content bottom");
            AssertEqualFloat(600f - safeHeight - gap,
                ZoneManagerMetrics.ZoneListBottom(600f, safeHeight, gap, true));
            Assert(ZoneManagerMetrics.ZoneListBottom(600f, safeHeight, gap, true)
                    == 600f - safeHeight - gap,
                "Visible safe zones reserve their height and one gap");
            AssertEqualFloat(600f,
                ZoneManagerMetrics.ZoneListBottom(600f, 0f, gap, false));
        }

        private static void TestWorkControlZoneControlsHiddenLayout()
        {
            WorkControlZoneColumnMetrics.TopBarZoneControlsLayout(900f, 80f, true,
                80f, 104f, 4f, false, out float zonesX, out float zonesWidth,
                out float toggleX, out float toggleWidth);
            AssertEqualFloat(0f, zonesWidth);
            AssertEqualFloat(0f, toggleWidth);
            AssertEqualFloat(900f, zonesX);
            AssertEqualFloat(900f, toggleX);
            WorkControlZoneColumnMetrics.TopBarZoneControlsLayout(900f, 80f, true,
                80f, 104f, 4f, true, out float visibleZonesX,
                out float visibleZonesWidth, out float visibleToggleX,
                out float visibleToggleWidth);
            AssertEqualFloat(80f, visibleZonesWidth);
            AssertEqualFloat(104f, visibleToggleWidth);
            AssertEqualFloat(900f - 4f - 80f, visibleZonesX);
            AssertEqualFloat(visibleZonesX - 4f - visibleToggleWidth,
                visibleToggleX);
        }

        private static void TestUiRefreshRulesDefaultsAndClamp()
        {
            AssertEqual(60, UiRefreshRules.DefaultIntervalTicks);
            AssertEqual(15, UiRefreshRules.MinIntervalTicks);
            AssertEqual(250, UiRefreshRules.MaxIntervalTicks);
            AssertEqual(60, UiRefreshRules.ResolveInterval(null));
            AssertEqual(60, UiRefreshRules.ResolveInterval(0));
            AssertEqual(60, UiRefreshRules.ResolveInterval(-20));
            AssertEqual(15, UiRefreshRules.ResolveInterval(5));
            AssertEqual(60, UiRefreshRules.ResolveInterval(60));
            AssertEqual(250, UiRefreshRules.ResolveInterval(999));
            AssertEqual(15, UiRefreshRules.ClampInterval(-4));
            AssertEqual(15, UiRefreshRules.ClampInterval(0));
            AssertEqual(250, UiRefreshRules.ClampInterval(999));
        }

        private static void TestUiRefreshRulesFreshness()
        {
            Assert(UiRefreshRules.IsFresh(100, 100, 60), "same tick is fresh");
            Assert(UiRefreshRules.IsFresh(100, 159, 60), "tick before interval is fresh");
            Assert(!UiRefreshRules.IsFresh(100, 160, 60), "interval reached is stale");
            Assert(!UiRefreshRules.IsFresh(-1, 0, 60), "unset cache is stale");
            Assert(!UiRefreshRules.IsFresh(500, 10, 60), "clock reset or new game is stale");
            Assert(!UiRefreshRules.IsFresh(100, 99, 60), "backward clock is stale");
            Assert(UiRefreshRules.IsFresh(100, 120, 0), "invalid interval falls back to default 60");
            Assert(UiRefreshRules.IsFresh(100, 110, 5), "below-min interval clamps to 15");
            Assert(!UiRefreshRules.IsFresh(100, 115, 5), "clamped interval 15 expires at 15");
        }

        private static void TestUiRefreshRulesSnapshotReuse()
        {
            Assert(UiRefreshRules.IsSnapshotReusable("a\u001fb", "a\u001fb", 100, 130, 60),
                "matching fresh snapshot is reused");
            Assert(!UiRefreshRules.IsSnapshotReusable("a\u001fb", "a\u001fc", 100, 130, 60),
                "filter change rebuilds");
            Assert(!UiRefreshRules.IsSnapshotReusable("a\u001fb", "a\u001fb", 100, 160, 60),
                "stale snapshot rebuilds");
            Assert(!UiRefreshRules.IsSnapshotReusable("a\u001fb", "a\u001fb", 500, 10, 60),
                "clock reset rebuilds");
            Assert(!UiRefreshRules.IsSnapshotReusable(null, "a\u001fb", 100, 130, 60),
                "missing snapshot rebuilds");
        }

        private static void TestFrameTimingAccumulatorSummary()
        {
            FrameTimingAccumulator accumulator = new FrameTimingAccumulator();
            Assert(accumulator.AddSample(10, 2, 3, 5, 100) == null, "first sample waits");
            Assert(accumulator.AddSample(20, 4, 6, 10, 101) == null, "second sample waits");
            string summary = accumulator.AddSample(30, 6, 9, 15, 160);
            AssertEqual("WorkControl frame timing: frames=3 avg=20.00ms max=30.00ms top=4.00ms palette=6.00ms grid=10.00ms tick=160",
                summary ?? "");
            Assert(accumulator.AddSample(5, 1, 2, 2, 200) == null,
                "summary resets the accumulator");
        }

        private static void TestFrameTimingAccumulatorFrameWindow()
        {
            FrameTimingAccumulator accumulator = new FrameTimingAccumulator();
            string summary = null;
            for (int i = 0; i < FrameTimingAccumulator.SummaryFrameInterval; i++)
            {
                summary = accumulator.AddSample(1, 0.25, 0.25, 0.5, 10);
                if (i < FrameTimingAccumulator.SummaryFrameInterval - 1)
                {
                    Assert(summary == null, "summary waits for the frame window");
                }
            }
            Assert(summary != null, "frame window emits a summary");
            Assert(summary.Contains("frames=250 "), "frame window counts every frame");
            Assert(summary.Contains("avg=1.00ms max=1.00ms top=0.25ms palette=0.25ms grid=0.50ms tick=10"),
                "frame window aggregates phases");
        }

        private static void TestFrameTimingAccumulatorClockReset()
        {
            FrameTimingAccumulator accumulator = new FrameTimingAccumulator();
            Assert(accumulator.AddSample(10, 2, 3, 5, 1000) == null, "old game sample waits");
            Assert(accumulator.AddSample(4, 1, 1, 2, 5) == null,
                "clock reset starts a new window");
            string summary = accumulator.AddSample(6, 2, 2, 2, 65);
            AssertEqual("WorkControl frame timing: frames=2 avg=5.00ms max=6.00ms top=1.50ms palette=1.50ms grid=2.00ms tick=65",
                summary ?? "");
        }

        private static void TestFrameTimingElapsedAndSanitize()
        {
            AssertEqualFloat(1000f, (float)FrameTimingRules.ElapsedMilliseconds(0, 1000, 1000));
            AssertEqualFloat(2500f, (float)FrameTimingRules.ElapsedMilliseconds(100, 600, 200));
            AssertEqualFloat(0f, (float)FrameTimingRules.ElapsedMilliseconds(100, 50, 1000));
            AssertEqualFloat(0f, (float)FrameTimingRules.ElapsedMilliseconds(0, 100, 0));
            FrameTimingAccumulator accumulator = new FrameTimingAccumulator();
            Assert(accumulator.AddSample(-10, double.NaN, double.PositiveInfinity, 2, 0) == null,
                "invalid sample waits");
            string summary = accumulator.AddSample(2, 1, 0, 1, 60);
            AssertEqual("WorkControl frame timing: frames=2 avg=1.00ms max=2.00ms top=0.50ms palette=0.00ms grid=1.50ms tick=60",
                summary ?? "");
        }

        private static void TestScrollRulesWheelAxisAndFallback()
        {
            Assert(UiScrollRules.ResolveWheelAxis(false, true, true) == ScrollAxis.Vertical,
                "plain wheel prefers vertical");
            Assert(UiScrollRules.ResolveWheelAxis(true, true, true) == ScrollAxis.Horizontal,
                "Shift+wheel prefers horizontal");
            Assert(UiScrollRules.ResolveWheelAxis(false, false, true) == ScrollAxis.Horizontal,
                "plain wheel falls back to horizontal when vertical cannot scroll");
            Assert(UiScrollRules.ResolveWheelAxis(true, true, false) == ScrollAxis.Vertical,
                "Shift+wheel falls back to vertical when horizontal cannot scroll");
            Assert(UiScrollRules.ResolveWheelAxis(false, false, false) == ScrollAxis.None,
                "no overflow handles no wheel");
            Assert(UiScrollRules.ResolveWheelAxis(true, false, false) == ScrollAxis.None,
                "Shift with no overflow handles nothing");
            Assert(UiScrollRules.RequestedAxis(false) == ScrollAxis.Vertical,
                "plain requested axis is vertical");
            Assert(UiScrollRules.RequestedAxis(true) == ScrollAxis.Horizontal,
                "Shift requested axis is horizontal");
        }

        private static void TestScrollRulesOverflowAndWheelMath()
        {
            Assert(UiScrollRules.HasOverflow(110f, 100f), "110 content over 100 overflows");
            Assert(!UiScrollRules.HasOverflow(100.05f, 100f), "epsilon guards float noise");
            Assert(!UiScrollRules.HasOverflow(200f, 100f, 150f), "custom epsilon respected");
            AssertEqualFloat(50f, UiScrollRules.MaxScroll(150f, 100f));
            AssertEqualFloat(0f, UiScrollRules.MaxScroll(90f, 100f));
            AssertEqualFloat(-5f, UiScrollRules.ScrollDelta(3f, -5f));
            AssertEqualFloat(3f, UiScrollRules.ScrollDelta(3f, 0f));
            AssertEqualFloat(0f, UiScrollRules.ScrollDelta(0f, 0.0005f));
            AssertEqualFloat(40f, UiScrollRules.WheelStep(ScrollAxis.Vertical, 2f));
            AssertEqualFloat(80f, UiScrollRules.WheelStep(ScrollAxis.Horizontal, 2f));
            AssertEqualFloat(0f, UiScrollRules.WheelStep(ScrollAxis.None, 2f));
            AssertEqualFloat(0f, UiScrollRules.ClampScroll(-5f, 100f));
            AssertEqualFloat(50f, UiScrollRules.ClampScroll(50f, 100f));
            AssertEqualFloat(100f, UiScrollRules.ClampScroll(150f, 100f));
            AssertEqualFloat(0f, UiScrollRules.ClampScroll(5f, 0f));
        }

        private static void TestScrollRulesViewportReservation()
        {
            ScrollViewportLayout vertical = UiScrollRules.ResolveViewport(200f, 100f, 150f, 0f, 12f, 4f);
            Assert(vertical.Vertical && !vertical.Horizontal, "vertical-only overflow");
            AssertEqualFloat(184f, vertical.Width);
            AssertEqualFloat(100f, vertical.Height);

            ScrollViewportLayout horizontal = UiScrollRules.ResolveViewport(200f, 100f, 80f, 250f, 12f, 4f);
            Assert(!horizontal.Vertical && horizontal.Horizontal, "horizontal-only overflow");
            AssertEqualFloat(200f, horizontal.Width);
            AssertEqualFloat(84f, horizontal.Height);

            ScrollViewportLayout both = UiScrollRules.ResolveViewport(200f, 100f, 92f, 250f, 12f, 4f);
            Assert(both.Vertical && both.Horizontal, "horizontal track can expose vertical overflow");
            AssertEqualFloat(184f, both.Width);
            AssertEqualFloat(84f, both.Height);

            ScrollViewportLayout noPhantom = UiScrollRules.ResolveViewport(200f, 100f, 150f, 195f, 12f, 4f);
            Assert(noPhantom.Vertical && !noPhantom.Horizontal,
                "reduced width does not invent horizontal overflow");
            AssertEqualFloat(184f, noPhantom.Width);

            ScrollViewportLayout verticalOff = UiScrollRules.ResolveViewport(200f, 100f, 200f, 250f,
                12f, 4f, allowVertical: false);
            Assert(!verticalOff.Vertical && verticalOff.Horizontal, "vertical disabled keeps full width");
            AssertEqualFloat(200f, verticalOff.Width);
            AssertEqualFloat(84f, verticalOff.Height);

            ScrollViewportLayout horizontalOff = UiScrollRules.ResolveViewport(200f, 100f, 150f, 250f,
                12f, 4f, allowHorizontal: false);
            Assert(horizontalOff.Vertical && !horizontalOff.Horizontal,
                "horizontal disabled keeps full height");
            AssertEqualFloat(184f, horizontalOff.Width);
            AssertEqualFloat(100f, horizontalOff.Height);
        }

        private static void TestScrollRulesNestedOwnerSelection()
        {
            ScrollRegion outer = new ScrollRegion(1, 0f, 0f, 400f, 300f, 0, true, true);
            ScrollRegion inner = new ScrollRegion(2, 50f, 50f, 200f, 150f, 1, true, false);
            List<ScrollRegion> regions = new List<ScrollRegion> { outer, inner };

            ScrollWheelTarget plain = UiScrollRules.ResolveWheelOwner(regions, 100f, 100f, false);
            Assert(plain.Handled, "inner handles plain wheel");
            AssertEqual(2, plain.OwnerId);
            Assert(plain.Axis == ScrollAxis.Vertical, "plain wheel requested vertical");

            ScrollWheelTarget shifted = UiScrollRules.ResolveWheelOwner(regions, 100f, 100f, true);
            Assert(shifted.Handled, "Shift wheel falls through to outer horizontal");
            AssertEqual(1, shifted.OwnerId);
            Assert(shifted.Axis == ScrollAxis.Horizontal, "outer handles horizontal requested axis");

            ScrollRegion innerHorizontalOnly = new ScrollRegion(3, 50f, 50f, 200f, 150f, 1, false, true);
            List<ScrollRegion> horizontalInner = new List<ScrollRegion> { outer, innerHorizontalOnly };
            ScrollWheelTarget outerPlain = UiScrollRules.ResolveWheelOwner(horizontalInner, 100f, 100f, false);
            AssertEqual(1, outerPlain.OwnerId);
            Assert(outerPlain.Axis == ScrollAxis.Vertical,
                "outer handles requested vertical when inner only scrolls horizontally");

            ScrollRegion outerStatic = new ScrollRegion(4, 0f, 0f, 400f, 300f, 0, false, false);
            ScrollRegion innerVerticalOnly = new ScrollRegion(5, 50f, 50f, 200f, 150f, 1, true, false);
            List<ScrollRegion> fallbackInner = new List<ScrollRegion> { outerStatic, innerVerticalOnly };
            ScrollWheelTarget shiftedFallback = UiScrollRules.ResolveWheelOwner(fallbackInner, 100f, 100f, true);
            AssertEqual(5, shiftedFallback.OwnerId);
            Assert(shiftedFallback.Axis == ScrollAxis.Vertical,
                "horizontal request falls back to inner vertical when no horizontal can scroll");

            ScrollWheelTarget outerOnly = UiScrollRules.ResolveWheelOwner(regions, 10f, 290f, false);
            AssertEqual(1, outerOnly.OwnerId);
            Assert(outerOnly.Axis == ScrollAxis.Vertical, "pointer over outer outside inner targets outer");

            ScrollWheelTarget none = UiScrollRules.ResolveWheelOwner(regions, 999f, 999f, false);
            Assert(!none.Handled, "pointer outside all regions targets nothing");
            AssertEqual(-1, none.OwnerId);

            ScrollRegion deadInner = new ScrollRegion(6, 60f, 60f, 100f, 100f, 2, false, false);
            List<ScrollRegion> deadRegions = new List<ScrollRegion> { outer, deadInner };
            ScrollWheelTarget through = UiScrollRules.ResolveWheelOwner(deadRegions, 80f, 80f, false);
            AssertEqual(1, through.OwnerId);
            Assert(through.Axis == ScrollAxis.Vertical,
                "non-scrollable inner region does not block outer scroll");

            Assert(UiScrollRules.ResolveWheelOwner(null, 10f, 10f, false).OwnerId == -1,
                "null region list resolves to none");
            Assert(inner.Contains(50f, 50f), "containment includes the top-left edge");
            Assert(!inner.Contains(250f, 50f), "containment excludes the right edge");
        }

        private static void TestScrollRulesThumbGeometry()
        {
            AssertEqualFloat(25f, UiScrollRules.ThumbLength(100f, 50f, 200f, 24f));
            AssertEqualFloat(24f, UiScrollRules.ThumbLength(100f, 10f, 1000f, 24f));
            AssertEqualFloat(10f, UiScrollRules.ThumbLength(10f, 5f, 1000f, 24f));
            AssertEqualFloat(0f, UiScrollRules.ThumbLength(100f, 50f, 0f, 24f));
            AssertEqualFloat(20f, UiScrollRules.ThumbOffset(20f, 100f, 25f, 0f, 150f));
            AssertEqualFloat(57.5f, UiScrollRules.ThumbOffset(20f, 100f, 25f, 75f, 150f));
            AssertEqualFloat(95f, UiScrollRules.ThumbOffset(20f, 100f, 25f, 150f, 150f));
            AssertEqualFloat(20f, UiScrollRules.ThumbOffset(20f, 100f, 25f, 30f, 0f));
        }

        private static void TestScrollRulesSnapScroll()
        {
            AssertEqualFloat(24f, UiScrollRules.SnapScroll(30f, 24f, 100f));
            AssertEqualFloat(48f, UiScrollRules.SnapScroll(50f, 24f, 100f));
            AssertEqualFloat(0f, UiScrollRules.SnapScroll(-5f, 24f, 100f));
            AssertEqualFloat(0f, UiScrollRules.SnapScroll(5f, 24f, 100f));
            AssertEqualFloat(96f, UiScrollRules.SnapScroll(130f, 24f, 100f));
            AssertEqualFloat(24f, UiScrollRules.SnapScroll(50f, 24f, 40f));
            AssertEqualFloat(96f, UiScrollRules.SnapScroll(100f, 24f, 100f));
            AssertEqualFloat(30f, UiScrollRules.SnapScroll(30f, 0f, 100f));
            AssertEqualFloat(0f, UiScrollRules.SnapScroll(30f, 24f, 0f));
        }

        private static void TestScrollRulesNoAutoHideOption()
        {
            string root = FindRepoRoot();
            string[] files =
            {
                Path.Combine(root, "Source", "Config", "OrderedWorkSettings.cs"),
                Path.Combine(root, "Source", "OrderedWorkMod.cs"),
                Path.Combine(root, "Source", "Mod", "OrderedWorkMod.GeneralTab.cs"),
                Path.Combine(root, "Source", "OrderedWork.Core", "UiScrollRules.cs"),
                Path.Combine(root, "Source", "UI", "Layout", "UiScrollPane.cs"),
                Path.Combine(root, "Source", "UI", "WorkPanel", "WorkGridScrollView.cs"),
                Path.Combine(root, "Source", "UI", "MainTab", "MainTabWindow_WorkControl.cs"),
                Path.Combine(root, "Source", "UI", "MainTab", "WorkControlGrid.cs"),
                Path.Combine(root, "Source", "UI", "Palette", "WorkTypePaletteView.cs"),
                Path.Combine(root, "Languages", "English", "Keyed", "OrderedWork.Config.xml"),
                Path.Combine(root, "Languages", "Spanish", "Keyed", "OrderedWork.Config.xml"),
                Path.Combine(root, "Languages", "SpanishLatin", "Keyed", "OrderedWork.Config.xml")
            };
            string[] forbidden =
            {
                "autoHide", "AutoHide", "auto-hide", "Auto-hide", "auto-hid",
                "ShouldRevealTracks", "RecentlyScrolled", "TrackRevealed"
            };
            foreach (string file in files)
            {
                Assert(File.Exists(file), "scroll removal target exists: " + file);
                string text = File.ReadAllText(file);
                foreach (string token in forbidden)
                {
                    Assert(text.IndexOf(token, StringComparison.Ordinal) < 0,
                        "removed auto-hide scrollbar code must not remain: " + token + " (" + file + ")");
                }
            }
        }

        private static void TestScrollRulesExplicitOverflow()
        {
            ScrollOverflow vertical = UiScrollRules.ResolveOverflow(200f, 100f, 200f, 150f);
            Assert(vertical.Vertical && !vertical.Horizontal, "vertical-only explicit overflow");

            ScrollOverflow horizontal = UiScrollRules.ResolveOverflow(200f, 100f, 250f, 80f);
            Assert(!horizontal.Vertical && horizontal.Horizontal, "horizontal-only explicit overflow");

            ScrollOverflow both = UiScrollRules.ResolveOverflow(200f, 100f, 250f, 150f);
            Assert(both.Vertical && both.Horizontal, "both axes explicit overflow");

            ScrollOverflow noWidth = UiScrollRules.ResolveOverflow(200f, 100f, 0f, 80f);
            Assert(!noWidth.Vertical && !noWidth.Horizontal,
                "zero content width keeps horizontal overflow off");

            ScrollOverflow verticalOff = UiScrollRules.ResolveOverflow(200f, 100f, 250f, 150f,
                allowVertical: false);
            Assert(!verticalOff.Vertical && verticalOff.Horizontal,
                "vertical disabled ignores vertical overflow");

            ScrollOverflow horizontalOff = UiScrollRules.ResolveOverflow(200f, 100f, 250f, 150f,
                allowHorizontal: false);
            Assert(horizontalOff.Vertical && !horizontalOff.Horizontal,
                "horizontal disabled ignores horizontal overflow");
        }

        private static void TestScrollRulesSourceHasNoKeybindAxisInversion()
        {
            string root = FindRepoRoot();
            string[] forbidden = { "Increment10x", "Increment100x", "ModifierIncrement_10x", "ModifierIncrement_100x" };
            string[] files =
            {
                Path.Combine(root, "Source", "OrderedWork.Core", "UiScrollRules.cs"),
                Path.Combine(root, "Source", "UI", "WorkPanel", "WorkGridScrollView.cs"),
                Path.Combine(root, "Source", "UI", "Layout", "UiScrollPane.cs")
            };
            foreach (string file in files)
            {
                Assert(File.Exists(file), "scroll source exists: " + file);
                string text = File.ReadAllText(file);
                foreach (string token in forbidden)
                {
                    Assert(text.IndexOf(token, StringComparison.Ordinal) < 0,
                        "scroll code must not read " + token + " (" + file + ")");
                }
            }
            string workGrid = File.ReadAllText(files[1]);
            Assert(workGrid.IndexOf("HorizontalScroll", StringComparison.Ordinal) >= 0,
                "WorkGridScrollView uses the real Shift horizontal modifier");
        }

        private static void TestWorkspaceWindowPolicy()
        {
            Assert(!UiWindowPolicy.WorkspaceAbsorbInputAroundWindow,
                "workspace windows must not absorb input around the window");
            Assert(!UiWindowPolicy.WorkspaceCloseOnClickedOutside,
                "workspace windows stay open on outside clicks");
            Assert(!UiWindowPolicy.WorkspaceForcePause,
                "workspace windows must not force pause");
            Assert(!UiWindowPolicy.WorkspacePreventCameraMotion,
                "workspace windows allow vanilla camera motion");
            Assert(!UiWindowPolicy.WorkspaceFocusWhenOpened,
                "workspace windows do not steal focus when opened");

            string root = FindRepoRoot();
            string policyPath = Path.Combine(root, "Source", "UI", "Layout", "UiWindowPolicy.cs");
            Assert(File.Exists(policyPath), "UiWindowPolicy helper exists");
            string policy = File.ReadAllText(policyPath);
            Assert(policy.IndexOf("ApplyWorkspace(Window", StringComparison.Ordinal) >= 0,
                "UiWindowPolicy exposes the workspace configuration method");
            Assert(policy.IndexOf("absorbInputAroundWindow = WorkspaceAbsorbInputAroundWindow",
                    StringComparison.Ordinal) >= 0,
                "workspace policy assigns the shared absorb flag");
            Assert(policy.IndexOf("preventCameraMotion = WorkspacePreventCameraMotion",
                    StringComparison.Ordinal) >= 0,
                "workspace policy assigns the shared camera flag");
            Assert(policy.IndexOf("focusWhenOpened = WorkspaceFocusWhenOpened",
                    StringComparison.Ordinal) >= 0,
                "workspace policy assigns the shared focus flag");

            string[] workspaceFiles =
            {
                Path.Combine(root, "Source", "UI", "Dialogs", "Dialog_WorkControlDetails.cs"),
                Path.Combine(root, "Source", "UI", "Dialogs", "Dialog_EquipmentEditor.cs"),
                Path.Combine(root, "Source", "UI", "Dialogs", "Dialog_ZoneManager.cs"),
                Path.Combine(root, "Source", "UI", "Dialogs", "Dialog_AnchorConfig.cs")
            };
            string[] forbidden =
            {
                "UiCameraControls", "HandlePanZoom", "HandleTimeHotkeys", "PlayTimeSound",
                "KeyBindingDefOf.MapDolly", "KeyBindingDefOf.MapZoom",
                "KeyBindingDefOf.TimeSpeed", "KeyBindingDefOf.TogglePause"
            };
            foreach (string file in workspaceFiles)
            {
                Assert(File.Exists(file), "workspace window source exists: " + file);
                string text = File.ReadAllText(file);
                Assert(text.IndexOf("UiWindowPolicy.ApplyWorkspace(this)",
                        StringComparison.Ordinal) >= 0,
                    "workspace window applies UiWindowPolicy: " + file);
                Assert(text.IndexOf("UiWindowPolicy.FocusGuard", StringComparison.Ordinal) >= 0,
                    "workspace window exposes the text focus guard: " + file);
                foreach (string token in forbidden)
                {
                    Assert(text.IndexOf(token, StringComparison.Ordinal) < 0,
                        "manual camera/time handler must not remain: " + token + " (" + file + ")");
                }
            }

            string cameraPath = Path.Combine(root, "Source", "UI", "Layout", "UiCameraControls.cs");
            if (File.Exists(cameraPath))
            {
                string camera = File.ReadAllText(cameraPath);
                Assert(camera.IndexOf("HandlePanZoom", StringComparison.Ordinal) < 0
                        && camera.IndexOf("MapDolly_", StringComparison.Ordinal) < 0
                        && camera.IndexOf("MapZoom_", StringComparison.Ordinal) < 0,
                    "manual camera helper code must not remain");
            }
            string pawnPicker = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_PawnPicker.cs"));
            Assert(pawnPicker.IndexOf("absorbInputAroundWindow = true",
                    StringComparison.Ordinal) >= 0,
                "PawnPicker stays a modal picker");
        }

        private static void TestDetailsHeaderNavigationMetrics()
        {
            AssertEqualFloat(DetailsHeaderMetrics.FindMinWidth,
                DetailsHeaderMetrics.FindButtonWidth(0f));
            AssertEqualFloat(DetailsHeaderMetrics.FindMinWidth,
                DetailsHeaderMetrics.FindButtonWidth(30f));
            float wideFind = DetailsHeaderMetrics.FindButtonWidth(120f);
            Assert(wideFind > 120f, "Find button grows to fit a wider localized label");
            AssertEqualFloat(DetailsHeaderMetrics.StepMinWidth,
                DetailsHeaderMetrics.StepButtonWidth(0f));
            AssertEqualFloat(DetailsHeaderMetrics.StepMinWidth,
                DetailsHeaderMetrics.StepButtonWidth(8f));
            float wideStep = DetailsHeaderMetrics.StepButtonWidth(40f);
            Assert(wideStep > 40f, "Step button grows to fit a wider measured label");
            Assert(DetailsHeaderMetrics.NavigationHeight > 0f,
                "navigation button height is defined");
        }

        private static void TestPickerRowIconWidth()
        {
            AssertEqualFloat(PresetDialogMetrics.PickerIconSize + PresetDialogMetrics.CardInset,
                PresetDialogMetrics.PickerIconReserve);
            float withoutIcon = PresetDialogMetrics.PickerRowWidth(120f, null);
            float withIcon = PresetDialogMetrics.PickerRowWidth(120f, null, true);
            AssertEqualFloat(withoutIcon + PresetDialogMetrics.PickerIconReserve, withIcon);
            Assert(withIcon > withoutIcon, "icon reserve widens the picker row");
            AssertEqualFloat(PresetDialogMetrics.CardInset * 2f
                    + PresetDialogMetrics.PickerIconReserve,
                PresetDialogMetrics.PickerRowWidth(0f, null, true));
            PresetRowAction[] actions = { PresetRowAction.Delete };
            AssertEqualFloat(
                PresetDialogMetrics.PickerRowWidth(120f, actions)
                    + PresetDialogMetrics.PickerIconReserve,
                PresetDialogMetrics.PickerRowWidth(120f, actions, true));
        }

        private static void TestDetailsAndPawnPickerPolish()
        {
            string root = FindRepoRoot();
            string detailsPath = Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.cs");
            string details = File.ReadAllText(detailsPath);
            int navStart = details.IndexOf("private void DrawPawnNavigation",
                StringComparison.Ordinal);
            int navEnd = details.IndexOf("private void StepPawn", navStart,
                StringComparison.Ordinal);
            Assert(navStart >= 0 && navEnd > navStart,
                "Details pawn navigation method is present");
            string nav = details.Substring(navStart, navEnd - navStart);
            Assert(nav.IndexOf("GameFont.Small", StringComparison.Ordinal) >= 0,
                "Details navigation buttons use GameFont.Small");
            Assert(nav.IndexOf("Text.Font = previousFont", StringComparison.Ordinal) >= 0,
                "Details navigation restores the previous font");
            Assert(nav.IndexOf("DetailsHeaderMetrics", StringComparison.Ordinal) >= 0,
                "Details navigation uses measured header metrics");

            string pickerPath = Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_PawnPicker.cs");
            string picker = File.ReadAllText(pickerPath);
            Assert(picker.IndexOf("PortraitsCache.Get(pawn, new Vector2(32f, 32f), Rot4.South)",
                    StringComparison.Ordinal) >= 0,
                "PawnPicker requests a small pawn portrait per row");
            Assert(picker.IndexOf("PresetDialogMetrics.PickerRowWidth(maxLabel, null, true)",
                    StringComparison.Ordinal) >= 0,
                "PawnPicker row width includes the portrait icon reserve");
        }

        private static void TestPanelSizeRules()
        {
            AssertEqual(10, PanelSizeRules.LargeRows);
            AssertEqual(5, PanelSizeRules.CompactRows);
            const float rowHeight = 32f;
            const float rowGap = 4f;
            const float chrome = 120f;
            float tenRequired = PanelSizeRules.LargeRows * rowHeight
                + (PanelSizeRules.LargeRows - 1) * rowGap + chrome;
            AssertEqual(10, PanelSizeRules.ResolveRowCap(tenRequired, rowHeight, rowGap, chrome));
            AssertEqual(5, PanelSizeRules.ResolveRowCap(tenRequired - 0.5f, rowHeight, rowGap, chrome));
            AssertEqual(10, PanelSizeRules.ResolveRowCap(2000f, rowHeight, rowGap, chrome));
            AssertEqual(5, PanelSizeRules.ResolveRowCap(100f, rowHeight, rowGap, chrome));
            AssertEqual(5, PanelSizeRules.ResolveRowCap(0f, rowHeight, rowGap, chrome));
            AssertEqual(5, PanelSizeRules.ResolveRowCap(-50f, rowHeight, rowGap, chrome));
            Assert(!PanelSizeRules.IsCompact(tenRequired, rowHeight, rowGap, chrome),
                "Enough height for ten rows is large, not compact");
            Assert(PanelSizeRules.IsCompact(tenRequired - 1f, rowHeight, rowGap, chrome),
                "Not enough height for ten rows is compact five-row mode");
            AssertEqual(0, PanelSizeRules.ResolveVisibleRows(0, tenRequired, rowHeight, rowGap, chrome));
            AssertEqual(0, PanelSizeRules.ResolveVisibleRows(-4, tenRequired, rowHeight, rowGap, chrome));
            AssertEqual(3, PanelSizeRules.ResolveVisibleRows(3, tenRequired, rowHeight, rowGap, chrome));
            AssertEqual(10, PanelSizeRules.ResolveVisibleRows(40, tenRequired, rowHeight, rowGap, chrome));
            AssertEqual(5, PanelSizeRules.ResolveVisibleRows(40, tenRequired - 1f, rowHeight, rowGap, chrome));
            AssertEqual(5, PanelSizeRules.ResolveVisibleRows(7, 100f, rowHeight, rowGap, chrome));
            AssertEqual(2, PanelSizeRules.ResolveVisibleRows(2, 100f, rowHeight, rowGap, chrome));

            AssertEqualFloat(1888f, PanelSizeRules.ClampWindowWidth(2000f, 1920f, 16f));
            AssertEqualFloat(1000f, PanelSizeRules.ClampWindowWidth(1000f, 1920f, 16f));
            AssertEqualFloat(368f, PanelSizeRules.ClampWindowWidth(500f, 414f, 400f, 16f));
            AssertEqualFloat(300f, PanelSizeRules.ClampWindowWidth(300f, 0f, 0f, 16f));
            AssertEqualFloat(1048f, PanelSizeRules.ClampWindowHeight(2000f, 1080f, 16f));
            AssertEqualFloat(900f, PanelSizeRules.ClampWindowHeight(900f, 1080f, 16f));
            AssertEqualFloat(688f, PanelSizeRules.ClampWindowHeight(900f, 720f, 16f));
            AssertEqualFloat(328f, PanelSizeRules.ClampWindowHeight(900f, 360f, 16f));
            AssertEqualFloat(88f, PanelSizeRules.ClampWindowHeight(120f, 150f, 120f, 16f));
            AssertEqualFloat(1048f, PanelSizeRules.ClampWindowHeight(2000f, 150f, 1080f, 16f));

            PanelWindowSize size = PanelSizeRules.ClampWindowSize(1400f, 1200f, 1920f, 1080f, 16f);
            AssertEqualFloat(1400f, size.Width);
            AssertEqualFloat(1048f, size.Height);
            PanelWindowSize hd2x = PanelSizeRules.ClampWindowSize(1100f, 900f, 960f, 540f, 16f);
            AssertEqualFloat(928f, hd2x.Width);
            AssertEqualFloat(508f, hd2x.Height);
            PanelWindowSize minBound = PanelSizeRules.ClampWindowSize(200f, 100f, 414f, 150f,
                400f, 120f, 16f);
            AssertEqualFloat(368f, minBound.Width);
            AssertEqualFloat(88f, minBound.Height);
        }

        private static void TestPickerWindowScreenHeightMetrics()
        {
            float chrome = PresetDialogMetrics.HeaderHeight
                + PresetDialogMetrics.BodyPadding * 2f
                + UiSpacing.ControlHeight + PresetDialogMetrics.Gap
                + 18f * 2f;
            float tenRows = 10f * PresetDialogMetrics.RowHeight
                + 9f * PresetDialogMetrics.RowGap;
            float fiveRows = 5f * PresetDialogMetrics.RowHeight
                + 4f * PresetDialogMetrics.RowGap;

            float large = PresetDialogMetrics.PickerWindowHeight(12, true, 0f, 18f, 1080f);
            AssertEqualFloat(chrome + tenRows, large);
            AssertEqualFloat(chrome + tenRows,
                PresetDialogMetrics.PickerWindowHeight(12, true, 0f, 18f,
                    PresetDialogMetrics.RowHeight, PresetDialogMetrics.RowGap, 1080f));
            float compact = PresetDialogMetrics.PickerWindowHeight(12, true, 0f, 18f, 360f);
            AssertEqualFloat(chrome + fiveRows, compact);
            Assert(compact <= 360f - PresetDialogMetrics.ScreenMargin * 2f + 0.001f,
                "Compact picker height fits the 2x-scale 720p usable height");
            float tiny = PresetDialogMetrics.PickerWindowHeight(12, true, 0f, 18f, 200f);
            Assert(tiny <= 200f - PresetDialogMetrics.ScreenMargin * 2f + 0.001f,
                "Small screen picker height clamps to the usable screen height");
            AssertEqualFloat(200f - PresetDialogMetrics.ScreenMargin * 2f, tiny);
            AssertEqualFloat(chrome + tenRows,
                PresetDialogMetrics.PickerWindowHeight(12, true, 0f, 18f));

            PresetDialogSize largeSize = PresetDialogMetrics.PickerWindowSize(
                12, PresetDialogMetrics.PickerRowWidth(240f, null), true, 0f, 18f,
                1920f, 1080f);
            AssertEqualFloat(chrome + tenRows, largeSize.Height);
            PresetDialogSize compactSize = PresetDialogMetrics.PickerWindowSize(
                12, PresetDialogMetrics.PickerRowWidth(240f, null), true, 0f, 18f,
                1920f, 360f);
            AssertEqualFloat(chrome + fiveRows, compactSize.Height);
            PresetDialogSize smallScreen = PresetDialogMetrics.PickerWindowSize(
                12, PresetDialogMetrics.PickerRowWidth(400f, null), true, 0f, 18f,
                600f, 200f);
            Assert(smallScreen.Width <= 600f - PresetDialogMetrics.ScreenMargin * 2f + 0.001f,
                "Picker width clamps to the usable screen width");
            AssertEqualFloat(200f - PresetDialogMetrics.ScreenMargin * 2f, smallScreen.Height);

            const float customRow = 44f;
            const float customGap = 4f;
            float customChrome = chrome;
            float customLarge = PresetDialogMetrics.PickerWindowHeight(20, true, 0f, 18f,
                customRow, customGap, 1080f);
            AssertEqualFloat(customChrome + 10f * customRow + 9f * customGap, customLarge);
            float customCompact = PresetDialogMetrics.PickerWindowHeight(20, true, 0f, 18f,
                customRow, customGap, 420f);
            AssertEqualFloat(customChrome + 5f * customRow + 4f * customGap, customCompact);
        }

        private static void TestPanelSizeMigrationGuards()
        {
            string root = FindRepoRoot();
            string corePath = Path.Combine(root, "Source", "OrderedWork.Core",
                "PanelSizeRules.cs");
            Assert(File.Exists(corePath), "PanelSizeRules pure core file exists");
            string core = File.ReadAllText(corePath);
            Assert(core.IndexOf("namespace OrderedWork.Core", StringComparison.Ordinal) >= 0,
                "PanelSizeRules lives in OrderedWork.Core");
            Assert(core.IndexOf("using UnityEngine", StringComparison.Ordinal) < 0
                    && core.IndexOf("using Verse", StringComparison.Ordinal) < 0
                    && core.IndexOf("using RimWorld", StringComparison.Ordinal) < 0,
                "PanelSizeRules has no Unity or RimWorld dependency");

            string[] screenHeightFiles =
            {
                "Source/UI/Dialogs/Dialog_WorkPreset.cs",
                "Source/UI/Dialogs/Dialog_FocusPreset.cs",
                "Source/UI/Dialogs/Dialog_SchedulePreset.cs",
                "Source/UI/Dialogs/Dialog_EquipmentSetLoad.cs",
                "Source/UI/Dialogs/Dialog_EquipmentSetPicker.cs",
                "Source/UI/Dialogs/Dialog_EquipmentSetName.cs",
                "Source/UI/Dialogs/Dialog_EquipmentUnsaved.cs",
                "Source/UI/Dialogs/Dialog_PawnPicker.cs",
                "Source/UI/Dialogs/Dialog_SafeZoneCandidatePicker.cs",
                "Source/UI/Dialogs/Dialog_SafeZoneScopePicker.cs",
                "Source/UI/Dialogs/Dialog_EquipmentInventoryPicker.cs",
                "Source/UI/Dialogs/Dialog_SkillFilter.cs",
                "Source/UI/Dialogs/Dialog_ZonePicker.cs",
                "Source/UI/Dialogs/Dialog_AnchorSearch.cs",
                "Source/UI/Dialogs/Dialog_AnchorConfig.cs",
                "Source/UI/Dialogs/Dialog_EquipmentEditor.cs",
                "Source/UI/Dialogs/Dialog_WorkControlDetails.cs",
                "Source/UI/Dialogs/Dialog_ZoneManager.cs",
                "Source/UI/Dialogs/Dialog_ZoneManager.MapActions.cs",
                "Source/UI/Dialogs/WorkTypeDropdownWindow.cs",
                "Source/UI/WorkPanel/WorkPanel.WorkTypes.Picker.cs",
                "Source/UI/MainTab/MainTabWindow_WorkControl.Search.cs",
                "Source/UI/Equipment/Dialog_SearchableStuff.cs"
            };
            foreach (string relative in screenHeightFiles)
            {
                string file = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
                Assert(File.Exists(file), "panel sizing target exists: " + relative);
                string text = File.ReadAllText(file);
                Assert(text.IndexOf("Verse.UI.screenHeight", StringComparison.Ordinal) >= 0,
                    "dialog reads the screen height: " + relative);
            }

            string addPicker = File.ReadAllText(Path.Combine(root, "Source", "UI", "WorkPanel",
                "WorkPanel.WorkTypes.Picker.cs"));
            Assert(addPicker.IndexOf("MaxVisibleRows = 12", StringComparison.Ordinal) < 0,
                "add-worktype popup no longer keeps a private 12-row cap");
            Assert(addPicker.IndexOf("PanelSizeRules.ResolveRowCap", StringComparison.Ordinal) >= 0,
                "add-worktype popup uses the shared row-cap rule");
            Assert(addPicker.IndexOf("PanelSizeRules.ClampWindowHeight",
                    StringComparison.Ordinal) >= 0,
                "add-worktype popup clamps its height to the screen");

            string dropdown = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "WorkTypeDropdownWindow.cs"));
            Assert(dropdown.IndexOf("const int MaxVisibleRows = 10", StringComparison.Ordinal) < 0,
                "WorkType dropdown drops its private 10-row constant");
            Assert(dropdown.IndexOf("new Vector2(340f, (MaxVisibleRows + 1)",
                    StringComparison.Ordinal) < 0,
                "WorkType dropdown drops its fixed 340x300 size");
            Assert(dropdown.IndexOf("PanelSizeRules.ResolveRowCap", StringComparison.Ordinal) >= 0,
                "WorkType dropdown uses the shared row cap");
            Assert(dropdown.IndexOf("ClampWindowWidth", StringComparison.Ordinal) >= 0
                    && dropdown.IndexOf("ClampWindowHeight", StringComparison.Ordinal) >= 0,
                "WorkType dropdown clamps width and height to the screen");

            string searchable = File.ReadAllText(Path.Combine(root, "Source", "UI", "Equipment",
                "Dialog_SearchableStuff.cs"));
            Assert(searchable.IndexOf("new Vector2(380f, 520f)", StringComparison.Ordinal) < 0,
                "material picker no longer uses the fixed 380x520 size");
            Assert(searchable.IndexOf("PanelSizeRules.ResolveRowCap", StringComparison.Ordinal) >= 0,
                "material picker uses the shared row cap");
            Assert(searchable.IndexOf("PanelSizeRules.ClampWindowHeight",
                    StringComparison.Ordinal) >= 0,
                "material picker clamps height to the screen");

            string anchor = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_AnchorConfig.cs"));
            Assert(anchor.IndexOf("new Vector2(520f, 640f)", StringComparison.Ordinal) < 0,
                "anchor config no longer returns the fixed 520x640 size");
            Assert(anchor.IndexOf("PanelSizeRules.ClampWindowSize", StringComparison.Ordinal) >= 0,
                "anchor config clamps its window size to the screen");

            string editor = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_EquipmentEditor.cs"));
            Assert(editor.IndexOf("PanelSizeRules.ClampWindowSize", StringComparison.Ordinal) >= 0,
                "equipment editor clamps its window size to the screen");
            Assert(editor.IndexOf("EffectiveMinSize", StringComparison.Ordinal) >= 0,
                "equipment editor clamps its effective minimum size");

            string details = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.cs"));
            Assert(details.IndexOf("PanelSizeRules.ClampWindowSize", StringComparison.Ordinal) >= 0,
                "work control details clamps its window size to the screen");
            Assert(details.IndexOf("EffectiveMinSize", StringComparison.Ordinal) >= 0,
                "work control details clamps its effective minimum size");

            string zone = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_ZoneManager.cs"));
            Assert(zone.IndexOf("PanelSizeRules.ClampWindowSize", StringComparison.Ordinal) >= 0,
                "zone manager clamps its window size to the screen");
            Assert(zone.IndexOf("EffectiveMinSize", StringComparison.Ordinal) >= 0,
                "zone manager clamps its effective minimum size");
        }

        private static void TestDetailSelectionSyncRules()
        {
            Assert(!DetailSelectionSyncRules.ShouldFollowSelection(false, 0, false, false, false),
                "no selection does not follow");
            Assert(!DetailSelectionSyncRules.ShouldFollowSelection(false, 1, false, false, false),
                "null or non-pawn selection does not follow");
            Assert(!DetailSelectionSyncRules.ShouldFollowSelection(false, 2, true, true, false),
                "multiple selected objects do not follow");
            Assert(!DetailSelectionSyncRules.ShouldFollowSelection(false, 1, true, false, false),
                "ineligible colonist does not follow");
            Assert(!DetailSelectionSyncRules.ShouldFollowSelection(false, 1, true, true, true),
                "current pawn does not follow itself");
            Assert(!DetailSelectionSyncRules.ShouldFollowSelection(true, 1, true, true, false),
                "sync guard suppresses loop follow");
            Assert(DetailSelectionSyncRules.ShouldFollowSelection(false, 1, true, true, false),
                "single eligible different colonist follows");

            string details = File.ReadAllText(Path.Combine(FindRepoRoot(), "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.cs"));
            Assert(details.IndexOf("DetailSelectionSyncRules.ShouldFollowSelection", StringComparison.Ordinal) >= 0,
                "details window decides world-selection sync through the pure rule");
            Assert(details.IndexOf("Find.Selector.SingleSelectedThing as Pawn", StringComparison.Ordinal) >= 0,
                "details window reads the single selected pawn from the selector");
            Assert(details.IndexOf("selectWorld: false", StringComparison.Ordinal) >= 0,
                "world-selection follow applies the pawn without reselecting the world");
        }

        private static void TestDetailNavigationHotkeyTooltips()
        {
            AssertEqual("Previous colonist (hotkey: ,)",
                DetailNavigationTooltipRules.FormatTooltip(
                    "Previous colonist", "{0} (hotkey: {1})", ","));
            AssertEqual("Colono anterior (tecla rápida: ,)",
                DetailNavigationTooltipRules.FormatTooltip(
                    "Colono anterior", "{0} (tecla rápida: {1})", " , "));
            AssertEqual("Next colonist",
                DetailNavigationTooltipRules.FormatTooltip(
                    "Next colonist", "{0} (hotkey: {1})", null));
            AssertEqual("Next colonist",
                DetailNavigationTooltipRules.FormatTooltip(
                    "Next colonist", "{0} (hotkey: {1})", "  "));
            AssertEqual("Find",
                DetailNavigationTooltipRules.FormatTooltip(
                    "Find", "{0} (hotkey: {1})", ""));

            string root = FindRepoRoot();
            string details = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.cs"));
            Assert(details.IndexOf("OrderedWork.Main.HotkeyTip", StringComparison.Ordinal) >= 0,
                "details navigation tooltip uses the localized hotkey format key");
            Assert(details.IndexOf("DetailNavigationTooltipRules.FormatTooltip",
                    StringComparison.Ordinal) >= 0,
                "details navigation tooltip formats the base label and bound key");
            Assert(details.IndexOf("UiKeyBindings.BoundKeyLabel(KeyBindingDefOf.PreviousColonist)",
                    StringComparison.Ordinal) >= 0
                && details.IndexOf("UiKeyBindings.BoundKeyLabel(KeyBindingDefOf.NextColonist)",
                    StringComparison.Ordinal) >= 0,
                "details navigation resolves the live vanilla Previous/Next colonist bindings");
            Assert(details.IndexOf("OrderedWork.Main.Previous", StringComparison.Ordinal) >= 0
                && details.IndexOf("OrderedWork.Main.Next", StringComparison.Ordinal) >= 0,
                "details navigation keeps the base Previous/Next colonist labels");
            Assert(details.IndexOf("StepPawn(-1)", StringComparison.Ordinal) >= 0
                && details.IndexOf("StepPawn(1)", StringComparison.Ordinal) >= 0,
                "details navigation buttons keep their step behavior");
            Assert(details.IndexOf("OrderedWork.Main.SearchTip", StringComparison.Ordinal) >= 0,
                "details Find tooltip stays unchanged");
            Assert(details.IndexOf("KeyCode.Comma", StringComparison.Ordinal) < 0
                && details.IndexOf("KeyCode.Period", StringComparison.Ordinal) < 0,
                "details navigation does not hardcode the vanilla keys");

            string bindings = File.ReadAllText(Path.Combine(root, "Source", "UI", "Layout",
                "UiKeyBindings.cs"));
            Assert(bindings.IndexOf("BoundKeyLabel(KeyBindingDef? def)", StringComparison.Ordinal) >= 0
                && bindings.IndexOf("def.MainKeyLabel", StringComparison.Ordinal) >= 0
                && bindings.IndexOf("KeyPrefs.KeyPrefsData", StringComparison.Ordinal) >= 0
                && bindings.IndexOf("KeyCode.None", StringComparison.Ordinal) >= 0,
                "UiKeyBindings reads the actual current bound key label with safe fallback");

            string[] expected =
            {
                "English:{0} (hotkey: {1})",
                "Spanish:{0} (tecla rápida: {1})",
                "SpanishLatin:{0} (tecla rápida: {1})"
            };
            foreach (string entry in expected)
            {
                int split = entry.IndexOf(':');
                string language = entry.Substring(0, split);
                string value = entry.Substring(split + 1);
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.xml"));
                string tag = "<OrderedWork.Main.HotkeyTip>" + value
                    + "</OrderedWork.Main.HotkeyTip>";
                Assert(loc.IndexOf(tag, StringComparison.Ordinal) >= 0,
                    "localization " + language + " defines the exact hotkey tooltip format");
            }
        }

        private static void TestUiSpacingContractGuard()
        {
            string root = FindRepoRoot();
            Func<string, string> read = relative => File.ReadAllText(
                Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));

            string spacing = read("Source/UI/Layout/UiSpacing.cs");
            string[] constants =
            {
                "public const float Micro = 2f;",
                "public const float Pad = 4f;",
                "public const float Gap = 4f;",
                "public const float RowPadding = 6f;",
                "public const float PanelPadding = 6f;",
                "public const float Small = 8f;",
                "public const float Medium = 10f;",
                "public const float MediumLarge = 12f;",
                "public const float LargeGap = 14f;",
                "public const float Large = 16f;",
                "public const float XLarge = 18f;",
                "public const float RowHeight = 28f;",
                "public const float RowGap = 4f;",
                "public const int MaxVisibleRows = 10;",
                "public const float CompactRowHeight = 20f;",
                "public const float SectionBodyOffset = 22f;",
                "public const float ControlHeight = 24f;",
                "public const float LeftColumnRatio = 0.22f;",
                "public const float IconSmall = 16f;",
                "public const float IconMedium = 20f;",
                "public const float IconLarge = 24f;",
                "public const float EllipsisSlack = 13f;",
                "public static float FitLabelWidth(float measuredWidth, float maxWidth)"
            };
            foreach (string expected in constants)
            {
                Assert(spacing.IndexOf(expected, StringComparison.Ordinal) >= 0,
                    "UiSpacing keeps: " + expected);
            }

            Assert(read("Source/UI/Layout/UiRows.cs")
                    .IndexOf("gap = UiSpacing.RowGap", StringComparison.Ordinal) >= 0,
                "UiRows default gap uses UiSpacing.RowGap");
            Assert(read("Source/UI/Layout/UiGrid.cs")
                    .IndexOf("gap = UiSpacing.RowPadding", StringComparison.Ordinal) >= 0,
                "UiGrid default gap uses UiSpacing.RowPadding");
            Assert(read("Source/UI/Layout/UiTable.cs")
                    .IndexOf("gap = UiSpacing.RowPadding", StringComparison.Ordinal) >= 0,
                "UiTable default gap uses UiSpacing.RowPadding");
            Assert(read("Source/UI/Layout/UiCard.cs")
                    .IndexOf("UiInset.All(rect, UiSpacing.RowPadding)", StringComparison.Ordinal) >= 0,
                "UiCard inset uses UiSpacing.RowPadding");
            Assert(read("Source/UI/Layout/UiDragGhost.cs")
                    .IndexOf("UiInset.All(rect, UiSpacing.RowPadding)", StringComparison.Ordinal) >= 0,
                "UiCardPreview inset uses UiSpacing.RowPadding");

            string profile = read("Source/UI/Profile/ProfileSummaryPanel.cs");
            Assert(profile.IndexOf("y += UiSpacing.CompactRowHeight;", StringComparison.Ordinal) >= 0
                    && profile.IndexOf("y += UiSpacing.Gap;", StringComparison.Ordinal) >= 0
                    && profile.IndexOf("row.x + UiSpacing.Pad", StringComparison.Ordinal) >= 0
                    && profile.IndexOf("UiSpacing.ControlHeight", StringComparison.Ordinal) >= 0,
                "ProfileSummaryPanel uses UiSpacing for padding, gap and row heights");
            Assert(profile.IndexOf("y += 20f;", StringComparison.Ordinal) < 0
                    && profile.IndexOf("y += 4f;", StringComparison.Ordinal) < 0
                    && profile.IndexOf("row.x + 4f", StringComparison.Ordinal) < 0,
                "ProfileSummaryPanel drops migrated spacing literals");

            string metadata = read("Source/UI/Equipment/EquipmentMetadataPanel.cs");
            Assert(metadata.IndexOf("new UiRows(area, UiSpacing.ControlHeight, UiSpacing.RowPadding)",
                        StringComparison.Ordinal) >= 0
                    && metadata.IndexOf("new UiRows(view, summaryRowHeight, UiSpacing.RowGap)",
                        StringComparison.Ordinal) >= 0
                    && metadata.IndexOf("listRows.Next(UiSpacing.CompactRowHeight)",
                        StringComparison.Ordinal) >= 0
                    && metadata.IndexOf("rows.Next(UiSpacing.RowHeight)",
                        StringComparison.Ordinal) >= 0,
                "EquipmentMetadataPanel uses UiSpacing row and gap metrics");
            Assert(metadata.IndexOf("new UiRows(area, 24f, 6f)", StringComparison.Ordinal) < 0
                    && metadata.IndexOf("summaryContentHeight += 20f;", StringComparison.Ordinal) < 0,
                "EquipmentMetadataPanel drops migrated spacing literals");

            string layoutDocs = read("docs/reference/ui-layout-rules.md");
            Assert(layoutDocs.IndexOf("Ui spacing audit (T2–T6, complete)", StringComparison.Ordinal) >= 0,
                "ui-layout-rules documents the completed spacing audit");
            Assert(layoutDocs.IndexOf("component-specific dimensions", StringComparison.Ordinal) >= 0,
                "ui-layout-rules documents why component dimensions stay outside UiSpacing");
            Assert(layoutDocs.IndexOf("| Pad / Gap | 4 |", StringComparison.Ordinal) >= 0
                    && layoutDocs.IndexOf("| Padding (PanelPadding / RowPadding) | 6 |",
                        StringComparison.Ordinal) >= 0,
                "ui-layout-rules metrics table matches actual UiSpacing values");

            string task = read("odd/tasks/ui-spacing-standardization.md");
            Assert(task.IndexOf("Complete — T1–T6 done", StringComparison.Ordinal) >= 0,
                "spacing task status is complete");
        }

        private static void TestQualityColorDefaults()
        {
            AssertEqual(7, QualityColorRules.SlotCount);
            AssertEqual(0, QualityColorRules.MinQuality);
            AssertEqual(6, QualityColorRules.MaxQuality);
            QualityColor[] palette = new QualityColor[QualityColorRules.SlotCount];
            for (int index = 0; index < palette.Length; index++)
            {
                palette[index] = QualityColorRules.Default(index);
                AssertEqualFloat(1f, palette[index].A);
                AssertBetween(palette[index].R, 0f, 1f);
                AssertBetween(palette[index].G, 0f, 1f);
                AssertBetween(palette[index].B, 0f, 1f);
                Assert(QualityColorRules.RelativeLuminance(palette[index]) >= 0.35f,
                    "quality default must stay readable on dark panels at slot " + index);
            }
            for (int left = 0; left < palette.Length; left++)
            {
                for (int right = left + 1; right < palette.Length; right++)
                {
                    float dr = palette[left].R - palette[right].R;
                    float dg = palette[left].G - palette[right].G;
                    float db = palette[left].B - palette[right].B;
                    float distance = (float)Math.Sqrt(dr * dr + dg * dg + db * db);
                    Assert(distance >= 0.18f,
                        "quality defaults must be visually distinct at slots " + left + "/" + right);
                }
            }
            QualityColor awful = palette[QualityColorRules.Awful];
            QualityColor poor = palette[QualityColorRules.Poor];
            QualityColor normal = palette[QualityColorRules.Normal];
            QualityColor good = palette[QualityColorRules.Good];
            QualityColor excellent = palette[QualityColorRules.Excellent];
            QualityColor masterwork = palette[QualityColorRules.Masterwork];
            QualityColor legendary = palette[QualityColorRules.Legendary];
            Assert(awful.R >= awful.G && awful.G >= awful.B,
                "Awful stays muted gray/brown");
            Assert(poor.R > poor.G && poor.G > poor.B,
                "Poor stays warm brown");
            Assert(normal.R >= 0.7f && normal.G >= 0.7f && normal.B >= 0.7f,
                "Normal stays light");
            Assert(good.G > good.R && good.G > good.B, "Good is green");
            Assert(excellent.B > excellent.R && excellent.B > excellent.G,
                "Excellent is blue");
            Assert(masterwork.B > masterwork.G && masterwork.R > masterwork.G,
                "Masterwork is purple");
            Assert(legendary.R > legendary.G && legendary.G > legendary.B,
                "Legendary is gold");
            AssertEqualFloat(awful.R, QualityColorRules.Default(-4).R);
            AssertEqual(0, QualityColorRules.ClampQuality(-3));
            AssertEqual(20, QualityColorRules.ClampQuality(20));
        }

        private static void TestQualityColorDynamicSlotsAndMerge()
        {
            int firstDynamic = QualityColorRules.MaxQuality + 1;
            const int count = 18;
            QualityColor[] dynamic = new QualityColor[count];
            for (int index = 0; index < count; index++)
            {
                int slot = firstDynamic + index;
                dynamic[index] = QualityColorRules.Default(slot);
                QualityColor repeat = QualityColorRules.Default(slot);
                AssertEqualFloat(dynamic[index].R, repeat.R);
                AssertEqualFloat(dynamic[index].G, repeat.G);
                AssertEqualFloat(dynamic[index].B, repeat.B);
                AssertEqualFloat(1f, dynamic[index].A);
                AssertBetween(dynamic[index].R, 0f, 1f);
                AssertBetween(dynamic[index].G, 0f, 1f);
                AssertBetween(dynamic[index].B, 0f, 1f);
                Assert(QualityColorRules.RelativeLuminance(dynamic[index]) >= 0.35f,
                    "dynamic quality default must stay readable on dark panels at slot " + slot);
            }
            for (int left = 0; left < dynamic.Length; left++)
            {
                for (int right = left + 1; right < dynamic.Length; right++)
                {
                    float dr = dynamic[left].R - dynamic[right].R;
                    float dg = dynamic[left].G - dynamic[right].G;
                    float db = dynamic[left].B - dynamic[right].B;
                    float distance = (float)Math.Sqrt(dr * dr + dg * dg + db * db);
                    Assert(distance >= 0.06f,
                        "dynamic quality defaults must be distinct at slots "
                        + (firstDynamic + left) + "/" + (firstDynamic + right));
                }
            }
            AssertEqual(500, QualityColorRules.ClampQuality(500));
            AssertEqual(0, QualityColorRules.ClampQuality(-12));
            QualityColor negative = QualityColorRules.Default(-12);
            QualityColor awful = QualityColorRules.Default(QualityColorRules.Awful);
            AssertEqualFloat(awful.R, negative.R);
            AssertEqualFloat(awful.G, negative.G);
            AssertEqualFloat(awful.B, negative.B);

            QualityColorRules.MergeSlots(null, null);
            List<int> merged = QualityColorRules.MergeSlots(
                new[] { 2, 0, 1, 2 }, new[] { 10, 7, 2, -4, 42 });
            AssertEqual("0,1,2,7,10,42", string.Join(",", merged));
            List<int> onlyOverrides = QualityColorRules.MergeSlots(
                new[] { 3, 1 }, new[] { 9, 1 });
            AssertEqual("1,3,9", string.Join(",", onlyOverrides));
        }

        private static void TestQualityColorOverridesAndHex()
        {
            QualityColor hostile = new QualityColor(2f, -1f, float.NaN, 0.2f);
            QualityColor resolved = QualityColorRules.Resolve(QualityColorRules.Good,
                true, hostile);
            AssertEqualFloat(1f, resolved.R);
            AssertEqualFloat(0f, resolved.G);
            AssertEqualFloat(0f, resolved.B);
            AssertEqualFloat(1f, resolved.A);
            QualityColor fallback = QualityColorRules.Resolve(42, false, hostile);
            QualityColor dynamic42 = QualityColorRules.Default(42);
            QualityColor legendary = QualityColorRules.Default(QualityColorRules.Legendary);
            AssertEqualFloat(dynamic42.R, fallback.R);
            AssertEqualFloat(dynamic42.G, fallback.G);
            AssertEqualFloat(dynamic42.B, fallback.B);
            AssertEqualFloat(1f, fallback.A);
            Assert(!(Math.Abs(dynamic42.R - legendary.R) < 0.001f
                    && Math.Abs(dynamic42.G - legendary.G) < 0.001f
                    && Math.Abs(dynamic42.B - legendary.B) < 0.001f),
                "dynamic fallback is not clamped to Legendary");
            QualityColor fallbackLow = QualityColorRules.Resolve(-8, false, hostile);
            AssertEqualFloat(QualityColorRules.Default(QualityColorRules.Awful).R,
                fallbackLow.R);

            AssertEqual("#FF8000", QualityColorRules.ToHex(
                new QualityColor(1f, 0.5f, 0f, 1f)));
            QualityColor parsed;
            Assert(QualityColorRules.TryParseHex("#ff8000", out parsed),
                "hex parser accepts lowercase #RRGGBB");
            AssertEqualFloat(1f, parsed.R);
            AssertEqualFloat(128f / 255f, parsed.G);
            AssertEqualFloat(0f, parsed.B);
            AssertEqualFloat(1f, parsed.A);
            Assert(QualityColorRules.TryParseHex("FF8000", out parsed),
                "hex parser accepts RRGGBB without #");
            Assert(!QualityColorRules.TryParseHex("#FF80", out parsed),
                "hex parser rejects short input");
            Assert(!QualityColorRules.TryParseHex("nope", out parsed),
                "hex parser rejects non-hex input");
            Assert(!QualityColorRules.TryParseHex(null, out parsed),
                "hex parser rejects null input");
        }

        private static void TestQualityColorSettingsAndUiWiring()
        {
            string root = FindRepoRoot();
            string settings = File.ReadAllText(Path.Combine(root, "Source", "Config",
                "OrderedWorkSettings.cs"));
            Assert(settings.IndexOf("List<QualityColorEntry> qualityColors",
                    StringComparison.Ordinal) >= 0,
                "settings stor quality color overrides");
            Assert(settings.IndexOf("Scribe_Collections.Look(ref qualityColors, \"qualityColors\", LookMode.Deep)",
                    StringComparison.Ordinal) >= 0,
                "quality color overrides use the qualityColors Scribe key");
            Assert(settings.IndexOf("class QualityColorEntry : IExposable",
                    StringComparison.Ordinal) >= 0,
                "quality color entry is exposable");
            Assert(settings.IndexOf("QualityColorRules.ClampQuality",
                    StringComparison.Ordinal) >= 0,
                "quality color entries clamp quality slots on load");
            Assert(settings.IndexOf("QualityColorRules.Clamp01",
                    StringComparison.Ordinal) >= 0,
                "quality color entries clamp rgb on load");
            Assert(settings.IndexOf("if (qualityColors == null) qualityColors = new List<QualityColorEntry>();",
                    StringComparison.Ordinal) >= 0,
                "quality color overrides normalize a null list on load");
            Assert(settings.IndexOf("MaxQuality", StringComparison.Ordinal) < 0,
                "quality color load/storage no longer caps slots at the enum maximum");

            string registry = File.ReadAllText(Path.Combine(root, "Source", "UI", "Layout",
                "QualityColorRegistry.cs"));
            Assert(registry.IndexOf("Invalidate()", StringComparison.Ordinal) >= 0,
                "quality color registry exposes Invalidate for config saves");
            Assert(registry.IndexOf("GetColor(QualityCategory", StringComparison.Ordinal) >= 0,
                "quality color registry resolves QualityCategory colors");
            Assert(registry.IndexOf("GetColor(int quality)", StringComparison.Ordinal) >= 0,
                "quality color registry resolves arbitrary non-negative quality slots");
            Assert(registry.IndexOf("TryGetColor(Thing? thing, out Color color)",
                    StringComparison.Ordinal) >= 0,
                "quality color registry resolves Thing quality colors");
            foreach (string member in new[]
            {
                "SetOverride(int quality, Color color)",
                "ClearOverride(int quality)",
                "ClearAllOverrides()",
                "HasOverride(int quality)",
                "HasAnyOverride",
                "SaveToSettings()"
            })
            {
                Assert(registry.IndexOf(member, StringComparison.Ordinal) >= 0,
                    "quality color registry exposes " + member);
            }
            Assert(registry.IndexOf("settings.qualityColors", StringComparison.Ordinal) >= 0,
                "quality color registry persists overrides to settings.qualityColors");
            Assert(registry.IndexOf("MaxQuality", StringComparison.Ordinal) < 0,
                "quality color registry accepts arbitrary non-negative slots");
            Assert(registry.IndexOf("Pawn", StringComparison.Ordinal) < 0
                    && registry.IndexOf("System.IO", StringComparison.Ordinal) < 0,
                "quality color registry has no pawn or disk cache");

            string qualityUi = File.ReadAllText(Path.Combine(root, "Source", "UI", "Layout",
                "QualityUi.cs"));
            Assert(qualityUi.IndexOf("CardBackground(Thing? thing)",
                    StringComparison.Ordinal) >= 0,
                "quality UI provides default card background lookup");
            Assert(qualityUi.IndexOf("CardBackground(Color baseColor, Thing? thing)",
                    StringComparison.Ordinal) >= 0,
                "quality UI blends quality tint into a base background");
            Assert(qualityUi.IndexOf("TryGetQuality", StringComparison.Ordinal) >= 0
                    && qualityUi.IndexOf("QualityColorRegistry.GetColor(quality)",
                        StringComparison.Ordinal) >= 0,
                "quality card backgrounds resolve the live quality color");
            Assert(qualityUi.IndexOf("GUI.color = previousColor",
                    StringComparison.Ordinal) >= 0
                    && qualityUi.IndexOf("Text.Font = previousFont",
                        StringComparison.Ordinal) >= 0,
                "quality label drawing restores GUI.color and Text.Font");
            Assert(qualityUi.IndexOf("DrawDot", StringComparison.Ordinal) < 0
                    && qualityUi.IndexOf("DrawBadge", StringComparison.Ordinal) < 0
                    && qualityUi.IndexOf("DotReserve", StringComparison.Ordinal) < 0,
                "dead quality dot/badge helpers and reserves are removed");

            string[] appliedFiles =
            {
                Path.Combine(root, "Source", "UI", "Dialogs",
                    "Dialog_WorkControlDetails.Equipment.Pawn.Worn.cs"),
                Path.Combine(root, "Source", "UI", "Dialogs",
                    "Dialog_WorkControlDetails.Equipment.Pawn.Weapons.cs"),
                Path.Combine(root, "Source", "UI", "Dialogs",
                    "Dialog_WorkControlDetails.Equipment.Pawn.Addable.View.cs"),
                Path.Combine(root, "Source", "UI", "Dialogs",
                    "Dialog_WorkControlDetails.Equipment.Pawn.Inventory.cs")
            };
            foreach (string file in appliedFiles)
            {
                string text = File.ReadAllText(file);
                Assert(text.IndexOf("QualityUi.CardBackground", StringComparison.Ordinal) >= 0,
                    "quality card background is applied in " + file);
                Assert(text.IndexOf("QualityUi.DrawDot", StringComparison.Ordinal) < 0
                        && text.IndexOf("QualityUi.DrawBadge", StringComparison.Ordinal) < 0
                        && text.IndexOf("DotReserve", StringComparison.Ordinal) < 0,
                    "quality dot/badge draws are removed from " + file);
            }
            string metadata = File.ReadAllText(Path.Combine(root, "Source", "UI",
                "Equipment", "EquipmentMetadataPanel.cs"));
            Assert(metadata.IndexOf("QualityColorRegistry.GetColor(line.Quality.Value)",
                    StringComparison.Ordinal) >= 0,
                "metadata quality value keeps its colored quality label");
            Assert(metadata.IndexOf("QualityUi.DrawDot", StringComparison.Ordinal) < 0
                    && metadata.IndexOf("QualityUi.DrawBadge", StringComparison.Ordinal) < 0,
                "metadata preview no longer draws a quality dot");

            string settingsTabs = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.SettingsTabs.cs"));
            Assert(settingsTabs.IndexOf("EquipmentQualityColorsSection = \"equipment-quality-colors\"",
                    StringComparison.Ordinal) >= 0,
                "Equipment tab section list includes the quality colors section key");
            foreach (string wiring in new[]
            {
                "SettingsTabs.EquipmentQualityColorsSection",
                "DrawQualityColorsSection(list)",
                "QualityColorRules.MergeSlots",
                "QualityUtility.GetLabel",
                "QualityColorRegistry.SetOverride",
                "QualityColorRegistry.ClearAllOverrides",
                "QualityColorRegistry.HasAnyOverride",
                "new Dialog_ColorWheelPicker(current",
                "QualityColorSwatchTip",
                "ResetQualityColors",
                "EquipmentQualityColorsDisabled"
            })
            {
                Assert(settingsTabs.IndexOf(wiring, StringComparison.Ordinal) >= 0,
                    "Equipment tab quality colors section wires " + wiring);
            }

            Assert(settingsTabs.IndexOf("QualityColorRegistry.ClearOverride",
                    StringComparison.Ordinal) < 0,
                "quality swatches no longer reset a single slot on right-click");

            string[] qualityKeys =
            {
                "OrderedWork.Config.General.EquipmentQualityColorsSection",
                "OrderedWork.Config.General.EquipmentQualityColorsInfo",
                "OrderedWork.Config.General.EquipmentQualityColorsDisabled",
                "OrderedWork.Config.General.QualityColorSlot",
                "OrderedWork.Config.General.QualityColorSwatchTip",
                "OrderedWork.Config.General.ResetQualityColors",
                "OrderedWork.Config.General.ResetQualityColorsTip"
            };
            foreach (string language in new[] { "English", "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.Config.xml"));
                foreach (string key in qualityKeys)
                {
                    Assert(loc.IndexOf("<" + key + ">", StringComparison.Ordinal) >= 0,
                        "localization " + language + " defines " + key);
                }
            }
        }

        private static void TestSkillTintSettingsAndUiWiring()
        {
            string root = FindRepoRoot();
            string settings = File.ReadAllText(Path.Combine(root, "Source", "Config",
                "OrderedWorkSettings.cs"));
            Assert(settings.IndexOf("List<SkillTintColorEntry> skillTintColors",
                    StringComparison.Ordinal) >= 0,
                "settings store skill tint color overrides");
            Assert(settings.IndexOf("Scribe_Collections.Look(ref skillTintColors, \"skillTintColors\", LookMode.Deep)",
                    StringComparison.Ordinal) >= 0,
                "skill tint overrides use the skillTintColors Scribe key");
            Assert(settings.IndexOf("class SkillTintColorEntry : IExposable",
                    StringComparison.Ordinal) >= 0,
                "skill tint color entry is exposable");
            Assert(settings.IndexOf("SkillTintRules.ClampStop",
                    StringComparison.Ordinal) >= 0,
                "skill tint entries clamp stops on load");
            Assert(settings.IndexOf("SkillTintRules.Clamp01",
                    StringComparison.Ordinal) >= 0,
                "skill tint entries clamp rgb on load");

            string tintRegistry = File.ReadAllText(Path.Combine(root, "Source", "UI",
                "Layout", "WorkTypeTintRegistry.cs"));
            Assert(tintRegistry.IndexOf("Invalidate()", StringComparison.Ordinal) >= 0,
                "skill tint registry exposes Invalidate");
            Assert(tintRegistry.IndexOf("SetOverride(int stop, Color color)",
                    StringComparison.Ordinal) >= 0,
                "skill tint registry persists stop overrides");
            Assert(tintRegistry.IndexOf("ClearOverride(int stop)",
                    StringComparison.Ordinal) >= 0,
                "skill tint registry resets a single stop");
            Assert(tintRegistry.IndexOf("ClearAllOverrides()",
                    StringComparison.Ordinal) >= 0,
                "skill tint registry resets every stop");
            Assert(tintRegistry.IndexOf("Evaluate(int level, int maxLevel, int passion",
                    StringComparison.Ordinal) >= 0,
                "skill tint registry evaluates level and passion through the palette");
            Assert(tintRegistry.IndexOf("Pawn", StringComparison.Ordinal) < 0
                    && tintRegistry.IndexOf("System.IO", StringComparison.Ordinal) < 0,
                "skill tint registry has no pawn or disk cache");

            string workTypeRegistry = File.ReadAllText(Path.Combine(root, "Source", "UI",
                "Palette", "WorkTypeColorRegistry.cs"));
            foreach (string member in new[]
            {
                "ClearOverride(string defName)",
                "ClearAllOverrides()",
                "HasAnyOverride",
                "Invalidate()"
            })
            {
                Assert(workTypeRegistry.IndexOf(member, StringComparison.Ordinal) >= 0,
                    "worktype color registry exposes " + member);
            }

            string colorRules = File.ReadAllText(Path.Combine(root, "Source", "UI", "Shared",
                "WorkTypeColorRules.cs"));
            Assert(colorRules.IndexOf("WorkTypeTintRegistry.Evaluate(",
                    StringComparison.Ordinal) >= 0,
                "worktype border color evaluation reads the live tint registry");
            Assert(colorRules.IndexOf("UiColors.Overcap", StringComparison.Ordinal) < 0,
                "worktype border colors no longer bypass the tint palette");
            string uiColors = File.ReadAllText(Path.Combine(root, "Source", "UI", "Layout",
                "UiColors.cs"));
            Assert(uiColors.IndexOf("Overcap", StringComparison.Ordinal) < 0,
                "the replaced hardcoded overcap color constant is removed");

            string picker = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_ColorWheelPicker.cs"));
            Assert(picker.IndexOf("class Dialog_ColorWheelPicker : Dialog_ColorPickerBase",
                    StringComparison.Ordinal) >= 0,
                "shared color wheel picker reuses vanilla Dialog_ColorPickerBase");
            Assert(picker.IndexOf("PickableColors => pickableColors",
                    StringComparison.Ordinal) >= 0,
                "shared picker keeps the configured palette");
            Assert(picker.IndexOf("ForcedColorValue => -1f", StringComparison.Ordinal) >= 0
                    && picker.IndexOf("ShowColorTemperatureBar => false",
                        StringComparison.Ordinal) >= 0
                    && picker.IndexOf("new Color(saved.r, saved.g, saved.b, 1f)",
                        StringComparison.Ordinal) >= 0,
                "shared picker keeps opaque colors and the wheel behavior");
            string zoneList = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_ZoneManager.List.cs"));
            Assert(zoneList.IndexOf("new Dialog_ColorWheelPicker(initial",
                    StringComparison.Ordinal) >= 0,
                "area color uses the shared color wheel picker");
            Assert(zoneList.IndexOf("Dialog_ZoneColorPicker",
                    StringComparison.Ordinal) < 0,
                "the duplicate zone picker class is removed");

            string rulesPanel = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "Panels", "WorkOrderRulesPanel.cs"));
            Assert(rulesPanel.IndexOf("WorkTypeColorRegistry.GetColor(type)",
                    StringComparison.Ordinal) >= 0,
                "WorkType rows show the live WorkType color swatch");
            Assert(rulesPanel.IndexOf("new Dialog_ColorWheelPicker(current",
                    StringComparison.Ordinal) >= 0,
                "WorkType swatch opens the shared color wheel");
            Assert(rulesPanel.IndexOf("WorkTypeColorRegistry.SetOverride",
                    StringComparison.Ordinal) >= 0,
                "WorkType swatch persists the picked color");
            Assert(rulesPanel.IndexOf("WorkTypeColorRegistry.ClearOverride",
                    StringComparison.Ordinal) < 0,
                "WorkType swatches no longer reset a single color on right-click");
            Assert(rulesPanel.IndexOf("WorkTypeColorSwatchTip",
                    StringComparison.Ordinal) >= 0,
                "WorkType swatch tooltip explains the color action");
            Assert(rulesPanel.IndexOf("RowSwatchRect(row)", StringComparison.Ordinal) >= 0
                    && rulesPanel.IndexOf("HandleReorderRowInput(1", StringComparison.Ordinal) >= 0,
                "WorkType swatch keeps the reorder row layout and drag handle");

            string rulesTab = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.RulesTab.cs"));
            foreach (string wiring in new[]
            {
                "SettingsTabs.SkillTintColorsSection",
                "WorkTypeTintRegistry.SetOverride",
                "WorkTypeTintRegistry.ClearAllOverrides",
                "new Dialog_ColorWheelPicker(current",
                "ResetSkillTintColors",
                "SkillTintSwatchTip"
            })
            {
                Assert(rulesTab.IndexOf(wiring, StringComparison.Ordinal) >= 0,
                    "WorkType tab color section wires " + wiring);
            }

            string settingsTabs = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.SettingsTabs.cs"));
            Assert(settingsTabs.IndexOf("SkillTintColorsSection = \"skill-capacity-colors\"",
                    StringComparison.Ordinal) >= 0,
                "WorkType section list includes the skill capacity colors section key");

            string mod = File.ReadAllText(Path.Combine(root, "Source", "OrderedWorkMod.cs"));
            foreach (string reset in new[]
            {
                "Settings.workTypeColors.Clear();",
                "Settings.skillTintColors.Clear();",
                "Settings.qualityColors.Clear();",
                "WorkTypeColorRegistry.Invalidate();",
                "WorkTypeTintRegistry.Invalidate();",
                "QualityColorRegistry.Invalidate();"
            })
            {
                Assert(mod.IndexOf(reset, StringComparison.Ordinal) >= 0,
                    "whole-mod reset covers " + reset);
            }

            string[] newKeys =
            {
                "OrderedWork.Config.Rules.WorkTypeColorSwatchTip",
                "OrderedWork.Config.Rules.ResetWorkTypeColors",
                "OrderedWork.Config.Rules.ResetWorkTypeColorsTip",
                "OrderedWork.Config.Rules.SkillTintSection",
                "OrderedWork.Config.Rules.SkillTintInfo",
                "OrderedWork.Config.Rules.SkillTintLowest",
                "OrderedWork.Config.Rules.SkillTintLow",
                "OrderedWork.Config.Rules.SkillTintMid",
                "OrderedWork.Config.Rules.SkillTintHigh",
                "OrderedWork.Config.Rules.SkillTintAboveCap",
                "OrderedWork.Config.Rules.SkillTintSwatchTip",
                "OrderedWork.Config.Rules.ResetSkillTintColors",
                "OrderedWork.Config.Rules.ResetSkillTintColorsTip"
            };
            foreach (string language in new[] { "English", "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.Config.xml"));
                foreach (string key in newKeys)
                {
                    Assert(loc.IndexOf("<" + key + ">", StringComparison.Ordinal) >= 0,
                        "localization " + language + " defines " + key);
                }
            }
        }

        private static void TestQualityColorSlotLabelGuard()
        {
            string root = FindRepoRoot();
            string settingsTabs = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.SettingsTabs.cs"));
            Assert(settingsTabs.IndexOf("Enum.IsDefined(typeof(QualityCategory), slot)",
                    StringComparison.Ordinal) < 0,
                "quality slot labels must not call Enum.IsDefined with an int against byte-backed QualityCategory");
            Assert(settingsTabs.IndexOf("KnownQualitySlotLookup.Contains(slot)",
                    StringComparison.Ordinal) >= 0,
                "quality slot labels check a precomputed known-slot lookup");
            Assert(settingsTabs.IndexOf("Enum.GetValues(typeof(QualityCategory))",
                    StringComparison.Ordinal) >= 0,
                "the known-slot lookup is built from the QualityCategory values");
            Assert(settingsTabs.IndexOf("QualityUtility.GetLabel((QualityCategory)slot)",
                    StringComparison.Ordinal) >= 0,
                "known quality slots still use the localized vanilla quality label");
            Assert(settingsTabs.IndexOf("OrderedWork.Config.General.QualityColorSlot",
                    StringComparison.Ordinal) >= 0,
                "dynamic extra slots still use the localized Quality {0} label");
        }

        private static void TestWorkTypeResetActionRowGuard()
        {
            string root = FindRepoRoot();
            string rulesPanel = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "Panels", "WorkOrderRulesPanel.cs"));
            foreach (string wiring in new[]
            {
                "WorkTypeColorRegistry.HasAnyOverride",
                "WorkTypeColorRegistry.ClearAllOverrides",
                "OrderedWork.Config.Rules.ResetWorkTypeColors",
                "OrderedWork.Config.Rules.ResetWorkTypeColorsTip",
                "UiPresetDialog.DrawActionRow"
            })
            {
                Assert(rulesPanel.IndexOf(wiring, StringComparison.Ordinal) >= 0,
                    "WorkOrderRulesPanel action row wires " + wiring);
            }
            Assert(rulesPanel.IndexOf("WorkTypeColorRegistry.ClearOverride",
                    StringComparison.Ordinal) < 0,
                "WorkType swatches no longer reset a single color on right-click");

            string rulesTab = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.RulesTab.cs"));
            Assert(rulesTab.IndexOf("ResetWorkTypeColors", StringComparison.Ordinal) < 0,
                "the WorkType tab no longer draws a standalone reset row");
            Assert(rulesTab.IndexOf("WorkTypeColorRegistry.ClearAllOverrides",
                    StringComparison.Ordinal) < 0,
                "the WorkType reset action moved into the rules panel action row");
        }

        private static void TestColorSwatchRightClickGuard()
        {
            string root = FindRepoRoot();
            string settingsTabs = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.SettingsTabs.cs"));
            Assert(settingsTabs.IndexOf("QualityColorRegistry.ClearOverride",
                    StringComparison.Ordinal) < 0,
                "quality swatches no longer reset on right-click");
            Assert(settingsTabs.IndexOf("OpenQualityColorPicker(slot)",
                    StringComparison.Ordinal) >= 0,
                "quality swatches still open the shared color wheel picker");

            string rulesTab = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.RulesTab.cs"));
            Assert(rulesTab.IndexOf("WorkTypeTintRegistry.ClearOverride",
                    StringComparison.Ordinal) < 0,
                "skill tint swatches no longer reset on right-click");
            Assert(rulesTab.IndexOf("OpenSkillTintColorPicker(stop)",
                    StringComparison.Ordinal) >= 0,
                "skill tint swatches still open the shared color wheel picker");

            string rulesPanel = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "Panels", "WorkOrderRulesPanel.cs"));
            Assert(rulesPanel.IndexOf("WorkTypeColorRegistry.ClearOverride",
                    StringComparison.Ordinal) < 0,
                "WorkType swatches no longer reset on right-click");
            Assert(rulesPanel.IndexOf("OpenColorPicker(type)",
                    StringComparison.Ordinal) >= 0,
                "WorkType swatches still open the shared color wheel picker");

            string[] keys =
            {
                "OrderedWork.Config.Rules.WorkTypeColorSwatchTip",
                "OrderedWork.Config.Rules.SkillTintInfo",
                "OrderedWork.Config.Rules.SkillTintSwatchTip",
                "OrderedWork.Config.General.EquipmentQualityColorsInfo",
                "OrderedWork.Config.General.QualityColorSwatchTip"
            };
            foreach (string language in new[] { "English", "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.Config.xml"));
                foreach (string key in keys)
                {
                    int start = loc.IndexOf("<" + key + ">", StringComparison.Ordinal);
                    Assert(start >= 0, "localization " + language + " defines " + key);
                    int end = loc.IndexOf("</" + key + ">", start, StringComparison.Ordinal);
                    Assert(end > start, "localization " + language + " closes " + key);
                    string value = loc.Substring(start, end - start);
                    Assert(value.IndexOf("right-click", StringComparison.OrdinalIgnoreCase) < 0
                            && value.IndexOf("clic derecho", StringComparison.OrdinalIgnoreCase) < 0,
                        "localization " + language + " " + key + " no longer mentions right-click reset");
                }
            }
        }

        private static void TestPawnCellQualityBackground()
        {
            string root = FindRepoRoot();
            string cells = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.Equipment.Pawn.Cells.cs"));
            Assert(cells.IndexOf("QualityUi.CardBackground(UiColors.Card, shown)",
                    StringComparison.Ordinal) >= 0,
                "covered pawn cells use the worn piece quality-tinted card background");
            Assert(cells.IndexOf("UiColors.PreviewFill", StringComparison.Ordinal) < 0,
                "covered pawn cells no longer use the green preview fill");
            Assert(cells.IndexOf("UiColors.PreviewWarningFill", StringComparison.Ordinal) >= 0,
                "reserved pawn cells keep the yellow warning fill");
            Assert(cells.IndexOf(": UiColors.Card;", StringComparison.Ordinal) >= 0,
                "empty pawn cells keep the default card fill");
            Assert(cells.IndexOf("Green: covered", StringComparison.Ordinal) < 0,
                "cell legend fallback no longer describes a green covered cell");

            string[] keys = { "OrderedWork.Equipment.CellsLegendWorn" };
            foreach (string language in new[] { "English", "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.xml"));
                foreach (string key in keys)
                {
                    int start = loc.IndexOf("<" + key + ">", StringComparison.Ordinal);
                    Assert(start >= 0, "localization " + language + " defines " + key);
                    int end = loc.IndexOf("</" + key + ">", start, StringComparison.Ordinal);
                    Assert(end > start, "localization " + language + " closes " + key);
                    string value = loc.Substring(start, end - start);
                    Assert(value.IndexOf("Green:", StringComparison.OrdinalIgnoreCase) < 0
                            && value.IndexOf("Verde:", StringComparison.OrdinalIgnoreCase) < 0,
                        "localization " + language + " cell legend no longer says green covered");
                    Assert(value.IndexOf("L:", StringComparison.Ordinal) >= 0,
                        "localization " + language + " cell legend keeps the L forced marker");
                    Assert(language == "English"
                            ? value.IndexOf("Quality color:", StringComparison.Ordinal) >= 0
                                && value.IndexOf("Yellow:", StringComparison.Ordinal) >= 0
                                && value.IndexOf("Gray/default:", StringComparison.Ordinal) >= 0
                            : value.IndexOf("Color de calidad:", StringComparison.Ordinal) >= 0
                                && value.IndexOf("Amarillo:", StringComparison.Ordinal) >= 0
                                && value.IndexOf("Gris/default:", StringComparison.Ordinal) >= 0,
                        "localization " + language + " cell legend describes quality color, yellow and default cells");
                }
            }
        }

        private static SnapshotEnvelope SnapshotEnvelopeWith(params SnapshotObject[] objects)
        {
            return new SnapshotEnvelope
            {
                ExportedUtc = "2026-12-24T12:00:00.0000000Z",
                Objects = objects == null
                    ? new List<SnapshotObject>()
                    : objects.ToList()
            };
        }

        private static void TestSnapshotEnvelopeValidation()
        {
            SnapshotEnvelope defaults = new SnapshotEnvelope();
            AssertEqual("orderedwork.snapshot", defaults.Format);
            AssertEqual(1, defaults.SchemaVersion);
            Assert(defaults.Objects != null, "envelope initializes its objects list");

            SnapshotValidationResult missingObjects = EquipmentSetSnapshotRules.Validate(
                new SnapshotEnvelope { Objects = null });
            Assert(missingObjects.IsValid, "missing/null objects are safe");
            AssertEqual(0, missingObjects.Sets.Count);

            EquipmentSet set = new EquipmentSet
            {
                Id = "imported",
                Name = "Coat",
                Cells = new List<CellRule> { Rule(TorsoShell(), "KnownCoat") },
                Inventory = new List<InventoryGroup> { Group("potion", 1, false, "KnownPotion") }
            };
            SnapshotValidationResult valid = EquipmentSetSnapshotRules.Validate(SnapshotEnvelopeWith(
                new SnapshotObject { Data = set }));
            Assert(valid.IsValid, "valid equipmentSet envelope accepted");
            AssertEqual(1, valid.Sets.Count);
            AssertEqual("imported", valid.Sets[0].Id);
            AssertEqual("Coat", valid.Sets[0].Name);
            Assert(!ReferenceEquals(set, valid.Sets[0]), "validation returns a cloned set");

            Assert(!EquipmentSetSnapshotRules.Validate(new SnapshotEnvelope { Format = "other" }).IsValid,
                "wrong envelope format rejected");
            Assert(!EquipmentSetSnapshotRules.Validate(new SnapshotEnvelope { SchemaVersion = 0 }).IsValid,
                "non-positive envelope schema rejected");

            SnapshotValidationResult wrongSetSchema = EquipmentSetSnapshotRules.Validate(SnapshotEnvelopeWith(
                new SnapshotObject { SchemaVersion = 2, Data = new EquipmentSet { Id = "old", Name = "Old" } }));
            Assert(!wrongSetSchema.IsValid, "equipmentSet wrong schema rejected");
            AssertEqual(0, wrongSetSchema.Sets.Count);
            Assert(wrongSetSchema.Errors.Any(error => error.Code == SnapshotCode.UnsupportedEquipmentSetSchema),
                "equipmentSet schema error is reported");

            SnapshotValidationResult nullEntry = EquipmentSetSnapshotRules.Validate(new SnapshotEnvelope
            {
                Objects = new List<SnapshotObject> { null }
            });
            Assert(nullEntry.IsValid, "null object entry is tolerated");
            AssertEqual(0, nullEntry.Sets.Count);

            SnapshotValidationResult missingData = EquipmentSetSnapshotRules.Validate(SnapshotEnvelopeWith(
                new SnapshotObject { Data = null }));
            Assert(!missingData.IsValid, "equipmentSet without data is invalid");
            Assert(missingData.Errors.Any(error => error.Code == SnapshotCode.MissingObjectData),
                "missing object data is reported");
        }

        private static void TestSnapshotFutureSchemaRejected()
        {
            SnapshotEnvelope future = SnapshotEnvelopeWith(new SnapshotObject
            {
                Data = new EquipmentSet { Id = "future", Name = "Future" }
            });
            future.SchemaVersion = SnapshotEnvelope.CurrentSchemaVersion + 1;
            List<EquipmentSet> targets = new List<EquipmentSet>
            {
                new EquipmentSet { Id = "target", Name = "Target" }
            };

            SnapshotValidationResult validation = EquipmentSetSnapshotRules.Validate(future);
            Assert(!validation.IsValid, "future envelope schema rejected");
            AssertEqual(0, validation.Sets.Count);
            Assert(validation.Errors.Any(error => error.Code == SnapshotCode.FutureSchema),
                "future schema error is reported");

            SnapshotPlan plan = EquipmentSetSnapshotRules.BuildImportPlan(
                future, targets, "Fallback", () => "fresh");
            Assert(!plan.IsValid, "future schema plan is invalid");
            AssertEqual(0, plan.Operations.Count);
            Assert(plan.Errors.Any(error => error.Code == SnapshotCode.FutureSchema),
                "future schema plan preserves the error");
            AssertEqual("Target", targets[0].Name);
        }

        private static void TestSnapshotUnknownKindWarning()
        {
            SnapshotEnvelope mixed = SnapshotEnvelopeWith(
                new SnapshotObject
                {
                    Kind = "schedulePreset",
                    SchemaVersion = 2,
                    Data = new EquipmentSet { Id = "ignored", Name = "Ignored" }
                },
                new SnapshotObject
                {
                    Data = new EquipmentSet { Id = "set", Name = "Coat" }
                });

            SnapshotValidationResult validation = EquipmentSetSnapshotRules.Validate(mixed);
            Assert(validation.IsValid, "unknown kind does not invalidate the envelope");
            AssertEqual(1, validation.Sets.Count);
            Assert(validation.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.UnknownObjectKind
                    && warning.Kind == "schedulePreset"),
                "unknown kind is warned with its kind");

            SnapshotValidationResult onlyUnknown = EquipmentSetSnapshotRules.Validate(SnapshotEnvelopeWith(
                new SnapshotObject { Kind = "ruleBlock", SchemaVersion = 1, Data = null }));
            Assert(onlyUnknown.IsValid, "unknown-only envelope remains valid");
            AssertEqual(0, onlyUnknown.Sets.Count);
            Assert(onlyUnknown.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.UnknownObjectKind && warning.Kind == "ruleBlock"),
                "unknown-only object warns");

            SnapshotPlan plan = EquipmentSetSnapshotRules.BuildImportPlan(
                mixed, new List<EquipmentSet>(), "Fallback", () => "fresh");
            AssertEqual(1, plan.Operations.Count);
            Assert(plan.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.UnknownObjectKind),
                "unknown kind warning is preserved in the plan");
        }

        private static void TestSnapshotUnknownDefsWarnedAndKept()
        {
            EquipmentSet source = new EquipmentSet
            {
                Id = "source",
                Name = "Unknown gear",
                WorkTypeDefName = "MissingModWork",
                Cells = new List<CellRule> { Rule(TorsoShell(), "KnownCoat", "MissingModCoat") },
                Inventory = new List<InventoryGroup>
                {
                    Group("potion", 2, false, "MissingModPotion", "KnownPotion")
                }
            };
            SnapshotEnvelope envelope = SnapshotEnvelopeWith(new SnapshotObject { Data = source });
            IReadOnlyCollection<string> known = new[] { "KnownCoat", "KnownPotion" };

            SnapshotValidationResult validation = EquipmentSetSnapshotRules.Validate(envelope, known);
            Assert(validation.IsValid, "envelope with unknown defs stays valid");
            AssertEqual(1, validation.Sets.Count);
            EquipmentSet kept = validation.Sets[0];
            Assert(kept.Cells.Any(rule => rule.Cell == TorsoShell()
                    && rule.Alternatives.Any(alternative => alternative.DefName == "MissingModCoat")),
                "unknown cell defName is kept");
            Assert(kept.Inventory.Any(group => group.Id == "potion"
                    && group.Alternatives.Any(alternative => alternative.DefName == "MissingModPotion")),
                "unknown inventory defName is kept");
            Assert(kept.ExecutionOrder.Any(entry => entry.Kind == EquipmentEntryKind.ApparelCell
                    && entry.Cell == TorsoShell()),
                "unknown cell keeps its execution order entry");
            Assert(validation.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.MissingDef && warning.DefName == "MissingModCoat"),
                "missing cell def is warned by defName");
            Assert(validation.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.MissingDef && warning.DefName == "MissingModPotion"),
                "missing inventory def is warned by defName");
            Assert(validation.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.MissingDef && warning.DefName == "MissingModWork"),
                "missing WorkType def is warned by defName");
            Assert(!validation.Warnings.Any(warning => warning.DefName == "KnownCoat"
                    || warning.DefName == "KnownPotion"),
                "known defs are not warned");

            SnapshotValidationResult predicate = EquipmentSetSnapshotRules.Validate(
                envelope, defName => defName == "KnownCoat" || defName == "KnownPotion");
            Assert(predicate.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.MissingDef && warning.DefName == "MissingModCoat"),
                "predicate overload reports unknown defs");

            SnapshotPlan plan = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, new List<EquipmentSet>(), "Fallback", () => "fresh", knownDefNames: known);
            AssertEqual(1, plan.Operations.Count);
            EquipmentSet copy = plan.Operations[0].Set;
            Assert(copy.Cells[0].Alternatives.Any(alternative => alternative.DefName == "MissingModCoat"),
                "copy keeps unknown cell defName");
            Assert(copy.Inventory[0].Alternatives.Any(alternative => alternative.DefName == "MissingModPotion"),
                "copy keeps unknown inventory defName");
            Assert(plan.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.MissingDef && warning.DefName == "MissingModCoat"),
                "plan preserves unknown def warnings");
            AssertEqual(0, source.ExecutionOrder.Count);
        }

        private static void TestSnapshotNormalizationSafety()
        {
            EquipmentSet messy = new EquipmentSet
            {
                Id = "messy",
                Name = "  Messy  ",
                Cells = new List<CellRule>
                {
                    new CellRule
                    {
                        Cell = TorsoShell(),
                        Alternatives = new List<CellAlternative>
                        {
                            new CellAlternative { DefName = "Coat", Priority = 1 },
                            new CellAlternative { DefName = " Coat ", Priority = 0 },
                            new CellAlternative { DefName = "Coat", Priority = 2 },
                            new CellAlternative { DefName = " ", Priority = 0 },
                            null
                        }
                    },
                    new CellRule
                    {
                        Cell = TorsoShell(),
                        Alternatives = new List<CellAlternative>
                        {
                            new CellAlternative { DefName = "Coat", Priority = 0 }
                        }
                    },
                    new CellRule
                    {
                        Cell = default,
                        Alternatives = new List<CellAlternative>
                        {
                            new CellAlternative { DefName = "Coat", Priority = 0 }
                        }
                    }
                },
                Inventory = new List<InventoryGroup>
                {
                    new InventoryGroup
                    {
                        Id = "potion",
                        Count = 2,
                        Alternatives = new List<InventoryAlternative>
                        {
                            new InventoryAlternative { DefName = "Potion" },
                            new InventoryAlternative { DefName = " Potion " },
                            new InventoryAlternative { DefName = "" }
                        }
                    },
                    new InventoryGroup
                    {
                        Id = "empty",
                        Alternatives = new List<InventoryAlternative>
                        {
                            new InventoryAlternative { DefName = " " }
                        }
                    }
                },
                ExecutionOrder = new List<EquipmentEntry>
                {
                    new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "potion" },
                    new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "potion" }
                }
            };
            SnapshotEnvelope envelope = SnapshotEnvelopeWith(new SnapshotObject { Data = messy });

            SnapshotValidationResult result = EquipmentSetSnapshotRules.Validate(envelope);
            Assert(result.IsValid, "messy set still validates");
            AssertEqual(1, result.Sets.Count);
            EquipmentSet normalized = result.Sets[0];
            AssertEqual("Messy", normalized.Name);
            AssertEqual(1, normalized.Cells.Count);
            AssertEqual(1, normalized.Cells[0].Alternatives.Count);
            AssertEqual("Coat", normalized.Cells[0].Alternatives[0].DefName);
            AssertEqual(1, normalized.Inventory.Count);
            AssertEqual("potion", normalized.Inventory[0].Id);
            AssertEqual(1, normalized.Inventory[0].Alternatives.Count);
            AssertEqual("Potion", normalized.Inventory[0].Alternatives[0].DefName);
            AssertEqual(2, normalized.ExecutionOrder.Count);
            Assert(normalized.ExecutionOrder.Select(entry => entry.Key).Distinct().Count()
                    == normalized.ExecutionOrder.Count,
                "normalized execution order has no duplicates");
            Assert(result.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.NormalizationDropped && warning.Count > 0),
                "normalization drop count is warned");

            AssertEqual(3, messy.Cells.Count);
            AssertEqual(2, messy.Inventory.Count);
            AssertEqual(2, messy.ExecutionOrder.Count);
            AssertEqual("  Messy  ", messy.Name);
        }

        private static void TestSnapshotCopyPlanFreshGuidAndUniqueName()
        {
            EquipmentSet imported = new EquipmentSet
            {
                Id = "source-id",
                Name = "Coat",
                Role = EquipmentSetRole.Principal,
                Order = 4,
                WorkTypeDefName = "Doctor",
                Cells = new List<CellRule> { Rule(TorsoShell(), "MissingModCoat", "KnownCoat") },
                Inventory = new List<InventoryGroup> { Group("hand", 1, true, "MissingModRifle") },
                ExecutionOrder = new List<EquipmentEntry>
                {
                    new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "hand" }
                }
            };
            SnapshotEnvelope envelope = SnapshotEnvelopeWith(new SnapshotObject { Data = imported });
            List<EquipmentSet> targets = new List<EquipmentSet>
            {
                new EquipmentSet { Id = "t1", Name = "coat (imported)" },
                new EquipmentSet { Id = "t2", Name = "COAT (IMPORTED 2)" }
            };

            SnapshotPlan plan = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, targets, "Fallback", () => "fresh-id");
            Assert(plan.IsValid, "copy plan valid");
            AssertEqual(1, plan.Operations.Count);
            SnapshotOperation operation = plan.Operations[0];
            Assert(operation.Action == SnapshotAction.Copy, "copy plan uses Copy action");
            AssertEqual("fresh-id", operation.FreshId);
            AssertEqual("fresh-id", operation.Set.Id);
            AssertEqual("Coat (Imported 3)", operation.FreshName);
            AssertEqual("Coat (Imported 3)", operation.Set.Name);
            Assert(operation.TargetId == null && operation.TargetName == null,
                "copy has no existing target");
            Assert(!operation.RequiresConfirmation, "copy needs no confirmation");
            AssertSequence(new[] { "MissingModCoat", "KnownCoat" },
                operation.Set.Cells.First(rule => rule.Cell == TorsoShell())
                    .Alternatives.Select(alternative => alternative.DefName));
            AssertEqual("hand", operation.Set.Inventory[0].Id);
            Assert(operation.Set.Inventory[0].EquipInHand, "copy keeps hand mark");
            Assert(operation.Set.ExecutionOrder.Any(entry =>
                    entry.Kind == EquipmentEntryKind.InventoryGroup && entry.GroupId == "hand"),
                "copy keeps internal group execution entry");
            Assert(operation.Set.ExecutionOrder.Any(entry =>
                    entry.Kind == EquipmentEntryKind.ApparelCell && entry.Cell == TorsoShell()),
                "copy keeps normalized cell execution entry");
            Assert(operation.Set.Role == EquipmentSetRole.Principal, "copy keeps role");
            AssertEqual("Doctor", operation.Set.WorkTypeDefName);
            AssertEqual(4, operation.Set.Order);

            SnapshotPlan free = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, new List<EquipmentSet>(), "Fallback", () => "fresh-2");
            AssertEqual("Coat (Imported)", free.Operations[0].FreshName);
            SnapshotPlan defaultGuid = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, new List<EquipmentSet>(), "Fallback");
            string generated = defaultGuid.Operations[0].FreshId;
            Assert(!string.IsNullOrWhiteSpace(generated) && generated != "source-id"
                    && generated.Length == 32,
                "default guid factory produces a fresh 32-char id");

            AssertEqual("source-id", imported.Id);
            AssertEqual("Coat", imported.Name);
            AssertEqual(1, imported.ExecutionOrder.Count);
            AssertEqual("coat (imported)", targets[0].Name);
            AssertEqual("COAT (IMPORTED 2)", targets[1].Name);
        }

        private static void TestSnapshotReplaceContentRequiresConfirmation()
        {
            EquipmentSet target = new EquipmentSet
            {
                Id = "target-id",
                Name = "Existing",
                Role = EquipmentSetRole.Mandatory,
                WorkTypeDefName = "OldWork",
                Cells = new List<CellRule> { Rule(LegsShell(), "OldPants") },
                Inventory = new List<InventoryGroup> { Group("old", 1, false, "OldPotion") }
            };
            EquipmentSet imported = new EquipmentSet
            {
                Id = "source-id",
                Name = "Imported",
                Role = EquipmentSetRole.Principal,
                Order = 2,
                WorkTypeDefName = "Doctor",
                Cells = new List<CellRule> { Rule(TorsoShell(), "MissingModCoat") },
                Inventory = new List<InventoryGroup> { Group("new", 3, true, "KnownRifle") }
            };
            SnapshotEnvelope envelope = SnapshotEnvelopeWith(new SnapshotObject { Data = imported });
            List<EquipmentSet> targets = new List<EquipmentSet> { target };

            SnapshotPlan unconfirmed = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, targets, "Fallback", () => "fresh", confirmReplace: false,
                action: SnapshotAction.ReplaceContent, replaceTarget: target);
            Assert(unconfirmed.IsValid, "unconfirmed replace plan is a valid confirmation preview");
            AssertEqual(1, unconfirmed.Operations.Count);
            SnapshotOperation pending = unconfirmed.Operations[0];
            Assert(pending.Action == SnapshotAction.ReplaceContent, "pending replace keeps the intended action");
            Assert(pending.RequiresConfirmation, "pending replace requires confirmation");
            Assert(pending.Set == null, "pending replace prepares no replacement content");
            AssertEqual("target-id", pending.TargetId);
            AssertEqual("Existing", pending.TargetName);
            Assert(unconfirmed.Warnings.Any(warning =>
                    warning.Code == SnapshotCode.ReplaceConfirmationRequired),
                "pending replace warns confirmation is required");
            AssertEqual("OldPants", target.Cells[0].Alternatives[0].DefName);
            AssertEqual("old", target.Inventory[0].Id);

            SnapshotPlan confirmed = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, targets, "Fallback", () => "fresh", confirmReplace: true,
                action: SnapshotAction.ReplaceContent, replaceTarget: target);
            Assert(confirmed.IsValid, "confirmed replace plan valid");
            AssertEqual(1, confirmed.Operations.Count);
            SnapshotOperation replace = confirmed.Operations[0];
            Assert(replace.Action == SnapshotAction.ReplaceContent, "replace plan uses ReplaceContent");
            Assert(!replace.RequiresConfirmation, "confirmed replace no longer requires confirmation");
            AssertEqual("target-id", replace.TargetId);
            AssertEqual("Existing", replace.TargetName);
            Assert(replace.FreshId == null && replace.FreshName == null,
                "replace keeps the target identity instead of a fresh one");
            Assert(replace.Set != null, "confirmed replace prepares normalized content");
            AssertEqual("target-id", replace.Set.Id);
            AssertEqual("Existing", replace.Set.Name);
            Assert(replace.Set.Role == EquipmentSetRole.Principal, "replace updates role");
            AssertEqual("Doctor", replace.Set.WorkTypeDefName);
            AssertEqual(2, replace.Set.Order);
            Assert(replace.Set.Cells.Any(rule => rule.Cell == TorsoShell()
                    && rule.Alternatives.Any(alternative => alternative.DefName == "MissingModCoat")),
                "replace updates cells including unknown defs");
            Assert(replace.Set.Inventory.Any(group => group.Id == "new" && group.Count == 3
                    && group.EquipInHand), "replace updates inventory");
            Assert(replace.Set.ExecutionOrder.Any(entry =>
                    entry.Kind == EquipmentEntryKind.InventoryGroup && entry.GroupId == "new"),
                "replace updates execution order");
            AssertEqual("OldPants", target.Cells[0].Alternatives[0].DefName);
            AssertEqual("old", target.Inventory[0].Id);

            SnapshotPlan overload = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, target, targets, "Fallback", () => "fresh", confirmReplace: true);
            Assert(overload.IsValid && overload.Operations.Count == 1
                    && overload.Operations[0].Action == SnapshotAction.ReplaceContent,
                "target overload selects ReplaceContent");

            SnapshotPlan noTarget = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, targets, "Fallback", () => "fresh", confirmReplace: true,
                action: SnapshotAction.ReplaceContent, replaceTarget: null);
            Assert(!noTarget.IsValid, "replace without a target is invalid");
            AssertEqual(0, noTarget.Operations.Count);
            Assert(noTarget.Errors.Any(error => error.Code == SnapshotCode.ReplaceTargetRequired),
                "replace without target reports the missing target");

            List<EquipmentSet> duplicates = new List<EquipmentSet>
            {
                new EquipmentSet { Id = "a", Name = "Shared" },
                new EquipmentSet { Id = "b", Name = "Shared" }
            };
            AssertEqual("b", EquipmentSetSnapshotRules.FindTargetById(duplicates, "b").Id);
            AssertEqual("a", EquipmentSetSnapshotRules.FindTargetByName(duplicates, " shared ").Id);
            AssertEqual("a", EquipmentSetSnapshotRules.FindTarget(duplicates, "a").Id);
            Assert(EquipmentSetSnapshotRules.FindTarget(duplicates, "Shared") != null,
                "duplicate names resolve safely");
            Assert(EquipmentSetSnapshotRules.FindTarget(duplicates, "missing") == null,
                "missing target returns null");
            Assert(EquipmentSetSnapshotRules.FindTarget(null, "x") == null,
                "null target list is safe");
        }

        private static void TestSnapshotSkipAndInvalidPayloadNoMutation()
        {
            EquipmentSet imported = new EquipmentSet
            {
                Id = "source-id",
                Name = "Coat",
                Cells = new List<CellRule> { Rule(TorsoShell(), "KnownCoat") },
                Inventory = new List<InventoryGroup> { Group("potion", 1, false, "KnownPotion") }
            };
            EquipmentSet target = new EquipmentSet
            {
                Id = "target-id",
                Name = "Target",
                Cells = new List<CellRule> { Rule(LegsShell(), "OldPants") }
            };
            SnapshotEnvelope envelope = SnapshotEnvelopeWith(new SnapshotObject { Data = imported });
            List<EquipmentSet> targets = new List<EquipmentSet> { target };

            SnapshotPlan skip = EquipmentSetSnapshotRules.BuildImportPlan(
                envelope, targets, "Fallback", () => "fresh", false, SnapshotAction.Skip);
            Assert(skip.IsValid, "Skip plan is valid");
            AssertEqual(0, skip.Operations.Count);
            AssertEqual("Coat", imported.Name);
            AssertEqual("Target", target.Name);

            SnapshotPlan nullPayload = EquipmentSetSnapshotRules.BuildImportPlan(
                null, targets, "Fallback", () => "fresh");
            Assert(!nullPayload.IsValid, "null payload invalid");
            AssertEqual(0, nullPayload.Operations.Count);
            Assert(!EquipmentSetSnapshotRules.Validate(null).IsValid, "null envelope invalid");

            SnapshotPlan future = EquipmentSetSnapshotRules.BuildImportPlan(
                new SnapshotEnvelope { SchemaVersion = 99 }, targets, "Fallback", () => "fresh");
            Assert(!future.IsValid && future.Operations.Count == 0,
                "invalid future payload produces zero operations");

            SnapshotPlan missingData = EquipmentSetSnapshotRules.BuildImportPlan(
                SnapshotEnvelopeWith(new SnapshotObject { Data = null }), targets, "Fallback", () => "fresh");
            Assert(!missingData.IsValid && missingData.Operations.Count == 0,
                "missing object data produces zero operations");

            AssertEqual("source-id", imported.Id);
            AssertEqual("Coat", imported.Name);
            AssertEqual(1, imported.Cells.Count);
            AssertEqual(1, imported.Inventory.Count);
            AssertEqual(0, imported.ExecutionOrder.Count);
            AssertEqual("target-id", target.Id);
            AssertEqual("Target", target.Name);
            AssertEqual(1, target.Cells.Count);
            AssertEqual("OldPants", target.Cells[0].Alternatives[0].DefName);
        }

        private static void TestSnapshotMissingOrEmptyNamesSafe()
        {
            SnapshotEnvelope blankName = SnapshotEnvelopeWith(new SnapshotObject
            {
                Data = new EquipmentSet { Id = "blank", Name = "   " }
            });
            SnapshotPlan fallbackPlan = EquipmentSetSnapshotRules.BuildImportPlan(
                blankName, new List<EquipmentSet>(), "Fallback", () => "fresh-a");
            Assert(fallbackPlan.IsValid && fallbackPlan.Operations.Count == 1,
                "blank imported name still plans a copy");
            AssertEqual("Fallback (Imported)", fallbackPlan.Operations[0].FreshName);
            AssertEqual("Fallback (Imported)", fallbackPlan.Operations[0].Set.Name);

            SnapshotEnvelope nullName = SnapshotEnvelopeWith(new SnapshotObject
            {
                Data = new EquipmentSet { Id = "null-name", Name = null }
            });
            SnapshotPlan emptyDefault = EquipmentSetSnapshotRules.BuildImportPlan(
                nullName, new List<EquipmentSet>(), null, () => "fresh-b");
            Assert(emptyDefault.IsValid && emptyDefault.Operations.Count == 1,
                "null imported name and null default name stay safe");
            AssertEqual("Equipment set (Imported)", emptyDefault.Operations[0].FreshName);

            SnapshotEnvelope noObjects = new SnapshotEnvelope { Objects = null };
            SnapshotPlan emptyPlan = EquipmentSetSnapshotRules.BuildImportPlan(
                noObjects, null, "Fallback", () => "fresh-c");
            Assert(emptyPlan.IsValid && emptyPlan.Operations.Count == 0,
                "empty envelope yields no operations");

            EquipmentSet target = new EquipmentSet { Id = "blank-target", Name = "" };
            SnapshotPlan replaceBlank = EquipmentSetSnapshotRules.BuildImportPlan(
                blankName, new List<EquipmentSet> { target }, "Fallback", () => "fresh-d",
                confirmReplace: true, action: SnapshotAction.ReplaceContent, replaceTarget: target);
            Assert(replaceBlank.IsValid && replaceBlank.Operations.Count == 1,
                "replace with blank target name stays safe");
            AssertEqual("blank-target", replaceBlank.Operations[0].Set.Id);
            AssertEqual("", replaceBlank.Operations[0].Set.Name);
        }

        private static void TestSaveEquipmentConfigCopyIsolation()
        {
            EquipmentSet source = new EquipmentSet
            {
                Id = "set-farm",
                Name = "  Farm  ",
                WorkTypeDefName = "  Farming  ",
                Role = EquipmentSetRole.WorkType,
                Order = 3,
                Cells = new List<CellRule>
                {
                    Rule(TorsoShell(), "Coat", " Coat "),
                    new CellRule
                    {
                        Cell = default,
                        Alternatives = new List<CellAlternative>
                        {
                            new CellAlternative { DefName = "Ignored" }
                        }
                    }
                },
                Inventory = new List<InventoryGroup>
                {
                    Group("potion", 2, false, "Potion", " Potion "),
                    Group("", 0, false)
                }
            };
            List<EquipmentSet> sourceSets = new List<EquipmentSet> { source, null };

            List<EquipmentSet> copies = SaveEquipmentConfigRules.CopySets(sourceSets);
            AssertEqual(1, copies.Count);
            EquipmentSet copy = copies[0];
            Assert(!ReferenceEquals(source, copy), "copy is a distinct set instance");
            AssertEqual("Farm", copy.Name);
            AssertEqual("set-farm", copy.Id);
            AssertEqual("Farming", copy.WorkTypeDefName);
            AssertEqual("  Farm  ", source.Name);
            AssertEqual(2, source.Cells.Count);
            AssertEqual(0, source.ExecutionOrder.Count);
            AssertEqual(2, source.Inventory.Count);
            Assert(copy.ExecutionOrder.Any(entry => entry.Kind == EquipmentEntryKind.ApparelCell
                    && entry.Cell == TorsoShell()),
                "normalized copy builds its execution order");
            Assert(!ReferenceEquals(source.Cells[0], copy.Cells[0]), "cells are deep copied");
            Assert(!ReferenceEquals(source.Inventory[0], copy.Inventory[0]),
                "inventory groups are deep copied");
            Assert(!ReferenceEquals(source.Inventory[0].Alternatives[0], copy.Inventory[0].Alternatives[0]),
                "inventory alternatives are deep copied");

            copy.Name = "Changed";
            copy.Cells[0].Alternatives[0].DefName = "ChangedDef";
            copy.Inventory[0].Id = "changed-group";
            copy.Inventory[0].Alternatives[0].DefName = "ChangedPotion";
            copy.ExecutionOrder.Clear();
            AssertEqual("  Farm  ", source.Name);
            AssertEqual("Coat", source.Cells[0].Alternatives[0].DefName);
            AssertEqual("potion", source.Inventory[0].Id);
            AssertEqual("Potion", source.Inventory[0].Alternatives[0].DefName);
        }

        private static void TestSaveEquipmentConfigPreservesIdentityAndUnknownDefs()
        {
            EquipmentSet source = new EquipmentSet
            {
                Id = "set-unknown",
                Name = "Missing mod kit",
                WorkTypeDefName = "MissingModWork",
                Role = EquipmentSetRole.Emergency,
                Order = 5,
                Cells = new List<CellRule>
                {
                    Rule(LegsShell(), "MissingModPants"),
                    Rule(TorsoShell(), "MissingModCoat", "KnownCoat")
                },
                Inventory = new List<InventoryGroup>
                {
                    Group("potion", 2, false, "MissingModPotion", "KnownPotion"),
                    Group("hand", 1, true, "MissingModRifle")
                },
                ExecutionOrder = new List<EquipmentEntry>
                {
                    new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "potion" },
                    new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = TorsoShell() },
                    new EquipmentEntry { Kind = EquipmentEntryKind.InventoryGroup, GroupId = "hand" }
                }
            };

            SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                new[] { source }, null, true);
            AssertEqual(1, config.EquipmentSets.Count);
            EquipmentSet local = config.EquipmentSets[0];
            AssertEqual("set-unknown", local.Id);
            AssertEqual("Missing mod kit", local.Name);
            AssertEqual("MissingModWork", local.WorkTypeDefName);
            Assert(local.Role == EquipmentSetRole.Emergency,
                "role is preserved");
            AssertEqual(5, local.Order);
            CellRule torso = local.Cells.First(rule => rule.Cell == TorsoShell());
            AssertSequence(new[] { "MissingModCoat", "KnownCoat" },
                torso.Alternatives.Select(alternative => alternative.DefName));
            CellRule legs = local.Cells.First(rule => rule.Cell == LegsShell());
            AssertSequence(new[] { "MissingModPants" },
                legs.Alternatives.Select(alternative => alternative.DefName));
            InventoryGroup potion = local.Inventory.First(group => group.Id == "potion");
            AssertSequence(new[] { "MissingModPotion", "KnownPotion" },
                potion.Alternatives.Select(alternative => alternative.DefName));
            Assert(local.HandGroup != null && local.HandGroup.Id == "hand",
                "hand mark and unknown def are preserved");
            AssertSequence(new[] { "MissingModRifle" },
                local.HandGroup.Alternatives.Select(alternative => alternative.DefName));
            AssertSequence(
                new[]
                {
                    "group:potion",
                    "cell:Human|Torso|Shell",
                    "group:hand"
                },
                local.ExecutionOrder.Take(3).Select(entry => entry.Key));
            AssertEqual("MissingModPotion", source.Inventory[0].Alternatives[0].DefName);
        }

        private static void TestSaveEquipmentConfigMigrationMapCopy()
        {
            WorkConfigProfile profile = new WorkConfigProfile();
            profile.WorkTypes["Doctor"] = new WorkTypeConfig { EquipmentSetId = "set-doc" };
            profile.WorkTypes["Cook"] = new WorkTypeConfig { EquipmentSetId = "" };
            profile.WorkTypes["Blank"] = new WorkTypeConfig { EquipmentSetId = "   " };
            profile.WorkTypes["MissingSet"] = new WorkTypeConfig { EquipmentSetId = "unknown-set" };
            profile.WorkTypes["Trimmed"] = new WorkTypeConfig { EquipmentSetId = " set-doc " };
            profile.WorkTypes["NullConfig"] = null;

            Dictionary<string, string> assignments = profile.EquipmentSetAssignments();
            AssertEqual("set-doc", assignments["Doctor"]);
            AssertEqual("unknown-set", assignments["MissingSet"]);
            AssertEqual("set-doc", assignments["Trimmed"]);
            Assert(!assignments.ContainsKey("Cook") && !assignments.ContainsKey("Blank")
                    && !assignments.ContainsKey("NullConfig"),
                "empty or null WorkType links are skipped");
            AssertEqual(3, assignments.Count);

            Dictionary<string, string> map = SaveEquipmentConfigRules.CopyWorkTypeMap(assignments);
            AssertEqual("set-doc", map["Doctor"]);
            AssertEqual("unknown-set", map["MissingSet"]);
            AssertEqual("set-doc", map["Trimmed"]);
            AssertEqual(3, map.Count);

            EquipmentSet sourceSet = new EquipmentSet { Id = "set-doc", Name = "Doctor kit" };
            SaveEquipmentConfig migrated = SaveEquipmentConfigRules.MigrateIfNeeded(
                null, new[] { sourceSet }, assignments);
            Assert(migrated.Initialized, "first migration marks the local config initialized");
            AssertEqual(1, migrated.EquipmentSets.Count);
            AssertEqual("set-doc", migrated.EquipmentSets[0].Id);
            AssertEqual("set-doc", SaveEquipmentConfigRules.LookupWorkTypeSetId(migrated, "Doctor"));
            AssertEqual("unknown-set", SaveEquipmentConfigRules.LookupWorkTypeSetId(migrated, "MissingSet"));
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(migrated, "Cook") == null,
                "empty links resolve as unassigned");

            Dictionary<string, string> nullMap = SaveEquipmentConfigRules.CopyWorkTypeMap(null);
            AssertEqual(0, nullMap.Count);
            SaveEquipmentConfig empty = SaveEquipmentConfigRules.MigrateIfNeeded(null, null, null);
            Assert(empty.Initialized && empty.EquipmentSets.Count == 0
                    && empty.WorkTypeEquipmentSetMap.Count == 0,
                "null sources migrate to an initialized empty local config");
        }

        private static void TestSaveEquipmentConfigNoResyncAfterMarker()
        {
            EquipmentSet sourceA = new EquipmentSet { Id = "set-a", Name = "Source A" };
            WorkConfigProfile profileA = new WorkConfigProfile();
            profileA.WorkTypes["Doctor"] = new WorkTypeConfig { EquipmentSetId = "set-a" };
            SaveEquipmentConfig local = SaveEquipmentConfigRules.MigrateIfNeeded(
                null, new[] { sourceA }, profileA.EquipmentSetAssignments());
            Assert(local.Initialized, "migration initializes local config");

            local.EquipmentSets[0].Name = "Edited locally";
            SaveEquipmentConfigRules.SetWorkTypeSetId(local, "Doctor", "local-set");
            SaveEquipmentConfigRules.SetWorkTypeSetId(local, "Cook", "local-set");

            EquipmentSet sourceB = new EquipmentSet { Id = "set-b", Name = "Source B" };
            WorkConfigProfile profileB = new WorkConfigProfile();
            profileB.WorkTypes["Doctor"] = new WorkTypeConfig { EquipmentSetId = "set-b" };
            profileB.WorkTypes["Haul"] = new WorkTypeConfig { EquipmentSetId = "set-b" };

            SaveEquipmentConfig kept = SaveEquipmentConfigRules.MigrateIfNeeded(
                local, new[] { sourceB }, profileB.EquipmentSetAssignments());
            Assert(ReferenceEquals(local, kept), "initialized local config is preserved in place");
            AssertEqual(1, kept.EquipmentSets.Count);
            AssertEqual("set-a", kept.EquipmentSets[0].Id);
            AssertEqual("Edited locally", kept.EquipmentSets[0].Name);
            AssertEqual("local-set", SaveEquipmentConfigRules.LookupWorkTypeSetId(kept, "Doctor"));
            AssertEqual("local-set", SaveEquipmentConfigRules.LookupWorkTypeSetId(kept, "Cook"));
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(kept, "Haul") == null,
                "changed global profile never re-syncs after marker");
            AssertEqual("Source A", sourceA.Name);
            AssertEqual("Source B", sourceB.Name);
            Assert(!SaveEquipmentConfigRules.ShouldSeedFromSource(kept),
                "initialized marker suppresses later migration");
            Assert(SaveEquipmentConfigRules.ShouldSeedFromSource(new SaveEquipmentConfig()),
                "unmarked config still needs migration");

            SaveEquipmentConfig unmarked = new SaveEquipmentConfig();
            SaveEquipmentConfig replaced = SaveEquipmentConfigRules.MigrateIfNeeded(
                unmarked, new[] { sourceB }, profileB.EquipmentSetAssignments());
            AssertEqual("set-b", replaced.EquipmentSets[0].Id);
            AssertEqual("Source B", replaced.EquipmentSets[0].Name);
        }

        private static void TestSaveEquipmentConfigNewSaveSeeding()
        {
            EquipmentSet first = new EquipmentSet { Id = "set-1", Name = "Set one" };
            EquipmentSet second = new EquipmentSet { Id = "set-2", Name = "Set two" };
            WorkConfigProfile profile = new WorkConfigProfile();
            profile.WorkTypes["Doctor"] = new WorkTypeConfig { EquipmentSetId = "set-1" };
            profile.WorkTypes["Cook"] = new WorkTypeConfig { EquipmentSetId = "set-2" };

            SaveEquipmentConfig seeded = SaveEquipmentConfigRules.CreateFromSource(
                new[] { first, second }, profile.EquipmentSetAssignments(), true);
            Assert(seeded.Initialized, "new-save seeding marks the local config initialized");
            AssertEqual(2, seeded.EquipmentSets.Count);
            AssertSequence(new[] { "set-1", "set-2" },
                seeded.EquipmentSets.Select(set => set.Id));
            AssertEqual("set-1", SaveEquipmentConfigRules.LookupWorkTypeSetId(seeded, "Doctor"));
            AssertEqual("set-2", SaveEquipmentConfigRules.LookupWorkTypeSetId(seeded, "Cook"));
            Assert(!ReferenceEquals(first, seeded.EquipmentSets[0]),
                "seeding copies rather than sharing the global library object");
            seeded.EquipmentSets[0].Name = "Local edit";
            AssertEqual("Set one", first.Name);

            SaveEquipmentConfig defaulted = new SaveEquipmentConfig();
            Assert(!defaulted.Initialized, "new config starts unmarked before seeding");
            Assert(SaveEquipmentConfigRules.ShouldSeedFromSource(defaulted),
                "new config needs seeding");
            SaveEquipmentConfig migrated = SaveEquipmentConfigRules.MigrateIfNeeded(
                defaulted, new[] { first }, profile.EquipmentSetAssignments());
            Assert(migrated.Initialized && migrated.EquipmentSets.Count == 1,
                "seeding through migration copies all sets");
        }

        private static void TestSaveEquipmentConfigNormalizeLegacyAndNull()
        {
            SaveEquipmentConfigRules.Normalize(null);

            SaveEquipmentConfig legacy = new SaveEquipmentConfig
            {
                SchemaVersion = 0,
                Initialized = false,
                EquipmentSets = null,
                WorkTypeEquipmentSetMap = null
            };
            SaveEquipmentConfigRules.Normalize(legacy);
            AssertEqual(SaveEquipmentConfig.CurrentSchemaVersion, legacy.SchemaVersion);
            Assert(legacy.EquipmentSets != null && legacy.WorkTypeEquipmentSetMap != null,
                "null collections normalize to empty lists and maps");
            AssertEqual(0, legacy.EquipmentSets.Count);
            AssertEqual(0, legacy.WorkTypeEquipmentSetMap.Count);

            EquipmentSet duplicate = new EquipmentSet
            {
                Id = "set-dup",
                Name = "  First  ",
                Cells = new List<CellRule> { Rule(TorsoShell(), "Coat") }
            };
            EquipmentSet duplicateAgain = new EquipmentSet
            {
                Id = "set-dup",
                Name = "Second",
                Cells = new List<CellRule> { Rule(LegsShell(), "Pants") }
            };
            EquipmentSet other = new EquipmentSet { Id = "", Name = "  " };
            SaveEquipmentConfig messy = new SaveEquipmentConfig
            {
                SchemaVersion = 0,
                EquipmentSets = new List<EquipmentSet> { null, duplicate, duplicateAgain, other },
                WorkTypeEquipmentSetMap = new Dictionary<string, string>
                {
                    { "  Doctor  ", "  set-dup  " },
                    { "Cook", "" },
                    { " ", "ignored" },
                    { "Haul", "   " },
                    { "Doctor", "set-second" }
                }
            };
            SaveEquipmentConfigRules.Normalize(messy);
            AssertEqual(SaveEquipmentConfig.CurrentSchemaVersion, messy.SchemaVersion);
            AssertEqual(2, messy.EquipmentSets.Count);
            AssertEqual("set-dup", messy.EquipmentSets[0].Id);
            AssertEqual("First", messy.EquipmentSets[0].Name);
            AssertEqual(0, messy.EquipmentSets[0].Cells.Count(rule => rule.Cell == LegsShell()));
            Assert(!string.IsNullOrWhiteSpace(messy.EquipmentSets[1].Id),
                "missing id is regenerated by EquipmentSet.Normalize");
            AssertEqual("new set", messy.EquipmentSets[1].Name);
            AssertEqual(1, messy.WorkTypeEquipmentSetMap.Count);
            AssertEqual("set-second", messy.WorkTypeEquipmentSetMap["Doctor"]);
            AssertEqual("Doctor", messy.WorkTypeEquipmentSetMap.Keys.First());
        }

        private static void TestSaveWorkTypeEquipmentSetMapRules()
        {
            SaveEquipmentConfig config = new SaveEquipmentConfig();
            AssertEqual(0, config.WorkTypeEquipmentSetMap.Count);
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(null, "Doctor") == null,
                "null config lookup is safe");
            Assert(!SaveEquipmentConfigRules.SetWorkTypeSetId(null, "Doctor", "set-a"),
                "null config set is a no-op");
            Assert(!SaveEquipmentConfigRules.RemoveWorkTypeSetId(null, "Doctor"),
                "null config remove is a no-op");
            Assert(!SaveEquipmentConfigRules.SetWorkTypeSetId(config, " ", "set-a"),
                "blank WorkType name set is a no-op");
            Assert(!SaveEquipmentConfigRules.RemoveWorkTypeSetId(config, null),
                "null WorkType remove is a no-op");

            Assert(SaveEquipmentConfigRules.SetWorkTypeSetId(config, " Doctor ", " set-a "),
                "new assignment is reported as a change");
            Assert(config.WorkTypeEquipmentSetMap.ContainsKey("Doctor")
                    && !config.WorkTypeEquipmentSetMap.ContainsKey(" Doctor "),
                "assignment key is trimmed");
            AssertEqual("set-a", SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Doctor"));
            AssertEqual("set-a", SaveEquipmentConfigRules.LookupWorkTypeSetId(config, " Doctor "));
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "doctor") == null,
                "defName lookup follows the exact WorkType defName convention");
            Assert(!SaveEquipmentConfigRules.SetWorkTypeSetId(config, "Doctor", "set-a"),
                "identical assignment is not reported as a change");
            Assert(SaveEquipmentConfigRules.SetWorkTypeSetId(config, "Doctor", "set-b"),
                "changed assignment is reported");
            AssertEqual("set-b", SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Doctor"));
            Assert(SaveEquipmentConfigRules.SetWorkTypeSetId(config, "Doctor", "  "),
                "blank set id removes the assignment");
            Assert(SaveEquipmentConfigRules.LookupWorkTypeSetId(config, "Doctor") == null,
                "removed assignment is absent");
            Assert(!SaveEquipmentConfigRules.RemoveWorkTypeSetId(config, "Doctor"),
                "removing a missing assignment is a no-op");

            Dictionary<string, string> normalized = SaveEquipmentConfigRules.NormalizeWorkTypeMap(
                new Dictionary<string, string>
                {
                    { "Haul", "set-2" },
                    { "  Doctor  ", " set-1 " },
                    { "Blank", " " },
                    { "Doctor", "set-1b" }
                });
            AssertSequence(new[] { "Doctor", "Haul" }, normalized.Keys);
            AssertEqual("set-1b", normalized["Doctor"]);
            AssertEqual("set-2", normalized["Haul"]);
            Assert(SaveEquipmentConfigRules.NormalizeWorkTypeMap(null).Count == 0,
                "null map normalizes to empty");
        }

        private static void TestSaveEquipmentConfigSourceGuards()
        {
            string root = FindRepoRoot();
            string componentPath = Path.Combine(root, "Source", "Game", "OrderedWorkGameComponent.cs");
            string adapterPath = Path.Combine(root, "Source", "Game", "SaveEquipmentConfig.cs");
            string corePath = Path.Combine(root, "Source", "OrderedWork.Core", "SaveEquipmentConfig.cs");
            string rulesPath = Path.Combine(root, "Source", "OrderedWork.Core", "SaveEquipmentConfigRules.cs");
            Assert(File.Exists(componentPath) && File.Exists(adapterPath)
                    && File.Exists(corePath) && File.Exists(rulesPath),
                "per-save equipment config files exist");
            string component = File.ReadAllText(componentPath);
            string adapter = File.ReadAllText(adapterPath);
            string core = File.ReadAllText(corePath);
            string rules = File.ReadAllText(rulesPath);

            Assert(core.IndexOf("namespace OrderedWork.Core", StringComparison.Ordinal) >= 0
                    && core.IndexOf("using Verse", StringComparison.Ordinal) < 0
                    && rules.IndexOf("namespace OrderedWork.Core", StringComparison.Ordinal) >= 0
                    && rules.IndexOf("using Verse", StringComparison.Ordinal) < 0
                    && rules.IndexOf("using RimWorld", StringComparison.Ordinal) < 0,
                "per-save equipment config models and rules stay in pure Core");
            Assert(core.IndexOf("EquipmentSets", StringComparison.Ordinal) >= 0
                    && core.IndexOf("WorkTypeEquipmentSetMap", StringComparison.Ordinal) >= 0
                    && core.IndexOf("Initialized", StringComparison.Ordinal) >= 0
                    && core.IndexOf("SchemaVersion", StringComparison.Ordinal) >= 0,
                "Core model exposes sets, WorkType map, marker and version");
            Assert(rules.IndexOf("ShouldSeedFromSource", StringComparison.Ordinal) >= 0
                    && rules.IndexOf("MigrateIfNeeded", StringComparison.Ordinal) >= 0
                    && rules.IndexOf("CopySets", StringComparison.Ordinal) >= 0
                    && rules.IndexOf("CopyWorkTypeMap", StringComparison.Ordinal) >= 0,
                "Core rules own the migration decision, copy and seeding");
            string models = File.ReadAllText(Path.Combine(root, "Source", "Config",
                "WorkConfigModels.cs"));
            Assert(models.IndexOf("EquipmentSetAssignments()", StringComparison.Ordinal) >= 0,
                "global profile projects WorkType EquipmentSetId assignments");

            Assert(adapter.IndexOf("Scribe_Values.Look(ref schemaVersion, \"schemaVersion\"",
                        StringComparison.Ordinal) >= 0
                    && adapter.IndexOf("Scribe_Values.Look(ref initialized, \"initialized\"",
                        StringComparison.Ordinal) >= 0
                    && adapter.IndexOf("Scribe_Collections.Look(ref equipmentSets, \"equipmentSets\"",
                        StringComparison.Ordinal) >= 0
                    && adapter.IndexOf("Scribe_Collections.Look(ref workTypeEquipmentSetMap, \"workTypeEquipmentSetMap\"",
                        StringComparison.Ordinal) >= 0,
                "adapter scribes local sets, WorkType map, marker and version");

            Assert(component.IndexOf("Scribe_Deep.Look(ref scribedEquipmentConfig, \"saveEquipmentConfig\"",
                        StringComparison.Ordinal) >= 0,
                "component scribes the additive per-save equipment config block");
            foreach (string key in new[]
            {
                "\"entries\"", "\"dressingAnchors\"", "\"safeZoneNames\"",
                "\"safeZoneDefaultEnabled\"", "\"safeZoneMapOverrides\"", "\"initialized\""
            })
            {
                Assert(component.IndexOf(key, StringComparison.Ordinal) >= 0,
                    "existing Scribe key is preserved: " + key);
            }
            string orders = File.ReadAllText(Path.Combine(root, "Source", "Game", "PawnWorkOrder.cs"));
            Assert(orders.IndexOf("CurrentPolicySchemaVersion = 10", StringComparison.Ordinal) >= 0,
                "save policy schema stays at 10");

            int loadedStart = component.IndexOf("public override void LoadedGame()", StringComparison.Ordinal);
            int startedStart = component.IndexOf("public override void StartedNewGame()", StringComparison.Ordinal);
            int exposeStart = component.IndexOf("public override void ExposeData()", StringComparison.Ordinal);
            int tickStart = component.IndexOf("public override void GameComponentTick()", StringComparison.Ordinal);
            int getEntryStart = component.IndexOf("public PawnWorkOrder? GetEntry(Pawn? pawn)", StringComparison.Ordinal);
            Assert(loadedStart >= 0 && startedStart > loadedStart && exposeStart > startedStart
                    && tickStart > exposeStart && getEntryStart > tickStart,
                "component lifecycle hooks stay present");
            string loadedBody = component.Substring(loadedStart, startedStart - loadedStart);
            string startedBody = component.Substring(startedStart, exposeStart - startedStart);
            string exposeBody = component.Substring(exposeStart, tickStart - exposeStart);
            string tickBody = component.Substring(tickStart, getEntryStart - tickStart);
            Assert(loadedBody.IndexOf("EnsureEquipmentConfigInitialized()", StringComparison.Ordinal) >= 0,
                "LoadedGame migrates existing saves once");
            Assert(startedBody.IndexOf("EnsureEquipmentConfigInitialized()", StringComparison.Ordinal) >= 0,
                "StartedNewGame seeds new saves");
            Assert(exposeBody.IndexOf("LoadSaveMode.Saving", StringComparison.Ordinal) >= 0
                    && exposeBody.IndexOf("LoadSaveMode.LoadingVars", StringComparison.Ordinal) >= 0
                    && exposeBody.IndexOf("LoadSaveMode.PostLoadInit", StringComparison.Ordinal) >= 0,
                "ExposeData handles save sync, loading normalization and post-load normalization");
            Assert(tickBody.IndexOf("EquipmentSetStore", StringComparison.Ordinal) < 0
                    && tickBody.IndexOf("LoadCachedActive", StringComparison.Ordinal) < 0
                    && tickBody.IndexOf("File.", StringComparison.Ordinal) < 0,
                "tick path never reads the global library or disk");

            int ensureStart = component.IndexOf("private void EnsureEquipmentConfigInitialized()",
                StringComparison.Ordinal);
            int gameTickStart = component.IndexOf("public override void GameComponentTick()",
                StringComparison.Ordinal);
            Assert(ensureStart >= 0 && gameTickStart > ensureStart,
                "migration helper exists");
            string ensureBody = component.Substring(ensureStart, gameTickStart - ensureStart);
            Assert(ensureBody.IndexOf("ShouldSeedFromSource", StringComparison.Ordinal) >= 0
                    && ensureBody.IndexOf("EquipmentSetStore.LoadLibraryAll()", StringComparison.Ordinal) >= 0
                    && ensureBody.IndexOf("WorkConfigStore.LoadCachedActive()", StringComparison.Ordinal) >= 0
                    && ensureBody.IndexOf("EquipmentSetAssignments()", StringComparison.Ordinal) >= 0,
                "migration reads the global library only when the marker is absent");
            Assert(component.IndexOf("public List<EquipmentSet> LocalEquipmentSets",
                        StringComparison.Ordinal) >= 0
                    && component.IndexOf("public Dictionary<string, string> WorkTypeEquipmentSetMap",
                        StringComparison.Ordinal) >= 0,
                "component exposes T5 accessors for local sets and WorkType map");
        }

        private static void TestLocalEquipmentStoreResolutionPrefersSaveCopy()
        {
            EquipmentSet source = new EquipmentSet
            {
                Id = "shared-set",
                Name = "Global kit",
                Cells = new List<CellRule> { Rule(TorsoShell(), "GlobalCoat") }
            };
            SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                new[] { source }, null, initialized: true);
            SaveEquipmentConfigLocalStore store = new SaveEquipmentConfigLocalStore(config);

            EquipmentSet? loaded = store.TryLoadById("shared-set");
            Assert(loaded != null, "save copy resolves by id");
            Assert(!ReferenceEquals(loaded, config.EquipmentSets[0]),
                "loads return independent copies, not the stored instance");
            loaded.Name = "Unsaved edit";
            loaded.Cells[0].Alternatives[0].DefName = "UnsavedCoat";
            AssertEqual("Global kit", config.EquipmentSets[0].Name);
            AssertEqual("GlobalCoat", config.EquipmentSets[0].Cells[0].Alternatives[0].DefName);

            EquipmentSet saved = store.TryLoadById("shared-set");
            saved.Name = "Save kit";
            saved.Cells[0].Alternatives[0].DefName = "SaveCoat";
            Assert(store.Save(saved), "save copy with the same id overwrites the local set");
            EquipmentSet? resolved = store.TryLoadById("shared-set");
            Assert(resolved != null && resolved.Name == "Save kit",
                "local content resolves for the shared id");
            AssertEqual("SaveCoat", resolved.Cells[0].Alternatives[0].DefName);
            AssertEqual(1, store.LoadAll().Count);
            Assert(source.Name == "Global kit", "global source object is untouched");
            AssertEqual("GlobalCoat", source.Cells[0].Alternatives[0].DefName);

            EquipmentSet saveOnly = new EquipmentSet { Id = "save-only", Name = "Save only" };
            Assert(store.Save(saveOnly), "new local-only set saves");
            Assert(store.TryLoadById("save-only") != null, "local-only set resolves");
            Assert(store.TryLoadById("missing-set") == null, "missing set id resolves as null");
            Assert(store.TryLoadById(" ") == null, "blank set id resolves as null");
        }

        private static void TestLocalEquipmentStoreDeleteClearsReferences()
        {
            EquipmentSet first = new EquipmentSet { Id = "set-a", Name = "Set A" };
            EquipmentSet second = new EquipmentSet { Id = "set-b", Name = "Set B" };
            SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                new[] { first, second },
                new Dictionary<string, string>
                {
                    { "Doctor", "set-a" },
                    { "Cook", "set-a" },
                    { "Haul", "set-b" },
                    { "MissingWork", "unknown-set" }
                },
                initialized: true);
            SaveEquipmentConfigLocalStore store = new SaveEquipmentConfigLocalStore(config);
            int revision = config.Revision;

            Assert(store.Delete("set-a"), "existing local set deletes");
            Assert(store.TryLoadById("set-a") == null, "deleted local set is removed");
            Assert(store.TryLoadById("set-b") != null, "unrelated local set remains");
            Assert(store.GetWorkTypeSetId("Doctor") == null, "WorkType map clears deleted set links");
            Assert(store.GetWorkTypeSetId("Cook") == null, "all links to the deleted set clear");
            AssertEqual("set-b", store.GetWorkTypeSetId("Haul"));
            AssertEqual("unknown-set", store.GetWorkTypeSetId("MissingWork"));
            Assert(store.TryLoadById("unknown-set") == null,
                "unknown mapped set id stays safe when no local set exists");
            Assert(config.Revision > revision, "delete bumps the local revision");

            int afterDelete = config.Revision;
            Assert(!store.Delete("set-a"), "deleting a missing set reports no change");
            AssertEqual(afterDelete, config.Revision);

            Assert(store.Delete("set-b"), "second set deletes");
            Assert(store.GetWorkTypeSetId("Haul") == null, "last map link clears with its set");
            AssertEqual("unknown-set", store.GetWorkTypeSetId("MissingWork"));
            AssertEqual(0, store.LoadAll().Count);

            List<string> mandatory = new List<string> { "set-a", "set-b", "set-a" };
            Assert(EquipmentSetReferenceRules.RemoveSetId(mandatory, "set-a"),
                "pawn set id cleanup removes matching entries");
            AssertSequence(new[] { "set-b" }, mandatory);
            Assert(!EquipmentSetReferenceRules.RemoveSetId(mandatory, "set-a"),
                "removing an absent set id is a no-op");
            Assert(!EquipmentSetReferenceRules.RemoveSetId(null, "set-a"),
                "null pawn lists are safe");
            Assert(!EquipmentSetReferenceRules.RemoveSetId(mandatory, " "),
                "blank set id is a no-op");
        }

        private static void TestLocalEquipmentStoreLibraryIsolation()
        {
            string directory = Path.Combine(Path.GetTempPath(), "OrderedWork-LocalIsolationTests",
                Guid.NewGuid().ToString("N"));
            try
            {
                EquipmentSetJsonStore library = new EquipmentSetJsonStore(directory);
                EquipmentSet global = new EquipmentSet
                {
                    Id = "shared-id",
                    Name = "Global kit",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "GlobalCoat") }
                };
                Assert(library.Save(global), "global library set saves");
                string libraryPath = library.PathFor("shared-id");
                string originalJson = File.ReadAllText(libraryPath);
                List<EquipmentSet> librarySnapshot = library.LoadAll();
                SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                    librarySnapshot, null, initialized: true);
                SaveEquipmentConfigLocalStore local = new SaveEquipmentConfigLocalStore(config);

                EquipmentSet localEdit = local.TryLoadById("shared-id");
                localEdit.Name = "Save-local kit";
                localEdit.Cells[0].Alternatives[0].DefName = "LocalCoat";
                Assert(local.Save(localEdit), "local same-id save succeeds");
                EquipmentSet newLocal = new EquipmentSet
                {
                    Id = "local-only",
                    Name = "Local only",
                    Cells = new List<CellRule> { Rule(LegsShell(), "LocalPants") }
                };
                Assert(local.Save(newLocal), "local-only save succeeds");
                AssertEqual(2, local.LoadAll().Count);

                Assert(local.Delete("shared-id"), "local delete removes the local copy");
                AssertEqual(1, local.LoadAll().Count);
                Assert(local.TryLoadById("shared-id") == null, "deleted local copy stays deleted");
                Assert(originalJson == File.ReadAllText(libraryPath),
                    "local save and delete never rewrite the global file");
                EquipmentSet loadedGlobal = library.TryLoadById("shared-id");
                Assert(loadedGlobal != null && loadedGlobal.Name == "Global kit",
                    "global library content is unchanged");
                AssertEqual("GlobalCoat", loadedGlobal.Cells[0].Alternatives[0].DefName);
                AssertSequence(new[] { "shared-id" },
                    library.LoadAll().Select(item => item.Id));
                Assert(!File.Exists(library.PathFor("local-only")),
                    "local-only sets never create global library files");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static void TestLocalEquipmentStoreRevisionAndInvalidation()
        {
            SaveEquipmentConfig config = new SaveEquipmentConfig { Initialized = true };
            SaveEquipmentConfigLocalStore store = new SaveEquipmentConfigLocalStore(config);
            AssertEqual(0, config.Revision);

            EquipmentSet set = new EquipmentSet { Id = "rev-set", Name = "Revision kit" };
            Assert(store.Save(set), "initial save succeeds");
            AssertEqual(1, config.Revision);
            AssertEqual(EquipmentSet.CurrentSchemaVersion, set.SchemaVersion);
            Assert(!string.IsNullOrWhiteSpace(set.ModifiedUtc),
                "local save stamps ModifiedUtc");

            Assert(store.Save(set.Clone()), "re-saving the same set succeeds");
            AssertEqual(2, config.Revision);
            Assert(store.SetWorkTypeSetId("Doctor", "rev-set"),
                "WorkType map change reports changed");
            AssertEqual(3, config.Revision);
            Assert(!store.SetWorkTypeSetId("Doctor", "rev-set"),
                "identical WorkType map change is a no-op");
            AssertEqual(3, config.Revision);
            Assert(store.SetWorkTypeSetId("Doctor", ""),
                "blank assignment removes the map entry");
            AssertEqual(4, config.Revision);
            Assert(!store.RemoveWorkTypeSetId("Doctor"),
                "removing an absent WorkType map entry is a no-op");
            AssertEqual(4, config.Revision);
            Assert(store.Save(set.Clone()), "replacement save succeeds");
            AssertEqual(5, config.Revision);
            Assert(store.Delete("rev-set"), "delete succeeds");
            AssertEqual(6, config.Revision);
            Assert(!store.Delete("rev-set"), "missing delete is a no-op");
            AssertEqual(6, config.Revision);
        }

        private static void TestLocalEquipmentStoreCacheContextIsolation()
        {
            EquipmentSetCache cache = new EquipmentSetCache();
            SaveEquipmentConfig configA = SaveEquipmentConfigRules.CreateFromSource(
                new[] { new EquipmentSet { Id = "a", Name = "A" } }, null, true);
            SaveEquipmentConfig configB = SaveEquipmentConfigRules.CreateFromSource(
                new[] { new EquipmentSet { Id = "b", Name = "B" } }, null, true);
            List<EquipmentSet> setsA = new SaveEquipmentConfigLocalStore(configA).LoadAll();
            List<EquipmentSet> setsB = new SaveEquipmentConfigLocalStore(configB).LoadAll();

            cache.Set(setsA, 100, configA.Revision, configA);
            Assert(ReferenceEquals(setsA, cache.TryGet(110, configA.Revision, configA)),
                "same context, version and fresh tick hits the cache");
            Assert(cache.TryGet(110, configA.Revision, configB) == null,
                "a different game context never reuses the cached sets");
            Assert(cache.TryGet(110, configA.Revision + 1, configA) == null,
                "a revision bump invalidates the cached sets");
            Assert(cache.TryGet(100 + EquipmentSetCache.TtlTicks, configA.Revision, configA) == null,
                "cache entries expire at the TTL boundary");
            cache.Set(setsA, 100, configA.Revision, configA);
            Assert(cache.TryGet(99, configA.Revision, configA) == null,
                "clock reset invalidates the cached sets");

            cache.Invalidate();
            Assert(cache.TryGet(110, configA.Revision, configA) == null,
                "explicit invalidation clears the cache");
            cache.Set(setsB, 100, configB.Revision, configB);
            Assert(ReferenceEquals(setsB, cache.TryGet(110, configB.Revision, configB)),
                "new context caches independently");
        }

        private static void TestLocalWorkTypeAssignmentStaysLocal()
        {
            WorkConfigProfile profile = new WorkConfigProfile();
            profile.WorkTypes["Doctor"] = new WorkTypeConfig { EquipmentSetId = "global-doc" };
            profile.WorkTypes["Cook"] = new WorkTypeConfig { EquipmentSetId = "global-cook" };
            string profileBefore = System.Text.Json.JsonSerializer.Serialize(profile);

            EquipmentSet globalDoc = new EquipmentSet { Id = "global-doc", Name = "Global doc" };
            EquipmentSet localDoc = new EquipmentSet { Id = "local-doc", Name = "Local doc" };
            SaveEquipmentConfig local = SaveEquipmentConfigRules.CreateFromSource(
                new[] { globalDoc }, profile.EquipmentSetAssignments(), initialized: true);
            SaveEquipmentConfigLocalStore store = new SaveEquipmentConfigLocalStore(local);
            AssertEqual("global-doc", store.GetWorkTypeSetId("Doctor"));
            AssertEqual("global-cook", store.GetWorkTypeSetId("Cook"));

            Assert(store.Save(localDoc), "local set saves beside migrated set");
            Assert(store.SetWorkTypeSetId("Doctor", "local-doc"),
                "WorkType reassignment mutates the save map");
            AssertEqual("local-doc", store.GetWorkTypeSetId("Doctor"));
            Assert(store.SetWorkTypeSetId("Haul", "missing-set"),
                "unknown set ids are kept as text");
            AssertEqual("missing-set", store.GetWorkTypeSetId("Haul"));
            Assert(store.TryLoadById("missing-set") == null,
                "missing mapped set resolves as no set without throwing");
            AssertEqual("global-doc", profile.WorkTypes["Doctor"].EquipmentSetId);
            AssertEqual("global-cook", profile.WorkTypes["Cook"].EquipmentSetId);
            Assert(profileBefore == System.Text.Json.JsonSerializer.Serialize(profile),
                "global profile JSON shape and content stay unchanged");

            WorkConfigProfile nextProfile = new WorkConfigProfile();
            nextProfile.WorkTypes["Doctor"] = new WorkTypeConfig { EquipmentSetId = "global-next" };
            nextProfile.WorkTypes["Haul"] = new WorkTypeConfig { EquipmentSetId = "global-next" };
            EquipmentSet nextGlobal = new EquipmentSet { Id = "global-next", Name = "Global next" };
            SaveEquipmentConfig reloaded = SaveEquipmentConfigRules.MigrateIfNeeded(
                local, new[] { nextGlobal }, nextProfile.EquipmentSetAssignments());
            SaveEquipmentConfigRules.Normalize(reloaded);
            Assert(ReferenceEquals(local, reloaded), "initialized save keeps its local map instance");
            AssertEqual("local-doc", store.GetWorkTypeSetId("Doctor"));
            AssertEqual("missing-set", store.GetWorkTypeSetId("Haul"));
            Assert(store.TryLoadById("global-next") == null,
                "changed global profile never re-syncs the local map or sets");
        }

        private static void TestLocalEquipmentStoreRuntimeSourceGuards()
        {
            string root = FindRepoRoot();
            string store = File.ReadAllText(Path.Combine(root, "Source", "Config",
                "EquipmentSetStore.cs"));
            foreach (string symbol in new[]
            {
                "LoadLibraryAll", "SaveLibrary", "DeleteLibrary", "LibraryDirectoryPath",
                "LoadAll", "LoadCached", "TryLoadById", "Save", "Delete",
                "UsingLocalEquipmentConfig", "ResolveWorkTypeSetId",
                "GetWorkTypeSetAssignments", "SetLocalWorkTypeSetId",
                "NotifyGameContextChanged", "SaveEquipmentConfigLocalStore"
            })
            {
                Assert(store.IndexOf(symbol, StringComparison.Ordinal) >= 0,
                    "EquipmentSetStore exposes the local/library split symbol: " + symbol);
            }
            Assert(store.IndexOf("EquipmentCatalogBuilder.Invalidate()", StringComparison.Ordinal) >= 0,
                "local mutations invalidate EquipmentCatalogBuilder snapshots");

            string[] saveLocalFiles =
            {
                Path.Combine("Source", "Services", "EquipmentPlanBuilder.cs"),
                Path.Combine("Source", "Services", "EquipmentPreWorkService.cs"),
                Path.Combine("Source", "Services", "EquipmentActionAvailability.cs"),
                Path.Combine("Source", "Services", "InventoryCleanupService.cs"),
                Path.Combine("Source", "UI", "Dialogs",
                    "Dialog_WorkControlDetails.Equipment.Helpers.cs"),
                Path.Combine("Source", "UI", "Dialogs",
                    "Dialog_WorkControlDetails.Equipment.cs"),
                Path.Combine("Source", "UI", "Dialogs",
                    "Dialog_WorkControlDetails.Equipment.RoleRows.cs"),
                Path.Combine("Source", "UI", "Palette", "WorkTypePaletteView.Equipment.cs")
            };
            foreach (string relative in saveLocalFiles)
            {
                string text = File.ReadAllText(Path.Combine(root, relative));
                Assert(text.IndexOf("WorkConfigStore", StringComparison.Ordinal) < 0,
                    "in-game path must not read the global WorkConfigStore: " + relative);
                Assert(text.IndexOf(".EquipmentSetId", StringComparison.Ordinal) < 0,
                    "in-game path must not read WorkTypeConfig.EquipmentSetId directly: " + relative);
                Assert(text.IndexOf("EquipmentSetStore.", StringComparison.Ordinal) >= 0,
                    "in-game path resolves equipment through EquipmentSetStore: " + relative);
            }
            string planBuilder = File.ReadAllText(Path.Combine(root, "Source", "Services",
                "EquipmentPlanBuilder.cs"));
            Assert(planBuilder.IndexOf("EquipmentSetStore.ResolveWorkTypeSetId",
                        StringComparison.Ordinal) >= 0,
                "plan builder resolves WorkType sets through the save-local map");
            string helper = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.Equipment.Helpers.cs"));
            Assert(helper.IndexOf("EquipmentSetStore.GetWorkTypeSetAssignments",
                        StringComparison.Ordinal) >= 0,
                "pawn Equipment tab lists WorkType sets from the save-local map");
            string palette = File.ReadAllText(Path.Combine(root, "Source", "UI", "Palette",
                "WorkTypePaletteView.Equipment.cs"));
            Assert(palette.IndexOf("EquipmentSetStore.ResolveWorkTypeSetId",
                        StringComparison.Ordinal) >= 0,
                "WorkType palette reads the save-local assignment map");

            string modEquipment = File.ReadAllText(Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.Equipment.cs"));
            Assert(modEquipment.IndexOf("EquipmentSetStore.UsingLocalEquipmentConfig",
                        StringComparison.Ordinal) >= 0
                    && modEquipment.IndexOf("SetLocalWorkTypeSetId", StringComparison.Ordinal) >= 0,
                "in-game WorkType assignment edits the save-local map");
            int assignStart = modEquipment.IndexOf("internal void AssignWorkTypeEquipmentSet",
                StringComparison.Ordinal);
            int createStart = modEquipment.IndexOf("internal void CreateWorkTypeEquipmentSet",
                StringComparison.Ordinal);
            Assert(assignStart >= 0 && createStart > assignStart,
                "WorkType assignment method stays present");
            string assignBody = modEquipment.Substring(assignStart, createStart - assignStart);
            int localAssign = assignBody.IndexOf("UsingLocalEquipmentConfig", StringComparison.Ordinal);
            int globalAssign = assignBody.IndexOf("WorkConfigStore.LoadEditingProfile",
                StringComparison.Ordinal);
            Assert(localAssign >= 0 && (globalAssign < 0 || localAssign < globalAssign),
                "local assignment decision happens before any global profile fallback");
            int deleteStart = modEquipment.IndexOf("internal bool DeleteEquipmentSet",
                StringComparison.Ordinal);
            Assert(deleteStart >= 0, "equipment set delete method stays present");
            string deleteBody = modEquipment.Substring(deleteStart);
            int localDelete = deleteBody.IndexOf("UsingLocalEquipmentConfig", StringComparison.Ordinal);
            int globalDelete = deleteBody.IndexOf("WorkConfigStore.LoadEditingProfile",
                StringComparison.Ordinal);
            Assert(localDelete >= 0 && (globalDelete < 0 || localDelete < globalDelete),
                "in-game set deletion returns through the local path before global profile cleanup");
        }

        private static void TestLocalEquipmentStoreLifecycleSourceGuards()
        {
            string root = FindRepoRoot();
            string component = File.ReadAllText(Path.Combine(root, "Source", "Game",
                "OrderedWorkGameComponent.cs"));
            int ctorStart = component.IndexOf("public OrderedWorkGameComponent(Game game)",
                StringComparison.Ordinal);
            int loadedStart = component.IndexOf("public override void LoadedGame()", StringComparison.Ordinal);
            int startedStart = component.IndexOf("public override void StartedNewGame()", StringComparison.Ordinal);
            int exposeStart = component.IndexOf("public override void ExposeData()", StringComparison.Ordinal);
            int tickStart = component.IndexOf("public override void GameComponentTick()", StringComparison.Ordinal);
            int getEntryStart = component.IndexOf("public PawnWorkOrder? GetEntry(Pawn? pawn)", StringComparison.Ordinal);
            Assert(ctorStart >= 0 && loadedStart > ctorStart && startedStart > loadedStart
                    && exposeStart > startedStart && tickStart > exposeStart && getEntryStart > tickStart,
                "component lifecycle hooks stay present");
            string ctorBody = component.Substring(ctorStart, loadedStart - ctorStart);
            string loadedBody = component.Substring(loadedStart, startedStart - loadedStart);
            string startedBody = component.Substring(startedStart, exposeStart - startedStart);
            string tickBody = component.Substring(tickStart, getEntryStart - tickStart);
            Assert(ctorBody.IndexOf("EquipmentSetStore.NotifyGameContextChanged()", StringComparison.Ordinal) >= 0
                    && loadedBody.IndexOf("EquipmentSetStore.NotifyGameContextChanged()", StringComparison.Ordinal) >= 0
                    && startedBody.IndexOf("EquipmentSetStore.NotifyGameContextChanged()", StringComparison.Ordinal) >= 0,
                "constructor, LoadedGame and StartedNewGame clear the equipment set cache context");
            Assert(tickBody.IndexOf("EquipmentSetStore", StringComparison.Ordinal) < 0
                    && tickBody.IndexOf("LoadCachedActive", StringComparison.Ordinal) < 0
                    && tickBody.IndexOf("File.", StringComparison.Ordinal) < 0,
                "tick path never reads the local/global equipment store or disk");

            int ensureStart = component.IndexOf("private void EnsureEquipmentConfigInitialized()",
                StringComparison.Ordinal);
            int gameTickStart = component.IndexOf("public override void GameComponentTick()", StringComparison.Ordinal);
            string ensureBody = component.Substring(ensureStart, gameTickStart - ensureStart);
            Assert(ensureBody.IndexOf("EquipmentSetStore.LoadLibraryAll()", StringComparison.Ordinal) >= 0
                    && ensureBody.IndexOf("EquipmentSetStore.LoadAll()", StringComparison.Ordinal) < 0,
                "one-time migration uses the explicit global library method, not the in-game local route");

            int deleteStart = component.IndexOf("public bool DeleteLocalEquipmentSet",
                StringComparison.Ordinal);
            Assert(deleteStart >= 0, "component owns local delete reference cleanup");
            string deleteBody = component.Substring(deleteStart);
            Assert(deleteBody.IndexOf("SaveEquipmentConfigRules.DeleteSet", StringComparison.Ordinal) >= 0
                    && deleteBody.IndexOf("EquipmentSetReferenceRules.RemoveSetId", StringComparison.Ordinal) >= 0,
                "local delete clears the set, WorkType map and pawn role lists");

            string coreStore = File.ReadAllText(Path.Combine(root, "Source", "OrderedWork.Core",
                "SaveEquipmentConfigLocalStore.cs"));
            Assert(coreStore.IndexOf("using Verse", StringComparison.Ordinal) < 0
                    && coreStore.IndexOf("using RimWorld", StringComparison.Ordinal) < 0
                    && coreStore.IndexOf("Pawn", StringComparison.Ordinal) < 0
                    && coreStore.IndexOf("Thing", StringComparison.Ordinal) < 0,
                "local store and cache stay pure Core with no game/pawn/thing references");
            string store = File.ReadAllText(Path.Combine(root, "Source", "Config",
                "EquipmentSetStore.cs"));
            Assert(store.IndexOf("EquipmentSetCache", StringComparison.Ordinal) >= 0
                    && store.IndexOf("NotifyLocalMutation", StringComparison.Ordinal) >= 0,
                "EquipmentSetStore scopes its cache and centralizes local invalidation");
        }

        private static void TestEquipmentSetNormalizePreservesUnknownDefs()
        {
            EquipmentSet set = new EquipmentSet
            {
                Cells = new List<CellRule>
                {
                    Rule(TorsoShell(), "MissingModCoat", "KnownCoat"),
                    Rule(LegsShell(), "MissingModPants")
                },
                Inventory = new List<InventoryGroup>
                {
                    Group("potion", 2, false, "MissingModPotion", "KnownPotion")
                }
            };

            set.Normalize();

            CellRule torso = set.Cells.First(rule => rule.Cell == TorsoShell());
            AssertSequence(new[] { "MissingModCoat", "KnownCoat" },
                torso.Alternatives.Select(alternative => alternative.DefName));
            CellRule legs = set.Cells.First(rule => rule.Cell == LegsShell());
            AssertSequence(new[] { "MissingModPants" },
                legs.Alternatives.Select(alternative => alternative.DefName));
            AssertEqual(1, set.Inventory.Count);
            AssertSequence(new[] { "MissingModPotion", "KnownPotion" },
                set.Inventory[0].Alternatives.Select(alternative => alternative.DefName));
            Assert(set.ExecutionOrder.Any(entry => entry.Kind == EquipmentEntryKind.ApparelCell
                && entry.Cell == LegsShell()), "unknown-only cell keeps its execution entry");
            Assert(set.ExecutionOrder.Any(entry => entry.Kind == EquipmentEntryKind.InventoryGroup
                && entry.GroupId == "potion"), "unknown inventory group keeps its execution entry");
        }

        private static void TestMissingDefHandGroupRoundtrip()
        {
            string directory = Path.Combine(Path.GetTempPath(), "OrderedWork-EquipmentSetTests",
                Guid.NewGuid().ToString("N"));
            try
            {
                EquipmentInventoryRules.IsDefResolved = defName => defName == "KnownRifle";
                EquipmentInventoryRules.IsHandEquippable = defName => defName == "KnownRifle";
                EquipmentSet set = new EquipmentSet
                {
                    Name = "Missing mod",
                    Role = EquipmentSetRole.Principal,
                    Cells = new List<CellRule>
                    {
                        Rule(TorsoShell(), "MissingModArmor", "KnownArmor"),
                        Rule(LegsShell(), "MissingModPants")
                    },
                    Inventory = new List<InventoryGroup>
                    {
                        Group("hand", 1, true, "MissingModRifle"),
                        Group("potion", 2, false, "MissingModPotion", "KnownPotion")
                    }
                };

                set.Normalize();
                Assert(set.HandGroup != null && set.HandGroup.Id == "hand",
                    "missing def hand group keeps EquipInHand on normalize");

                EquipmentSetJsonStore store = new EquipmentSetJsonStore(directory);
                Assert(store.Save(set), "missing-def set saved");
                EquipmentSet loaded = store.TryLoadById(set.Id);
                Assert(loaded != null, "missing-def set loaded");
                CellRule torso = loaded.Cells.First(rule => rule.Cell == TorsoShell());
                AssertSequence(new[] { "MissingModArmor", "KnownArmor" },
                    torso.Alternatives.Select(alternative => alternative.DefName));
                CellRule legs = loaded.Cells.First(rule => rule.Cell == LegsShell());
                AssertSequence(new[] { "MissingModPants" },
                    legs.Alternatives.Select(alternative => alternative.DefName));
                InventoryGroup hand = loaded.HandGroup;
                Assert(hand != null && hand.Id == "hand",
                    "missing def hand group keeps EquipInHand through JSON roundtrip");
                AssertSequence(new[] { "MissingModRifle" },
                    hand.Alternatives.Select(alternative => alternative.DefName));
                InventoryGroup potion = loaded.Inventory.First(group => group.Id == "potion");
                AssertSequence(new[] { "MissingModPotion", "KnownPotion" },
                    potion.Alternatives.Select(alternative => alternative.DefName));
                Assert(loaded.ExecutionOrder.Any(entry => entry.Kind == EquipmentEntryKind.ApparelCell
                    && entry.Cell == TorsoShell()), "unknown cell keeps its execution entry on load");
                Assert(loaded.ExecutionOrder.Any(entry => entry.Kind == EquipmentEntryKind.InventoryGroup
                    && entry.GroupId == "hand"), "unknown hand group keeps its execution entry on load");

                EquipmentInventoryRules.IsDefResolved = _ => true;
                EquipmentInventoryRules.IsHandEquippable = defName =>
                    defName == "KnownRifle" || defName == "MissingModRifle";
                loaded.Normalize();
                Assert(loaded.HandGroup != null && loaded.HandGroup.Id == "hand",
                    "hand mark survives normalization when the mod returns");
                Assert(EquipmentInventoryRules.IsHandHomogeneous(loaded.HandGroup),
                    "resolved hand group becomes valid when the mod returns");
            }
            finally
            {
                EquipmentInventoryRules.IsHandEquippable = _ => true;
                EquipmentInventoryRules.IsDefResolved = _ => true;
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static void TestUnknownDefsRemainReorderable()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey legs = LegsShell();
            EquipmentSet set = new EquipmentSet
            {
                Cells = new List<CellRule>
                {
                    Rule(torso, "MissingModCoat", "KnownCoat"),
                    Rule(legs, "MissingModPants")
                },
                Inventory = new List<InventoryGroup>
                {
                    Group("weapon", 1, true, "MissingModRifle", "KnownRifle")
                }
            };
            set.Normalize();

            CellRule torsoRule = set.Cells.First(rule => rule.Cell == torso);
            Assert(EquipmentSetEditing.MoveAlternative(torsoRule, "KnownCoat", 0),
                "known alternative moves above the unknown def");
            AssertSequence(new[] { "KnownCoat", "MissingModCoat" },
                torsoRule.Alternatives.OrderBy(alternative => alternative.Priority)
                    .Select(alternative => alternative.DefName));
            Assert(EquipmentSetEditing.MoveAlternative(torsoRule, "MissingModCoat", 0),
                "unknown alternative moves back to the top");
            AssertSequence(new[] { "MissingModCoat", "KnownCoat" },
                torsoRule.Alternatives.OrderBy(alternative => alternative.Priority)
                    .Select(alternative => alternative.DefName));

            InventoryGroup weapon = set.Inventory[0];
            Assert(EquipmentSetEditing.MoveGroupAlternative(weapon, "KnownRifle", 0),
                "known group alternative moves above the unknown def");
            AssertSequence(new[] { "KnownRifle", "MissingModRifle" },
                weapon.Alternatives.OrderBy(alternative => alternative.Priority)
                    .Select(alternative => alternative.DefName));
            List<InventoryLocalRow> rows = EquipmentInventoryViewRules.BuildSetLocalRows(
                weapon.Alternatives, null, null,
                new[] { "MissingModRifle", "KnownRifle" }, null, null);
            AssertSequence(new[] { "MissingModRifle", "KnownRifle" },
                rows.Select(row => row.DefName));

            EquipmentEntry torsoEntry = set.ExecutionOrder.First(entry =>
                entry.Kind == EquipmentEntryKind.ApparelCell && entry.Cell == torso);
            int targetIndex = set.ExecutionOrder.Count - 1;
            Assert(EquipmentSetEditing.MoveExecutionEntry(set, torsoEntry.Key, targetIndex),
                "unknown cell execution entry reorders");
            Assert(set.ExecutionOrder[targetIndex].Key == torsoEntry.Key,
                "unknown cell execution entry lands at the requested index");
        }

        private static void TestEquipmentResolverMissingDefTolerance()
        {
            ApparelSlotKey torso = TorsoShell();
            ApparelSlotKey head = new ApparelSlotKey("Human", "Head", "Shell");
            EquipmentSet set = new EquipmentSet
            {
                Id = "missing",
                Role = EquipmentSetRole.Principal,
                Cells = new List<CellRule>
                {
                    Rule(torso, "MissingModCoat", "KnownCoat"),
                    Rule(head, "MissingModHelmet")
                },
                Inventory = new List<InventoryGroup>
                {
                    Group("potion", 1, false, "MissingModPotion", "KnownPotion")
                }
            };

            EquipmentResolutionContext missingContext = Context(
                new[] { set },
                new[] { "KnownCoat", "KnownPotion" },
                Footprints(Footprint("KnownCoat", torso)),
                isApparelAvailable: _ => true);
            EquipmentPlan missingPlan = EquipmentResolver.Resolve(missingContext);

            Assert(missingPlan.Selections.All(selection =>
                    selection.DefName != "MissingModCoat"
                    && selection.DefName != "MissingModHelmet"),
                "unknown defs are never selected without a resolved footprint");
            Assert(missingPlan.ByCell.TryGetValue(torso, out EquipmentSelection? torsoSelection)
                && torsoSelection != null
                && torsoSelection.DefName == "KnownCoat",
                "known alternative still resolves next to the missing def");
            Assert(!missingPlan.ByCell.ContainsKey(head),
                "unknown-only cell does not block other cells");
            Assert(missingPlan.Conflicts.Any(conflict => conflict.DefName == "MissingModHelmet"),
                "unknown def is reported instead of throwing");
            InventoryPlanEntry potion = missingPlan.InventoryEntries.First(entry =>
                entry.GroupId == "potion");
            AssertSequence(new[] { "MissingModPotion", "KnownPotion" },
                potion.OrderedAlternatives.Select(alternative => alternative.DefName));

            EquipmentResolutionContext restoredContext = Context(
                new[] { set },
                new[] { "MissingModCoat", "MissingModHelmet", "KnownCoat", "KnownPotion" },
                Footprints(
                    Footprint("MissingModCoat", torso),
                    Footprint("MissingModHelmet", head),
                    Footprint("KnownCoat", torso)),
                isApparelAvailable: _ => true);
            EquipmentPlan restoredPlan = EquipmentResolver.Resolve(restoredContext);
            Assert(restoredPlan.ByCell.TryGetValue(torso, out EquipmentSelection? restoredTorso)
                && restoredTorso != null && restoredTorso.DefName == "MissingModCoat",
                "returning mod def resolves at its priority");
            Assert(restoredPlan.ByCell.TryGetValue(head, out EquipmentSelection? restoredHead)
                && restoredHead != null && restoredHead.DefName == "MissingModHelmet",
                "returning mod def becomes valid for decisions");
        }

        private static void TestMissingDefRequiredGroupSourceGuard()
        {
            string root = FindRepoRoot();
            string cards = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.Equipment.Pawn.Inventory.Expected.Cards.cs"));
            Assert(cards.IndexOf("if (def == null && !isPrimary)", StringComparison.Ordinal) < 0,
                "required inventory groups must not drop unresolved defs silently");
            Assert(cards.IndexOf("alternatives.Count == 0", StringComparison.Ordinal) >= 0,
                "required groups only skip identity-less empty entries");
            string expected = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.Equipment.Pawn.Inventory.Expected.cs"));
            Assert(expected.IndexOf("public string DefName", StringComparison.Ordinal) >= 0,
                "expected inventory entries keep a text def name independent of the ThingDef");
            string colors = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.Equipment.Pawn.Inventory.Expected.Colors.cs"));
            Assert(colors.IndexOf("item.Def == null", StringComparison.Ordinal) < 0,
                "override reasons use the text def name when the ThingDef is missing");
        }

        private static void TestMissingDefToleranceSourceGuards()
        {
            string root = FindRepoRoot();
            string available = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_EquipmentEditor.Available.cs"));
            Assert(available.IndexOf("catalog.Footprints.Values", StringComparison.Ordinal) >= 0,
                "available candidates come from resolved catalog footprints");
            Assert(available.IndexOf("GetNamedSilentFail(footprint.DefName)", StringComparison.Ordinal) >= 0,
                "available candidates resolve defs silently");
            Assert(available.IndexOf(".Where(def => def != null)", StringComparison.Ordinal) >= 0,
                "unresolved available defs are excluded");
            Assert(available.IndexOf("if (set == null || !catalog.Footprints.TryGetValue(defName",
                StringComparison.Ordinal) >= 0,
                "add-by-footprint rejects unresolved defs");
            string inventory = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_EquipmentEditor.Inventory.Helpers.cs"));
            Assert(inventory.IndexOf("DefDatabase<ThingDef>.AllDefsListForReading",
                StringComparison.Ordinal) >= 0,
                "inventory addable lists resolved defs only");
            string weapon = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_EquipmentEditor.Weapon.cs"));
            Assert(weapon.IndexOf("DefDatabase<ThingDef>.AllDefsListForReading",
                StringComparison.Ordinal) >= 0,
                "weapon addable lists resolved defs only");
            string scanner = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_WorkControlDetails.Equipment.Pawn.Addable.Scanner.cs"));
            Assert(scanner.IndexOf("DefDatabase<ThingDef>.AllDefsListForReading",
                StringComparison.Ordinal) >= 0,
                "required-group addable lists resolved defs only");
            string catalog = File.ReadAllText(Path.Combine(root, "Source", "Services",
                "EquipmentCatalogBuilder.cs"));
            Assert(catalog.IndexOf("DefDatabase<ThingDef>.AllDefsListForReading",
                StringComparison.Ordinal) >= 0
                && catalog.IndexOf("def == null || !def.IsApparel", StringComparison.Ordinal) >= 0,
                "catalog snapshots only resolved apparel defs");
            string editor = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_EquipmentEditor.cs"));
            Assert(editor.IndexOf("return def == null ? defName : def.LabelCap.ToString();",
                StringComparison.Ordinal) >= 0,
                "editor labels fall back to the stored text def name");
            string icon = File.ReadAllText(Path.Combine(root, "Source", "Services",
                "ApparelIconResolver.cs"));
            Assert(icon.IndexOf("GetNamedSilentFail(defName)?.uiIcon", StringComparison.Ordinal) >= 0,
                "icon lookup tolerates missing defs");
            string localGroups = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_EquipmentEditor.Added.Local.Groups.cs"));
            Assert(localGroups.IndexOf("EquipmentSetEditing.MoveAlternative(rule, defName, targetIndex)",
                StringComparison.Ordinal) >= 0,
                "local cell reorder uses the pure def-name rule");
            Assert(localGroups.IndexOf("EquipmentSetEditing.MoveExecutionEntry(set, sourceEntry.Key, index)",
                StringComparison.Ordinal) >= 0,
                "local cell header reorder needs no resolved footprint");
            Assert(localGroups.IndexOf("EquipmentSetEditing.MoveGroupAlternative(HandGroup(),",
                StringComparison.Ordinal) >= 0,
                "local weapon reorder needs no resolved footprint");
            string addedGlobal = File.ReadAllText(Path.Combine(root, "Source", "UI", "Dialogs",
                "Dialog_EquipmentEditor.Added.Global.cs"));
            Assert(addedGlobal.IndexOf("EquipmentSetEditing.MoveExecutionGroup(set, sourceEntry.Key, index)",
                StringComparison.Ordinal) >= 0,
                "global row reorder needs no resolved footprint");
        }

        private static void TestMissingDefExecutionSourceGuards()
        {
            string root = FindRepoRoot();
            string defRules = File.ReadAllText(Path.Combine(root, "Source", "Services",
                "EquipmentDefRules.cs"));
            Assert(defRules.IndexOf("EquipmentInventoryRules.IsDefResolved =",
                StringComparison.Ordinal) >= 0,
                "RimWorld def rules register the def presence seam");
            Assert(defRules.IndexOf("HasThingDef", StringComparison.Ordinal) >= 0,
                "def presence resolves through GetNamedSilentFail");
            string planner = File.ReadAllText(Path.Combine(root, "Source", "Services",
                "EquipmentInventoryPlanner.cs"));
            Assert(planner.IndexOf("GetNamedSilentFail(alternative.DefName)",
                StringComparison.Ordinal) >= 0
                && planner.IndexOf("if (def == null)", StringComparison.Ordinal) >= 0,
                "inventory execution skips unresolved defs");
            Assert(planner.IndexOf("GetNamedSilentFail(better.DefName)",
                StringComparison.Ordinal) >= 0,
                "inventory upgrade skips unresolved defs");
            string stock = File.ReadAllText(Path.Combine(root, "Source", "Services",
                "EquipmentStockService.cs"));
            Assert(stock.IndexOf("GetNamedSilentFail(defName)", StringComparison.Ordinal) >= 0
                && stock.IndexOf("if (def == null || pawn.Map == null)", StringComparison.Ordinal) >= 0,
                "stock searches tolerate missing defs");
            Assert(stock.IndexOf("if (pawn?.inventory?.innerContainer == null || def == null)",
                StringComparison.Ordinal) >= 0,
                "inventory counting tolerates missing defs");
            string primary = File.ReadAllText(Path.Combine(root, "Source", "Services",
                "EquipmentPrimaryPlanner.cs"));
            Assert(primary.IndexOf("FindInventoryEquipment(", StringComparison.Ordinal) >= 0
                && primary.IndexOf("FindAvailableEquipment(", StringComparison.Ordinal) >= 0,
                "primary planning relies on silent stock lookups");
        }

        private static void TestSnapshotExportCreatesGlobalRecord()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                EquipmentSet other = new EquipmentSet
                {
                    Id = "other-global",
                    Name = "Other",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "OtherCoat") }
                };
                Assert(store.Save(other), "unrelated global set saves");
                string otherPath = store.PathFor("other-global");
                string otherBefore = File.ReadAllText(otherPath);
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);
                EquipmentSet source = new EquipmentSet
                {
                    Id = "local-1",
                    Name = "  Field Kit  ",
                    Role = EquipmentSetRole.Emergency,
                    Order = 4,
                    WorkTypeDefName = "Doctor",
                    Cells = new List<CellRule>
                    {
                        Rule(TorsoShell(), "MissingModCoat", "KnownCoat")
                    },
                    Inventory = new List<InventoryGroup>
                    {
                        Group("potion", 2, false, "MissingModPotion", "KnownPotion")
                    }
                };

                ExportEquipmentSetResult result = service.ExportTagToGlobal(source);

                Assert(result.Success, "new global export succeeds: " + result.Message);
                AssertEqual(SnapshotTransferCode.None, result.ErrorCode);
                AssertEqual("local-1", result.GlobalId);
                AssertEqual("Field Kit", result.GlobalName);
                Assert(!result.ReplacedExisting, "new export is not a replacement");
                Assert(File.Exists(result.Path), "export writes the global record file immediately");
                Assert(!File.Exists(result.Path + ".tmp"), "atomic save leaves no temp file");
                EquipmentSet? global = store.TryLoadById("local-1");
                Assert(global != null, "exported global set loads");
                AssertEqual("Field Kit", global.Name);
                AssertEqual("Doctor", global.WorkTypeDefName);
                Assert(global.Role == EquipmentSetRole.Emergency && global.Order == 4,
                    "export preserves role and order");
                CellRule torso = global.Cells.First(rule => rule.Cell == TorsoShell());
                AssertSequence(new[] { "MissingModCoat", "KnownCoat" },
                    torso.Alternatives.Select(alternative => alternative.DefName));
                AssertSequence(new[] { "MissingModPotion", "KnownPotion" },
                    global.Inventory[0].Alternatives.Select(alternative => alternative.DefName));
                AssertEqual("  Field Kit  ", source.Name);
                AssertEqual("", source.ModifiedUtc);
                Assert(otherBefore == File.ReadAllText(otherPath), "unrelated global file is untouched");
                AssertEqual(2, store.LoadAll().Count);

                SnapshotEnvelope envelope = SnapshotEnvelopeWith(new SnapshotObject
                {
                    Data = new EquipmentSet
                    {
                        Id = "snapshot-1",
                        Name = "Snapshot Kit",
                        Cells = new List<CellRule> { Rule(LegsShell(), "SnapshotPants") }
                    }
                });
                ExportEquipmentSetResult fromSnapshot = service.ExportTagToGlobal(envelope);
                Assert(fromSnapshot.Success, "snapshot content export succeeds: " + fromSnapshot.Message);
                Assert(store.TryLoadById("snapshot-1") != null,
                    "snapshot content export creates a global library record");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestSnapshotExportSameIdUpdatesKeepingIdentity()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                EquipmentSet existing = new EquipmentSet
                {
                    Id = "shared-id",
                    Name = "Field Kit",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "OldCoat") }
                };
                Assert(store.Save(existing), "existing global set saves");
                EquipmentSet other = new EquipmentSet { Id = "other", Name = "Other" };
                Assert(store.Save(other), "unrelated global set saves");
                string otherPath = store.PathFor("other");
                string otherBefore = File.ReadAllText(otherPath);
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);
                EquipmentSet export = new EquipmentSet
                {
                    Id = "shared-id",
                    Name = "Field Kit",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "NewCoat") }
                };

                ExportEquipmentSetResult result = service.ExportTagToGlobal(export);

                Assert(result.Success, "same id export succeeds: " + result.Message);
                Assert(result.ReplacedExisting, "same id export updates the existing global record");
                AssertEqual("shared-id", result.GlobalId);
                AssertEqual("Field Kit", result.GlobalName);
                EquipmentSet? updated = store.TryLoadById("shared-id");
                Assert(updated != null && updated.Name == "Field Kit",
                    "same id update keeps the global name and id");
                AssertEqual("NewCoat", updated.Cells[0].Alternatives[0].DefName);
                string backupPath = result.Path + ".bak";
                Assert(File.Exists(backupPath), "same id update keeps the existing .bak mechanism");
                EquipmentSet? backup = store.TryLoad(backupPath);
                Assert(backup != null && backup.Name == "Field Kit", "backup keeps the previous record");
                AssertEqual("OldCoat", backup.Cells[0].Alternatives[0].DefName);
                Assert(otherBefore == File.ReadAllText(otherPath), "unrelated global file is untouched");
                AssertEqual(2, store.LoadAll().Count);
                AssertEqual("", export.ModifiedUtc);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestSnapshotExportNameConflictAndReplaceGlobal()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                EquipmentSet existing = new EquipmentSet
                {
                    Id = "global-kit",
                    Name = "Kit",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "OldCoat") }
                };
                EquipmentSet other = new EquipmentSet { Id = "other", Name = "Other" };
                Assert(store.Save(existing), "existing global kit saves");
                Assert(store.Save(other), "other global saves");
                string otherPath = store.PathFor("other");
                string otherBefore = File.ReadAllText(otherPath);
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);
                EquipmentSet incoming = new EquipmentSet
                {
                    Id = "new-local-id",
                    Name = "Kit",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "NewCoat") }
                };

                ExportEquipmentSetResult conflict = service.ExportTagToGlobal(incoming);
                Assert(!conflict.Success, "same name with a different id is a conflict");
                AssertEqual(SnapshotTransferCode.NameConflict, conflict.ErrorCode);
                AssertEqual("global-kit", conflict.ConflictId);
                AssertEqual("Kit", conflict.ConflictName);
                Assert(!File.Exists(store.PathFor("new-local-id")),
                    "name conflict writes no new global file");
                EquipmentSet? unchanged = store.TryLoadById("global-kit");
                Assert(unchanged != null && unchanged.Cells[0].Alternatives[0].DefName == "OldCoat",
                    "name conflict leaves the existing global content unchanged");

                ExportEquipmentSetResult missingTarget = service.ExportTagToGlobal(incoming,
                    replaceGlobalId: "missing-global");
                Assert(!missingTarget.Success, "explicit replace target must exist");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missingTarget.ErrorCode);
                Assert(!File.Exists(store.PathFor("new-local-id")),
                    "missing replace target writes nothing");

                ExportEquipmentSetResult replaced = service.ExportTagToGlobal(incoming,
                    replaceGlobalId: "global-kit");
                Assert(replaced.Success, "explicit global replace succeeds: " + replaced.Message);
                Assert(replaced.ReplacedExisting, "explicit global replace reports replacement");
                AssertEqual("global-kit", replaced.GlobalId);
                AssertEqual("Kit", replaced.GlobalName);
                EquipmentSet? after = store.TryLoadById("global-kit");
                Assert(after != null && after.Id == "global-kit" && after.Name == "Kit",
                    "global replace preserves the existing global name and id");
                AssertEqual("NewCoat", after.Cells[0].Alternatives[0].DefName);
                Assert(!File.Exists(store.PathFor("new-local-id")),
                    "global replace never writes under the incoming id");
                Assert(File.Exists(store.PathFor("global-kit") + ".bak"),
                    "global replace keeps the previous record backup");
                Assert(otherBefore == File.ReadAllText(otherPath), "unrelated global file is untouched");
                AssertEqual(2, store.LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestSnapshotImportCreatesFreshLocalCopyWithUniqueName()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                EquipmentSet global = new EquipmentSet
                {
                    Id = "global-kit",
                    Name = "Kit",
                    Role = EquipmentSetRole.Principal,
                    Order = 3,
                    WorkTypeDefName = "Doctor",
                    Cells = new List<CellRule>
                    {
                        Rule(TorsoShell(), "MissingModCoat", "KnownCoat")
                    },
                    Inventory = new List<InventoryGroup>
                    {
                        Group("potion", 2, false, "MissingModPotion", "KnownPotion")
                    }
                };
                Assert(store.Save(global), "global source saves");
                string globalPath = store.PathFor("global-kit");
                string globalBefore = File.ReadAllText(globalPath);
                SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                    new[]
                    {
                        new EquipmentSet { Id = "local-kit", Name = "Kit" },
                        new EquipmentSet { Id = "local-other", Name = "Other" }
                    },
                    null,
                    initialized: true);
                int revision = config.Revision;
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);
                Func<string, bool> known = name => name == "KnownCoat" || name == "KnownPotion";

                ImportEquipmentSetResult first = service.ImportTagFromGlobal(config, "global-kit",
                    requestedName: null, isDefKnown: known);

                Assert(first.Success, "import succeeds: " + first.Message);
                Assert(first.LocalSet != null, "import returns the fresh local set");
                Assert(first.LocalSet.Id != "global-kit", "import creates a fresh id");
                Assert(!string.IsNullOrWhiteSpace(first.LocalSet.Id), "fresh id is non-empty");
                AssertEqual("Kit (Imported)", first.LocalSet.Name);
                Assert(first.Warnings.Any(warning => warning.Code == SnapshotCode.MissingDef
                        && warning.DefName == "MissingModCoat"),
                    "missing def warning is returned while the def is kept");
                Assert(first.Warnings.Any(warning => warning.Code == SnapshotCode.MissingDef
                        && warning.DefName == "MissingModPotion"),
                    "missing inventory def warning is returned");
                Assert(config.Revision > revision, "import bumps the local revision");
                SaveEquipmentConfigLocalStore local = new SaveEquipmentConfigLocalStore(config);
                EquipmentSet? stored = local.TryLoadById(first.LocalSet.Id);
                Assert(stored != null, "imported local set persists in the save container");
                AssertSequence(new[] { "MissingModCoat", "KnownCoat" },
                    stored.Cells[0].Alternatives.Select(alternative => alternative.DefName));
                Assert(stored.Role == EquipmentSetRole.Principal && stored.Order == 3,
                    "import preserves role and order");
                AssertEqual("Doctor", stored.WorkTypeDefName);
                EquipmentSet? other = local.TryLoadById("local-other");
                Assert(other != null && other.Name == "Other", "unrelated local set is unchanged");

                ImportEquipmentSetResult second = service.ImportTagFromGlobal(config, "global-kit",
                    requestedName: null, isDefKnown: known);
                Assert(second.Success, "second import succeeds");
                AssertEqual("Kit (Imported 2)", second.LocalSet.Name);
                Assert(second.LocalSet.Id != first.LocalSet.Id, "each import gets its own id");

                ImportEquipmentSetResult custom = service.ImportTagFromGlobal(config, "global-kit",
                    requestedName: "  Custom Kit  ", isDefKnown: known);
                Assert(custom.Success, "custom local name import succeeds: " + custom.Message);
                AssertEqual("Custom Kit", custom.LocalSet.Name);

                ImportEquipmentSetResult colliding = service.ImportTagFromGlobal(config, "global-kit",
                    requestedName: "Kit", isDefKnown: known);
                Assert(colliding.Success, "explicit colliding name resolves with a readable suffix");
                AssertEqual("Kit (Imported 3)", colliding.LocalSet.Name);
                Assert(globalBefore == File.ReadAllText(globalPath),
                    "import never modifies the global library file");
                AssertEqual(6, local.LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestSnapshotReplaceLocalContentRequiresConfirmAndKeepsIdentity()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                EquipmentSet global = new EquipmentSet
                {
                    Id = "global-new",
                    Name = "Global Source",
                    Role = EquipmentSetRole.Emergency,
                    Order = 7,
                    WorkTypeDefName = "Cook",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "NewCoat") },
                    Inventory = new List<InventoryGroup>
                    {
                        Group("food", 5, false, "Meal")
                    }
                };
                Assert(store.Save(global), "global source saves");
                string globalPath = store.PathFor("global-new");
                string globalBefore = File.ReadAllText(globalPath);
                SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                    new[]
                    {
                        new EquipmentSet
                        {
                            Id = "target-local",
                            Name = "Target",
                            Cells = new List<CellRule> { Rule(TorsoShell(), "OldCoat") }
                        },
                        new EquipmentSet { Id = "local-other", Name = "Other" }
                    },
                    new Dictionary<string, string> { { "Cook", "target-local" } },
                    initialized: true);
                int revision = config.Revision;
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);

                ReplaceEquipmentSetResult unconfirmed = service.ReplaceLocalTagContent(config,
                    "target-local", "global-new", confirmReplace: false);
                Assert(!unconfirmed.Success, "replace requires confirmation");
                AssertEqual(SnapshotTransferCode.ConfirmationRequired, unconfirmed.ErrorCode);
                AssertEqual(revision, config.Revision);
                Assert(!Directory.Exists(backups), "unconfirmed replace writes no backup");
                SaveEquipmentConfigLocalStore local = new SaveEquipmentConfigLocalStore(config);
                EquipmentSet? stillOld = local.TryLoadById("target-local");
                Assert(stillOld != null && stillOld.Cells[0].Alternatives[0].DefName == "OldCoat",
                    "unconfirmed replace leaves the local target unchanged");

                ReplaceEquipmentSetResult replaced = service.ReplaceLocalTagContent(config,
                    "target-local", "global-new", confirmReplace: true);
                Assert(replaced.Success, "confirmed replace succeeds: " + replaced.Message);
                AssertEqual("target-local", replaced.LocalSet.Id);
                AssertEqual("Target", replaced.LocalSet.Name);
                AssertEqual("target-local", replaced.TargetId);
                AssertEqual("Target", replaced.TargetName);
                Assert(replaced.LocalSet.Role == EquipmentSetRole.Emergency
                        && replaced.LocalSet.Order == 7
                        && replaced.LocalSet.WorkTypeDefName == "Cook",
                    "replace copies all content fields");
                AssertEqual("NewCoat", replaced.LocalSet.Cells[0].Alternatives[0].DefName);
                AssertEqual("Meal", replaced.LocalSet.Inventory[0].Alternatives[0].DefName);
                EquipmentSet? stored = local.TryLoadById("target-local");
                Assert(stored != null && stored.Name == "Target",
                    "stored target keeps its local name and id");
                AssertEqual("NewCoat", stored.Cells[0].Alternatives[0].DefName);
                EquipmentSet? other = local.TryLoadById("local-other");
                Assert(other != null && other.Name == "Other", "unrelated local set is unchanged");
                AssertEqual("target-local", local.GetWorkTypeSetId("Cook"));
                Assert(config.Revision > revision, "replace bumps the local revision");
                Assert(globalBefore == File.ReadAllText(globalPath),
                    "replace never modifies the global source file");
                Assert(!string.IsNullOrWhiteSpace(replaced.BackupPath) && File.Exists(replaced.BackupPath),
                    "replace writes a pre-import backup");

                int backupsBefore = Directory.GetFiles(backups).Length;
                int revisionAfter = config.Revision;
                ReplaceEquipmentSetResult missing = service.ReplaceLocalTagContent(config,
                    "missing-target", "global-new", confirmReplace: true);
                Assert(!missing.Success, "missing target is rejected");
                AssertEqual(SnapshotTransferCode.TargetNotFound, missing.ErrorCode);
                AssertEqual(revisionAfter, config.Revision);
                AssertEqual(backupsBefore, Directory.GetFiles(backups).Length);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestSnapshotNameValidationRejectsUnsafeNames()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);
                EquipmentSet source = new EquipmentSet
                {
                    Id = "bad-export",
                    Name = "Kit",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "Coat") }
                };

                foreach ((string raw, SaveNameError expected) in new[]
                {
                    ("", SaveNameError.Empty),
                    ("   ", SaveNameError.Empty),
                    ("Bad/Name", SaveNameError.InvalidCharacter),
                    ("CON", SaveNameError.ReservedDeviceName),
                    ("Trailing.", SaveNameError.TrailingDotOrSpace),
                    ("Tab\tName", SaveNameError.ControlCharacter)
                })
                {
                    ExportEquipmentSetResult invalid = service.ExportTagToGlobal(source,
                        requestedName: raw);
                    Assert(!invalid.Success, "unsafe export name is rejected: " + raw);
                    AssertEqual(SnapshotTransferCode.InvalidName, invalid.ErrorCode);
                    Assert(invalid.NameError == expected,
                        "unsafe export name reports " + expected + " for '" + raw + "'");
                }
                Assert(!Directory.Exists(library) || Directory.GetFiles(library).Length == 0,
                    "rejected export names write no global file");

                ExportEquipmentSetResult caseLower = service.ExportTagToGlobal(
                    new EquipmentSet { Id = "case-a", Name = "kit" });
                ExportEquipmentSetResult caseUpper = service.ExportTagToGlobal(
                    new EquipmentSet { Id = "case-b", Name = "Kit" });
                Assert(caseLower.Success && caseUpper.Success,
                    "case variants remain distinct exact names");

                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                EquipmentSet global = new EquipmentSet
                {
                    Id = "global-1",
                    Name = "Valid",
                    Cells = new List<CellRule> { Rule(TorsoShell(), "Coat") }
                };
                Assert(store.Save(global), "valid global source saves");
                EquipmentSet invalidSourceName = new EquipmentSet
                {
                    Id = "global-bad-name",
                    Name = "Bad/Name"
                };
                Assert(store.Save(invalidSourceName), "treated-as-malformed name fixture saves raw");
                SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                    new[] { new EquipmentSet { Id = "local", Name = "Local" } }, null, true);
                int revision = config.Revision;

                ImportEquipmentSetResult invalidRequested = service.ImportTagFromGlobal(config,
                    "global-1", requestedName: "Bad:Name");
                Assert(!invalidRequested.Success, "unsafe import name is rejected");
                AssertEqual(SnapshotTransferCode.InvalidName, invalidRequested.ErrorCode);
                Assert(invalidRequested.NameError == SaveNameError.InvalidCharacter,
                    "unsafe import name reports the invalid character error");
                AssertEqual(revision, config.Revision);
                Assert(!Directory.Exists(backups), "rejected import name writes no backup");

                ImportEquipmentSetResult invalidSource = service.ImportTagFromGlobal(config,
                    "global-bad-name", requestedName: null);
                Assert(!invalidSource.Success, "unsafe automatic import name is rejected");
                AssertEqual(SnapshotTransferCode.InvalidName, invalidSource.ErrorCode);
                AssertEqual(revision, config.Revision);
                AssertEqual(1, new SaveEquipmentConfigLocalStore(config).LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestSnapshotInvalidGlobalFilesAbortWithoutMutation()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                Assert(store.Save(new EquipmentSet { Id = "good", Name = "Good" }),
                    "valid global set saves");
                string goodPath = store.PathFor("good");
                string goodBefore = File.ReadAllText(goodPath);
                Directory.CreateDirectory(library);
                File.WriteAllText(store.PathFor("broken"), "{ not json");
                File.WriteAllText(store.PathFor("legacy"),
                    "{\n  \"SchemaVersion\": 2,\n  \"Id\": \"legacy\",\n  \"Name\": \"Legacy\"\n}");
                File.WriteAllText(store.PathFor("wrong-format"),
                    "{\n  \"format\": \"orderedwork.snapshot\",\n  \"schemaVersion\": 1,\n  \"objects\": []\n}");
                SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                    new[] { new EquipmentSet { Id = "local", Name = "Local" } }, null, true);
                int revision = config.Revision;
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);

                ImportEquipmentSetResult broken = service.ImportTagFromGlobal(config, "broken");
                Assert(!broken.Success, "malformed global file import aborts");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, broken.ErrorCode);
                Assert(!string.IsNullOrWhiteSpace(broken.Message), "error result carries a message");
                AssertEqual(revision, config.Revision);
                Assert(!Directory.Exists(backups), "aborted import writes no backup");

                ImportEquipmentSetResult legacy = service.ImportTagFromGlobal(config, "legacy");
                Assert(!legacy.Success, "unsupported schema import aborts");
                AssertEqual(SnapshotTransferCode.UnsupportedSchema, legacy.ErrorCode);
                AssertEqual(revision, config.Revision);

                ImportEquipmentSetResult wrongFormat = service.ImportTagFromGlobal(config, "wrong-format");
                Assert(!wrongFormat.Success, "wrong format global file import aborts");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, wrongFormat.ErrorCode);

                ImportEquipmentSetResult missing = service.ImportTagFromGlobal(config, "missing");
                Assert(!missing.Success, "missing global file import aborts");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missing.ErrorCode);

                GlobalLibraryListResult listed = service.ListGlobalLibrary();
                Assert(listed.Success, "listing tolerates malformed files and reports diagnostics");
                AssertSequence(new[] { "good" }, listed.Sets.Select(set => set.Id));
                AssertEqual(3, listed.Diagnostics.Count);

                ExportEquipmentSetResult blockedExport = service.ExportTagToGlobal(
                    new EquipmentSet { Id = "new-id", Name = "New Kit" });
                Assert(!blockedExport.Success, "export aborts when the global library contains malformed files");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, blockedExport.ErrorCode);
                Assert(!File.Exists(store.PathFor("new-id")), "blocked export writes no file");
                Assert(goodBefore == File.ReadAllText(goodPath), "valid global file is unchanged");
                AssertEqual(revision, config.Revision);
                AssertEqual(1, new SaveEquipmentConfigLocalStore(config).LoadAll().Count);

                ReplaceEquipmentSetResult brokenReplace = service.ReplaceLocalTagContent(config,
                    "local", "broken", confirmReplace: true);
                Assert(!brokenReplace.Success, "replace from malformed global aborts");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, brokenReplace.ErrorCode);
                AssertEqual(revision, config.Revision);
                AssertEqual(1, new SaveEquipmentConfigLocalStore(config).LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestSnapshotBackupCreatedAndFailureAborts()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            string failedRoot = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                Assert(store.Save(new EquipmentSet { Id = "global-1", Name = "Global" }),
                    "global source saves");
                SaveEquipmentConfig config = SaveEquipmentConfigRules.CreateFromSource(
                    new[]
                    {
                        new EquipmentSet
                        {
                            Id = "local-existing",
                            Name = "Existing Local",
                            Cells = new List<CellRule> { Rule(TorsoShell(), "OldCoat") }
                        }
                    },
                    null,
                    true);
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);
                DateTime fixedTime = new DateTime(2026, 12, 24, 12, 34, 56, DateTimeKind.Utc);

                ImportEquipmentSetResult imported = service.ImportTagFromGlobal(config, "global-1",
                    requestedName: "Imported Name", utcNow: () => fixedTime);

                Assert(imported.Success, "import with backup succeeds: " + imported.Message);
                string expectedBackup = Path.Combine(backups, "import-20261224123456.owcfg.json");
                AssertEqual(expectedBackup, imported.BackupPath);
                Assert(File.Exists(expectedBackup), "pre-import backup file exists at the fixed path");
                SnapshotEnvelope backup = System.Text.Json.JsonSerializer.Deserialize<SnapshotEnvelope>(
                    File.ReadAllText(expectedBackup));
                Assert(backup != null && backup.Format == SnapshotEnvelope.CurrentFormat,
                    "backup uses the snapshot envelope format");
                AssertEqual(1, backup.Objects.Count);
                AssertEqual("local-existing", backup.Objects[0].Data.Id);
                AssertEqual("Existing Local", backup.Objects[0].Data.Name);
                AssertEqual("OldCoat", backup.Objects[0].Data.Cells[0].Alternatives[0].DefName);
                Assert(!backup.Objects[0].Data.Name.Contains("Imported Name"),
                    "backup records the pre-import state only");

                string failedLibrary = Path.Combine(failedRoot, "EquipmentSets");
                string failedBackups = Path.Combine(failedRoot, "backups");
                EquipmentSetJsonStore failedStore = new EquipmentSetJsonStore(failedLibrary);
                Assert(failedStore.Save(new EquipmentSet { Id = "global-2", Name = "Global Two" }),
                    "failed-backup global source saves");
                Directory.CreateDirectory(failedRoot);
                File.WriteAllText(failedBackups, "backup path is a file");
                SaveEquipmentConfig local = SaveEquipmentConfigRules.CreateFromSource(
                    new[] { new EquipmentSet { Id = "target", Name = "Target" } }, null, true);
                int revision = local.Revision;
                EquipmentSetSnapshotService failing = new EquipmentSetSnapshotService(
                    failedLibrary, failedBackups);

                ImportEquipmentSetResult backupFailed = failing.ImportTagFromGlobal(local,
                    "global-2", requestedName: "Blocked");
                Assert(!backupFailed.Success, "backup failure aborts the import");
                AssertEqual(SnapshotTransferCode.BackupFailed, backupFailed.ErrorCode);
                AssertEqual(revision, local.Revision);
                AssertEqual(1, new SaveEquipmentConfigLocalStore(local).LoadAll().Count);

                ReplaceEquipmentSetResult replaceBackupFailed = failing.ReplaceLocalTagContent(local,
                    "target", "global-2", confirmReplace: true);
                Assert(!replaceBackupFailed.Success, "backup failure aborts replace");
                AssertEqual(SnapshotTransferCode.BackupFailed, replaceBackupFailed.ErrorCode);
                AssertEqual(revision, local.Revision);
                EquipmentSet? target = new SaveEquipmentConfigLocalStore(local).TryLoadById("target");
                Assert(target != null && target.Name == "Target",
                    "backup failure leaves the local target unchanged");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
                if (Directory.Exists(failedRoot))
                {
                    Directory.Delete(failedRoot, true);
                }
            }
        }

        private static void TestSnapshotReplaceGlobalContentKeepsTargetIdentity()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                EquipmentSet target = new EquipmentSet
                {
                    Id = "global-target",
                    Name = "Target Global",
                    Role = EquipmentSetRole.Principal,
                    Cells = new List<CellRule> { Rule(TorsoShell(), "OldCoat") }
                };
                EquipmentSet source = new EquipmentSet
                {
                    Id = "global-source",
                    Name = "Source Global",
                    Role = EquipmentSetRole.Emergency,
                    Order = 4,
                    WorkTypeDefName = "Cook",
                    Cells = new List<CellRule>
                    {
                        Rule(TorsoShell(), "NewCoat", "MissingModCoat")
                    },
                    Inventory = new List<InventoryGroup>
                    {
                        Group("food", 3, false, "Meal", "MissingModMeal")
                    }
                };
                EquipmentSet other = new EquipmentSet { Id = "other", Name = "Other" };
                Assert(store.Save(target), "global target saves");
                Assert(store.Save(source), "global source saves");
                Assert(store.Save(other), "unrelated global saves");
                string sourceBefore = File.ReadAllText(store.PathFor("global-source"));
                string otherBefore = File.ReadAllText(store.PathFor("other"));
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);
                Func<string, bool> known = name => name == "NewCoat" || name == "Meal";

                ReplaceEquipmentSetResult unconfirmed = service.ReplaceGlobalTagContent(
                    "global-target", "global-source", confirmReplace: false, isDefKnown: known);
                Assert(!unconfirmed.Success, "global replace requires confirmation");
                AssertEqual(SnapshotTransferCode.ConfirmationRequired, unconfirmed.ErrorCode);
                EquipmentSet? unchanged = store.TryLoadById("global-target");
                Assert(unchanged != null && unchanged.Cells[0].Alternatives[0].DefName == "OldCoat",
                    "unconfirmed global replace leaves target unchanged");

                ReplaceEquipmentSetResult missingTarget = service.ReplaceGlobalTagContent(
                    "missing", "global-source", confirmReplace: true, isDefKnown: known);
                Assert(!missingTarget.Success, "missing global target aborts");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missingTarget.ErrorCode);

                ReplaceEquipmentSetResult missingSource = service.ReplaceGlobalTagContent(
                    "global-target", "missing", confirmReplace: true, isDefKnown: known);
                Assert(!missingSource.Success, "missing global source aborts");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missingSource.ErrorCode);
                unchanged = store.TryLoadById("global-target");
                Assert(unchanged != null && unchanged.Cells[0].Alternatives[0].DefName == "OldCoat",
                    "missing source leaves target unchanged");

                ReplaceEquipmentSetResult replaced = service.ReplaceGlobalTagContent(
                    "global-target", "global-source", confirmReplace: true, isDefKnown: known);
                Assert(replaced.Success, "confirmed global replace succeeds: " + replaced.Message);
                AssertEqual("global-target", replaced.TargetId);
                AssertEqual("Target Global", replaced.TargetName);
                Assert(replaced.Warnings.Any(warning => warning.Code == SnapshotCode.MissingDef
                        && warning.DefName == "MissingModCoat"),
                    "global replace reports missing cell defs");
                Assert(replaced.Warnings.Any(warning => warning.Code == SnapshotCode.MissingDef
                        && warning.DefName == "MissingModMeal"),
                    "global replace reports missing inventory defs");
                EquipmentSet? after = store.TryLoadById("global-target");
                Assert(after != null, "replaced target still loads");
                AssertEqual("global-target", after.Id);
                AssertEqual("Target Global", after.Name);
                Assert(after.Role == EquipmentSetRole.Emergency && after.Order == 4
                        && after.WorkTypeDefName == "Cook",
                    "global replace copies all content fields");
                AssertSequence(new[] { "NewCoat", "MissingModCoat" },
                    after.Cells[0].Alternatives.Select(alternative => alternative.DefName));
                AssertEqual("Meal", after.Inventory[0].Alternatives[0].DefName);
                Assert(sourceBefore == File.ReadAllText(store.PathFor("global-source")),
                    "global replace never modifies the source file");
                Assert(otherBefore == File.ReadAllText(store.PathFor("other")),
                    "global replace never modifies unrelated files");
                Assert(File.Exists(store.PathFor("global-target") + ".bak"),
                    "global replace keeps the previous record backup");

                Directory.CreateDirectory(library);
                File.WriteAllText(store.PathFor("broken"), "{ not json");
                File.WriteAllText(store.PathFor("legacy"),
                    "{\n  \"SchemaVersion\": 2,\n  \"Id\": \"legacy\",\n  \"Name\": \"Legacy\"\n}");
                string targetBefore = File.ReadAllText(store.PathFor("global-target"));
                ReplaceEquipmentSetResult invalidSource = service.ReplaceGlobalTagContent(
                    "global-target", "broken", confirmReplace: true, isDefKnown: known);
                Assert(!invalidSource.Success, "malformed global source aborts replace");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, invalidSource.ErrorCode);
                Assert(targetBefore == File.ReadAllText(store.PathFor("global-target")),
                    "malformed global source leaves target unchanged");

                ReplaceEquipmentSetResult invalidTarget = service.ReplaceGlobalTagContent(
                    "broken", "global-source", confirmReplace: true, isDefKnown: known);
                Assert(!invalidTarget.Success, "malformed global target aborts replace");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, invalidTarget.ErrorCode);
                AssertEqual(sourceBefore, File.ReadAllText(store.PathFor("global-source")));

                ReplaceEquipmentSetResult unsupportedSource = service.ReplaceGlobalTagContent(
                    "global-target", "legacy", confirmReplace: true, isDefKnown: known);
                Assert(!unsupportedSource.Success, "unsupported global source schema aborts replace");
                AssertEqual(SnapshotTransferCode.UnsupportedSchema, unsupportedSource.ErrorCode);
                Assert(targetBefore == File.ReadAllText(store.PathFor("global-target")),
                    "unsupported global source leaves target unchanged");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestSnapshotGlobalLibraryStrictLoadAndDelete()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-SnapshotServiceTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "EquipmentSets");
            string backups = Path.Combine(root, "backups");
            try
            {
                EquipmentSetJsonStore store = new EquipmentSetJsonStore(library);
                Assert(store.Save(new EquipmentSet { Id = "good", Name = "Good" }),
                    "valid global tag saves");
                Directory.CreateDirectory(library);
                File.WriteAllText(store.PathFor("broken"), "{ not json");
                File.WriteAllText(store.PathFor("legacy"),
                    "{\n  \"SchemaVersion\": 2,\n  \"Id\": \"legacy\",\n  \"Name\": \"Legacy\"\n}");
                string brokenBefore = File.ReadAllText(store.PathFor("broken"));
                EquipmentSetSnapshotService service = new EquipmentSetSnapshotService(library, backups);

                Assert(service.TryLoadGlobalTag("good", out EquipmentSet? good, out _, out _)
                        && good != null && good.Name == "Good",
                    "strict global load reads a valid tag");
                Assert(!service.TryLoadGlobalTag("broken", out _, out string brokenCode, out _),
                    "strict global load rejects a malformed tag without repair");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, brokenCode);
                Assert(!service.TryLoadGlobalTag("legacy", out _, out string legacyCode, out _),
                    "strict global load rejects an unsupported schema");
                AssertEqual(SnapshotTransferCode.UnsupportedSchema, legacyCode);
                Assert(!service.TryLoadGlobalTag("missing", out _, out string missingCode, out _),
                    "strict global load reports a missing tag");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missingCode);

                Assert(service.DeleteGlobalTag("good", out _, out _), "valid global tag deletes");
                Assert(!File.Exists(store.PathFor("good")), "deleted global file is removed");
                Assert(!service.DeleteGlobalTag("broken", out string brokenDeleteCode, out _),
                    "malformed global tag delete aborts");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, brokenDeleteCode);
                Assert(File.Exists(store.PathFor("broken"))
                        && brokenBefore == File.ReadAllText(store.PathFor("broken")),
                    "aborted delete leaves the malformed file untouched");
                Assert(!service.DeleteGlobalTag("missing", out string missingDeleteCode, out _),
                    "missing global tag delete aborts");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missingDeleteCode);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestGlobalTagManagerAndLibraryEditorWiring()
        {
            string root = FindRepoRoot();
            string dialogs = Path.Combine(root, "Source", "UI", "Dialogs");
            string managerPath = Path.Combine(dialogs, "Dialog_GlobalEquipmentTagManager.cs");
            string editorPath = Path.Combine(dialogs, "Dialog_EquipmentEditor.cs");
            string loadPath = Path.Combine(dialogs, "Dialog_EquipmentSetLoad.cs");
            string namePath = Path.Combine(dialogs, "Dialog_EquipmentSetName.cs");
            string transferPath = Path.Combine(dialogs, "Dialog_EquipmentSetTransfer.cs");
            string servicePath = Path.Combine(root, "Source", "Services",
                "EquipmentConfigSnapshotService.cs");
            string coreServicePath = Path.Combine(root, "Source", "OrderedWork.Core",
                "EquipmentSetSnapshotService.cs");
            string settingsTabsPath = Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.SettingsTabs.cs");
            foreach (string path in new[]
            {
                managerPath, editorPath, loadPath, namePath, transferPath,
                servicePath, coreServicePath, settingsTabsPath
            })
            {
                Assert(File.Exists(path), "Batch 3b source file exists: " + path);
            }

            string manager = File.ReadAllText(managerPath);
            foreach (string marker in new[]
            {
                "public sealed class Dialog_GlobalEquipmentTagManager : Window",
                "UiWindowPolicy.ApplyWorkspace(this)",
                "EquipmentConfigSnapshotService.ListGlobalLibrary",
                "private void RefreshLibrary()",
                "refreshPending",
                "Dialog_EquipmentEditor",
                "libraryMode: true",
                "startNew: true",
                "EquipmentConfigSnapshotService.TryLoadGlobalTag",
                "EquipmentConfigSnapshotService.DeleteGlobalTag",
                "EquipmentConfigSnapshotService.ReplaceGlobalTagContent",
                "confirmReplace: true",
                "Dialog_GlobalEquipmentTagDeleteConfirm",
                "Dialog_GlobalEquipmentTagReplaceConfirm",
                "OrderedWork.GlobalTag.Manager.Info",
                "OrderedWork.GlobalTag.Manager.New",
                "OrderedWork.GlobalTag.Manager.Edit",
                "OrderedWork.GlobalTag.Manager.Delete",
                "OrderedWork.GlobalTag.Manager.Replace",
                "EquipmentTransferUi.MissingDefWarning",
                "EquipmentTransferUi.NotifyGlobalLibraryChanged",
                "EquipmentTransferUi.ReportGlobalLibraryRead",
                "EquipmentTransferUi.ShowFailure",
                "Messages.Message"
            })
            {
                Assert(manager.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "global tag manager wiring marker exists: " + marker);
            }
            Assert(manager.IndexOf("EquipmentSetStore.", StringComparison.Ordinal) < 0,
                "global tag manager never touches the local equipment store");
            int blockingModals = CountOccurrences(manager, "absorbInputAroundWindow = true");
            Assert(blockingModals >= 2,
                "global tag manager confirm modals block background input");
            Assert(manager.IndexOf("OrderedWork.GlobalTag.Delete.ConfirmMessage",
                        StringComparison.Ordinal) >= 0
                    && manager.IndexOf("OrderedWork.GlobalTag.Replace.ConfirmMessage",
                        StringComparison.Ordinal) >= 0,
                "global tag manager confirm modals name the target tag");
            string deleteMethod = Between(manager, "private void DeleteGlobalTag",
                "private void OpenReplaceSource");
            Assert(deleteMethod.IndexOf("if (!EquipmentConfigSnapshotService.DeleteGlobalTag",
                        StringComparison.Ordinal) >= 0
                    && deleteMethod.IndexOf("if (!EquipmentConfigSnapshotService.DeleteGlobalTag",
                        StringComparison.Ordinal) < deleteMethod.IndexOf("RefreshLibrary()",
                        StringComparison.Ordinal),
                "global delete aborts before list refresh on failure");
            string replaceMethod = Between(manager, "private void ReplaceGlobalTagContent",
                "private void RefreshLibrary");
            Assert(replaceMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal) >= 0
                    && replaceMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal)
                        < replaceMethod.IndexOf("RefreshLibrary()", StringComparison.Ordinal),
                "global replace aborts before list refresh on failure");

            string editor = File.ReadAllText(editorPath);
            foreach (string marker in new[]
            {
                "private readonly bool libraryMode;",
                "bool libraryMode = false",
                "private List<EquipmentSet> LoadLibraryForEditor",
                "EquipmentConfigSnapshotService.ListGlobalLibrary",
                "EquipmentConfigSnapshotService.TryLoadGlobalTag",
                "EquipmentConfigSnapshotService.ExportTagToGlobal",
                "private bool SaveEditorSet",
                "if (!libraryMode)",
                "libraryMode: libraryMode",
                "OrderedWork.GlobalTag.Editor.Title",
                "EquipmentSetStore.LoadAll()",
                "EquipmentSetStore.Save("
            })
            {
                Assert(editor.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "library-mode editor wiring marker exists: " + marker);
            }
            string libraryLoader = Between(editor, "private List<EquipmentSet> LoadLibraryForEditor",
                "private bool TryLoadEditorSets");
            Assert(libraryLoader.IndexOf("EquipmentSetStore.", StringComparison.Ordinal) < 0,
                "library-mode editor loader never calls the local equipment store");
            string saveEditorSet = Between(editor, "private bool SaveEditorSet",
                "private void OpenLoad");
            Assert(saveEditorSet.IndexOf("if (!libraryMode)", StringComparison.Ordinal) >= 0
                    && saveEditorSet.IndexOf("EquipmentConfigSnapshotService.ExportTagToGlobal",
                        StringComparison.Ordinal) >= 0
                    && saveEditorSet.IndexOf("EquipmentSetStore.Save(",
                        StringComparison.Ordinal)
                        < saveEditorSet.IndexOf("EquipmentConfigSnapshotService.ExportTagToGlobal",
                        StringComparison.Ordinal),
                "library-mode save uses the global library backend and only non-library mode writes locally");
            Assert(editor.IndexOf("OrderedWork.GlobalTag.Editor.Title",
                        StringComparison.Ordinal) >= 0,
                "library-mode editor labels its global scope");

            string load = File.ReadAllText(loadPath);
            foreach (string marker in new[]
            {
                "bool libraryMode = false",
                "EquipmentConfigSnapshotService.ListGlobalLibrary",
                "EquipmentConfigSnapshotService.DeleteGlobalTag",
                "EquipmentConfigSnapshotService.ExportTagToGlobal",
                "private bool DeleteGlobalSet",
                "OrderedWork.GlobalTag.LoadTitle",
                "OrderedWork.GlobalTag.LoadInfo"
            })
            {
                Assert(load.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "library-mode load dialog wiring marker exists: " + marker);
            }
            string deleteSet = Between(load, "private bool DeleteGlobalSet",
                "private void OpenNameDialog");
            Assert(deleteSet.IndexOf("EquipmentConfigSnapshotService.DeleteGlobalTag",
                        StringComparison.Ordinal) >= 0
                    && deleteSet.IndexOf("EquipmentSetStore.", StringComparison.Ordinal) < 0,
                "library-mode load dialog delete uses only the global library");
            Assert(load.IndexOf("EquipmentSetStore.Delete", StringComparison.Ordinal) >= 0,
                "normal in-game load dialog delete path is preserved");

            string name = File.ReadAllText(namePath);
            Assert(name.IndexOf("bool libraryMode = false", StringComparison.Ordinal) >= 0
                    && name.IndexOf("if (libraryMode)", StringComparison.Ordinal) >= 0
                    && name.IndexOf("SaveNameFieldRules.Evaluate", StringComparison.Ordinal) >= 0
                    && name.IndexOf("UiPresetDialog.DrawNameField", StringComparison.Ordinal) >= 0
                    && name.IndexOf("invalid: !state.IsValid", StringComparison.Ordinal) >= 0
                    && name.IndexOf("UiNameField.ShowTemporaryNameError", StringComparison.Ordinal) >= 0,
                "library-mode name dialog reuses shared validation with red border and disabled save");

            string transfer = File.ReadAllText(transferPath);
            foreach (string marker in new[]
            {
                "ReportGlobalLibraryRead",
                "NotifyGlobalLibraryChanged",
                "DeleteFailed",
                "Log.Warning",
                "Messages.Message"
            })
            {
                Assert(transfer.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "global transfer UI helper marker exists: " + marker);
            }

            string service = File.ReadAllText(servicePath);
            foreach (string marker in new[]
            {
                "TryLoadGlobalTag",
                "ReplaceGlobalTagContent",
                "DeleteGlobalTag",
                "EquipmentSetStore.SaveLibrary",
                "EquipmentSetStore.DeleteLibrary"
            })
            {
                Assert(service.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "global library adapter marker exists: " + marker);
            }
            string coreService = File.ReadAllText(coreServicePath);
            foreach (string marker in new[]
            {
                "ReplaceGlobalTagContent",
                "TryLoadGlobalTag",
                "DeleteGlobalTag",
                "ConfirmationRequired",
                "SaveNameRules.Validate",
                "Clone()",
                "Normalize()"
            })
            {
                Assert(coreService.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "global library core service marker exists: " + marker);
            }

            string settingsTabs = File.ReadAllText(settingsTabsPath);
            Assert(settingsTabs.IndexOf("GlobalTagManagerSection = \"equipment-global-tags\"",
                        StringComparison.Ordinal) >= 0
                    && settingsTabs.IndexOf("SettingsTabs.GlobalTagManagerSection",
                        StringComparison.Ordinal) >= 0
                    && settingsTabs.IndexOf("Dialog_GlobalEquipmentTagManager",
                        StringComparison.Ordinal) >= 0
                    && settingsTabs.IndexOf("OrderedWork.Config.General.GlobalTagManagerOpen",
                        StringComparison.Ordinal) >= 0,
                "Config Mod Equipment tab wires the global tag manager entry section");

            string[] keys =
            {
                "OrderedWork.Config.General.GlobalTagManagerSection",
                "OrderedWork.Config.General.GlobalTagManagerInfo",
                "OrderedWork.Config.General.GlobalTagManagerOpen",
                "OrderedWork.Config.General.GlobalTagManagerOpenTip",
                "OrderedWork.GlobalTag.Manager.Title",
                "OrderedWork.GlobalTag.Manager.Info",
                "OrderedWork.GlobalTag.Manager.Empty",
                "OrderedWork.GlobalTag.Manager.Hint",
                "OrderedWork.GlobalTag.Manager.New",
                "OrderedWork.GlobalTag.Manager.NewTip",
                "OrderedWork.GlobalTag.Manager.Edit",
                "OrderedWork.GlobalTag.Manager.EditTip",
                "OrderedWork.GlobalTag.Manager.Delete",
                "OrderedWork.GlobalTag.Manager.DeleteTip",
                "OrderedWork.GlobalTag.Manager.Replace",
                "OrderedWork.GlobalTag.Manager.ReplaceTip",
                "OrderedWork.GlobalTag.Manager.SelectRequired",
                "OrderedWork.GlobalTag.Manager.Deleted",
                "OrderedWork.GlobalTag.Manager.Replaced",
                "OrderedWork.GlobalTag.Delete.ConfirmTitle",
                "OrderedWork.GlobalTag.Delete.ConfirmMessage",
                "OrderedWork.GlobalTag.Delete.ConfirmButton",
                "OrderedWork.GlobalTag.Replace.ConfirmTitle",
                "OrderedWork.GlobalTag.Replace.ConfirmMessage",
                "OrderedWork.GlobalTag.Replace.ConfirmButton",
                "OrderedWork.GlobalTag.Replace.SourceTitle",
                "OrderedWork.GlobalTag.Replace.Choose",
                "OrderedWork.GlobalTag.Editor.Title",
                "OrderedWork.GlobalTag.Editor.NewTitle",
                "OrderedWork.GlobalTag.Editor.SaveAsTitle",
                "OrderedWork.GlobalTag.Editor.Saved",
                "OrderedWork.GlobalTag.LoadTitle",
                "OrderedWork.GlobalTag.LoadInfo",
                "OrderedWork.GlobalTag.Load.DeleteConfirm",
                "OrderedWork.Equipment.Transfer.Error.DeleteFailed"
            };
            foreach (string language in new[] { "English", "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.xml"));
                foreach (string key in keys)
                {
                    Assert(loc.IndexOf("<" + key + ">", StringComparison.Ordinal) >= 0,
                        "localization " + language + " defines " + key);
                }
            }
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }

        private static void TestSnapshotServiceSourceGuards()
        {
            string root = FindRepoRoot();
            string corePath = Path.Combine(root, "Source", "OrderedWork.Core",
                "EquipmentSetSnapshotService.cs");
            string servicePath = Path.Combine(root, "Source", "Services",
                "EquipmentConfigSnapshotService.cs");
            string storePath = Path.Combine(root, "Source", "Config", "EquipmentSetStore.cs");
            Assert(File.Exists(corePath) && File.Exists(servicePath) && File.Exists(storePath),
                "snapshot transfer service files exist");
            string core = File.ReadAllText(corePath);
            string service = File.ReadAllText(servicePath);
            string store = File.ReadAllText(storePath);

            Assert(core.IndexOf("using Verse", StringComparison.Ordinal) < 0
                    && core.IndexOf("using RimWorld", StringComparison.Ordinal) < 0,
                "snapshot transfer core stays free of RimWorld references");
            Assert(core.IndexOf("SaveNameRules.Validate", StringComparison.Ordinal) >= 0
                    && core.IndexOf("EquipmentSetNaming.ImportedCopyName", StringComparison.Ordinal) >= 0
                    && core.IndexOf("EquipmentSetSnapshotRules.Validate", StringComparison.Ordinal) >= 0
                    && core.IndexOf("SaveEquipmentConfigLocalStore", StringComparison.Ordinal) >= 0
                    && core.IndexOf("import-", StringComparison.Ordinal) >= 0
                    && core.IndexOf(".owcfg.json", StringComparison.Ordinal) >= 0,
                "core service reuses shared name, naming, validation and local store rules");
            Assert(service.IndexOf("EquipmentSetStore.LibraryDirectoryPath", StringComparison.Ordinal) >= 0
                    && service.IndexOf("WorkConfigPaths.BackupsDirectory", StringComparison.Ordinal) >= 0
                    && service.IndexOf("EquipmentSetStore.TryGetLocalEquipmentConfig()", StringComparison.Ordinal) >= 0
                    && service.IndexOf("EquipmentSetStore.NotifyLocalChanged()", StringComparison.Ordinal) >= 0
                    && service.IndexOf("EquipmentSetStore.SaveLibrary", StringComparison.Ordinal) >= 0,
                "adapter uses the fixed global library, SaveLibrary, backups directory and store invalidation paths");
            Assert(service.IndexOf("ExportTagToGlobal", StringComparison.Ordinal) >= 0
                    && service.IndexOf("ImportTagFromGlobal", StringComparison.Ordinal) >= 0
                    && service.IndexOf("ReplaceLocalTagContent", StringComparison.Ordinal) >= 0
                    && service.IndexOf("Log.Warning", StringComparison.Ordinal) >= 0
                    && service.IndexOf("Log.ErrorOnce", StringComparison.Ordinal) >= 0,
                "adapter exposes export/import/replace and logs failures");
            Assert(store.IndexOf("TryGetLocalEquipmentConfig()", StringComparison.Ordinal) >= 0
                    && store.IndexOf("NotifyLocalChanged()", StringComparison.Ordinal) >= 0
                    && store.IndexOf("SaveLibrary(", StringComparison.Ordinal) >= 0,
                "EquipmentSetStore exposes local/library transfer hooks");
        }

        private static void TestSaveNameFieldRules()
        {
            SaveNameFieldState valid = SaveNameFieldRules.Evaluate("  Alpha  ", null, false);
            Assert(valid.IsValid, "valid name accepted");
            AssertEqual("Alpha", valid.NormalizedName);
            AssertEqual((int)SaveNameError.None, (int)valid.Error);

            SaveNameFieldState empty = SaveNameFieldRules.Evaluate("   ", null, false);
            Assert(!empty.IsValid, "empty name rejected when blank is not allowed");
            AssertEqual((int)SaveNameError.Empty, (int)empty.Error);

            SaveNameFieldState optional = SaveNameFieldRules.Evaluate("   ", null, true);
            Assert(optional.IsValid, "optional import name allows blank");
            AssertEqual("", optional.NormalizedName);

            SaveNameFieldState invalid = SaveNameFieldRules.Evaluate("bad/name", null, false);
            Assert(!invalid.IsValid, "invalid filename character rejected");
            AssertEqual((int)SaveNameError.InvalidCharacter, (int)invalid.Error);
            Assert(valid.NameValid && valid.UniqueValid, "valid state flags name and uniqueness");
            Assert(!invalid.NameValid, "invalid name reports name failure");

            SaveNameFieldState duplicate = SaveNameFieldRules.Evaluate("Alpha",
                name => !string.Equals(name, "Alpha", StringComparison.Ordinal), false);
            Assert(!duplicate.IsValid, "duplicate name blocks submit");
            Assert(duplicate.NameValid && !duplicate.UniqueValid,
                "duplicate name is name-valid but not unique");
            Assert(!SaveNameFieldRules.CanSubmit("Alpha", name => false, false),
                "CanSubmit mirrors Evaluate");
            Assert(SaveNameFieldRules.CanSubmit(" Alpha ", name => true, true),
                "CanSubmit accepts trimmed unique name");

            SaveNameFieldState reserved = SaveNameFieldRules.Evaluate("CON", null, false);
            Assert(!reserved.IsValid && reserved.Error == SaveNameError.ReservedDeviceName,
                "reserved device name rejected");

            AssertEqual("OrderedWork.Name.Error.Empty",
                SaveNameFieldRules.ErrorKey(SaveNameError.Empty));
            AssertEqual("OrderedWork.Name.Error.ControlCharacter",
                SaveNameFieldRules.ErrorKey(SaveNameError.ControlCharacter));
            AssertEqual("OrderedWork.Name.Error.InvalidCharacter",
                SaveNameFieldRules.ErrorKey(SaveNameError.InvalidCharacter));
            AssertEqual("OrderedWork.Name.Error.ReservedDeviceName",
                SaveNameFieldRules.ErrorKey(SaveNameError.ReservedDeviceName));
            AssertEqual("OrderedWork.Name.Error.TrailingDotOrSpace",
                SaveNameFieldRules.ErrorKey(SaveNameError.TrailingDotOrSpace));
            AssertEqual("", SaveNameFieldRules.ErrorKey(SaveNameError.None));
        }

        private static void TestEquipmentTransferUiWiringAndLocalization()
        {
            string root = FindRepoRoot();
            string dialogs = Path.Combine(root, "Source", "UI", "Dialogs");
            string layout = Path.Combine(root, "Source", "UI", "Layout");
            string nameDialogPath = Path.Combine(dialogs, "Dialog_EquipmentSetName.cs");
            string loadDialogPath = Path.Combine(dialogs, "Dialog_EquipmentSetLoad.cs");
            string pickerPath = Path.Combine(dialogs, "Dialog_EquipmentGlobalTagPicker.cs");
            string importNamePath = Path.Combine(dialogs, "Dialog_EquipmentSetImportName.cs");
            string replaceConfirmPath = Path.Combine(dialogs, "Dialog_EquipmentSetReplaceConfirm.cs");
            string exportConflictPath = Path.Combine(dialogs, "Dialog_EquipmentSetExportConflict.cs");
            string transferPath = Path.Combine(dialogs, "Dialog_EquipmentSetTransfer.cs");
            string editorPath = Path.Combine(dialogs, "Dialog_EquipmentEditor.cs");
            string nameFieldPath = Path.Combine(layout, "UiNameField.cs");
            string validationPath = Path.Combine(layout, "UiValidation.cs");
            string presetPath = Path.Combine(layout, "UiPresetDialog.cs");
            foreach (string path in new[]
            {
                nameDialogPath, loadDialogPath, pickerPath, importNamePath,
                replaceConfirmPath, exportConflictPath, transferPath, editorPath,
                nameFieldPath, validationPath, presetPath
            })
            {
                Assert(File.Exists(path), "transfer UI file exists: " + path);
            }

            string nameDialog = File.ReadAllText(nameDialogPath);
            string loadDialog = File.ReadAllText(loadDialogPath);
            string picker = File.ReadAllText(pickerPath);
            string importName = File.ReadAllText(importNamePath);
            string replaceConfirm = File.ReadAllText(replaceConfirmPath);
            string exportConflict = File.ReadAllText(exportConflictPath);
            string transfer = File.ReadAllText(transferPath);
            string editor = File.ReadAllText(editorPath);
            string nameField = File.ReadAllText(nameFieldPath);
            string validation = File.ReadAllText(validationPath);
            string preset = File.ReadAllText(presetPath);

            Assert(nameDialog.IndexOf("OrderedWork.Equipment.Export.Action", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("OrderedWork.Equipment.Export.SaveAndExport", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("OrderedWork.Common.Save", StringComparison.Ordinal) >= 0,
                "equipment set name dialog wires Save Export and Save & Export buttons");
            Assert(nameDialog.IndexOf("SaveNameFieldRules.Evaluate", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("state.IsValid", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("UiPresetDialog.DrawNameField", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("invalid:", StringComparison.Ordinal) >= 0,
                "equipment set name dialog validates names and disables actions until valid");
            Assert(nameDialog.IndexOf("EquipmentConfigSnapshotService.ExportTagToGlobal", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("replaceGlobalId:", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("Dialog_EquipmentSetExportConflict", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("onSave", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("exportSnapshot", StringComparison.Ordinal) >= 0
                    && nameDialog.IndexOf("Messages.Message", StringComparison.Ordinal) >= 0,
                "equipment set name dialog exports through backend with conflict confirmation");
            Assert(exportConflict.IndexOf("absorbInputAroundWindow = true", StringComparison.Ordinal) >= 0
                    && exportConflict.IndexOf("OrderedWork.Equipment.Export.ConflictMessage", StringComparison.Ordinal) >= 0,
                "export conflict modal blocks background input and names the conflict");
            Assert(validation.IndexOf("SaveNameRules.Validate", StringComparison.Ordinal) >= 0
                    && validation.IndexOf("SaveNameFieldRules", StringComparison.Ordinal) >= 0,
                "shared name validation widget rules call SaveNameRules");
            Assert(nameField.IndexOf("UiColors.SafeZoneInvalid", StringComparison.Ordinal) >= 0
                    && nameField.IndexOf("UiBorder.Draw", StringComparison.Ordinal) >= 0
                    && nameField.IndexOf("Messages.Message", StringComparison.Ordinal) >= 0,
                "shared name field draws a red invalid border and temporary message");
            Assert(preset.IndexOf("UiNameField.Draw", StringComparison.Ordinal) >= 0
                    && preset.IndexOf("bool invalid = false", StringComparison.Ordinal) >= 0,
                "UiPresetDialog reuses the shared name field component");
            Assert(editor.IndexOf("exportSnapshot:", StringComparison.Ordinal) >= 0
                    && editor.IndexOf("onUpdated:", StringComparison.Ordinal) >= 0,
                "equipment editor supplies export snapshots and update callback");

            Assert(loadDialog.IndexOf("OrderedWork.Equipment.Import.Action", StringComparison.Ordinal) >= 0
                    && loadDialog.IndexOf("OrderedWork.Equipment.Import.ReplaceAction", StringComparison.Ordinal) >= 0
                    && loadDialog.IndexOf("OrderedWork.Equipment.Import.TargetRequired", StringComparison.Ordinal) >= 0
                    && loadDialog.IndexOf("hasTarget", StringComparison.Ordinal) >= 0,
                "load dialog exposes Import and Import & Replace with target requirement");
            Assert(loadDialog.IndexOf("Dialog_EquipmentGlobalTagPicker", StringComparison.Ordinal) >= 0
                    && loadDialog.IndexOf("EquipmentConfigSnapshotService.ImportTagFromGlobal", StringComparison.Ordinal) >= 0
                    && loadDialog.IndexOf("EquipmentConfigSnapshotService.ReplaceLocalTagContent", StringComparison.Ordinal) >= 0
                    && loadDialog.IndexOf("confirmReplace: true", StringComparison.Ordinal) >= 0
                    && loadDialog.IndexOf("Dialog_EquipmentSetReplaceConfirm", StringComparison.Ordinal) >= 0
                    && loadDialog.IndexOf("onUpdated", StringComparison.Ordinal) >= 0,
                "load dialog wires backend import and replace with confirmation and update callback");
            Assert(replaceConfirm.IndexOf("absorbInputAroundWindow = true", StringComparison.Ordinal) >= 0
                    && replaceConfirm.IndexOf("OrderedWork.Equipment.Import.ReplaceConfirmMessage", StringComparison.Ordinal) >= 0,
                "replace confirmation is modal and names the target");
            Assert(importName.IndexOf("SaveNameFieldRules.Evaluate", StringComparison.Ordinal) >= 0
                    && importName.IndexOf("allowEmpty: true", StringComparison.Ordinal) >= 0
                    && importName.IndexOf("OrderedWork.Equipment.Import.Title", StringComparison.Ordinal) >= 0,
                "import name prompt uses shared validation with optional blank name");
            Assert(picker.IndexOf("EquipmentConfigSnapshotService.ListGlobalLibrary", StringComparison.Ordinal) >= 0
                    && picker.IndexOf("RefreshLibrary();", StringComparison.Ordinal) >= 0
                    && picker.IndexOf("UiPresetDialog.DrawPickerRow", StringComparison.Ordinal) >= 0
                    && picker.IndexOf("UiScrollPane.Draw", StringComparison.Ordinal) >= 0
                    && picker.IndexOf("GlobalListInvalid", StringComparison.Ordinal) >= 0
                    && picker.IndexOf("GlobalListFailed", StringComparison.Ordinal) >= 0
                    && picker.IndexOf("Log.Warning", StringComparison.Ordinal) >= 0
                    && picker.IndexOf("Messages.Message", StringComparison.Ordinal) >= 0,
                "global picker refreshes via backend lists readable rows and alerts on invalid files");
            Assert(transfer.IndexOf("MissingDefs", StringComparison.Ordinal) >= 0
                    && transfer.IndexOf("Messages.Message", StringComparison.Ordinal) >= 0
                    && transfer.IndexOf("Log.Warning", StringComparison.Ordinal) >= 0,
                "transfer UI helper shows missing-def warnings and logs failures");

            string importMethod = Between(loadDialog, "private void ImportSource", "private void");
            Assert(importMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal) >= 0
                    && importMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal)
                        < importMethod.IndexOf("sets = EquipmentSetStore.LoadAll();", StringComparison.Ordinal)
                    && importMethod.IndexOf("onUpdated", StringComparison.Ordinal) < 0,
                "failed import aborts before local list refresh and does not update editor");
            string replaceMethod = Between(loadDialog, "private void ReplaceContent", "private void");
            Assert(replaceMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal) >= 0
                    && replaceMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal)
                        < replaceMethod.IndexOf("sets = EquipmentSetStore.LoadAll();", StringComparison.Ordinal)
                    && replaceMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal)
                        < replaceMethod.IndexOf("onUpdated", StringComparison.Ordinal),
                "failed replace aborts before local list refresh and update callback");

            string[] keys =
            {
                "OrderedWork.Name.Error.Empty",
                "OrderedWork.Name.Error.ControlCharacter",
                "OrderedWork.Name.Error.InvalidCharacter",
                "OrderedWork.Name.Error.ReservedDeviceName",
                "OrderedWork.Name.Error.TrailingDotOrSpace",
                "OrderedWork.Equipment.Export.Action",
                "OrderedWork.Equipment.Export.SaveAndExport",
                "OrderedWork.Equipment.Export.Success",
                "OrderedWork.Equipment.Export.ConflictTitle",
                "OrderedWork.Equipment.Export.ConflictMessage",
                "OrderedWork.Equipment.Export.ConflictConfirmButton",
                "OrderedWork.Equipment.Transfer.Error.InvalidSource",
                "OrderedWork.Equipment.Transfer.Error.InvalidName",
                "OrderedWork.Equipment.Transfer.Error.NameConflict",
                "OrderedWork.Equipment.Transfer.Error.GlobalInvalid",
                "OrderedWork.Equipment.Transfer.Error.UnsupportedSchema",
                "OrderedWork.Equipment.Transfer.Error.GlobalNotFound",
                "OrderedWork.Equipment.Transfer.Error.LocalUnavailable",
                "OrderedWork.Equipment.Transfer.Error.TargetNotFound",
                "OrderedWork.Equipment.Transfer.Error.BackupFailed",
                "OrderedWork.Equipment.Transfer.Error.Failed",
                "OrderedWork.Equipment.Import.Action",
                "OrderedWork.Equipment.Import.ReplaceAction",
                "OrderedWork.Equipment.Import.Title",
                "OrderedWork.Equipment.Import.NameTip",
                "OrderedWork.Equipment.Import.SourceTitle",
                "OrderedWork.Equipment.Import.SourceEmpty",
                "OrderedWork.Equipment.Import.SelectSourceHint",
                "OrderedWork.Equipment.Import.ReplaceSourceTitle",
                "OrderedWork.Equipment.Import.ReplaceChoose",
                "OrderedWork.Equipment.Import.TargetRequired",
                "OrderedWork.Equipment.Import.ImportTip",
                "OrderedWork.Equipment.Import.ReplaceTip",
                "OrderedWork.Equipment.Import.Success",
                "OrderedWork.Equipment.Import.ReplaceSuccess",
                "OrderedWork.Equipment.Import.MissingDefs",
                "OrderedWork.Equipment.Import.GlobalListInvalid",
                "OrderedWork.Equipment.Import.GlobalListFailed",
                "OrderedWork.Equipment.Import.ReplaceConfirmTitle",
                "OrderedWork.Equipment.Import.ReplaceConfirmMessage",
                "OrderedWork.Equipment.Import.ReplaceConfirmButton"
            };
            foreach (string language in new[] { "English", "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.xml"));
                foreach (string key in keys)
                {
                    Assert(loc.IndexOf("<" + key + ">", StringComparison.Ordinal) >= 0,
                        "localization " + language + " defines " + key);
                }
            }
        }

        private static SchedulePresetData ScheduleTestPreset(string id, string name,
            params string[] firstSlots)
        {
            SchedulePresetData preset = new SchedulePresetData { Id = id, Name = name };
            for (int hour = 0; hour < SchedulePresetData.SlotCount; hour++)
            {
                preset.Slots[hour] = firstSlots != null && hour < firstSlots.Length
                    ? firstSlots[hour]
                    : "Anything";
            }
            return preset;
        }

        private static void TestSaveScheduleConfigCopyIsolationAndUnknownDefs()
        {
            SchedulePresetData source = ScheduleTestPreset("p1", "  Day  ",
                "Anything", "MissingModAssign");
            source.SchemaVersion = 1;
            source.Mods = new List<string> { "Ludeon.RimWorld" };
            source.SlotMods[1] = 0;
            source.Slots[23] = "Sleep";
            List<SchedulePresetData> sources = new List<SchedulePresetData>
            {
                source,
                null,
                new SchedulePresetData { Id = "p1", Name = "Duplicate" },
                new SchedulePresetData
                {
                    Id = "p2",
                    Name = "Night",
                    Slots = null,
                    Mods = null,
                    SlotMods = null
                }
            };

            List<SchedulePresetData> copies = SaveScheduleConfigRules.CopyPresets(sources);

            AssertEqual(2, copies.Count);
            SchedulePresetData copy = copies[0];
            Assert(!ReferenceEquals(source, copy), "schedule copy is a distinct instance");
            AssertEqual("p1", copy.Id);
            AssertEqual("  Day  ", copy.Name);
            AssertEqual(SchedulePresetData.SlotCount, copy.Slots.Count);
            AssertEqual("MissingModAssign", copy.Slots[1]);
            AssertEqual("Sleep", copy.Slots[23]);
            AssertEqual(1, copy.Mods.Count);
            AssertEqual(0, copy.SlotMods[1]);
            AssertEqual(SchedulePresetData.SlotCount, copies[1].Slots.Count);
            AssertEqual(SchedulePresetData.SlotCount, copies[1].SlotMods.Count);
            AssertEqual(0, copies[1].Mods.Count);
            copy.Slots[1] = "Changed";
            copy.Mods.Add("Other");
            copy.Name = "Changed";
            AssertEqual("MissingModAssign", source.Slots[1]);
            AssertEqual(1, source.Mods.Count);
            AssertEqual("  Day  ", source.Name);

            SaveScheduleConfig empty = new SaveScheduleConfig
            {
                SchemaVersion = 0,
                Presets = null
            };
            SaveScheduleConfigRules.Normalize(empty);
            AssertEqual(SaveScheduleConfig.CurrentSchemaVersion, empty.SchemaVersion);
            AssertEqual(0, empty.Presets.Count);

            SaveScheduleConfig duplicated = new SaveScheduleConfig
            {
                Presets = new List<SchedulePresetData>
                {
                    source,
                    null,
                    new SchedulePresetData { Id = "p1", Name = "Duplicate" }
                }
            };
            SaveScheduleConfigRules.Normalize(duplicated);
            AssertEqual(1, duplicated.Presets.Count);
            AssertEqual("p1", duplicated.Presets[0].Id);
            AssertEqual("  Day  ", duplicated.Presets[0].Name);
            Assert(duplicated.Presets[0].Slots != null
                    && duplicated.Presets[0].SlotMods.Count == SchedulePresetData.SlotCount,
                "normalize fills slots and slot mods");
        }

        private static void TestSaveScheduleConfigMigrationAndNoResync()
        {
            SchedulePresetData unknown = ScheduleTestPreset("p-unknown", "Modded",
                "Anything", "UnknownAssign");
            List<SchedulePresetData> library = new List<SchedulePresetData>
            {
                ScheduleTestPreset("p-day", "Day"),
                unknown,
                null
            };

            SaveScheduleConfig migrated = SaveScheduleConfigRules.MigrateIfNeeded(null, library);

            Assert(migrated.Initialized, "missing save config migrates with the marker set");
            AssertEqual(2, migrated.Presets.Count);
            AssertEqual("p-day", migrated.Presets[0].Id);
            AssertEqual("p-unknown", migrated.Presets[1].Id);
            AssertEqual("UnknownAssign", migrated.Presets[1].Slots[1]);
            Assert(!ReferenceEquals(unknown, migrated.Presets[1]),
                "migration copies global presets");

            SaveScheduleConfig unmarked = new SaveScheduleConfig
            {
                Initialized = false,
                Presets = new List<SchedulePresetData>()
            };
            SaveScheduleConfig copied = SaveScheduleConfigRules.MigrateIfNeeded(unmarked, library);
            Assert(copied.Initialized, "unmarked save config migrates once");
            AssertEqual(2, copied.Presets.Count);

            SaveScheduleConfig initialized = new SaveScheduleConfig
            {
                Initialized = true,
                Presets = SaveScheduleConfigRules.CopyPresets(library)
            };
            initialized.Presets[0].Name = "Local Edit";
            List<SchedulePresetData> changedLibrary = new List<SchedulePresetData>
            {
                ScheduleTestPreset("p-day", "Global Renamed"),
                ScheduleTestPreset("p-new", "New Global")
            };
            SaveScheduleConfig kept = SaveScheduleConfigRules.MigrateIfNeeded(
                initialized, changedLibrary);
            Assert(ReferenceEquals(initialized, kept), "initialized config is kept");
            AssertEqual(2, kept.Presets.Count);
            AssertEqual("Local Edit", kept.Presets[0].Name);
            Assert(!kept.Presets.Any(preset => preset.Id == "p-new"),
                "initialized save config never re-syncs from the library");
        }

        private static void TestSaveScheduleConfigNewSaveSeedingModes()
        {
            SchedulePresetData day = ScheduleTestPreset("p-day", "Day",
                "Anything", "MissingAssign");
            SchedulePresetData night = ScheduleTestPreset("p-night", "Night", "Sleep");
            List<SchedulePresetData> library = new List<SchedulePresetData> { day, night, null };

            SaveScheduleConfig none = new SaveScheduleConfig();
            ScheduleNewSaveAutoImportResult noneResult =
                SaveScheduleConfigRules.SeedNewSaveFromAutoImport(none, library,
                    AutoImportMode.None, new[] { "Day" });
            Assert(none.Initialized, "None mode marks the schedule config initialized");
            AssertEqual(0, none.Presets.Count);
            AssertEqual(0, noneResult.ImportedNames.Count);
            AssertEqual(0, noneResult.MissingSelectedNames.Count);

            SaveScheduleConfig list = new SaveScheduleConfig();
            ScheduleNewSaveAutoImportResult listResult =
                SaveScheduleConfigRules.SeedNewSaveFromAutoImport(list, library,
                    AutoImportMode.List, new[] { "Day", "Ghost" });
            Assert(list.Initialized, "List mode marks the schedule config initialized");
            AssertEqual(1, list.Presets.Count);
            AssertEqual("p-day", list.Presets[0].Id);
            AssertEqual("Day", list.Presets[0].Name);
            AssertEqual("MissingAssign", list.Presets[0].Slots[1]);
            AssertSequence(new[] { "Day" }, listResult.ImportedNames);
            AssertSequence(new[] { "Ghost" }, listResult.MissingSelectedNames);

            SaveScheduleConfig caseList = new SaveScheduleConfig();
            ScheduleNewSaveAutoImportResult caseResult =
                SaveScheduleConfigRules.SeedNewSaveFromAutoImport(caseList, library,
                    AutoImportMode.List, new[] { "day" });
            AssertEqual(0, caseList.Presets.Count);
            AssertSequence(new[] { "day" }, caseResult.MissingSelectedNames);

            SaveScheduleConfig all = new SaveScheduleConfig();
            ScheduleNewSaveAutoImportResult allResult =
                SaveScheduleConfigRules.SeedNewSaveFromAutoImport(all, library,
                    AutoImportMode.All, null);
            Assert(all.Initialized, "All mode marks the schedule config initialized");
            AssertEqual(2, all.Presets.Count);
            AssertEqual("p-day", all.Presets[0].Id);
            AssertEqual("p-night", all.Presets[1].Id);
            AssertEqual("Sleep", all.Presets[1].Slots[0]);
            AssertEqual(2, allResult.ImportedNames.Count);
            AssertEqual(SchedulePresetData.CurrentSchemaVersion, all.Presets[0].SchemaVersion);

            SaveScheduleConfig duplicateLibrary = new SaveScheduleConfig();
            SaveScheduleConfigRules.SeedNewSaveFromAutoImport(duplicateLibrary,
                new[] { day, day, night }, AutoImportMode.All, null);
            AssertEqual(2, duplicateLibrary.Presets.Count);
            Assert(!ReferenceEquals(day, duplicateLibrary.Presets[0]),
                "seeded schedule presets are independent copies");
        }

        private static void TestSaveScheduleConfigLocalStoreAndDanglingReferences()
        {
            SaveScheduleConfig config = new SaveScheduleConfig();
            SaveScheduleConfigLocalStore store = new SaveScheduleConfigLocalStore(config);
            Assert(store.TryLoadById("missing") == null,
                "unknown preset id resolves to null without throwing");
            SchedulePresetData preset = ScheduleTestPreset("local-1", "Local Day",
                "Anything", "MissingAssign");
            int revision = config.Revision;
            Assert(store.Save(preset), "local schedule preset saves");
            Assert(config.Revision > revision, "local save bumps revision");
            int savedRevision = config.Revision;
            SchedulePresetData? loaded = store.TryLoadById("local-1");
            Assert(loaded != null, "local schedule preset loads by id");
            AssertEqual("Local Day", loaded.Name);
            AssertEqual("MissingAssign", loaded.Slots[1]);
            Assert(!ReferenceEquals(preset, loaded), "loaded preset is an independent copy");
            loaded.Slots[0] = "Changed";
            AssertEqual("Anything", store.TryLoadById("local-1").Slots[0]);
            Assert(store.Save(ScheduleTestPreset("local-1", "Local Day Updated")),
                "update same id saves");
            AssertEqual(1, store.LoadAll().Count);
            AssertEqual(savedRevision + 1, config.Revision);
            Assert(store.Delete("local-1"), "local preset delete succeeds");
            Assert(store.TryLoadById("local-1") == null,
                "deleted preset id resolves to null (dangling pawn link safe)");
            AssertEqual(0, store.LoadAll().Count);
            int afterDelete = config.Revision;
            Assert(!store.Delete("local-1"), "missing local delete is a no-op");
            AssertEqual(afterDelete, config.Revision);
        }

        private static void TestScheduleSnapshotExportConflictAndReplaceGlobal()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-ScheduleSnapshotTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "schedules");
            string backups = Path.Combine(root, "backups");
            try
            {
                SchedulePresetJsonStore store = new SchedulePresetJsonStore(library);
                Assert(store.Save(ScheduleTestPreset("other-global", "Other", "Sleep")),
                    "unrelated global schedule saves");
                string otherPath = store.PathFor("other-global");
                string otherBefore = File.ReadAllText(otherPath);
                SchedulePresetSnapshotService service = new SchedulePresetSnapshotService(
                    library, backups);
                SchedulePresetData source = ScheduleTestPreset("local-sched", "  Day Plan  ",
                    "Anything", "MissingModAssign");
                source.Mods = new List<string> { "Ludeon.RimWorld" };
                Func<string, bool> known = name => name == "Anything";

                ExportSchedulePresetResult exported = service.ExportPresetToGlobal(
                    source, isDefKnown: known);

                Assert(exported.Success, "schedule export succeeds: " + exported.Message);
                AssertEqual(SnapshotTransferCode.None, exported.ErrorCode);
                AssertEqual("local-sched", exported.GlobalId);
                AssertEqual("Day Plan", exported.GlobalName);
                Assert(exported.Path.Length > 0 && File.Exists(exported.Path),
                    "export writes the global schedule record immediately");
                Assert(!File.Exists(exported.Path + ".tmp"), "atomic save leaves no temp file");
                SchedulePresetData? global = store.TryLoadById("local-sched");
                Assert(global != null, "exported global schedule loads");
                AssertEqual("Day Plan", global.Name);
                AssertEqual("MissingModAssign", global.Slots[1]);
                AssertEqual("Ludeon.RimWorld", global.Mods[0]);
                Assert(exported.Warnings.Any(w => w.Code == SnapshotCode.MissingDef
                        && w.DefName == "MissingModAssign"),
                    "export reports missing assignment def warnings");
                AssertEqual("  Day Plan  ", source.Name);
                AssertEqual("", source.ModifiedUtc);
                Assert(otherBefore == File.ReadAllText(otherPath),
                    "unrelated global schedule file is untouched");

                ExportSchedulePresetResult updated = service.ExportPresetToGlobal(
                    ScheduleTestPreset("local-sched", "Day Plan", "Sleep"), isDefKnown: known);
                Assert(updated.Success && updated.ReplacedExisting,
                    "same id export updates the existing global record");
                AssertEqual("local-sched", updated.GlobalId);
                Assert(File.Exists(store.PathFor("local-sched") + ".bak"),
                    "same id update keeps the existing .bak mechanism");
                SchedulePresetData? afterUpdate = store.TryLoadById("local-sched");
                Assert(afterUpdate != null && afterUpdate.Slots[0] == "Sleep",
                    "same id update replaces content");

                SchedulePresetData conflictSource = ScheduleTestPreset("new-id", "Other", "Anything");
                ExportSchedulePresetResult conflict = service.ExportPresetToGlobal(conflictSource);
                Assert(!conflict.Success, "same name with different id is a conflict");
                AssertEqual(SnapshotTransferCode.NameConflict, conflict.ErrorCode);
                AssertEqual("other-global", conflict.ConflictId);
                AssertEqual("Other", conflict.ConflictName);
                Assert(!File.Exists(store.PathFor("new-id")), "conflict writes no new global file");

                SchedulePresetData incoming = ScheduleTestPreset("new-id2", "Other", "Anything");
                ExportSchedulePresetResult missingReplace = service.ExportPresetToGlobal(
                    incoming, replaceGlobalId: "missing-target");
                Assert(!missingReplace.Success, "explicit replace target must exist");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missingReplace.ErrorCode);
                Assert(!File.Exists(store.PathFor("new-id2")),
                    "missing replace target writes nothing");

                ExportSchedulePresetResult replaced = service.ExportPresetToGlobal(
                    incoming, replaceGlobalId: "other-global");
                Assert(replaced.Success, "explicit global replace succeeds: " + replaced.Message);
                Assert(replaced.ReplacedExisting, "explicit global replace reports replacement");
                AssertEqual("other-global", replaced.GlobalId);
                AssertEqual("Other", replaced.GlobalName);
                SchedulePresetData? after = store.TryLoadById("other-global");
                Assert(after != null && after.Id == "other-global" && after.Name == "Other",
                    "global replace preserves the existing global name and id");
                AssertEqual("Anything", after.Slots[0]);
                Assert(!File.Exists(store.PathFor("new-id2")),
                    "global replace never writes under the incoming id");
                AssertEqual(2, store.LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestScheduleSnapshotImportFreshCopyAndNames()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-ScheduleSnapshotTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "schedules");
            string backups = Path.Combine(root, "backups");
            try
            {
                SchedulePresetJsonStore store = new SchedulePresetJsonStore(library);
                SchedulePresetData global = ScheduleTestPreset("global-day", "Day Plan",
                    "Anything", "MissingModAssign");
                global.Mods = new List<string> { "Ludeon.RimWorld" };
                Assert(store.Save(global), "global schedule source saves");
                string globalPath = store.PathFor("global-day");
                string globalBefore = File.ReadAllText(globalPath);
                SaveScheduleConfig config = SaveScheduleConfigRules.CreateFromSource(
                    new[]
                    {
                        ScheduleTestPreset("local-day", "Day Plan", "Sleep"),
                        ScheduleTestPreset("local-other", "Other", "Sleep")
                    },
                    initialized: true);
                int revision = config.Revision;
                SchedulePresetSnapshotService service = new SchedulePresetSnapshotService(
                    library, backups);
                Func<string, bool> known = name => name == "Anything";

                ImportSchedulePresetResult first = service.ImportPresetFromGlobal(
                    config, "global-day", null, known);

                Assert(first.Success, "schedule import succeeds: " + first.Message);
                Assert(first.LocalPreset != null, "import returns the fresh local preset");
                Assert(first.LocalPreset.Id != "global-day", "import creates a fresh id");
                Assert(!string.IsNullOrWhiteSpace(first.LocalPreset.Id), "fresh id is non-empty");
                AssertEqual("Day Plan (Imported)", first.LocalPreset.Name);
                AssertEqual("MissingModAssign", first.LocalPreset.Slots[1]);
                AssertEqual("Ludeon.RimWorld", first.LocalPreset.Mods[0]);
                Assert(first.Warnings.Any(w => w.Code == SnapshotCode.MissingDef
                        && w.DefName == "MissingModAssign"),
                    "import reports missing assignment def warnings while keeping the name");
                Assert(config.Revision > revision, "import bumps the local revision");
                SaveScheduleConfigLocalStore local = new SaveScheduleConfigLocalStore(config);
                Assert(local.TryLoadById(first.LocalPreset.Id) != null,
                    "imported preset persists in the save container");
                Assert(local.TryLoadById("local-other") != null,
                    "unrelated local preset is unchanged");

                ImportSchedulePresetResult second = service.ImportPresetFromGlobal(
                    config, "global-day", null, known);
                Assert(second.Success, "second import succeeds");
                AssertEqual("Day Plan (Imported 2)", second.LocalPreset.Name);
                Assert(second.LocalPreset.Id != first.LocalPreset.Id,
                    "each import gets its own id");

                ImportSchedulePresetResult custom = service.ImportPresetFromGlobal(
                    config, "global-day", "  Custom Plan  ", known);
                Assert(custom.Success, "custom local name import succeeds: " + custom.Message);
                AssertEqual("Custom Plan", custom.LocalPreset.Name);

                ImportSchedulePresetResult colliding = service.ImportPresetFromGlobal(
                    config, "global-day", "Day Plan", known);
                Assert(colliding.Success, "explicit colliding name resolves with a readable suffix");
                AssertEqual("Day Plan (Imported 3)", colliding.LocalPreset.Name);

                int revisionBeforeInvalid = config.Revision;
                int countBeforeInvalid = local.LoadAll().Count;
                ImportSchedulePresetResult invalidName = service.ImportPresetFromGlobal(
                    config, "global-day", "bad/name", known);
                Assert(!invalidName.Success, "unsafe explicit name is rejected");
                AssertEqual(SnapshotTransferCode.InvalidName, invalidName.ErrorCode);
                Assert(invalidName.NameError != SaveNameError.None, "name error is reported");
                AssertEqual(revisionBeforeInvalid, config.Revision);
                AssertEqual(countBeforeInvalid, local.LoadAll().Count);

                ImportSchedulePresetResult missing = service.ImportPresetFromGlobal(
                    config, "missing", null, known);
                Assert(!missing.Success, "missing global source aborts import");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missing.ErrorCode);
                ImportSchedulePresetResult noLocal = service.ImportPresetFromGlobal(
                    null, "global-day", null, known);
                Assert(!noLocal.Success, "missing local container aborts import");
                AssertEqual(SnapshotTransferCode.LocalUnavailable, noLocal.ErrorCode);
                Assert(globalBefore == File.ReadAllText(globalPath),
                    "import never modifies the global schedule file");
                AssertEqual(6, local.LoadAll().Count);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestScheduleSnapshotReplaceLocalContentRequiresConfirm()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-ScheduleSnapshotTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "schedules");
            string backups = Path.Combine(root, "backups");
            try
            {
                SchedulePresetJsonStore store = new SchedulePresetJsonStore(library);
                SchedulePresetData global = ScheduleTestPreset("global-source", "Global Source",
                    "Sleep", "MissingModAssign");
                Assert(store.Save(global), "global schedule source saves");
                string globalPath = store.PathFor("global-source");
                string globalBefore = File.ReadAllText(globalPath);
                SaveScheduleConfig config = SaveScheduleConfigRules.CreateFromSource(
                    new[]
                    {
                        ScheduleTestPreset("target", "Local Plan", "Anything"),
                        ScheduleTestPreset("other", "Other", "Sleep")
                    },
                    initialized: true);
                int revision = config.Revision;
                SchedulePresetSnapshotService service = new SchedulePresetSnapshotService(
                    library, backups);
                Func<string, bool> known = name => name == "Anything";

                ReplaceSchedulePresetResult unconfirmed = service.ReplaceLocalPresetContent(
                    config, "target", "global-source", confirmReplace: false, known);
                Assert(!unconfirmed.Success, "replace requires confirmation");
                AssertEqual(SnapshotTransferCode.ConfirmationRequired, unconfirmed.ErrorCode);
                AssertEqual(revision, config.Revision);
                SaveScheduleConfigLocalStore local = new SaveScheduleConfigLocalStore(config);
                AssertEqual("Anything", local.TryLoadById("target").Slots[0]);

                ReplaceSchedulePresetResult missingTarget = service.ReplaceLocalPresetContent(
                    config, "missing-target", "global-source", confirmReplace: true, known);
                Assert(!missingTarget.Success, "replace requires an existing local target");
                AssertEqual(SnapshotTransferCode.TargetNotFound, missingTarget.ErrorCode);
                AssertEqual(revision, config.Revision);

                DateTime fixedTime = new DateTime(2026, 12, 24, 12, 34, 56, DateTimeKind.Utc);
                ReplaceSchedulePresetResult replaced = service.ReplaceLocalPresetContent(
                    config, "target", "global-source", confirmReplace: true, known,
                    () => fixedTime);

                Assert(replaced.Success, "confirmed replace succeeds: " + replaced.Message);
                AssertEqual("target", replaced.TargetId);
                AssertEqual("Local Plan", replaced.TargetName);
                Assert(replaced.LocalPreset != null && replaced.LocalPreset.Id == "target",
                    "replace preserves the target local id");
                AssertEqual("Local Plan", replaced.LocalPreset.Name);
                AssertEqual("Sleep", replaced.LocalPreset.Slots[0]);
                AssertEqual("MissingModAssign", replaced.LocalPreset.Slots[1]);
                Assert(replaced.Warnings.Any(w => w.Code == SnapshotCode.MissingDef
                        && w.DefName == "MissingModAssign"),
                    "replace reports missing assignment def warnings");
                Assert(config.Revision > revision, "replace bumps the local revision");
                AssertEqual("Local Plan", local.TryLoadById("target").Name);
                AssertEqual("Other", local.TryLoadById("other").Name);
                AssertEqual("Sleep", local.TryLoadById("other").Slots[0]);
                Assert(globalBefore == File.ReadAllText(globalPath),
                    "replace never modifies the global source file");

                string expectedBackup = Path.Combine(backups, "import-20261224123456.owcfg.json");
                AssertEqual(expectedBackup, replaced.BackupPath);
                Assert(File.Exists(expectedBackup), "pre-import backup file exists at the fixed path");
                ScheduleSnapshotEnvelope backup =
                    System.Text.Json.JsonSerializer.Deserialize<ScheduleSnapshotEnvelope>(
                        File.ReadAllText(expectedBackup));
                Assert(backup != null && backup.Format == SnapshotEnvelope.CurrentFormat,
                    "backup uses the snapshot envelope format");
                AssertEqual(2, backup.Objects.Count);
                ScheduleSnapshotObject backupTarget = backup.Objects.First(o =>
                    o.Data != null && o.Data.Id == "target");
                AssertEqual("schedulePreset", backupTarget.Kind);
                AssertEqual("Local Plan", backupTarget.Data.Name);
                AssertEqual("Anything", backupTarget.Data.Slots[0]);
                Assert(!backupTarget.Data.Name.Contains("Global Source"),
                    "backup records the pre-import state only");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestScheduleSnapshotInvalidFilesAbortWithoutMutation()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-ScheduleSnapshotTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "schedules");
            string backups = Path.Combine(root, "backups");
            try
            {
                SchedulePresetJsonStore store = new SchedulePresetJsonStore(library);
                Assert(store.Save(ScheduleTestPreset("good", "Good")), "valid global schedule saves");
                Directory.CreateDirectory(library);
                File.WriteAllText(store.PathFor("broken"), "{ not json");
                File.WriteAllText(store.PathFor("future"),
                    "{\n  \"SchemaVersion\": 3,\n  \"Id\": \"future\",\n  \"Name\": \"Future\"\n}");
                File.WriteAllText(store.PathFor("missing-fields"),
                    "{\n  \"SchemaVersion\": 2\n}");
                string brokenBefore = File.ReadAllText(store.PathFor("broken"));
                int warnings = 0;
                SchedulePresetSnapshotService service = new SchedulePresetSnapshotService(
                    library, backups, message => warnings++);

                Assert(service.TryLoadGlobalPreset("good", out SchedulePresetData? good,
                        out _, out _) && good != null && good.Name == "Good",
                    "strict global load reads a valid schedule preset");
                Assert(!service.TryLoadGlobalPreset("broken", out _, out string brokenCode, out _),
                    "strict global load rejects a malformed schedule file without repair");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, brokenCode);
                Assert(!service.TryLoadGlobalPreset("future", out _, out string futureCode, out _),
                    "strict global load rejects an unsupported schema");
                AssertEqual(SnapshotTransferCode.UnsupportedSchema, futureCode);
                Assert(!service.TryLoadGlobalPreset("missing-fields", out _, out string fieldsCode, out _),
                    "strict global load rejects a file missing required fields");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, fieldsCode);
                Assert(!service.TryLoadGlobalPreset("missing", out _, out string missingCode, out _),
                    "strict global load reports a missing schedule file");
                AssertEqual(SnapshotTransferCode.GlobalNotFound, missingCode);

                warnings = 0;
                ScheduleGlobalLibraryListResult list = service.ListGlobalLibrary();
                Assert(list.Success, "global library list reports success with diagnostics");
                Assert(list.Presets.Any(preset => preset.Id == "good"),
                    "global library list includes readable presets");
                Assert(list.Diagnostics.Count >= 3, "global library list reports invalid files");
                Assert(warnings >= 3, "invalid global files are logged while listing");

                ExportSchedulePresetResult blocked = service.ExportPresetToGlobal(
                    ScheduleTestPreset("new-id", "New Plan"));
                Assert(!blocked.Success, "export aborts while the library has invalid files");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, blocked.ErrorCode);
                Assert(!File.Exists(store.PathFor("new-id")), "blocked export writes nothing");

                ExportSchedulePresetResult badName = service.ExportPresetToGlobal(
                    ScheduleTestPreset("new-id2", "Bad/Name"));
                Assert(!badName.Success, "invalid export name is rejected");
                AssertEqual(SnapshotTransferCode.InvalidName, badName.ErrorCode);
                Assert(badName.NameError != SaveNameError.None, "export name error is reported");
                Assert(!File.Exists(store.PathFor("new-id2")), "invalid name writes nothing");

                SaveScheduleConfig config = SaveScheduleConfigRules.CreateFromSource(
                    new[] { ScheduleTestPreset("local", "Local", "Sleep") },
                    initialized: true);
                int revision = config.Revision;
                ImportSchedulePresetResult brokenImport = service.ImportPresetFromGlobal(
                    config, "broken", null);
                Assert(!brokenImport.Success, "import aborts on a malformed global file");
                AssertEqual(SnapshotTransferCode.GlobalInvalid, brokenImport.ErrorCode);
                AssertEqual(revision, config.Revision);
                SaveScheduleConfigLocalStore local = new SaveScheduleConfigLocalStore(config);
                AssertEqual(1, local.LoadAll().Count);
                AssertEqual("Sleep", local.TryLoadById("local").Slots[0]);
                Assert(File.Exists(store.PathFor("broken"))
                        && brokenBefore == File.ReadAllText(store.PathFor("broken")),
                    "aborted operations leave malformed files untouched");
                Assert(File.Exists(store.PathFor("future")),
                    "aborted operations leave unsupported files untouched");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void TestScheduleSnapshotBackupCreatedAndFailureAborts()
        {
            string root = Path.Combine(Path.GetTempPath(), "OrderedWork-ScheduleSnapshotTests",
                Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "schedules");
            string backups = Path.Combine(root, "backups");
            string failedRoot = Path.Combine(Path.GetTempPath(), "OrderedWork-ScheduleSnapshotTests",
                Guid.NewGuid().ToString("N"));
            try
            {
                SchedulePresetJsonStore store = new SchedulePresetJsonStore(library);
                Assert(store.Save(ScheduleTestPreset("global-1", "Global", "Sleep")),
                    "global source saves");
                SaveScheduleConfig config = SaveScheduleConfigRules.CreateFromSource(
                    new[] { ScheduleTestPreset("local-existing", "Existing Local", "Anything") },
                    initialized: true);
                SchedulePresetSnapshotService service = new SchedulePresetSnapshotService(
                    library, backups);
                DateTime fixedTime = new DateTime(2026, 12, 24, 12, 34, 56, DateTimeKind.Utc);

                ImportSchedulePresetResult imported = service.ImportPresetFromGlobal(
                    config, "global-1", requestedName: "Imported Name", utcNow: () => fixedTime);

                Assert(imported.Success, "import with backup succeeds: " + imported.Message);
                string expectedBackup = Path.Combine(backups, "import-20261224123456.owcfg.json");
                AssertEqual(expectedBackup, imported.BackupPath);
                Assert(File.Exists(expectedBackup), "pre-import backup file exists at the fixed path");
                ScheduleSnapshotEnvelope backup =
                    System.Text.Json.JsonSerializer.Deserialize<ScheduleSnapshotEnvelope>(
                        File.ReadAllText(expectedBackup));
                Assert(backup != null && backup.Format == SnapshotEnvelope.CurrentFormat,
                    "backup uses the snapshot envelope format");
                AssertEqual(1, backup.Objects.Count);
                AssertEqual("schedulePreset", backup.Objects[0].Kind);
                AssertEqual("local-existing", backup.Objects[0].Data.Id);
                AssertEqual("Existing Local", backup.Objects[0].Data.Name);
                AssertEqual("Anything", backup.Objects[0].Data.Slots[0]);

                string failedLibrary = Path.Combine(failedRoot, "schedules");
                string failedBackups = Path.Combine(failedRoot, "backups");
                SchedulePresetJsonStore failedStore = new SchedulePresetJsonStore(failedLibrary);
                Assert(failedStore.Save(ScheduleTestPreset("global-2", "Global Two", "Sleep")),
                    "failed-backup global source saves");
                Directory.CreateDirectory(failedRoot);
                File.WriteAllText(failedBackups, "backup path is a file");
                SaveScheduleConfig local = SaveScheduleConfigRules.CreateFromSource(
                    new[] { ScheduleTestPreset("target", "Target", "Anything") },
                    initialized: true);
                int revision = local.Revision;
                SchedulePresetSnapshotService failing = new SchedulePresetSnapshotService(
                    failedLibrary, failedBackups);

                ImportSchedulePresetResult backupFailed = failing.ImportPresetFromGlobal(
                    local, "global-2", requestedName: "Blocked");
                Assert(!backupFailed.Success, "backup failure aborts the import");
                AssertEqual(SnapshotTransferCode.BackupFailed, backupFailed.ErrorCode);
                AssertEqual(revision, local.Revision);
                SaveScheduleConfigLocalStore localStore = new SaveScheduleConfigLocalStore(local);
                AssertEqual(1, localStore.LoadAll().Count);

                ReplaceSchedulePresetResult replaceBackupFailed = failing.ReplaceLocalPresetContent(
                    local, "target", "global-2", confirmReplace: true);
                Assert(!replaceBackupFailed.Success, "backup failure aborts replace");
                AssertEqual(SnapshotTransferCode.BackupFailed, replaceBackupFailed.ErrorCode);
                AssertEqual(revision, local.Revision);
                SchedulePresetData? target = localStore.TryLoadById("target");
                Assert(target != null && target.Name == "Target" && target.Slots[0] == "Anything",
                    "backup failure leaves the local target unchanged");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
                if (Directory.Exists(failedRoot))
                {
                    Directory.Delete(failedRoot, true);
                }
            }
        }

        private static void TestScheduleTransferUiWiringAndLocalization()
        {
            string root = FindRepoRoot();
            string dialogs = Path.Combine(root, "Source", "UI", "Dialogs");
            string dialogPath = Path.Combine(dialogs, "Dialog_SchedulePreset.cs");
            string pickerPath = Path.Combine(dialogs, "Dialog_ScheduleGlobalPresetPicker.cs");
            string importNamePath = Path.Combine(dialogs, "Dialog_ScheduleImportName.cs");
            string replaceConfirmPath = Path.Combine(dialogs, "Dialog_ScheduleReplaceConfirm.cs");
            string exportConflictPath = Path.Combine(dialogs, "Dialog_ScheduleExportConflict.cs");
            string transferPath = Path.Combine(dialogs, "Dialog_ScheduleTransfer.cs");
            string adapterPath = Path.Combine(root, "Source", "Services",
                "ScheduleConfigSnapshotService.cs");
            string coreServicePath = Path.Combine(root, "Source", "OrderedWork.Core",
                "SchedulePresetSnapshotService.cs");
            foreach (string path in new[]
            {
                dialogPath, pickerPath, importNamePath, replaceConfirmPath,
                exportConflictPath, transferPath, adapterPath, coreServicePath
            })
            {
                Assert(File.Exists(path), "schedule transfer source file exists: " + path);
            }

            string dialog = File.ReadAllText(dialogPath);
            foreach (string marker in new[]
            {
                "OrderedWork.Common.Save",
                "OrderedWork.Schedule.Export.Action",
                "OrderedWork.Schedule.Export.SaveAndExport",
                "SaveNameFieldRules.Evaluate",
                "UiPresetDialog.DrawNameField",
                "invalid: !state.IsValid",
                "UiNameField.ShowTemporaryNameError",
                "ScheduleConfigSnapshotService.ExportPresetToGlobal",
                "replaceGlobalId:",
                "Dialog_ScheduleExportConflict",
                "ScheduleConfigSnapshotService.ImportPresetFromGlobal",
                "ScheduleConfigSnapshotService.ReplaceLocalPresetContent",
                "confirmReplace: true",
                "Dialog_ScheduleReplaceConfirm",
                "Dialog_ScheduleGlobalPresetPicker",
                "Dialog_ScheduleImportName",
                "OrderedWork.Schedule.Import.Action",
                "OrderedWork.Schedule.Import.ReplaceAction",
                "OrderedWork.Schedule.Import.TargetRequired",
                "hasTarget",
                "Messages.Message"
            })
            {
                Assert(dialog.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "schedule preset dialog wiring marker exists: " + marker);
            }
            string exportMethod = Between(dialog, "private void ExportPreset", "private void HandleExport");
            Assert(exportMethod.IndexOf("ScheduleConfigSnapshotService.ExportPresetToGlobal",
                        StringComparison.Ordinal) >= 0,
                "schedule export action calls the global library backend");
            string importMethod = Between(dialog, "private void ImportPreset", "private void ReplacePresetContent");
            Assert(importMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal) >= 0
                    && importMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal)
                        < importMethod.IndexOf("presets = SchedulePresetStore.LoadCached();",
                            StringComparison.Ordinal),
                "failed schedule import aborts before local list refresh");
            string replaceMethod = Between(dialog, "private void ReplacePresetContent", "private void Load(");
            Assert(replaceMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal) >= 0
                    && replaceMethod.IndexOf("if (!result.Success)", StringComparison.Ordinal)
                        < replaceMethod.IndexOf("presets = SchedulePresetStore.LoadCached();",
                            StringComparison.Ordinal),
                "failed schedule replace aborts before local list refresh");

            string picker = File.ReadAllText(pickerPath);
            foreach (string marker in new[]
            {
                "ScheduleConfigSnapshotService.ListGlobalLibrary",
                "RefreshLibrary();",
                "UiPresetDialog.DrawPickerRow",
                "UiScrollPane.Draw",
                "GlobalListInvalid",
                "GlobalListFailed",
                "Log.Warning",
                "Messages.Message"
            })
            {
                Assert(picker.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "schedule global picker marker exists: " + marker);
            }
            string importName = File.ReadAllText(importNamePath);
            Assert(importName.IndexOf("SaveNameFieldRules.Evaluate", StringComparison.Ordinal) >= 0
                    && importName.IndexOf("allowEmpty: true", StringComparison.Ordinal) >= 0
                    && importName.IndexOf("OrderedWork.Schedule.Import.Title", StringComparison.Ordinal) >= 0,
                "schedule import name prompt uses shared optional-name validation");
            string replaceConfirm = File.ReadAllText(replaceConfirmPath);
            Assert(replaceConfirm.IndexOf("absorbInputAroundWindow = true", StringComparison.Ordinal) >= 0
                    && replaceConfirm.IndexOf("OrderedWork.Schedule.Import.ReplaceConfirmMessage",
                        StringComparison.Ordinal) >= 0,
                "schedule replace confirmation is modal and names the target");
            string exportConflict = File.ReadAllText(exportConflictPath);
            Assert(exportConflict.IndexOf("absorbInputAroundWindow = true", StringComparison.Ordinal) >= 0
                    && exportConflict.IndexOf("OrderedWork.Schedule.Export.ConflictMessage",
                        StringComparison.Ordinal) >= 0,
                "schedule export conflict modal blocks background input and names the conflict");
            string transfer = File.ReadAllText(transferPath);
            Assert(transfer.IndexOf("MissingDefs", StringComparison.Ordinal) >= 0
                    && transfer.IndexOf("Messages.Message", StringComparison.Ordinal) >= 0
                    && transfer.IndexOf("Log.Warning", StringComparison.Ordinal) >= 0,
                "schedule transfer UI helper shows missing-def warnings and logs failures");

            string service = File.ReadAllText(adapterPath);
            foreach (string marker in new[]
            {
                "SchedulePresetStore.LibraryDirectoryPath",
                "WorkConfigPaths.BackupsDirectory",
                "SchedulePresetStore.SaveLibrary",
                "SchedulePresetStore.NotifyLocalChanged",
                "SchedulePolicyResolver.ResolveDef",
                "Log.Warning",
                "Log.ErrorOnce"
            })
            {
                Assert(service.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "schedule snapshot adapter marker exists: " + marker);
            }

            string[] keys =
            {
                "OrderedWork.Schedule.NameLabel",
                "OrderedWork.Schedule.Export.Action",
                "OrderedWork.Schedule.Export.SaveAndExport",
                "OrderedWork.Schedule.Export.Success",
                "OrderedWork.Schedule.Export.ConflictTitle",
                "OrderedWork.Schedule.Export.ConflictMessage",
                "OrderedWork.Schedule.Export.ConflictConfirmButton",
                "OrderedWork.Schedule.Import.Action",
                "OrderedWork.Schedule.Import.ReplaceAction",
                "OrderedWork.Schedule.Import.Title",
                "OrderedWork.Schedule.Import.NameTip",
                "OrderedWork.Schedule.Import.SourceTitle",
                "OrderedWork.Schedule.Import.SourceEmpty",
                "OrderedWork.Schedule.Import.SelectSourceHint",
                "OrderedWork.Schedule.Import.ReplaceSourceTitle",
                "OrderedWork.Schedule.Import.ReplaceChoose",
                "OrderedWork.Schedule.Import.TargetRequired",
                "OrderedWork.Schedule.Import.ImportTip",
                "OrderedWork.Schedule.Import.ReplaceTip",
                "OrderedWork.Schedule.Import.Success",
                "OrderedWork.Schedule.Import.ReplaceSuccess",
                "OrderedWork.Schedule.Import.MissingDefs",
                "OrderedWork.Schedule.Import.GlobalListInvalid",
                "OrderedWork.Schedule.Import.GlobalListFailed",
                "OrderedWork.Schedule.Import.ReplaceConfirmTitle",
                "OrderedWork.Schedule.Import.ReplaceConfirmMessage",
                "OrderedWork.Schedule.Import.ReplaceConfirmButton",
                "OrderedWork.Schedule.Transfer.Error.InvalidSource",
                "OrderedWork.Schedule.Transfer.Error.InvalidName",
                "OrderedWork.Schedule.Transfer.Error.NameConflict",
                "OrderedWork.Schedule.Transfer.Error.GlobalInvalid",
                "OrderedWork.Schedule.Transfer.Error.UnsupportedSchema",
                "OrderedWork.Schedule.Transfer.Error.GlobalNotFound",
                "OrderedWork.Schedule.Transfer.Error.LocalUnavailable",
                "OrderedWork.Schedule.Transfer.Error.TargetNotFound",
                "OrderedWork.Schedule.Transfer.Error.BackupFailed",
                "OrderedWork.Schedule.Transfer.Error.Failed"
            };
            foreach (string language in new[] { "English", "Spanish", "SpanishLatin" })
            {
                string loc = File.ReadAllText(Path.Combine(root, "Languages", language,
                    "Keyed", "OrderedWork.xml"));
                foreach (string key in keys)
                {
                    Assert(loc.IndexOf("<" + key + ">", StringComparison.Ordinal) >= 0,
                        "localization " + language + " defines " + key);
                }
            }
        }

        private static void TestSchedulePerSaveLifecycleSourceGuards()
        {
            string root = FindRepoRoot();
            string componentPath = Path.Combine(root, "Source", "Game",
                "OrderedWorkGameComponent.cs");
            string scribePath = Path.Combine(root, "Source", "Game", "SaveScheduleConfig.cs");
            string storePath = Path.Combine(root, "Source", "Config", "SchedulePresetStore.cs");
            string resolverPath = Path.Combine(root, "Source", "Services",
                "SchedulePolicyResolver.cs");
            string adapterPath = Path.Combine(root, "Source", "Services", "ScheduleAdapter.cs");
            string coreConfigPath = Path.Combine(root, "Source", "OrderedWork.Core",
                "SaveScheduleConfig.cs");
            string coreRulesPath = Path.Combine(root, "Source", "OrderedWork.Core",
                "SaveScheduleConfigRules.cs");
            string autoImportPath = Path.Combine(root, "Source", "Mod",
                "OrderedWorkMod.AutoImport.cs");
            foreach (string path in new[]
            {
                componentPath, scribePath, storePath, resolverPath, adapterPath,
                coreConfigPath, coreRulesPath, autoImportPath
            })
            {
                Assert(File.Exists(path), "schedule per-save source file exists: " + path);
            }

            string component = File.ReadAllText(componentPath);
            foreach (string marker in new[]
            {
                "saveScheduleConfig",
                "SaveScheduleConfigScribe",
                "LocalScheduleConfig",
                "EnsureScheduleConfigInitialized",
                "SeedNewSaveScheduleConfig",
                "SchedulePresetStore.NotifyGameContextChanged",
                "SaveScheduleConfigRules.CreateFromSource",
                "SaveScheduleConfigRules.SeedNewSaveFromAutoImport",
                "autoImportSchedulerMode",
                "autoImportSchedulerList",
                "DeleteLocalSchedulePreset"
            })
            {
                Assert(component.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "game component schedule marker exists: " + marker);
            }
            string scribe = File.ReadAllText(scribePath);
            Assert(scribe.IndexOf("class SaveScheduleConfigScribe", StringComparison.Ordinal) >= 0
                    && scribe.IndexOf("ExposeData()", StringComparison.Ordinal) >= 0
                    && scribe.IndexOf("schedulePresets", StringComparison.Ordinal) >= 0,
                "Scribe adapter persists the additive schedule config block");
            string store = File.ReadAllText(storePath);
            foreach (string marker in new[]
            {
                "LoadLibraryAll",
                "SaveLibrary",
                "DeleteLibrary",
                "LibraryDirectoryPath",
                "UsingLocalScheduleConfig",
                "NotifyGameContextChanged",
                "NotifyLocalChanged",
                "LoadCached",
                "SaveScheduleConfigLocalStore"
            })
            {
                Assert(store.IndexOf(marker, StringComparison.Ordinal) >= 0,
                    "schedule preset store marker exists: " + marker);
            }
            string resolver = File.ReadAllText(resolverPath);
            Assert(resolver.IndexOf("SchedulePresetStore.TryLoadById(entry.schedulePresetId)",
                        StringComparison.Ordinal) >= 0,
                "pawn schedulePresetId resolves through the schedule store (local in game)");
            Assert(resolver.IndexOf("if (preset != null", StringComparison.Ordinal) >= 0
                    && resolver.IndexOf("pawn != null && pawn.timetable != null",
                        StringComparison.Ordinal) >= 0,
                "dangling schedulePresetId falls back to the current timetable without crashing");
            string deleteLocal = Between(component, "public bool DeleteLocalSchedulePreset",
                "public bool DeleteLocalEquipmentSet");
            Assert(deleteLocal.IndexOf("SaveScheduleConfigRules.DeletePreset",
                        StringComparison.Ordinal) >= 0
                    && deleteLocal.IndexOf("entries", StringComparison.Ordinal) < 0
                    && deleteLocal.IndexOf("schedulePresetId", StringComparison.Ordinal) < 0,
                "deleting a local schedule preset never corrupts or deletes pawn references");
            string adapter = File.ReadAllText(adapterPath);
            Assert(adapter.IndexOf("entry.schedulePresetId = preset.Id", StringComparison.Ordinal) >= 0
                    && adapter.IndexOf("entry.schedulePresetId = \"\"", StringComparison.Ordinal) >= 0,
                "schedulePresetId semantics stay intact for apply and manual edits");
            string autoImport = File.ReadAllText(autoImportPath);
            Assert(autoImport.IndexOf("SchedulePresetStore.LoadLibraryAll", StringComparison.Ordinal) >= 0,
                "auto-import UI lists the explicit global schedule library");
            string[] newFiles =
            {
                coreConfigPath, coreRulesPath, storePath, scribePath,
                Path.Combine(root, "Source", "OrderedWork.Core", "SchedulePresetData.cs"),
                Path.Combine(root, "Source", "OrderedWork.Core", "SchedulePresetJsonStore.cs"),
                Path.Combine(root, "Source", "OrderedWork.Core", "SchedulePresetSnapshotService.cs"),
                Path.Combine(root, "Source", "OrderedWork.Core", "SchedulePresetCache.cs"),
                Path.Combine(root, "Source", "OrderedWork.Core", "SaveScheduleConfigLocalStore.cs")
            };
            foreach (string path in newFiles)
            {
                string text = File.ReadAllText(path);
                Assert(text.IndexOf("static Pawn", StringComparison.Ordinal) < 0
                        && text.IndexOf("static Thing", StringComparison.Ordinal) < 0
                        && text.IndexOf("static Game ", StringComparison.Ordinal) < 0,
                    "schedule per-save code keeps no static Pawn/Thing/Game caches: " + path);
            }
        }

        private static string Between(string text, string startMarker, string endMarker)
        {
            int start = text.IndexOf(startMarker, StringComparison.Ordinal);
            Assert(start >= 0, "source marker exists: " + startMarker);
            int end = text.IndexOf(endMarker, start + startMarker.Length, StringComparison.Ordinal);
            return end < 0 ? text.Substring(start) : text.Substring(start, end - start);
        }

        private static string FindRepoRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory))
            {
                if (File.Exists(Path.Combine(directory, "Source", "OrderedWork.Core", "UiScrollRules.cs")))
                {
                    return directory;
                }
                DirectoryInfo parent = Directory.GetParent(directory);
                directory = parent != null ? parent.FullName : null;
            }
            throw new Exception("Could not locate repository root from " + AppContext.BaseDirectory);
        }

        private static void AssertBetween(float value, float a, float b)
        {
            float low = a < b ? a : b;
            float high = a > b ? a : b;
            Assert(value >= low - 0.0001f && value <= high + 0.0001f,
                "Expected " + value + " between " + low + " and " + high + ".");
        }

        private static void AssertSequence(IEnumerable<string> expected, IEnumerable<string> actual)
        {
            string[] expectedArray = expected.ToArray();
            string[] actualArray = actual.ToArray();
            if (!expectedArray.SequenceEqual(actualArray, StringComparer.Ordinal))
            {
                throw new Exception("Expected [" + string.Join(", ", expectedArray) + "] but got [" + string.Join(", ", actualArray) + "].");
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void AssertEqual(int expected, int actual)
        {
            if (expected != actual)
            {
                throw new Exception("Expected " + expected + " but got " + actual + ".");
            }
        }

        private static void AssertEqual(string expected, string actual)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new Exception("Expected '" + expected + "' but got '" + actual + "'.");
            }
        }

        private static void AssertColor(TintColor expected, TintColor actual)
        {
            AssertEqualFloat(expected.R, actual.R);
            AssertEqualFloat(expected.G, actual.G);
            AssertEqualFloat(expected.B, actual.B);
            AssertEqualFloat(expected.A, actual.A);
        }

        private static void AssertEqualFloat(float expected, float actual)
        {
            if (Math.Abs(expected - actual) > 0.001f)
            {
                throw new Exception("Expected " + expected + " but got " + actual + ".");
            }
        }
    }
}
