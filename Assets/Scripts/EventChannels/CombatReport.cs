using System.Collections.Generic;

/// <summary>Payload for CombatReportEventChannel: both combatants, the numbers shown on the battle screen, and the pre-rolled strikes in play order.
/// DefenderWeapon is null when nothing the defender carries reaches the initiator.</summary>
public sealed class CombatReport
{
    public readonly Unit Initiator;
    public readonly Unit Defender;
    public readonly Weapon InitiatorWeapon;
    public readonly Weapon DefenderWeapon;
    public readonly float InitiatorHitChance;
    public readonly int InitiatorDamage;
    public readonly float DefenderHitChance;
    public readonly int DefenderDamage;
    public readonly IReadOnlyList<Strike> Strikes;

    public CombatReport(Unit initiator, Unit defender, Weapon initiatorWeapon, Weapon defenderWeapon,
        float initiatorHitChance, int initiatorDamage, float defenderHitChance, int defenderDamage, IReadOnlyList<Strike> strikes) {
        Initiator = initiator;
        Defender = defender;
        InitiatorWeapon = initiatorWeapon;
        DefenderWeapon = defenderWeapon;
        InitiatorHitChance = initiatorHitChance;
        InitiatorDamage = initiatorDamage;
        DefenderHitChance = defenderHitChance;
        DefenderDamage = defenderDamage;
        Strikes = strikes;
    }
}
