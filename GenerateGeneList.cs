using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using VREAndroids;

namespace RandomStartingGenes
{
    public static class GenerateGeneList
    {
        public static HashSet<GeneDef> acceptedGenes;
        public static HashSet<ThingDef> acceptedRaces;
        public static HashSet<XenotypeDef> acceptedXenos;

        public static List<GeneDef> positiveGenes;
        public static List<GeneDef> negativeGenes;
        public static List<GeneDef> neutralGenes;


        private static bool _listValid;
        private static bool _listChecked;

        public static readonly bool BetterPrereqsActive = ModsConfig.IsActive("redmattis.betterprerequisites");

        public static readonly bool VREAndroidsActive = ModsConfig.IsActive("vanillaracesexpanded.android");

        private static readonly bool VREStarJacksActive = ModsConfig.IsActive("vanillaracesexpanded.starjack");

        private static readonly List<string> IgnoreGeneList = SettingsDisplay.Settings.ignoreGenes;
        private static readonly List<int> IgnoreGeneCategoryList = SettingsDisplay.Settings.ignoreGenesCategory;

        private static readonly List<string> LooseGenesToIgnore = [];
        private static readonly List<string> StrictGenesToIgnore = [];
        private static readonly List<string> ExclusionTagsToIgnore = [];
        private static readonly List<string> ModsToIgnore = [];
        private static readonly List<string> XenosToIgnore = [];
        private static readonly List<string> RacesToIgnore = [];
        private static readonly List<string> CategoriesToIgnore = [];

        public static void RecalculateGenes() {
            _listChecked = false;
            _listValid = true;
            if (SettingsDisplay.Settings.logGeneration) {
                Log.Message("Recalculating genes");
            }

            FillLists();

            GeneCalculation();

            PawnCalculation();

            _listChecked = true;
        }


        private static void FillLists() {
            LooseGenesToIgnore.Clear();
            StrictGenesToIgnore.Clear();
            ExclusionTagsToIgnore.Clear();
            ModsToIgnore.Clear();
            XenosToIgnore.Clear();
            RacesToIgnore.Clear();
            CategoriesToIgnore.Clear();

            if (!IgnoreGeneList.NullOrEmpty()) {
                for (int i = 0; i < IgnoreGeneList.Count; i++) {
                    switch (IgnoreGeneCategoryList[i]) {
                        //loose
                        case 0:
                            LooseGenesToIgnore.Add(IgnoreGeneList[i]);
                            break;
                        //Strict
                        case 1:
                            StrictGenesToIgnore.Add(IgnoreGeneList[i]);
                            break;
                        //category
                        case 2:
                            ExclusionTagsToIgnore.Add(IgnoreGeneList[i]);
                            break;
                        //modId
                        case 3:
                            ModsToIgnore.Add(IgnoreGeneList[i]);
                            break;
                        //Xeno
                        case 4:
                            XenosToIgnore.Add(IgnoreGeneList[i]);
                            break;
                        //Race
                        case 5:
                            RacesToIgnore.Add(IgnoreGeneList[i]);
                            break;
                        //Category
                        case 6:
                            CategoriesToIgnore.Add(IgnoreGeneList[i]);
                            break;
                    }
                }
            }

            if (!GeneBlacklistDefOf.RSG_GeneBlacklist.modPackageIDToIgnore.NullOrEmpty()) {
                ModsToIgnore.AddRange(GeneBlacklistDefOf.RSG_GeneBlacklist.modPackageIDToIgnore);
            }
        }

        private static void PawnCalculation() {
            acceptedRaces = DefDatabase<ThingDef>.AllDefs.Where(x =>
                x?.race?.Humanlike == true &&
                !x.IsCorpse &&
                !RacesToIgnore.Contains(x.defName) &&
                ModsToIgnore.Contains(x.modContentPack?.PackageId) != true &&
                GeneBlacklistDefOf.RSG_GeneBlacklist.racesToIgnore.Contains(x) != true
            ).ToHashSet();

            acceptedXenos = DefDatabase<XenotypeDef>.AllDefs.Where(x =>
                !XenosToIgnore.Contains(x.defName) &&
                ModsToIgnore.Contains(x.modContentPack?.PackageId) != true &&
                GeneBlacklistDefOf.RSG_GeneBlacklist.xenotypesToIgnore.Contains(x) != true
            ).ToHashSet();


            if (acceptedXenos.NullOrEmpty()) {
                Log.Error("There are no valid xenotypes. Random Spawning Genes will not work.");
                _listValid = false;
            }

            if (acceptedRaces.NullOrEmpty()) {
                Log.Error("There are no valid races. Random Spawning Genes will not work.");
                _listValid = false;
            }

            if (SettingsDisplay.Settings.logGeneration) {
                Log.Message("These races are allowed genes in Random starting genes " +
                            string.Join(", ", acceptedRaces.Select(race => race.defName)));
                Log.Message("These xenotypes are allowed genes in Random starting genes " +
                            string.Join(", ", acceptedXenos.Select(xenotype => xenotype.defName)));
            }
        }

