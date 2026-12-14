using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Decides one enemy unit's turn: path toward the cheapest cell from which one of its
/// weapons reaches a player unit (lowest terrain movement cost, not tile count or
/// straight-line distance), then attack if a weapon reaches afterward. Builds the
/// same ICommand types a player action would — no separate AI combat path.
/// </summary>
[RequireComponent(typeof(Unit))]
public sealed class EnemyBrain : MonoBehaviour
{
    private Unit _unit;
    private GridManager _grid;
    private UnitRegistry _unitRegistry;
    private CombatSystem _combat;

    private readonly Dictionary<Vector2Int, int> _floodCosts = new Dictionary<Vector2Int, int>();

    private void Awake() {
        _unit = GetComponent<Unit>();
    }

    private void Start() {
        _grid = ServiceLocator.Get<GridManager>();
        _unitRegistry = ServiceLocator.Get<UnitRegistry>();
        _combat = ServiceLocator.Get<CombatSystem>();
    }

    /// <summary>This unit's turn: at most one move, then an attack or a wait.</summary>
    public List<ICommand> BuildTurn() {
        List<ICommand> result = new List<ICommand>();

        List<Unit> playerUnits = _unitRegistry.UnitsOnTeam(Team.Player);
        if (playerUnits.Count == 0) { return result; }

        _grid.Pathfinder.FloodCosts(_unit.Cell, int.MaxValue, _grid, _unitRegistry.IsOccupied, _floodCosts);

        Unit targetUnit = FindBestTarget(playerUnits, out Vector2Int bestAttackCell);
        if (targetUnit == null) { return result; }

        Vector2Int finalCell = _unit.Cell;
        if (_unit.Cell != bestAttackCell) {
            List<Vector2Int> fullPath = new List<Vector2Int>();
            _grid.Pathfinder.TryFindPath(_unit.Cell, bestAttackCell, _grid, _unitRegistry.IsOccupied, fullPath);
            List<Vector2Int> truncatedPath = TruncateToMovement(fullPath, _unit.Class.Movement);
            if (truncatedPath.Count > 0) {
                result.Add(new MoveCommand(_unit, truncatedPath));
                finalCell = truncatedPath[truncatedPath.Count - 1];
            }
        }

        int finalDistance = GridMath.ManhattanDistance(finalCell, targetUnit.Cell);
        Weapon weapon = _combat.ChooseBestWeapon(_unit, targetUnit, finalDistance);
        if (weapon != null) {
            result.Add(new AttackCommand(_unit, targetUnit, weapon));
        } else {
            result.Add(new WaitCommand(_unit));
        }

        return result;
    }

    /// <summary>The player unit reachable at the lowest movement cost from a cell where one of this unit's weapons reaches it. Ties go to a cell the target can't hit back from, so ranged units settle outside the target's reach.</summary>
    private Unit FindBestTarget(List<Unit> playerUnits, out Vector2Int bestAttackCell) {
        Unit bestUnit = null;
        bestAttackCell = default;
        int bestCost = int.MaxValue;
        bool bestIsSafe = false;

        foreach (Unit player in playerUnits) {
            foreach (KeyValuePair<Vector2Int, int> reachable in _floodCosts) {
                int distance = GridMath.ManhattanDistance(reachable.Key, player.Cell);
                if (!_unit.HasWeaponReaching(distance)) { continue; }

                bool isSafe = !player.HasWeaponReaching(distance);
                bool isBetter = reachable.Value < bestCost || (reachable.Value == bestCost && isSafe && !bestIsSafe);
                if (!isBetter) { continue; }

                bestCost = reachable.Value;
                bestAttackCell = reachable.Key;
                bestUnit = player;
                bestIsSafe = isSafe;
            }
        }

        return bestUnit;
    }

    private List<Vector2Int> TruncateToMovement(List<Vector2Int> fullPath, int movement) {
        List<Vector2Int> result = new List<Vector2Int>();
        int cumulativeCost = 0;
        foreach (Vector2Int step in fullPath) {
            int stepCost = _grid.MovementCost(step);
            if (cumulativeCost + stepCost > movement) { break; }
            cumulativeCost += stepCost;
            result.Add(step);
        }
        return result;
    }
}
