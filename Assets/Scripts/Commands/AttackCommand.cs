using UnityEngine;

/// <summary>Resolves one attack and the defender's counter. Both target selection and EnemyBrain construct this — no separate AI combat path.</summary>
public sealed class AttackCommand : ICommand
{
    private readonly Unit _attacker;
    private readonly Unit _defender;
    private readonly Weapon _weapon;

    public AttackCommand(Unit attacker, Unit defender, Weapon weapon) {
        _attacker = attacker;
        _defender = defender;
        _weapon = weapon;
    }

    public bool CanExecute() {
        if (_attacker.HasActed) { return false; }
        return _weapon.CanReach(GridMath.ManhattanDistance(_attacker.Cell, _defender.Cell));
    }

    // No visual to await here (ResolveCombat resolves instantly and the
    // battle screen holds the turn through BattleLocks) — kept async with no
    // await so every ICommand.Execute() has the same Awaitable-returning
    // shape for callers to sequence uniformly, rather than special-casing
    // this one command.
    public async Awaitable Execute() {
        ServiceLocator.Get<CombatSystem>().ResolveCombat(_attacker, _defender, _weapon);
        _attacker.MarkActed();
    }

    // Target selection gates this action before Execute() ever runs — once
    // an attack resolves it has real consequences (damage dealt, a unit
    // possibly defeated) that can't be meaningfully rolled back, unlike the
    // pre-move which is purely positional.
    public async Awaitable Undo() {
    }
}
