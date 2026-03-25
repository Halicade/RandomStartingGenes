using HarmonyLib;
using RimWorld;
using System;
using System.Linq;
using Verse;

namespace RandomStartingGenes
{
    internal class Harmony_Initializer : Mod
    {
        private static readonly Type PatchType = typeof(Harmony_Initializer);
        public Harmony_Initializer(ModContentPack content) : base(content) {
            LongEventHandler.QueueLongEvent(action: HarmonyPatches,
                textKey: null,
                doAsynchronously: true,
                exceptionHandler: null
            );
        }

        private static void HarmonyPatches() {
            Harmony harmony = new("Hali.StartingGenes");

            harmony.Patch(AccessTools.Method(typeof(PawnGenerator), "GenerateGenes"),
                postfix: new HarmonyMethod(PatchType, nameof(GenerateGenesPostFix)));
            /*
            // This is when baby is formed
            // removing this as TrySpawnHatchedOrBornPawnPostFix was used instead
            harmony.Patch(AccessTools.Method(typeof(PregnancyUtility), nameof(PregnancyUtility.ApplyBirthOutcome)),
                postfix: new HarmonyMethod(patchType, nameof(ApplyBirthOutcome_NewTempPostFix)));
            */
            // TODO see if I can patch this to wwork with redmattis litter gene
            // https://github.com/RedMattis/BigSmall_Framework/blob/f63fca207d75544d31287beb5b82dcb50334bd9d/1.6/Base/Source/BigSmallFramework/Gender%20and%20Reproduction/Birth.cs#L15
            /*
            // This is when baby is actually spawned
            harmony.Patch(AccessTools.Method(typeof(PawnUtility), nameof(PawnUtility.TrySpawnHatchedOrBornPawn)),
                postfix: new HarmonyMethod(PatchType, nameof(TrySpawnHatchedOrBornPawnPostFix)));
                */
        }

        // This is high priority so that it runs before all the genes that modify other things if their genes are added. Should prevent most errors
        [HarmonyPriority(Priority.High)]
        public static void TrySpawnHatchedOrBornPawnPostFix(ref bool __result, ref Pawn pawn) {
            if (!SettingsDisplay.Settings.allowBabies || !__result || pawn?.RaceProps?.Humanlike != true) {
                Log.Message("We have a baby that is not a humanlike");
                Log.Message("SettingsDisplay.Settings.allowBabies " + SettingsDisplay.Settings.allowBabies);
                Log.Message("pawn?.RaceProps?.Humanlike " + pawn?.RaceProps?.Humanlike);
                return;
            }

            bool displayLogs = SettingsDisplay.Settings.logGeneration;
            if (displayLogs) {
                Log.Message("Babby is being formed!");
                Log.Message("Baby is " + pawn.Name);
            }

            bool inheritanceRequirements = InheritanceRequirements(pawn.genes.Xenotype);
            GeneAdding.StartGeneAssignment(pawn, inheritanceRequirements);

            if (displayLogs) {
                Log.Message("Finished Pawn is " + pawn.Name + " Total Metabolism " + pawn.genes.GenesListForReading
                    .Where(x => !x.Overridden).Sum(x => x.def.biostatMet));
            }
        }

        // This is high priority so that it runs before all the genes that modify other things if their genes are added. Should prevent most errors
        [HarmonyPriority(Priority.High)]
        public static void GenerateGenesPostFix(Pawn pawn, XenotypeDef xenotype, PawnGenerationRequest request) {
            if (request.AllowedDevelopmentalStages == DevelopmentalStage.Newborn &&
                !SettingsDisplay.Settings.allowBabies) {
                if (SettingsDisplay.Settings.logGeneration) {
                    Log.Message("We have a baby. Not doing anything");
                }

                // We don't care about newborns that aren't born yet.
                // This way, the genes generated are a "surprise"
                // Also allows baby to follow rules of where to place the gene (normally doesn't account for xenogenes)
                return;
            }

            if (request.Context == PawnGenerationContext.PlayerStarter &&
                !SettingsDisplay.Settings.allowStartingPawns) {
                if (SettingsDisplay.Settings.logGeneration) {
                    Log.Message("Not adding starting pawn");
                }
                return;
            }

            if (SettingsDisplay.Settings.logGeneration) {
                Log.Message("New Random Pawn is " + pawn.NameFullColored +
                            " xeno: " + xenotype.defName +
                            " inheritable? " + xenotype.inheritable +
                            " race: " + pawn.def.defName);
            }

            bool inheritanceRequirements = InheritanceRequirements(pawn.genes.Xenotype);
            GeneAdding.StartGeneAssignment(pawn, inheritanceRequirements);
            if (SettingsDisplay.Settings.logGeneration) {
                Log.Message("Finished Pawn is " + pawn.NameFullColored +
                            " xeno " + xenotype.defName +
                            " race: " + pawn.def.defName +
                            " Total Metabolism " + pawn.genes.GenesListForReading.Where(x => !x.Overridden)
                                .Sum(x => x.def.biostatMet));
            }
        }

        /// <summary>
        /// If a xeno is inheritable that means it is germline, that means it should be false.
        /// settings corresponds to following.<br />
        /// 1   Germline<br />
        /// 2   Xenogene<br />
        /// 3   Follow Xenotype inheritance<br />
        /// 4   Inverse of Xenotype inheritance
        /// </summary>
        private static bool InheritanceRequirements(XenotypeDef xenotype) {
            switch (SettingsDisplay.Settings.geneLocation) {
                case 0:
                    // Germline
                    return false;
                case 1:
                    // Xenogene
                    return true;
                case 2:
                    // Follow Xenotype inheritance
                    // Visual studio simplified these. Original is 
                    // (xenotype.defName.Equals( XenotypeDefOf.Baseliner.defName ) ? false : !xenotype.inheritable);
                    return (!xenotype.defName.Equals(XenotypeDefOf.Baseliner.defName) && !xenotype.inheritable);
                case 3:
                    // Inverse of Xenotype inheritance
                    // Visual studio simplified these. Original is 
                    // (xenotype.defName.Equals( XenotypeDefOf.Baseliner.defName ) ? true : xenotype.inheritable);
                    return (xenotype.defName.Equals(XenotypeDefOf.Baseliner.defName) || xenotype.inheritable);
                default:
                    Log.Error("Invalid inheritance Requirements choice");
                    return false;
            }
        }
    }
}