        private static void GeneCalculation() {
            acceptedGenes = DefDatabase<GeneDef>.AllDefsListForReading.Where(gene =>
                gene.GetType() ==
                typeof(GeneDef) && // Want to get all genes that are base Rimworld Genedefs. Not subtypes
                (!VREAndroidsActive ||
                 !CheckIfAndroidGene(gene)) && // need to ignore genes created by VRE androids
                (!VREStarJacksActive || 
                 !CheckIfStarjackGene(gene))
            ).ToHashSet();
            List<GeneDef> blackListedGenes = GeneBlacklistDefOf.RSG_GeneBlacklist.genesToIgnore;
            if (!blackListedGenes.NullOrEmpty()) {
                acceptedGenes = acceptedGenes.Except(blackListedGenes).ToHashSet();
                if (SettingsDisplay.Settings.logGeneration) {
                    Log.Message("These genes are blacklisted from Random starting genes " +
                                string.Join(", ", blackListedGenes.Select(gene => gene.defName)));
                }
            }


            if (!GeneBlacklistDefOf.RSG_GeneBlacklist.exclusionTagsToIgnore.NullOrEmpty()) {
                ExclusionTagsToIgnore.AddRange(GeneBlacklistDefOf.RSG_GeneBlacklist.exclusionTagsToIgnore);
            }

            List<GeneDef> filteredGenes = acceptedGenes.Where(gene =>
                ExclusionTagsToIgnore.Any(ignore => gene.exclusionTags?.Contains(ignore) == true)
                || StrictGenesToIgnore.Any(ignore => gene.defName.Equals(ignore))
                || LooseGenesToIgnore.Any(ignore => gene.defName.Contains(ignore))
                || ModsToIgnore.Any(ignore => gene?.modContentPack?.PackageId.Equals(ignore) == true)
                || CategoriesToIgnore.Any(ignore => ignore.Equals(gene.displayCategory.label))
            ).ToList();

            if (SettingsDisplay.Settings.logGeneration) {
                Log.Message("These genes are being ignored from Random starting genes " +
                            string.Join(", ", filteredGenes.Select(gene => gene.defName)));
            }

            acceptedGenes = acceptedGenes.Except(filteredGenes).ToHashSet();


            positiveGenes = acceptedGenes.Where(g =>
                CheckPrerequisites(g) &&
                g.biostatMet >= 1 &&
                (SettingsDisplay.Settings.allowArchite || g.biostatArc == 0)
            ).ToList();

            negativeGenes = acceptedGenes.Where(g =>
                CheckPrerequisites(g) &&
                g.biostatMet <= -1 &&
                (SettingsDisplay.Settings.allowArchite || g.biostatArc == 0)
            ).ToList();

            neutralGenes = acceptedGenes.Where(g =>
                CheckPrerequisites(g) &&
                (
                    SettingsDisplay.Settings.allowNoMetabolism
                        ? g.biostatMet is <= 1 and >= -1 // Genes with -1, 0, 1 metabolism
                        : g.biostatMet is 1 or -1 // Else Only genes with -1, 1 metabolism
                )
                &&
                (SettingsDisplay.Settings.allowArchite || g.biostatArc == 0)
            ).ToList();

            if (positiveGenes.NullOrEmpty()) {
                Log.Error("There are no valid genes with a positive metabolism. Random Spawning Genes will not work.");
                _listValid = false;
            }

            if (neutralGenes.NullOrEmpty()) {
                Log.Error(
                    "There are no valid genes with -1, 0, or +1 metabolism. Random Spawning Genes will not work.");
                _listValid = false;
            }

            if (negativeGenes.NullOrEmpty()) {
                Log.Error("There are no valid genes with a negative metabolism. Random Spawning Genes will not work.");
                _listValid = false;
            }
        }


        private static bool CheckPrerequisites(GeneDef g) {
            // This is for if the gene can't have a prerequisite and it does
            if (SettingsDisplay.Settings.prereqSetting != 0) return true;
            if (g?.prerequisite != null) {
                return false;
            }

            if (BetterPrereqsActive) {
                return CheckBetterPrerequisitesEmpty(g);
            }

            return true;
        }

        /// <summary>
        /// Checks to see if gene has any prerequisites stored.
        /// </summary>
        /// <returns>returns true if empty</returns>
        public static bool CheckBetterPrerequisitesEmpty(GeneDef g) {
            if (!g.HasModExtension<BigAndSmall.GenePrerequisites>()) {
                return true;
            }

            g.GetModExtension<BigAndSmall.GenePrerequisites>();
            return g.GetModExtension<BigAndSmall.GenePrerequisites>()?.prerequisiteSets == null;
        }

        /// <summary>
        /// VRE Androids creates an android equivalent gene for a lot of base game genes. This is to remove these
        /// </summary>
        /// <returns>true if android gene</returns>
        private static bool CheckIfAndroidGene(GeneDef gene) => gene.defName.Contains("VREA_");

        /// <summary>
        /// VRE Starjacks creates a starjack equivalent gene for a lot of base game genes. This is to remove these
        /// </summary>
        /// <returns>true if starjack gene</returns>
        private static bool CheckIfStarjackGene(GeneDef gene) => gene.defName.Contains("_Astrogene");

        /// <summary>
        /// Generate gene list if not done already
        /// </summary>
        /// <returns>true if list is valid</returns>
        public static bool GeneListGenerator() {
            if (!_listChecked) {
                RecalculateGenes();
            }

            return _listValid;
        }
    }
}