namespace IronPerimeter.Core
{
    public enum SessionMode
    {
        Idle = 0,
        Placing = 1,
        TowerSelected = 2,
    }

    /// <summary>
    /// Player build-interaction state machine, independent of any UI: choose a tower type, move a ghost around,
    /// confirm; or select an existing tower to sell it or change its target mode. All rules come from <see cref="Battle"/>.
    /// </summary>
    public sealed class BuildSession
    {
        private readonly Battle _battle;

        public BuildSession(Battle battle)
        {
            _battle = battle;
        }

        public SessionMode Mode { get; private set; }

        public TowerKind PlacingKind { get; private set; }

        /// <summary>Ghost cell while placing, or the selected tower's cell.</summary>
        public GridCoord Cell { get; private set; }

        /// <summary>True once the player has put the ghost somewhere.</summary>
        public bool HasGhost { get; private set; }

        public PlacementResult LastResult { get; private set; }

        /// <summary>Live validity of the current ghost (re-evaluated, since gold and enemies change).</summary>
        public PlacementResult GhostValidity => Mode == SessionMode.Placing && HasGhost
            ? _battle.EvaluatePlacement(PlacingKind, Cell)
            : PlacementResult.Ok;

        public bool CanConfirm => Mode == SessionMode.Placing && HasGhost && GhostValidity == PlacementResult.Ok;

        public Tower SelectedTower => Mode == SessionMode.TowerSelected ? _battle.TowerAt(Cell) : null;

        /// <summary>Choosing the kind that is already being placed cancels placing.</summary>
        public void BeginPlacing(TowerKind kind)
        {
            if (_battle.Phase != BattlePhase.Playing)
            {
                return;
            }

            if (Mode == SessionMode.Placing && PlacingKind == kind)
            {
                Cancel();
                return;
            }

            Mode = SessionMode.Placing;
            PlacingKind = kind;
            HasGhost = false;
        }

        public void SetGhost(GridCoord cell)
        {
            if (Mode != SessionMode.Placing || !_battle.Map.InBounds(cell))
            {
                return;
            }

            Cell = cell;
            HasGhost = true;
        }

        public PlacementResult Confirm()
        {
            if (Mode != SessionMode.Placing || !HasGhost)
            {
                return PlacementResult.OutOfBounds;
            }

            LastResult = _battle.TryPlace(PlacingKind, Cell);
            if (LastResult == PlacementResult.Ok)
            {
                HasGhost = false;
            }

            return LastResult;
        }

        /// <summary>A tap on the map: places the ghost while placing, otherwise selects/deselects towers.</summary>
        public void TapCell(GridCoord cell)
        {
            if (!_battle.Map.InBounds(cell))
            {
                return;
            }

            switch (Mode)
            {
                case SessionMode.Placing:
                    SetGhost(cell);
                    break;
                default:
                    if (_battle.TowerAt(cell) != null)
                    {
                        Mode = SessionMode.TowerSelected;
                        Cell = cell;
                    }
                    else
                    {
                        Cancel();
                    }

                    break;
            }
        }

        public bool SellSelected()
        {
            if (Mode != SessionMode.TowerSelected)
            {
                return false;
            }

            var sold = _battle.Sell(Cell);
            Cancel();
            return sold;
        }

        public void CycleTargetMode()
        {
            var tower = SelectedTower;
            if (tower == null || !tower.Stats.CanShoot)
            {
                return;
            }

            _battle.SetTargetMode(Cell, tower.Mode == TargetMode.First ? TargetMode.Strongest : TargetMode.First);
        }

        public void Cancel()
        {
            Mode = SessionMode.Idle;
            HasGhost = false;
        }

        /// <summary>Call every frame: ends interaction when the battle is over or the selected tower is gone.</summary>
        public void Validate()
        {
            if (_battle.Phase != BattlePhase.Playing || (Mode == SessionMode.TowerSelected && SelectedTower == null))
            {
                Cancel();
            }
        }
    }
}
