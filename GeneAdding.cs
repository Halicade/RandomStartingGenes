using BigAndSmall;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using VREAndroids;

namespace RandomStartingGenes
{
    public static class GeneAdding
    {
        public static void StartGeneAssignment(Pawn pawn, bool inheritanceRequirements) {
            bool displayLogs = SettingsDisplay.Settings.logGeneration;
            if (!GetGeneAssignmentValid(pawn, displayLogs)) return;

            int idealMetabolism = SettingsDisplay.Settings.idealMetabolism;
            int prereqSetting = SettingsDisplay.Settings.prereqSetting;
            bool stopEarly = SettingsDisplay.Settings.stopEarly;

            int unableToAddCounter = 0; // Count of how many times a gene was not added successfully.
            int amtGenesRand =
                Rand.RangeInclusive(SettingsDisplay.Settings.amtGenes, SettingsDisplay.Settings.amtGenesMax);

            if (displayLogs) {
                Log.Message("Adding " + amtGenesRand + " genes.");
            }

            for (int geneNumber = 0; geneNumber < amtGenesRand; geneNumber++) {
                // Will try to get a gene 3 times before skipping
                if (unableToAddCounter == 3) {
                    if (displayLogs) {
                        Log.Message("Tried adding a gene 3 times. Skipping.");
                    }

                    unableToAddCounter = 0;
                    continue;
                }

                // First gene added will be completely random
                GeneDef holdGene;
                if (geneNumber == 0) {
                    holdGene = Rand.Bool
                        ? GenerateGeneList.positiveGenes.RandomElement()
                        : GenerateGeneList.negativeGenes.RandomElement();
                }
                else {
                    int pawnTotalMetabolism = 0;
                    List<Gene> pawnGeneList = pawn.genes.GenesListForReading;
                    foreach (Gene metabolicGene in pawnGeneList) {
                        if (!metabolicGene.Overridden)
                            pawnTotalMetabolism += metabolicGene.def.biostatMet;
                    }

                    if (stopEarly) {
                        if (pawnTotalMetabolism == idealMetabolism) {
                            break;
                        }
                    }

                    if (pawnTotalMetabolism < idealMetabolism - 1) {
                        holdGene = GenerateGeneList.positiveGenes.RandomElement();
                    }
                    else if (pawnTotalMetabolism > idealMetabolism + 1) {
                        holdGene = GenerateGeneList.negativeGenes.RandomElement();
                    }
                    else {
                        holdGene = GenerateGeneList.neutralGenes.RandomElement();
                    }
                }

                switch (prereqSetting) {
                    case 0:
                        // Won't have genes with prereqs. Can just add
                        if (displayLogs) {
                            Log.Message("adding gene " + holdGene.defName);
                        }

                        if (pawn.genes.AddGene(holdGene, inheritanceRequirements) == null) {
                            unableToAddCounter++;
                            geneNumber--;
                            if (displayLogs) {
                                Log.Message("Unable to add gene " + holdGene.defName);
                            }

                            continue;
                        }

                        break;
                    case 1:
                        // Add genes and their prereqs
                        if (CheckForPrereqs(pawn, holdGene, inheritanceRequirements, true, 0) == false) {
                            unableToAddCounter++;
                            geneNumber--;
                            if (displayLogs) {
                                Log.Message("Unable to add gene " + holdGene.defName);
                            }

                            continue;
                        }

                        break;
                    case 2:
                        // Add genes ignore prereqs
                        if (displayLogs) {
                            Log.Message("adding gene " + holdGene.defName);
                        }

                        if (pawn.genes.AddGene(holdGene, inheritanceRequirements) == null) {
                            unableToAddCounter++;
                            geneNumber--;
                            if (displayLogs) {
                                Log.Message("Unable to add gene " + holdGene.defName);
                            }

                            continue;
                        }

                        break;
                    case 3:
                        // Only add if pawn has it's prereq already
                        if (CheckForPrereqs(pawn, holdGene, inheritanceRequirements, false, 0) == false) {
                            unableToAddCounter++;
                            geneNumber--;
                            if (displayLogs) {
                                Log.Message("Unable to add gene " + holdGene.defName);
                            }

                            continue;
                        }

                        break;
                    default:
                        Log.Error("HALI_RSG_GenePrereqs_Missing".Translate());
                        return;
                }

                unableToAddCounter = 0;
            }
        }

