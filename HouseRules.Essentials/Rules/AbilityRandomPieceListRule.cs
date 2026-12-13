namespace HouseRules.Essentials.Rules
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Boardgame;
    using Boardgame.BoardEntities;
    using Boardgame.BoardEntities.Abilities;
    using DataKeys;
    using HarmonyLib;
    using HouseRules.Core;
    using HouseRules.Core.Types;
    using UnityEngine;
    using UnityEngine.AddressableAssets;

    public sealed class AbilityRandomPieceListRule : Rule, IConfigWritable<Dictionary<AbilityKey, List<BoardPieceId>>>, IPatchable, IMultiplayerSafe
    {
        public override string Description => "Random summon abilities are adjusted";

        private static bool _isActivated;
        private static bool _isRatSubstituted;
        private static bool _poisonousRatConfigFailed;
        private static AbilityFactory? _abilityFactory;
        private static PieceConfigData? _poisonousRatConfig;

        private readonly Dictionary<AbilityKey, List<BoardPieceId>> _adjustments;
        private Dictionary<AbilityKey, List<BoardPieceId>> _originals;

        /// <summary>
        /// Initializes a new instance of the <see cref="AbilityRandomPieceListRule"/> class.
        /// </summary>
        /// <param name="adjustments">Dict of ability name string and list of BoardPieceIDs.</param>
        /// <remarks>Replaces the list of pieces that certain abilities will spawn (e.g. RatWhisperer, SpawnCultists etc).</remarks>
        public AbilityRandomPieceListRule(Dictionary<AbilityKey, List<BoardPieceId>> adjustments)
        {
            _adjustments = adjustments;
            _originals = new Dictionary<AbilityKey, List<BoardPieceId>>();
        }

        public Dictionary<AbilityKey, List<BoardPieceId>> GetConfigObject() => _adjustments;

        protected override void OnActivate(Context context)
        {
            _isActivated = true;
            _isRatSubstituted = false;
            _poisonousRatConfigFailed = false;
            _poisonousRatConfig = null;
            _abilityFactory = context.AbilityFactory;
        }

        protected override void OnPreGameCreated(Context context)
        {
            ReplaceAbilities(context, _adjustments, _originals);
        }

        protected override void OnDeactivate(Context context)
        {
            _isActivated = false;
            _isRatSubstituted = false;
            _poisonousRatConfigFailed = false;

            // The copy is not destroyed: pieces made from it may still be on the board (a host reconnect
            // deactivates the rule mid-game). It is one small config per game.
            _poisonousRatConfig = null;

            var toRestore = _originals;
            _originals = new Dictionary<AbilityKey, List<BoardPieceId>>();
            RestoreAbilities(context, toRestore);
        }

        private static void Patch(Harmony harmony)
        {
            harmony.Patch(
                original: AccessTools.Method(typeof(Piece), "CreatePiece"),
                prefix: new HarmonyMethod(
                    typeof(AbilityRandomPieceListRule),
                    nameof(Piece_CreatePiece_Prefix)));
        }

        /// <summary>
        /// Gives party-team rats the stats and abilities the ruleset defined for the unavailable PoisonousRat.
        /// </summary>
        /// <remarks>
        /// The game has no PoisonousRat model, so summons of it are replaced by a plain Rat. A copy of the Rat
        /// config carrying the PoisonousRat settings is used only for those rats, leaving every other Rat unchanged.
        /// </remarks>
        private static void Piece_CreatePiece_Prefix(ref PieceConfigData config, BoardPieceId pieceType, Team team)
        {
            if (!_isActivated || !_isRatSubstituted || pieceType != BoardPieceId.Rat || team != Team.One)
            {
                return;
            }

            if (_poisonousRatConfig == null && !_poisonousRatConfigFailed)
            {
                // Built once per game; if it cannot be built, summoned Rats stay plain for this game
                // instead of retrying (and logging) on every Rat.
                _poisonousRatConfig = CreatePoisonousRatConfig(config);
                _poisonousRatConfigFailed = _poisonousRatConfig == null;
            }

            if (_poisonousRatConfig != null)
            {
                config = _poisonousRatConfig;
            }
        }

        private static PieceConfigData? CreatePoisonousRatConfig(PieceConfigData ratConfig)
        {
            try
            {
                var gameContext = Traverse.Create(typeof(GameHub)).Field<GameContext>("gameContext").Value;
                if (_abilityFactory == null ||
                    !gameContext.gameDataAPI.GetPieceConfig(BoardPieceId.PoisonousRat, MotherbrainGlobalVars.CurrentConfig, out var source))
                {
                    return null;
                }

                var copy = UnityEngine.Object.Instantiate(ratConfig);
                copy.name = "PoisonousRat (Rat)";
                copy.StartHealth = source.StartHealth;
                copy.StartArmor = source.StartArmor;
                copy.AttackDamage = source.AttackDamage;
                copy.MoveRange = source.MoveRange;
                copy.ActionPoint = source.ActionPoint;
                copy.CriticalHitChance = source.CriticalHitChance;
                copy.CriticalHitDamage = source.CriticalHitDamage;
                copy.ImmuneToStatusEffects = source.ImmuneToStatusEffects.ToArray();
                copy.Abilities = source.Abilities.ToArray();
                copy.AbilityPromises = _abilityFactory.LoadAbilities(copy.Abilities);
                return copy;
            }
            catch (Exception e)
            {
                HouseRulesEssentialsBase.LogWarning($"Could not build the poisonous Rat config; summoned Rats stay plain: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Puts the game's own lists back exactly as they were, without the summon filter: the filter is for
        /// the ruleset's lists, and running the game's lists through it logged misleading warnings and could
        /// leave the ruleset's list in place.
        /// </summary>
        private static void RestoreAbilities(Context context, Dictionary<AbilityKey, List<BoardPieceId>> originals)
        {
            foreach (var original in originals)
            {
                var pieces = original.Value.ToArray();
                context.AbilityFactory.LoadAbility(original.Key).OnLoaded(ability => ability.randomPieceList = pieces);
            }
        }

        /// <summary>
        /// Replaces each configured ability's list, recording the game's own list in <paramref name="originals"/>
        /// the first time only, so a second call before a restore never records the ruleset's list as original.
        /// </summary>
        private static void ReplaceAbilities(
            Context context,
            Dictionary<AbilityKey, List<BoardPieceId>> replacements,
            Dictionary<AbilityKey, List<BoardPieceId>> originals)
        {
            foreach (var replacement in replacements)
            {
                var abilityPromise = context.AbilityFactory.LoadAbility(replacement.Key);
                abilityPromise.OnLoaded(ability =>
                {
                    var availablePieces = new List<BoardPieceId>();
                    foreach (var pieceId in replacement.Value)
                    {
                        if (IsSpawnable(pieceId))
                        {
                            availablePieces.Add(pieceId);
                        }
                        else if (pieceId == BoardPieceId.PoisonousRat && IsSpawnable(BoardPieceId.Rat))
                        {
                            HouseRulesEssentialsBase.LogWarning($"Using Rat in place of unavailable PoisonousRat for {replacement.Key}.");
                            availablePieces.Add(BoardPieceId.Rat);
                            _isRatSubstituted = true;
                        }
                        else
                        {
                            HouseRulesEssentialsBase.LogWarning($"Skipping unavailable {pieceId} in {replacement.Key}.");
                        }
                    }

                    if (availablePieces.Count == 0)
                    {
                        HouseRulesEssentialsBase.LogWarning($"No available summon pieces configured for {replacement.Key}; keeping its original choices.");
                        return;
                    }

                    if (!originals.ContainsKey(replacement.Key))
                    {
                        originals[replacement.Key] = ability.randomPieceList.ToList();
                    }

                    ability.randomPieceList = availablePieces.ToArray();
                });
            }
        }

        private static bool IsSpawnable(BoardPieceId pieceId)
        {
            var baseKey = pieceId.ToString().ToLowerInvariant();
            if (BoardPieceRegistry.Instance == null)
            {
                // Not known yet whether the game spawns the high or low quality model, so either counts.
                return HasModel(baseKey) || HasModel(baseKey + "LQ");
            }

            var lowQuality = Traverse.Create(BoardPieceRegistry.Instance).Field<bool>("spawnLQAddressables").Value;
            return HasModel(baseKey + (lowQuality ? "LQ" : string.Empty));
        }

        private static bool HasModel(string assetKey)
        {
            foreach (var locator in Addressables.ResourceLocators)
            {
                if (locator.Locate(assetKey, typeof(GameObject), out var locations) && locations != null && locations.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
