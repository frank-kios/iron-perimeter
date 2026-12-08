namespace IronPerimeter.Core
{
    /// <summary>Outcome of a player action on a build slot (build, upgrade, swap, sell).</summary>
    public enum ActionResult
    {
        Ok = 0,
        InvalidSlot,
        SlotOccupied,
        SlotEmpty,
        MaxLevel,
        SameKind,
        NotEnoughGold,
        GameOver,
    }
}