        private static bool GetGeneAssignmentValid(Pawn pawn, bool displayLogs) {
            if (!GenerateGeneList.GeneListGenerator()) {
                return false;
            }

            if (!GenerateGeneList.acceptedXenos.Contains(pawn.genes.Xenotype)) {
                if (displayLogs) {
                    Log.Message("Pawn " + pawn.Name + " Is blocked xenotype. No genes being added.");
                }

                return false;
            }

            if (!GenerateGeneList.acceptedRaces.Contains(pawn.def)) {
                if (displayLogs) {
                    Log.Message("Pawn " + pawn.Name + " Is blocked race. No genes being added.");
                }

                return false;
            }

            if (pawn.Faction == Faction.OfEntities) {
                return false;
            }

            if (GenerateGeneList.VREAndroidsActive) {
                if (CheckIfAndroid(pawn)) {
                    if (displayLogs) {
                        Log.Message("Pawn " + pawn.Name + " Is an android. No genes being added.");
                    }

                    return false;
                }
            }

            if (!Rand.Chance(SettingsDisplay.Settings.geneChance / 100f)) {
                if (displayLogs) {
                    Log.Message("failed chance check. Not adding");
                }

                return false;
            }

            return true;
        }

        /// <summary>
        /// Will check gene to see if it has prereqs and how it should be addressed
        /// </summary>
        /// <param name="pawn">The pawn we are looking at</param>
        /// <param name="holdGene">The gene we are looking at</param>
        /// <param name="inheritanceRequirements">true if xenogene, false if endogene</param>
        /// <param name="addPrereq">true if add prereqs to gene, false if don't add gene prereqs</param>
        /// <param name="depth">How many genes down we've searched for genes with additional prereqs</param>
        /// <returns>true if gene can be added. False if gene can't be added</returns>
        private static bool CheckForPrereqs(Pawn pawn, GeneDef holdGene, bool inheritanceRequirements, bool addPrereq,
            int depth) {
            bool displayLogs = SettingsDisplay.Settings.logGeneration;

            if (displayLogs) {
                Log.Message("checking gene " + holdGene.defName + " for prereqs");
            }

            // This check is for if a prerequisite is on the ignore list
            if (!GenerateGeneList.acceptedGenes.Contains(holdGene)) {
                if (depth >= 1 && pawn.genes.HasActiveGene(holdGene)) {
                    if (displayLogs) {
                        Log.Message("Gene is on ignore list but pawn has the gene");
                    }
                }
                else {
                    if (displayLogs) {
                        Log.Message("Gene is on the ignore list, not adding");
                    }
                }

                return false;
            }

            depth++;
            if (depth == 5) {
                if (displayLogs) {
                    Log.Message("Have gone down 5 levels. Not adding gene to prevent possible loop");
                }

                return false;
            }

            if (holdGene.prerequisite != null) {
                // Gene has a prereq, See if we add its prereqs?
                if (addPrereq) {
                    // Check gene to see if it has prereqs
                    if (!CheckForPrereqs(pawn, holdGene.prerequisite, inheritanceRequirements, addPrereq: true, depth)) {
                        return false;
                    }
                }
                else {
                    // Only add if pawn has it's prereq already otherwise return because gene won't be added
                    if (pawn.genes.HasActiveGene(holdGene.prerequisite)) {
                        // pawn has gene, so we don't need to add it
                        if (displayLogs) {
                            Log.Message("pawn already has gene " + holdGene.prerequisite +
                                        " so far we can add this gene");
                        }

                    }
                    else {
                        // pawn does not have gene. Do not add it
                        if (displayLogs) {
                            Log.Message("pawn does not have gene " + holdGene.prerequisite + " not adding it.");
                        }

                        return false;
                    }
                }
            }

            if (GenerateGeneList.BetterPrereqsActive) {
                if (CheckBetterPrereqsForPrereqs(pawn, holdGene, inheritanceRequirements, addPrereq, depth) == false) {
                    return false;
                }
            }

            // Need to check if pawn already has gene. This check is for if the prereq is already added. We don't add it if it's a duplicate
            if (pawn.genes.HasActiveGene(holdGene)) {
                if (displayLogs) {
                    Log.Message("pawn already has gene " + holdGene.defName);
                }

                return true;
            }

            if (displayLogs) {
                Log.Message("Adding gene " + holdGene.defName);
            }

            // Will return false if gene was null. This should make it try to add a gene again
            return pawn.genes.AddGene(holdGene, inheritanceRequirements) != null;
        }

