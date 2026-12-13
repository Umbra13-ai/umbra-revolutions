namespace HouseRules.Essentials.Rules
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using Boardgame;
    using Boardgame.BoardEntities;
    using Boardgame.Data;
    using Boardgame.SerializableEvents;
    using DataKeys;
    using HarmonyLib;
    using HouseRules.Core.Types;

    public sealed class PotionAdditionOverriddenRule : Rule, IConfigWritable<Dictionary<BoardPieceId, List<AbilityKey>>>,
        IPatchable, IMultiplayerSafe
    {
        public override string Description => "Potion Racks loot is adjusted";

        private static Dictionary<BoardPieceId, List<AbilityKey>> _globalpotionCards;
        // Seconds a hero's potion card is waited for after a potion stand is used. A guest's request
        // arrives after a network round trip; anything older is left alone.
        private const float PendingSeconds = 20f;

        // Heroes a potion stand has just given a card to (piece id -> time the stand was used), so only
        // those cards are replaced, however late a guest's request arrives and whatever else happens
        // in between. A chest card (same card source) for a hero not waiting here is never touched.
        private static readonly Dictionary<int, float> _pendingPieces = new Dictionary<int, float>();
        private static bool _isActivated;
        private static int _numAlags;
        private readonly Dictionary<BoardPieceId, List<AbilityKey>> _potionCards;

        public PotionAdditionOverriddenRule(Dictionary<BoardPieceId, List<AbilityKey>> potionCards)
        {
            _potionCards = potionCards;
        }

        public Dictionary<BoardPieceId, List<AbilityKey>> GetConfigObject() => _potionCards;

        protected override void OnActivate(Context context)
        {
            _globalpotionCards = _potionCards;
            _isActivated = true;
        }

        protected override void OnDeactivate(Context context)
        {
            _numAlags = 0;
            _pendingPieces.Clear();
            _isActivated = false;
        }

        private static void Patch(Harmony harmony)
        {
            harmony.Patch(
                original: AccessTools.Method(typeof(Interactable), "OnInteraction", new[] { typeof(int), typeof(IntPoint2D), typeof(GameContext), typeof(int) }),
                prefix: new HarmonyMethod(
                    typeof(PotionAdditionOverriddenRule),
                    nameof(Interactable_OnInteraction_Prefix)));

            harmony.Patch(
                original: AccessTools.Method(typeof(SerializableEventQueue), "RespondToRequest"),
                prefix: new HarmonyMethod(
                    typeof(PotionAdditionOverriddenRule),
                    nameof(SerializableEventQueue_RespondToRequest_Prefix)));
        }

        public static class RandomProvider
        {
            private static int seed = Environment.TickCount;

            private static ThreadLocal<Random> randomWrapper = new ThreadLocal<Random>(
                () => new Random(Interlocked.Increment(ref seed)));

            public static Random GetThreadRandom()
            {
                return randomWrapper.Value;
            }
        }

        private static void Interactable_OnInteraction_Prefix(
            GameContext gameContext,
            IntPoint2D targetTile)
        {
            if (!_isActivated)
            {
                return;
            }

            if (!gameContext.pieceAndTurnController.GetInteractableAtPosition(targetTile))
            {
                return;
            }

            var interactable = gameContext.pieceAndTurnController.GetInteractableAtPosition(targetTile);
            if (interactable.type == Interactable.Type.PotionStand)
            {
                // The game gives every hero a card from the stand; each player's game sends the request
                // for its own hero.
                var now = UnityEngine.Time.realtimeSinceStartup;
                foreach (var playerPiece in gameContext.pieceAndTurnController.GetPlayerPieces())
                {
                    _pendingPieces[playerPiece.networkID] = now;
                }
            }
        }

        private static void SerializableEventQueue_RespondToRequest_Prefix(
            SerializableEventQueue __instance,
            ref SerializableEvent request)
        {
            if (!_isActivated)
            {
                return;
            }

            if (_pendingPieces.Count == 0)
            {
                return;
            }

            if (request.type != SerializableEvent.Type.AddCardToPiece)
            {
                return;
            }

            var addCardToPieceEvent = (SerializableEventAddCardToPiece)request;
            var gameContext = Traverse.Create(__instance).Property<GameContext>("gameContext").Value;
            var pieceId = Traverse.Create(addCardToPieceEvent).Field<int>("pieceId").Value;
            var cardSource = Traverse.Create(addCardToPieceEvent).Field<int>("cardSource").Value;

            // Potion stand cards are sent with the chest card source.
            if (cardSource != (int)MotherTracker.Context.Chest)
            {
                return;
            }

            if (!_pendingPieces.TryGetValue(pieceId, out var standUsedAt))
            {
                return;
            }

            _pendingPieces.Remove(pieceId);
            if (UnityEngine.Time.realtimeSinceStartup - standUsedAt > PendingSeconds)
            {
                return;
            }

            if (!gameContext.pieceAndTurnController.TryGetPiece(pieceId, out var piece))
            {
                return;
            }

            if (!piece.IsPlayer())
            {
                return;
            }

            if (!_globalpotionCards.TryGetValue(piece.boardPieceId, out var replacementAbilityKeys))
            {
                return;
            }

            int rand;
            int gameType = piece.GetStat(Stats.Type.InnateCounterDamageExtraDamage);
            if (gameType > 1 && gameType < 10)
            {
                int randNum = RandomProvider.GetThreadRandom().Next(101);
                if (randNum > 90)
                {
                    if (_numAlags < 2)
                    {
                        // Rejuv and Damage Resist Potions
                        _numAlags++;
                        rand = RandomProvider.GetThreadRandom().Next(0, 2);
                    }
                    else
                    {
                        rand = RandomProvider.GetThreadRandom().Next(2, replacementAbilityKeys.Count);
                    }
                }
                else
                {
                    rand = RandomProvider.GetThreadRandom().Next(2, replacementAbilityKeys.Count);
                }
            }
            else
            {
                rand = RandomProvider.GetThreadRandom().Next(2, replacementAbilityKeys.Count);
            }

            var replacementAbilityKey2 = replacementAbilityKeys[rand];
            Traverse.Create(addCardToPieceEvent).Field<AbilityKey>("card").Value = replacementAbilityKey2;

            return;
        }
    }
}
