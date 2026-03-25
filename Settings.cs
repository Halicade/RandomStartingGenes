using LudeonTK;
using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RandomStartingGenes
{
    public class RandomStartingSettings : ModSettings
    {
        public bool allowArchite = false;
        public bool allowNoMetabolism = true;
        public bool stopEarly = false;

        /// <summary>
        /// amtGenes is now minimum
        /// </summary>
        public int amtGenes = 3;

        public int amtGenesMax = 3;
        public int geneLocation = 2;
        public int idealMetabolism = 0;
        public int prereqSetting = 0;
        public int geneChance = 100;
        public bool allowStartingPawns = true;
        public bool allowBabies = true;
        public bool logGeneration = false;
        public List<string> ignoreGenes = [];
        public List<int> ignoreGenesCategory = [];

        public override void ExposeData() {
            Scribe_Values.Look(ref allowStartingPawns, "allowStartingPawns", true);
            Scribe_Values.Look(ref allowBabies, "allowBabies", true);
            Scribe_Values.Look(ref allowArchite, "allowArchite", false);
            Scribe_Values.Look(ref allowNoMetabolism, "allowNoMetabolism", true);
            Scribe_Values.Look(ref stopEarly, "stopEarly", false);
            Scribe_Values.Look(ref amtGenes, "amtGenes", 3);
            Scribe_Values.Look(ref amtGenesMax, "amtGenesMax", amtGenes);
            Scribe_Values.Look(ref geneLocation, "geneLocation", 2);
            Scribe_Values.Look(ref idealMetabolism, "idealMetabolism", 0);
            Scribe_Values.Look(ref prereqSetting, "prereqSetting", 0);
            Scribe_Values.Look(ref geneChance, "geneChance", 100);
            Scribe_Values.Look(ref logGeneration, "logGeneration", false);
            Scribe_Collections.Look(ref ignoreGenes, "ignoreGenes", LookMode.Value);
            Scribe_Collections.Look(ref ignoreGenesCategory, "ignoreGenesCategory", LookMode.Value);
            //because this is a new category it needed to be added like this
            if (ignoreGenesCategory.NullOrEmpty()) {
                //Log.Message("IgnoreGenesCategory is null/empty");
                if (!ignoreGenes.NullOrEmpty()) {
                    //Log.Message("IgnoreGenes is not null/empty");
                    ignoreGenesCategory ??= [];
                    for (int i = 0; i < ignoreGenes.Count; i++) {
                        ignoreGenesCategory.Add(0);
                    }
                }
            }

            base.ExposeData();
        }
    }

    public class SettingsDisplay : Mod
    {
        public static RandomStartingSettings Settings;

        public SettingsDisplay(ModContentPack content) : base(content) {
            Settings = GetSettings<RandomStartingSettings>();
        }

        public override string SettingsCategory() {
            return "HALI_RSG_Settings_Title".Translate();
        }

        private string _amtGenesBuf;
        private string _amtGenesMaxBuf;
        private string _idealMetabolismBuf;
        private Vector2 _scrollPosition = Vector2.zero;
        private const int TotalMenuNumbers = 7;

        /// <summary>
        /// The GUI part to set your settings.
        /// </summary>
        /// <param name="inRect">A Unity Rect with the size of the settings window.</param>
        public override void DoSettingsWindowContents(Rect inRect) {
            Settings.ignoreGenes ??= [];
            Settings.ignoreGenesCategory ??= [];
            Listing_Standard listingStandard = new();
            Rect outRect = new(inRect.x, inRect.y, inRect.width, inRect.height - 20);
            Rect viewRect = new(0f, 0f,
                width: inRect.width - 30f, // Width
                height: (float)( // Height. This is not perfect but it's good enough
                    (Text.LineHeight + listingStandard.verticalSpacing +
                     9) // length of each entry on list + gapHeight multiplied by below
                    * Math.Ceiling((float)Settings.ignoreGenes.Count) // Amount of entries on ignoreGenes
                    + (Text.LineHeight * 28 + // Plus height * amount of rows for basic settings.
                       16)) // +16 for additional gaps and such
            );
            Widgets.BeginScrollView(outRect, ref _scrollPosition, viewRect);
            listingStandard.Begin(viewRect);

            Settings.geneChance =
                (int)listingStandard.SliderLabeled("HALI_RSG_GeneChance".Translate(Settings.geneChance),
                    Settings.geneChance, 0f, 100f);

            Rect smallerRect = listingStandard.GetRect(Text.LineHeight + 4);
            Rect addingRightRect = smallerRect.RightPart(0.4f);
            Rect addingLeftRect = smallerRect.LeftPart(0.6f);

            // Cannot make maximum be equivalent to minimum because Rimworld UI doesn't play well with that.
            Widgets.TextFieldNumericLabeled(addingLeftRect, "HALI_RSG_AmtGenes".Translate(), ref Settings.amtGenes,
                ref _amtGenesBuf, max: 64, min: 0);
            Widgets.TextFieldNumericLabeled(addingRightRect, "HALI_RSG_AmtGenesMax".Translate(),
                ref Settings.amtGenesMax, ref _amtGenesMaxBuf, max: 64, min: 0);

            listingStandard.TextFieldNumericLabeled("HALI_RSG_IdealMetabolism".Translate(),
                ref Settings.idealMetabolism, ref _idealMetabolismBuf, min: -6, max: 6);
            listingStandard.CheckboxLabeled("HALI_RGS_AllowStartingPawns".Translate(), ref Settings.allowStartingPawns);
            listingStandard.CheckboxLabeled("HALI_RSG_AllowBabies".Translate(), ref Settings.allowBabies);
            listingStandard.CheckboxLabeled("HALI_RSG_AllowArchite".Translate(), ref Settings.allowArchite);
            listingStandard.CheckboxLabeled("HALI_RSG_AllowNoMetabolism".Translate(), ref Settings.allowNoMetabolism);
            listingStandard.CheckboxLabeled("HALI_RSG_StopEarly".Translate(), ref Settings.stopEarly);

            listingStandard.GapLine();

            listingStandard.Label("HALI_RSG_GeneLocation_Text".Translate());
            for (int geneLocationSetting = 0; geneLocationSetting < 4; geneLocationSetting++) {
                if (listingStandard.RadioButton(("HALI_RSG_GeneLocation_" + geneLocationSetting).Translate(),
                        Settings.geneLocation == geneLocationSetting)) {
                    Settings.geneLocation = geneLocationSetting;
                }
            }

            listingStandard.GapLine();

            listingStandard.Label("HALI_RSG_GenePrereqs_Text".Translate());
            for (int prereqSetting = 0; prereqSetting < 4; prereqSetting++) {
                if (listingStandard.RadioButton(("HALI_RSG_GenePrereqs_" + prereqSetting).Translate(),
                        Settings.prereqSetting == prereqSetting)) {
                    Settings.prereqSetting = prereqSetting;
                }
            }

            listingStandard.GapLine();

            listingStandard.CheckboxLabeled("HALI_RSG_LogGeneGeneration".Translate(), ref Settings.logGeneration);

            listingStandard.GapLine();

            listingStandard.Label("HALI_RSG_GenesToExclude".Translate());
            smallerRect = listingStandard.GetRect(Text.LineHeight + 4);
            Rect fourLeftSide = smallerRect.LeftHalf();
            Rect fourRightSide = smallerRect.RightHalf();
            Rect fourColOne = fourLeftSide.LeftHalf();
            Rect fourColTwo = fourLeftSide.RightHalf();
            Rect fourColThree = fourRightSide.LeftHalf();
            Rect fourColFour = fourRightSide.RightHalf();

            bool addManually = Widgets.ButtonText(fourColOne, "HALI_RSG_AddToFilter".Translate());

            bool addDefNameDropDown = Widgets.ButtonText(fourColTwo, "HALI_RSG_AddByDropdown".Translate());

            bool addExclusionTagDropDown = Widgets.ButtonText(fourColThree, "HALI_RSG_AddExclusionByDropdown".Translate());

            bool addModExclusion = Widgets.ButtonText(fourColFour, "HALI_RSG_AddModExclusion".Translate());

            if (Mouse.IsOver(fourColOne)) {
                Widgets.DrawHighlight(fourColOne);
                TooltipHandler.TipRegion(fourColOne, "RSG_HighlightText_0".Translate());
            }
            else if (Mouse.IsOver(fourColTwo)) {
                Widgets.DrawHighlight(fourColTwo);
                TooltipHandler.TipRegion(fourColTwo, "RSG_HighlightText_1".Translate());
            }
            else if (Mouse.IsOver(fourColThree)) {
                Widgets.DrawHighlight(fourColThree);
                TooltipHandler.TipRegion(fourColThree, "RSG_HighlightText_2".Translate());
            }
            else if (Mouse.IsOver(fourColFour)) {
                Widgets.DrawHighlight(fourColFour);
                TooltipHandler.TipRegion(fourColFour, "RSG_HighlightText_3".Translate());
            }

            smallerRect = listingStandard.GetRect(Text.LineHeight + 4);
            fourLeftSide = smallerRect.LeftHalf();
            fourRightSide = smallerRect.RightHalf();
            fourColOne = fourLeftSide.LeftHalf();
            fourColTwo = fourLeftSide.RightHalf();
            fourColThree = fourRightSide.LeftHalf();
            fourColFour = fourRightSide.RightHalf();

            bool addDefByLabel = Widgets.ButtonText(fourColOne, "HALI_RSG_AddByDefLabel".Translate());
            bool addCategoryExclusion = Widgets.ButtonText(fourColTwo, "HALI_RSG_AddByCategory".Translate());
            bool addXenoExclusion = Widgets.ButtonText(fourColThree, "HALI_RSG_AddByXeno".Translate());
            bool addRaceExclusion = Widgets.ButtonText(fourColFour, "HALI_RSG_AddByRace".Translate());
            
            
            if (Mouse.IsOver(fourColOne)) {
                Widgets.DrawHighlight(fourColOne);
                TooltipHandler.TipRegion(fourColOne, "RSG_HighlightText_1".Translate());
            }
            else if (Mouse.IsOver(fourColTwo)) {
                Widgets.DrawHighlight(fourColTwo);
                TooltipHandler.TipRegion(fourColTwo, "RSG_HighlightText_6".Translate());
            }
            else if (Mouse.IsOver(fourColThree)) {
                Widgets.DrawHighlight(fourColThree);
                TooltipHandler.TipRegion(fourColThree, "RSG_HighlightText_5".Translate());
            }
            else if (Mouse.IsOver(fourColFour)) {
                Widgets.DrawHighlight(fourColFour);
                TooltipHandler.TipRegion(fourColFour, "RSG_HighlightText_4".Translate());
            }
            
            smallerRect = listingStandard.GetRect(Text.LineHeight + 4);
            fourLeftSide = smallerRect.LeftHalf();
            fourRightSide = smallerRect.RightHalf();
            /*
            fourColOne = fourLeftSide.LeftHalf();
            fourColTwo = fourLeftSide.RightHalf();
            fourColThree = fourRightSide.LeftHalf();
            fourColFour = fourRightSide.RightHalf();*/
            bool addDefaults = Widgets.ButtonText(smallerRect, "HALI_RSG_AddDefault".Translate());
            if (Mouse.IsOver(smallerRect)) {
                Widgets.DrawHighlight(smallerRect);
                TooltipHandler.TipRegion(smallerRect, "HALI_RSG_AddDefault_Label".Translate());
            }

            if (addManually) {
                Settings.ignoreGenes.Add("");
                Settings.ignoreGenesCategory.Add(0);
            }
            else if (addDefNameDropDown) {
                Find.WindowStack.Add(new Dialog_DebugOptionListLister(DebugToolsPawns.Options_AddGene(
                    delegate(GeneDef geneDef) {
                        Settings.ignoreGenes.Add(geneDef.defName);
                        Settings.ignoreGenesCategory.Add(1);
                    })));
            }
            else if (addDefByLabel) {
                Find.WindowStack.Add(new Dialog_DebugOptionListLister(Options_AddGeneByLabel(
                    delegate(GeneDef geneDef) {
                        Settings.ignoreGenes.Add(geneDef.defName);
                        Settings.ignoreGenesCategory.Add(1);
                    })));
            }
            else if (addExclusionTagDropDown) {
                Find.WindowStack.Add(new Dialog_DebugOptionListLister(Options_AddExclusionByTag(
                    delegate(string exclusion) {
                        Settings.ignoreGenes.Add(exclusion);
                        Settings.ignoreGenesCategory.Add(2);
                    })));
            }
            else if (addModExclusion) {
                Find.WindowStack.Add(new Dialog_DebugOptionListLister(Options_AddModExclusion(
                    delegate(string exclusion) {
                        Settings.ignoreGenes.Add(exclusion);
                        Settings.ignoreGenesCategory.Add(3);
                    })));
            }
            else if (addXenoExclusion) {
                Find.WindowStack.Add(new Dialog_DebugOptionListLister(Options_AddXenoRestriction(
                    delegate(XenotypeDef exclusion) {
                        Settings.ignoreGenes.Add(exclusion.defName);
                        Settings.ignoreGenesCategory.Add(4);
                    })));
            }
            else if (addRaceExclusion) {
                Find.WindowStack.Add(new Dialog_DebugOptionListLister(Options_AddRaceRestriction(
                    delegate(ThingDef exclusion) {
                        Settings.ignoreGenes.Add(exclusion.defName);
                        Settings.ignoreGenesCategory.Add(5);
                    })));
            } else if (addCategoryExclusion) {
                Find.WindowStack.Add(new Dialog_DebugOptionListLister(Options_AddCategoryExclusion(
                    delegate(string exclusion) {
                        Settings.ignoreGenes.Add(exclusion);
                        Settings.ignoreGenesCategory.Add(6);
                    })));
            }
            else if (addDefaults) {
                AddDefaultList();
            }

            listingStandard.Gap(gapHeight: 9);
            if (Settings.ignoreGenes != null) {
                for (int ignorePosition = 0; ignorePosition < Settings.ignoreGenes.Count; ignorePosition++) {
                    smallerRect = listingStandard.GetRect(Text.LineHeight);
                    Rect threeColThree = smallerRect.RightPart(0.30f);
                    Rect leftRect = smallerRect.LeftPart(0.66f);
                    Rect threeColOne = leftRect.LeftPart(0.60f);
                    Rect threeColTwo = leftRect.RightPart(0.30f);

                    bool removeItem = Widgets.ButtonText(threeColThree, "HALI_RSG_Remove".Translate());

                    Settings.ignoreGenes[ignorePosition] =
                        Widgets.TextField(threeColOne, Settings.ignoreGenes[ignorePosition]);

                    int positionHolder = ignorePosition;
                    if (Widgets.ButtonText(rect: threeColTwo,
                            label: ("RSG_LabelText_" + Settings.ignoreGenesCategory[ignorePosition]).Translate())) {
                        List<FloatMenuOption> list2 = [];
                        for (int menuNumber = 0; menuNumber < TotalMenuNumbers; menuNumber++) {
                            int menuHolder = menuNumber;
                            list2.Add(new FloatMenuOption(("RSG_LabelText_" + menuHolder).Translate(),
                                delegate { Settings.ignoreGenesCategory[positionHolder] = menuHolder; }));
                        }

                        list2.Add(new FloatMenuOption(("RSG_LabelText_" + 99).Translate(),
                            delegate { Settings.ignoreGenesCategory[positionHolder] = 99; }));
                        Find.WindowStack.Add(new FloatMenu(list2));
                    }
                    else {
                        if (Mouse.IsOver(threeColTwo)) {
                            Widgets.DrawHighlight(threeColTwo);
                            TooltipHandler.TipRegion(threeColTwo,
                                ("RSG_HighlightText_" + Settings.ignoreGenesCategory[ignorePosition]).Translate());
                        }
                    }

                    if (removeItem) {
                        Settings.ignoreGenes.RemoveAt(ignorePosition);
                        Settings.ignoreGenesCategory.RemoveAt(ignorePosition);
                        ignorePosition--;
                    }

                    listingStandard.Gap(gapHeight: 9);
                }
            }

            listingStandard.End();
            Widgets.EndScrollView();

            base.DoSettingsWindowContents(inRect);
        }

        public override void WriteSettings() {
            // Need to remove any blanks in ignoreGenes first
            if (Settings.amtGenes > Settings.amtGenesMax) {
                Log.Error("HALI_RSG_AmtExceeded".Translate(Settings.amtGenesMax));
                Settings.amtGenes = Settings.amtGenesMax;
                _amtGenesBuf = Settings.amtGenesMax.ToString();
                Log.Message("minimum" + Settings.amtGenes);
                Log.Message("maximum" + Settings.amtGenesMax);
            }

            for (int i = 0; i < Settings.ignoreGenes.Count; i++) {
                if (Settings.ignoreGenesCategory[i] == 3) {
                    Settings.ignoreGenes[i] = Settings.ignoreGenes[i].ToLower();
                }

                if (Settings.ignoreGenes[i].Length != 0) continue;

                Settings.ignoreGenes.RemoveAt(i);
                Settings.ignoreGenesCategory.RemoveAt(i);
                i--;
            }

            base.WriteSettings();
            GenerateGeneList.RecalculateGenes();
        }

        private static List<DebugMenuOption> Options_AddModExclusion(Action<string> callback) {
            List<DebugMenuOption> debugMenuOptionList = [];
            foreach (var modName in DefDatabase<GeneDef>.AllDefs
                         .Select(x => x?.modContentPack).Where(x=>x!=null).Distinct()) {
                string localModName = modName.PackageId;
                debugMenuOptionList.Add(new DebugMenuOption(modName.Name, DebugMenuOptionMode.Action,
                    () => callback(localModName)));
            }

            return debugMenuOptionList;
        }

        private static List<DebugMenuOption> Options_AddExclusionByTag(Action<string> callback) {
            List<DebugMenuOption> debugMenuOptionList = [];
            foreach (string exclusionTag in DefDatabase<GeneDef>.AllDefs
                         .Where(x => x?.exclusionTags.NullOrEmpty() == false).SelectMany(x => x.exclusionTags)
                         .Distinct()) {
                string localExclusionTag = exclusionTag;
                debugMenuOptionList.Add(new DebugMenuOption(localExclusionTag, DebugMenuOptionMode.Action,
                    () => callback(localExclusionTag)));
            }

            return debugMenuOptionList;
        }

        private static List<DebugMenuOption> Options_AddGeneByLabel(Action<GeneDef> callback) {
            List<DebugMenuOption> debugMenuOptionList = [];
            foreach (GeneDef geneDef in DefDatabase<GeneDef>.AllDefs.OrderBy(
                         x => x.label)) {
                GeneDef localDef = geneDef;
                debugMenuOptionList.Add(new DebugMenuOption(localDef.label, DebugMenuOptionMode.Action,
                    () => callback(localDef)));
            }

            return debugMenuOptionList;
        }

        private static List<DebugMenuOption> Options_AddXenoRestriction(Action<XenotypeDef> callback) {
            List<DebugMenuOption> debugMenuOptionList = [];
            foreach (var eachThingDef in DefDatabase<XenotypeDef>.AllDefs.OrderBy(
                         x => x.label)) {
                var localDef = eachThingDef;
                debugMenuOptionList.Add(new DebugMenuOption(localDef.label, DebugMenuOptionMode.Action,
                    () => callback(localDef)));
            }

            return debugMenuOptionList;
        }


        private static List<DebugMenuOption> Options_AddRaceRestriction(Action<ThingDef> callback) {
            List<DebugMenuOption> debugMenuOptionList = [];
            foreach (var eachThingDef in DefDatabase<ThingDef>.AllDefs
                         .Where(x => x?.race?.Humanlike == true && !x.IsCorpse).OrderBy(
                             x => x.label)) {
                var localDef = eachThingDef;
                debugMenuOptionList.Add(new DebugMenuOption(localDef.label + "  " + localDef.defName,
                    DebugMenuOptionMode.Action,
                    () => callback(localDef)));
            }

            return debugMenuOptionList;
        }

        private static List<DebugMenuOption> Options_AddCategoryExclusion(Action<string> callback) {
            List<DebugMenuOption> debugMenuOptionList = [];
            foreach (var categoryName in DefDatabase<GeneCategoryDef>.AllDefs
                         .Where(x => x.label != null)
                         .Distinct()) {
                string localCategoryName = categoryName.label;
                debugMenuOptionList.Add(new DebugMenuOption(localCategoryName, DebugMenuOptionMode.Action,
                    () => callback(localCategoryName)));
            }

            return debugMenuOptionList;
        }

        private static void AddDefaultList() {
            List<string> recRemovalLoose = [
                "EBSG_Missing", // pawn will likely down
                "EBSG_Downed", // pawn will likely down
                "EBSG_RandomTier", // pawn will likely down
                "Gene_Tail_Fish" // missing textures for other body types
            ];
            Settings.ignoreGenes.AddRange(recRemovalLoose.Except([.. Settings.ignoreGenes]));
            // These get added under loose because there are multiple possibilities
            for (int missingLines = Settings.ignoreGenesCategory.Count;
                 missingLines < Settings.ignoreGenes.Count;
                 missingLines++) {
                Settings.ignoreGenesCategory.Add(0);
            }

            List<string> recRemovalStrict = [
                "AG_Sensitivity_Vicious", // pawn may spawn downed
                "AG_Sensitivity_Lethal", // pawn may spawn downed
                "ERN_CorvyiaBody", // missing textures for other body types
                "SAB_ShroomBody", // missing textures for other body types
                "SAB_SpudBody", // missing textures for other body types
                "VREStarjack_OxygenSensitivity_Extreme" // pawn will die when not in the vacuum of space
            ];
            Settings.ignoreGenes.AddRange(recRemovalStrict.Except([.. Settings.ignoreGenes]));

            for (int missingLines = Settings.ignoreGenesCategory.Count;
                 missingLines < Settings.ignoreGenes.Count;
                 missingLines++) {
                Settings.ignoreGenesCategory.Add(1);
            }

            //Excluding the exclusionTag in case other genes are made that don't follow the same naming convention
            Settings.ignoreGenes.Add("BS_Pilotable"); // pawn will likely spawn downed. There are multiple of these
            Settings.ignoreGenesCategory.Add(2);
        }
    }
}