        /// <summary>
        /// Checks redmattis.betterprerequisites to see if underlying mod has any prereqs to worry about
        /// </summary>
        /// <returns></returns>
        private static bool CheckBetterPrereqsForPrereqs(Pawn pawn, GeneDef holdGene, bool inheritanceRequirements,
            bool addPrereq, int depth) {
            bool displayLogs = SettingsDisplay.Settings.logGeneration;
            bool canAddGene = false;

            if (GenerateGeneList.CheckBetterPrerequisitesEmpty(holdGene)) {
                return true;
            }

            GenePrerequisites betterPrereqs = holdGene.GetModExtension<GenePrerequisites>();

            foreach (PrerequisiteSet prerequisiteSet in betterPrereqs.prerequisiteSets) {
                if (prerequisiteSet.prerequisites != null) {
                    List<Gene> otherGenes =
                        pawn.genes.GenesListForReading.Where(x => x.overriddenByGene == null).ToList();

                    switch (prerequisiteSet.type) {
                        // Need to see if the prerequisite is found in any of these cases
                        case PrerequisiteSet.PrerequisiteType.AnyOf:
                            // Check if Pawn has a gene that fulfills requirements
                            if (prerequisiteSet.prerequisites.Any(geneName =>
                                    otherGenes.Any(y => y.def.defName == geneName))) {
                                canAddGene = true;
                            }
                            else {
                                // Check a random gene to see if it can be added
                                string randGeneString = prerequisiteSet.prerequisites.RandomElement();
                                GeneDef randGeneDef = DefDatabase<GeneDef>.GetNamed(randGeneString, errorOnFail: false);
                                if (randGeneDef == null) {
                                    Log.Error("HALI_RSG_CantFindBetterPrereqs".Translate(randGeneString,
                                        holdGene.defName, holdGene.label));
                                    return false;
                                }

                                canAddGene = CheckForPrereqs(pawn, randGeneDef, inheritanceRequirements, addPrereq,
                                    depth);
                            }

                            if (displayLogs) {
                                Log.Message(
                                    "gene " + holdGene.defName + " has a gene needed to be added? " + canAddGene);
                            }

                            break;
                        case PrerequisiteSet.PrerequisiteType.AllOf:

                            for (int i = 0; i < prerequisiteSet.prerequisites.Count; i++) {
                                string randGeneString = prerequisiteSet.prerequisites.RandomElement();
                                GeneDef randGeneDef = DefDatabase<GeneDef>.GetNamed(randGeneString, errorOnFail: false);
                                if (randGeneDef == null) {
                                    Log.Error("HALI_RSG_CantFindBetterPrereqs".Translate(randGeneString,
                                        holdGene.defName, holdGene.label));
                                    return false;
                                }

                                canAddGene = CheckForPrereqs(pawn,
                                    DefDatabase<GeneDef>.GetNamed(prerequisiteSet.prerequisites[i]),
                                    inheritanceRequirements, addPrereq, depth);
                                if (!canAddGene) {
                                    break;
                                }
                            }

                            if (displayLogs) {
                                Log.Message("gene " + holdGene.defName + " has all genes needed to be added? " +
                                            canAddGene);
                            }

                            break;

                        case PrerequisiteSet.PrerequisiteType.NoneOf:
                            canAddGene = prerequisiteSet.prerequisites.All(geneName =>
                                otherGenes.All(y => y.def.defName != geneName));
                            if (displayLogs) {
                                Log.Message("gene " + holdGene.defName +
                                            " does not have genes that can't be added with " + canAddGene);
                            }

                            break;
                    }

                    if (!canAddGene) {
                        break;
                    }
                }

                // if canAddgene is false at any time we don't want to look at the rest
                if (!canAddGene) {
                    break;
                }
            }

            return canAddGene;
        }

        private static bool CheckIfAndroid(Pawn pawn) {
            return pawn.IsAndroid();
        }
    }
}