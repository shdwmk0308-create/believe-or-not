using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class PlayerTurnInput
    {
        private readonly TableController table;
        private readonly GameUI ui;
        private readonly TurnSignalTracker tracker;
        private Func<GameRules> rules;
        private bool isSelecting;
        private bool isClaiming;

        public PlayerTurnInput(TableController table, GameUI ui, TurnSignalTracker tracker)
        {
            this.table = table;
            this.ui = ui;
            this.tracker = tracker;
        }

        public CardKind? ChosenKind { get; private set; }
        public bool IsDiscardRequested { get; set; }
        public bool IsSelecting => isSelecting;

        private GameRules Rules => rules != null ? rules() : null;
        private int MaxCards => Rules != null ? Rules.Config.MaxCardsPerPlay : 1;
        private bool IsHumanPlaying => Rules != null && Rules.ActivePlayer == PlayerId.Human && Rules.Phase == RulesPhase.AwaitingPlay;

        public void Bind(Func<GameRules> source)
        {
            rules = source;
        }

        public void Subscribe(bool isSubscribing)
        {
            if (table != null)
            {
                table.OnSelectionChanged -= HandleSelectionChanged;
                if (isSubscribing)
                {
                    table.OnSelectionChanged += HandleSelectionChanged;
                }
            }
            if (ui == null)
            {
                return;
            }
            ui.OnPlayRequested -= HandlePlayRequested;
            ui.OnCancelSelectionRequested -= HandleCancelSelection;
            ui.OnDiscardSetRequested -= HandleDiscardSetRequested;
            ui.OnBackRequested -= HandleBack;
            ui.OnKindChosen -= HandleKindChosen;
            if (isSubscribing)
            {
                ui.OnPlayRequested += HandlePlayRequested;
                ui.OnCancelSelectionRequested += HandleCancelSelection;
                ui.OnDiscardSetRequested += HandleDiscardSetRequested;
                ui.OnBackRequested += HandleBack;
                ui.OnKindChosen += HandleKindChosen;
            }
        }

        public void BeginTurn()
        {
            ChosenKind = null;
            IsDiscardRequested = false;
            tracker.Begin(Time.time);
            EnterSelection();
        }

        public void EnterSelection()
        {
            isSelecting = true;
            isClaiming = false;
            List<CardKind> sets = Rules.GetDiscardableSets(PlayerId.Human);
            if (sets.Count > 0)
            {
                CardKind kind = sets[0];
                ui.SetDiscardSet(() => table.GetName(kind));
            }
            else
            {
                ui.SetDiscardSet(null);
            }
            ui.SetClaimVisible(false);
            ui.SetSelectionVisible(true);
            ui.SetSelectionCount(table.SelectedCount, MaxCards);
            table.SetPlayerSelectionEnabled(true, MaxCards);
        }

        public void EndTurn()
        {
            isSelecting = false;
            isClaiming = false;
            ui.SetClaimVisible(false);
            ui.SetSelectionVisible(false);
            table.SetPlayerInputEnabled(false);
        }

        private void HandleSelectionChanged(int count)
        {
            ui.SetSelectionCount(count, MaxCards);
            tracker.SelectionChanged(count);
        }

        private void HandlePlayRequested()
        {
            if (!isSelecting || !IsHumanPlaying || table.SelectedCount == 0)
            {
                return;
            }
            tracker.Played(Time.time);
            isSelecting = false;
            isClaiming = true;
            table.SetPlayerInputEnabled(false);
            ui.SetSelectionVisible(false);
            ui.SetClaimVisible(true);
        }

        private void HandleCancelSelection()
        {
            if (isSelecting && IsHumanPlaying)
            {
                table.ClearPlayerSelection();
            }
        }

        private void HandleDiscardSetRequested()
        {
            if (isSelecting && IsHumanPlaying && Rules.GetDiscardableSets(PlayerId.Human).Count > 0)
            {
                IsDiscardRequested = true;
            }
        }

        private void HandleBack()
        {
            if (isClaiming && IsHumanPlaying && !ChosenKind.HasValue)
            {
                tracker.WentBack();
                EnterSelection();
            }
        }

        private void HandleKindChosen(CardKind kind)
        {
            if (isClaiming && IsHumanPlaying && Rules.Config.Contains(kind) && table.SelectedCount > 0)
            {
                ChosenKind = kind;
            }
        }
    }
}
