using System.Collections.Generic;
using UnityEngine;

/// <summary>Range checks, weapon choice, and attack resolution — the one place combat math meets game state.</summary>
public sealed class CombatSystem : MonoBehaviour
{
    [SerializeField] private UnitEventChannel _unitDefeatedChannel;
    [SerializeField] private AttackOutcomeEventChannel _attackResolvedChannel;

    private UnitRegistry _unitRegistry;

    private void Awake() {
        ServiceLocator.Register(this);
    }

    private void OnDestroy() {
        ServiceLocator.Unregister<CombatSystem>();
    }

    private void Start() {
        _unitRegistry = ServiceLocator.Get<UnitRegistry>();
    }

    /// <summary>Every opponent of `unit` within reach of at least one of its weapons from `cell` — the single definition of attack range, used by the confirm menu and target selection.</summary>
    public List<Unit> FindOpponentsInRange(Vector2Int cell, Unit unit) {
        List<Unit> results = new List<Unit>();
        Team opposingTeam = unit.Team == Team.Player ? Team.Enemy : Team.Player;
        foreach (Unit opponent in _unitRegistry.UnitsOnTeam(opposingTeam)) {
            if (unit.HasWeaponReaching(GridMath.ManhattanDistance(cell, opponent.Cell))) { results.Add(opponent); }
        }
        return results;
    }

    /// <summary>Prefers the most accurate weapon that reaches `distance` and guarantees a kill on a hit; otherwise the reaching weapon with the highest expected damage (damage * hit chance). Null when nothing reaches.</summary>
    public Weapon ChooseBestWeapon(Unit attacker, Unit defender, int distance) {
        Weapon killWeapon = null;
        float killWeaponAccuracy = -1f;
        Weapon bestExpectedWeapon = null;
        float bestExpectedDamage = -1f;

        foreach (Weapon weapon in attacker.Weapons) {
            if (!weapon.CanReach(distance)) { continue; }

            float hitChance = CombatMath.AttackChance(attacker.Character, weapon, defender.Character, defender.Class.ArmorType);
            int damage = CombatMath.CalculateDamage(attacker.Character, weapon, defender.Character);

            if (damage >= defender.Health.Current && hitChance > killWeaponAccuracy) {
                killWeapon = weapon;
                killWeaponAccuracy = hitChance;
            }

            float expectedDamage = damage * (hitChance / 100f);
            if (expectedDamage > bestExpectedDamage) {
                bestExpectedWeapon = weapon;
                bestExpectedDamage = expectedDamage;
            }
        }

        return killWeapon != null ? killWeapon : bestExpectedWeapon;
    }

    public void ResolveAttack(Unit attacker, Unit defender, Weapon weapon) {
        float finalHitChance = CombatMath.AttackChance(attacker.Character, weapon, defender.Character, defender.Class.ArmorType);

        float roll = Random.Range(0f, 100f);
        bool didHit = roll <= finalHitChance;
        int damage = didHit ? CombatMath.CalculateDamage(attacker.Character, weapon, defender.Character) : 0;

        // Raised before ApplyDamage — a killing blow destroys the defender's
        // GameObject synchronously via Health.Died, so anything reading the
        // defender off this event must do so while it's still guaranteed alive.
        _attackResolvedChannel.Raise(new AttackOutcome(defender, damage, didHit));

        if (!didHit) { return; }

        defender.Health.ApplyDamage(damage);

        if (defender.Health.IsDead) {
            _unitDefeatedChannel.Raise(defender);
        }
    }
}
