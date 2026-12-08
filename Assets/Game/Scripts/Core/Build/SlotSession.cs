namespace IronPerimeter.Core
{
    public enum SessionMode
    {
        /// <summary>Nothing selected.</summary>
        Idle = 0,
        /// <summary>An empty slot is selected: the player picks a tower type to build.</summary>
        SlotSelected = 1,
        /// <summary>A built tower is selected: upgrade, change type, sell or switch targeting.</summary>
        TowerSelected = 2,
        /// <summary>Choosing the replacement type for the selected tower.</summary>
        SwapMenu = 3,
    }

    /// <summary>
    /// Player interaction state machine, independent of any UI: select a build slot, then build, upgrade, swap or
    /// sell. All rules come from <see cref="Battle"/>; this only tracks what is selected and which menu is open.
    /// </summary>
    public sealed class SlotSession
    {
        private readonly Battle _battle;

        public SlotSession(Battle battle)
        {
            _battle = battle;
            Slot = -1;
        }

        public SessionMode Mode { get; private set; }

        /// <summary>Selected slot index, or -1.</summary>
        public int Slot { get; private set; }

        public ActionResult LastResult { get; private set; }

        public Tower SelectedTower => Slot >= 0 ? _battle.TowerInSlot(Slot) : null;

        /// <summary>Tapping a slot selects it (tapping the selected one again deselects); -1 deselects.</summary>
        public void TapSlot(int slot)
        {
            if (_battle.Phase != BattlePhase.Playing || slot < 0 || slot >= _battle.Slots.Count || slot == Slot)
            {
                Cancel();
                return;
            }

            Slot = slot;
            Mode = _battle.TowerInSlot(slot) == null ? SessionMode.SlotSelected : SessionMode.TowerSelected;
        }

        public ActionResult Build(TowerKind kind)
        {
            if (Mode != SessionMode.SlotSelected)
            {
                return LastResult = ActionResult.InvalidSlot;
            }

            LastResult = _battle.TryBuild(Slot, kind);
            if (LastResult == ActionResult.Ok)
            {
                Mode = SessionMode.TowerSelected;
            }

            return LastResult;
        }

        public ActionResult Upgrade()
        {
            if (Mode != SessionMode.TowerSelected)
            {
                return LastResult = ActionResult.SlotEmpty;
            }

            return LastResult = _battle.TryUpgrade(Slot);
        }

        public void OpenSwapMenu()
        {
            if (Mode == SessionMode.TowerSelected)
            {
                Mode = SessionMode.SwapMenu;
            }
        }

        public void CloseSwapMenu()
        {
            if (Mode == SessionMode.SwapMenu)
            {
                Mode = SessionMode.TowerSelected;
            }
        }

        public ActionResult Swap(TowerKind kind)
        {
            if (Mode != SessionMode.SwapMenu)
            {
                return LastResult = ActionResult.SlotEmpty;
            }

            LastResult = _battle.TrySwap(Slot, kind);
            if (LastResult == ActionResult.Ok)
            {
                Mode = SessionMode.TowerSelected;
            }

            return LastResult;
        }

        public ActionResult Sell()
        {
            if (Mode != SessionMode.TowerSelected && Mode != SessionMode.SwapMenu)
            {
                return LastResult = ActionResult.SlotEmpty;
            }

            LastResult = _battle.Sell(Slot);
            if (LastResult == ActionResult.Ok)
            {
                Mode = SessionMode.SlotSelected;
            }

            return LastResult;
        }

        public void CycleTargetMode()
        {
            var tower = SelectedTower;
            if (tower == null || !tower.Stats.CanShoot)
            {
                return;
            }

            _battle.SetTargetMode(Slot, tower.Mode == TargetMode.First ? TargetMode.Strongest : TargetMode.First);
        }

        public void Cancel()
        {
            Mode = SessionMode.Idle;
            Slot = -1;
        }

        /// <summary>Call every frame: ends interaction when the battle is over and keeps the mode in sync with the slot.</summary>
        public void Validate()
        {
            if (_battle.Phase != BattlePhase.Playing)
            {
                Cancel();
                return;
            }

            if (Slot < 0)
            {
                return;
            }

            var built = _battle.TowerInSlot(Slot) != null;
            if (!built && (Mode == SessionMode.TowerSelected || Mode == SessionMode.SwapMenu))
            {
                Mode = SessionMode.SlotSelected;
            }
            else if (built && Mode == SessionMode.SlotSelected)
            {
                Mode = SessionMode.TowerSelected;
            }
        }
    }
}
