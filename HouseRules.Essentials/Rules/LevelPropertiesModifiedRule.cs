namespace HouseRules.Essentials.Rules
{
    using System.Collections.Generic;
    using Boardgame;
    using Boardgame.PlayerData;
    using HarmonyLib;
    using HouseRules.Core;
    using HouseRules.Core.Types;

    public sealed class LevelPropertiesModifiedRule : Rule, IConfigWritable<Dictionary<string, int>>, IMultiplayerSafe
    {
        public override string Description => "Each floor's POI's and maximum gold are adjusted";

        private const int DefaultDreadLevel = 1;

        // The game's own values this rule changed, per level data object, put back when the ruleset ends.
        private static readonly Dictionary<DreadLevelsData, Dictionary<string, int>> _originalValues =
            new Dictionary<DreadLevelsData, Dictionary<string, int>>();

        private readonly Dictionary<string, int> _levelProperties;
        private readonly Dictionary<string, int> _ratKing = new Dictionary<string, int>
        {
                { "BigGoldPileChance", 20 },
                { "FloorOneHealingFountains", 1 },
                { "FloorOnePotionStand", 1 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 2 },
                { "FloorOneElvenSummoners", 0 },
                { "FloorOneSellswords", 1 },
                { "FloorOneVillagers", 1 },
                { "FloorTwoHealingFountains", 2 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoMerchant", 1 },
                { "FloorTwoVillagers", 1 },
                { "FloorTwoLootChests", 4 },
                { "FloorTwoElvenSummoners", 0 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreePotionStand", 0 },
                { "FloorThreeMerchant", 0 },
                { "FloorThreeLootChests", 1 },
                { "FloorThreeElvenSummoners", 0 },
        };

        private readonly Dictionary<string, int> _ratKingEasy = new Dictionary<string, int>
        {
                { "BigGoldPileChance", 30 },
                { "FloorOneHealingFountains", 2 },
                { "FloorOnePotionStand", 1 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 5 },
                { "FloorOneElvenSummoners", 0 },
                { "FloorOneSellswords", 1 },
                { "FloorOneVillagers", 1 },
                { "FloorTwoHealingFountains", 2 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoMerchant", 1 },
                { "FloorTwoVillagers", 1 },
                { "FloorTwoLootChests", 5 },
                { "FloorTwoElvenSummoners", 0 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreePotionStand", 1 },
                { "FloorThreeMerchant", 0 },
                { "FloorThreeLootChests", 3 },
                { "FloorThreeElvenSummoners", 0 },
        };

        private readonly Dictionary<string, int> _ratKingHard = new Dictionary<string, int>
        {
                { "BigGoldPileChance", 0 },
                { "FloorOneHealingFountains", 1 },
                { "FloorOnePotionStand", 1 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 4 },
                { "FloorOneGoldMaxAmount", 600 },
                { "FloorOneElvenSummoners", 0 },
                { "FloorOneSellswords", 1 },
                { "FloorOneVillagers", 1 },
                { "FloorTwoHealingFountains", 2 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoMerchant", 1 },
                { "FloorTwoVillagers", 1 },
                { "FloorTwoLootChests", 5 },
                { "FloorTwoGoldMaxAmount", 750 },
                { "FloorTwoElvenSummoners", 0 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreePotionStand", 0 },
                { "FloorThreeMerchant", 0 },
                { "FloorThreeLootChests", 2 },
                { "FloorThreeElvenSummoners", 0 },
                { "PacingSpikeSegmentFloorThreeBudget", 9 },
        };

        private readonly Dictionary<string, int> _ratKingLegendary = new Dictionary<string, int>
        {
                { "BigGoldPileChance", 0 },
                { "FloorOneHealingFountains", 1 },
                { "FloorOnePotionStand", 0 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 6 },
                { "FloorOneGoldMaxAmount", 450 },
                { "FloorOneElvenSummoners", 0 },
                { "FloorOneVillagers", 1 },
                { "FloorTwoHealingFountains", 1 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoMerchant", 0 },
                { "FloorTwoVillagers", 1 },
                { "FloorTwoLootChests", 7 },
                { "FloorTwoGoldMaxAmount", 600 },
                { "FloorTwoElvenSummoners", 1 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreePotionStand", 0 },
                { "FloorThreeMerchant", 0 },
                { "FloorThreeLootChests", 3 },
                { "FloorThreeElvenSummoners", 0 },
                { "PacingSpikeSegmentFloorThreeBudget", 12 },
        };

        private readonly Dictionary<string, int> _elvenKing = new Dictionary<string, int>
        {
                { "BigGoldPileChance", 20 },
                { "FloorOneHealingFountains", 1 },
                { "FloorOnePotionStand", 0 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 3 },
                { "FloorOneElvenSummoners", 1 },
                { "FloorOneSellswords", 1 },
                { "FloorOneVillagers", 1 },
                { "FloorTwoHealingFountains", 2 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoMerchant", 1 },
                { "FloorTwoLootChests", 3 },
                { "FloorTwoElvenSummoners", 1 },
                { "FloorTwoBeggars", 1 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreePotionStand", 0 },
                { "FloorThreeMerchant", 0 },
                { "FloorThreeLootChests", 2 },
                { "FloorThreeElvenSummoners", 0 },
        };

        private readonly Dictionary<string, int> _elvenKingEasy = new Dictionary<string, int>
        {
                { "BigGoldPileChance", 30 },
                { "FloorOneHealingFountains", 2 },
                { "FloorOnePotionStand", 1 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 5 },
                { "FloorOneElvenSummoners", 1 },
                { "FloorOneSellswords", 1 },
                { "FloorOneVillagers", 1 },
                { "FloorTwoHealingFountains", 2 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoMerchant", 1 },
                { "FloorTwoLootChests", 5 },
                { "FloorTwoElvenSummoners", 1 },
                { "FloorTwoBeggars", 1 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreePotionStand", 1 },
                { "FloorThreeMerchant", 0 },
                { "FloorThreeLootChests", 3 },
                { "FloorThreeElvenSummoners", 0 },
        };

        private readonly Dictionary<string, int> _elvenKingHard = new Dictionary<string, int>
        {
                { "BigGoldPileChance", 0 },
                { "FloorOneHealingFountains", 1 },
                { "FloorOnePotionStand", 0 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 4 },
                { "FloorOneGoldMaxAmount", 650 },
                { "FloorOneElvenSummoners", 1 },
                { "FloorOneSellswords", 1 },
                { "FloorOneVillagers", 1 },
                { "FloorTwoHealingFountains", 1 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoMerchant", 1 },
                { "FloorTwoLootChests", 4 },
                { "FloorTwoGoldMaxAmount", 750 },
                { "FloorTwoElvenSummoners", 1 },
                { "FloorTwoBeggars", 1 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreePotionStand", 0 },
                { "FloorThreeMerchant", 0 },
                { "FloorThreeLootChests", 2 },
                { "FloorThreeElvenSummoners", 0 },
        };

        private readonly Dictionary<string, int> _elvenKingLegendary = new Dictionary<string, int>
        {
                { "BigGoldPileChance", 0 },
                { "FloorOneHealingFountains", 1 },
                { "FloorOnePotionStand", 0 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 6 },
                { "FloorOneGoldMaxAmount", 500 },
                { "FloorOneElvenSummoners", 1 },
                { "FloorOneSellswords", 0 },
                { "FloorOneVillagers", 1 },
                { "FloorTwoHealingFountains", 1 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoMerchant", 0 },
                { "FloorTwoLootChests", 7 },
                { "FloorTwoGoldMaxAmount", 600 },
                { "FloorTwoElvenSummoners", 2 },
                { "FloorTwoBeggars", 1 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreePotionStand", 0 },
                { "FloorThreeMerchant", 0 },
                { "FloorThreeLootChests", 3 },
                { "FloorThreeElvenSummoners", 0 },
        };

        private readonly Dictionary<string, int> _serpentLord = new Dictionary<string, int>
        {
                { "FloorOnePotionStand", 1 },
                { "FloorOneMerchant", 0 },
                { "FloorOneLootChests", 5 },
                { "FloorOneGoldMaxAmount", 800 },
                { "FloorOneSellswords", 1 },
                { "FloorTwoPotionStand", 1 },
                { "FloorTwoVillagers", 1 },
                { "FloorTwoLootChests", 6 },
                { "FloorTwoGoldMaxAmount", 1100 },
                { "FloorTwoSellswords", 1 },
                { "FloorThreeHealingFountains", 1 },
                { "FloorThreeLootChests", 2 },
        };

        public LevelPropertiesModifiedRule(Dictionary<string, int> levelProperties)
        {
            _levelProperties = levelProperties;
        }

        public Dictionary<string, int> GetConfigObject() => _levelProperties;

        protected override void OnDeactivate(Context context)
        {
            // Put back every value this rule changed. The game keeps one shared copy of this data for the whole
            // session (rebuilding the collection below wraps the same objects), so without this the last game's
            // counts carried into the next adventure and into unmodded games.
            foreach (var entry in _originalValues)
            {
                foreach (var original in entry.Value)
                {
                    AccessTools.FieldRefAccess<DreadLevelsData, int>(entry.Key, original.Key) = original.Value;
                }
            }

            _originalValues.Clear();

            Traverse.Create(context.GameContext.playerDataController)
                .Field<Dictionary<GameConfigType, PlayerDataController.MergedDreadData[]>>("mergedDreadDataCollection")
                .Value = null;
            Traverse.Create(context.GameContext.playerDataController).Method("AssembleDreadModesIfNull").GetValue();
        }

        protected override void OnPreGameCreated(Context context)
        {
            Traverse.Create(context.GameContext.playerDataController).Method("AssembleDreadModesIfNull").GetValue();

            var mergedDreadDataCollection = Traverse.Create(context.GameContext.playerDataController)
                .Field<Dictionary<GameConfigType, PlayerDataController.MergedDreadData[]>>("mergedDreadDataCollection")
                .Value;

            // The game reads these values for the adventure being played only (MotherbrainGlobalVars.CurrentConfig,
            // set once per game, also when the floors' maps come from other adventures), so only that adventure's
            // entry is changed.
            if (!mergedDreadDataCollection.TryGetValue(MotherbrainGlobalVars.CurrentConfig, out var mergedDreadData))
            {
                HouseRulesEssentialsBase.LogWarning($"No level properties found for {MotherbrainGlobalVars.CurrentConfig}; floors keep their own.");
                return;
            }

            var properties = SelectProperties();
            for (var i = 0; i < mergedDreadData.Length; i++)
            {
                if (mergedDreadData[i].dto.DreadLevel == DefaultDreadLevel)
                {
                    ApplyProperties(mergedDreadData[i].dto, properties);
                }
            }
        }

        private static void ApplyProperties(DreadLevelsData dreadLevel, Dictionary<string, int> properties)
        {
            if (!_originalValues.TryGetValue(dreadLevel, out var saved))
            {
                saved = new Dictionary<string, int>();
                _originalValues[dreadLevel] = saved;
            }

            foreach (var property in properties)
            {
                ref var field = ref AccessTools.FieldRefAccess<DreadLevelsData, int>(dreadLevel, property.Key);

                // Record the game's own value the first time only, so a second game before a restore never
                // records a changed value as the original.
                if (!saved.ContainsKey(property.Key))
                {
                    saved[property.Key] = field;
                }

                field = property.Value;
            }
        }

        /// <summary>
        /// Picks the values for the adventure being played. Revolutions rulesets use their own tuned tables for the
        /// Rat King (Sewers) and Elven King (Town) adventures, by difficulty, and the ruleset's settings elsewhere.
        /// </summary>
        private Dictionary<string, int> SelectProperties()
        {
            var ruleSet = HR.SelectedRuleset.Name;
            var config = MotherbrainGlobalVars.CurrentConfig;
            if (ruleSet.Contains("Revolutions"))
            {
                if (config == GameConfigType.Sewers)
                {
                    if (ruleSet.Contains("(EASY"))
                    {
                        return _ratKingEasy;
                    }

                    if (ruleSet.Contains("(HARD") || ruleSet.Contains("PROGRESSIVE"))
                    {
                        return _ratKingHard;
                    }

                    return ruleSet.Contains("(LEGENDARY") ? _ratKingLegendary : _ratKing;
                }

                if (config == GameConfigType.Town)
                {
                    if (ruleSet.Contains("(EASY"))
                    {
                        return _elvenKingEasy;
                    }

                    if (ruleSet.Contains("(HARD") || ruleSet.Contains("PROGRESSIVE"))
                    {
                        return _elvenKingHard;
                    }

                    return ruleSet.Contains("(LEGENDARY") ? _elvenKingLegendary : _elvenKing;
                }
            }
            else if (ruleSet.Equals("Darkest Dankest Demeo") && config == GameConfigType.Desert)
            {
                return _serpentLord;
            }

            return _levelProperties;
        }
    }
}
