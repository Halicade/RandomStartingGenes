using RimWorld;
using System.Collections.Generic;
using System.Security.Cryptography;
using Verse;

    namespace RandomStartingGenes
    {

        [DefOf]
        public static class GeneBlacklistDefOf
        {
            public static RGBlacklist.GeneBlacklist RSG_GeneBlacklist;

            static GeneBlacklistDefOf()
            {
                DefOfHelper.EnsureInitializedInCtor(typeof(GeneBlacklistDefOf));
            }
        }
    }


