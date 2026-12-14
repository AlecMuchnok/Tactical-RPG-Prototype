using System.Collections.Generic;
using UnityEngine;

/// <summary>Range checks, weapon choice, and attack resolution — the one place combat math meets game state.</summary>
public sealed class CombatSystem : MonoBehaviour
{
    [SerializeField] private UnitEventChannel _unitDefeatedChannel;
    [SerializeField] private CombatReportEventChannel _combatResolvedChannel;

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

    /// <summary>Resolves the initiator's strike and, if the defender survives and has a weapon that reaches, its counter. Every strike is rolled up front so the report is complete before any damage lands.</summary>
    public void ResolveCombat(Unit initiator, Unit defender, Weapon weapon) {
        int distance = GridMath.ManhattanDistance(initiator.Cell, defender.Cell);

        float initiatorHitChance = CombatMath.AttackChance(initiator.Character, weapon, defender.Character, defender.Class.ArmorType);
        int initiatorDamage = CombatMath.CalculateDamage(initiator.Character, weapon, defender.Character);

        Weapon counterWeapon = ChooseBestWeapon(defender, initiator, distance);
        float defenderHitChance = 0f;
        int defenderDamage = 0;
        if (counterWeapon != null) {
            defenderHitChance = CombatMath.AttackChance(defender.Character, counterWeapon, initiator.Character, initiator.Class.ArmorType);
            defenderDamage = CombatMath.CalculateDamage(defender.Character, counterWeapon, initiator.Character);
        }

        List<Strike> strikes = new List<Strike>(2);
        bool initiatorHit = Random.Range(0f, 100f) <= initiatorHitChance;
        strikes.Add(new Strike(true, initiatorHit, initiatorHit ? initiatorDamage : 0));

        bool defenderSurvives = !initiatorHit || initiatorDamage < defender.Health.Current;
        if (counterWeapon != null && defenderSurvives) {
            bool defenderHit = Random.Range(0f, 100f) <= defenderHitChance;
            strikes.Add(new Strike(false, defenderHit, defenderHit ? defenderDamage : 0));
        }

        // Raised before any damage is applied — a killing blow destroys the
        // victim's GameObject via Health.Died, so anything reading the units
        // off this event must do so while both are still guaranteed alive.
        CombatReport report = new CombatReport(initiator, defender, weapon, counterWeapon,
            initiatorHitChance, initiatorDamage, defenderHitChance, defenderDamage, strikes);
        _combatResolvedChannel.Raise(report);

        foreach (Strike strike in strikes) {
            if (!strike.Hit) { continue; }

            Unit victim = strike.ByInitiator ? defender : initiator;
            victim.Health.ApplyDamage(strike.Damage);
            if (victim.Health.IsDead) { _unitDefeatedChannel.Raise(victim); }
        }
    }
}
