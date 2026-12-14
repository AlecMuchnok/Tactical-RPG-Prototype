using System;
using UnityEngine;

/// <summary>Turns a CombatReport into the battle screen: maps the player to the right and the enemy to the left, fills both combatants, and plays the strikes while holding a BattleLocks lock.</summary>
public sealed class BattleScreenPresenter : MonoBehaviour
{
    [SerializeField] private CombatReportEventChannel _combatResolvedChannel;
    [SerializeField] private BattleScreenView _view;
    [SerializeField] private Color _playerPlateColor = new Color(0.2f, 0.4f, 0.85f, 1f);
    [SerializeField] private Color _enemyPlateColor = new Color(0.8f, 0.2f, 0.2f, 1f);

    private BattleLocks _locks;

    private void Start() {
        _locks = ServiceLocator.Get<BattleLocks>();
    }

    private void OnEnable() {
        _combatResolvedChannel.Raised += OnCombatResolved;
    }

    private void OnDisable() {
        _combatResolvedChannel.Raised -= OnCombatResolved;
    }

    private void OnCombatResolved(CombatReport report) {
        // Everything read off the units happens here, synchronously — a
        // killing blow destroys a unit's GameObject once CombatSystem applies
        // damage, so nothing below may touch a Unit after this method returns.
        bool initiatorOnLeft = report.Initiator.Team == Team.Enemy;
        CombatantView initiatorView = initiatorOnLeft ? _view.Left : _view.Right;
        CombatantView defenderView = initiatorOnLeft ? _view.Right : _view.Left;

        int initiatorHealth = report.Initiator.Health.Current;
        int defenderHealth = report.Defender.Health.Current;

        SetupCombatant(initiatorView, initiatorOnLeft, report.Initiator, report.InitiatorWeapon, report.InitiatorHitChance, report.InitiatorDamage);
        SetupCombatant(defenderView, !initiatorOnLeft, report.Defender, report.DefenderWeapon, report.DefenderHitChance, report.DefenderDamage);

        StrikeStyle initiatorStyle = StyleFor(report.InitiatorWeapon);
        StrikeStyle defenderStyle = report.DefenderWeapon != null ? StyleFor(report.DefenderWeapon) : StrikeStyle.Melee;

        _view.Show();
        _locks.Add();
        _ = PlayAsync(report, initiatorOnLeft, initiatorStyle, defenderStyle, initiatorHealth, defenderHealth);
    }

    private void SetupCombatant(CombatantView combatantView, bool onLeft, Unit unit, Weapon weapon, float hitChance, int damage) {
        // The left unit must face right and the right unit must face left, so
        // a sprite drawn facing the other way is mirrored.
        bool facesRight = unit.Character.SpriteFacesRight;
        bool mirror = onLeft ? !facesRight : facesRight;
        Color plateColor = unit.Team == Team.Player ? _playerPlateColor : _enemyPlateColor;

        string weaponName = weapon != null ? weapon.WeaponType.ToString() : "--";
        string hitText = weapon != null ? Mathf.RoundToInt(hitChance).ToString() : "--";
        string damageText = weapon != null ? damage.ToString() : "--";

        combatantView.Setup(unit.Character.DisplayName, unit.Character.Sprite, unit.View.NormalColor, mirror, plateColor,
            weaponName, hitText, damageText, unit.Health.Current, unit.Health.Max);
    }

    private async Awaitable PlayAsync(CombatReport report, bool initiatorOnLeft, StrikeStyle initiatorStyle, StrikeStyle defenderStyle, int initiatorHealth, int defenderHealth) {
        // try/finally so a screen cancelled mid-play (e.g. exiting play mode)
        // still releases its lock — otherwise the count would stick above
        // zero and every subsequent turn would hang.
        try {
            await _view.PlayOpenPauseAsync();

            foreach (Strike strike in report.Strikes) {
                bool attackerIsLeft = strike.ByInitiator == initiatorOnLeft;
                StrikeStyle style = strike.ByInitiator ? initiatorStyle : defenderStyle;

                int healthAfter;
                if (strike.ByInitiator) {
                    defenderHealth = Mathf.Max(0, defenderHealth - strike.Damage);
                    healthAfter = defenderHealth;
                } else {
                    initiatorHealth = Mathf.Max(0, initiatorHealth - strike.Damage);
                    healthAfter = initiatorHealth;
                }

                await _view.PlayStrikeAsync(attackerIsLeft, style, strike.Hit, strike.Damage, healthAfter);
            }

            await _view.PlayCloseAsync();
        } catch (OperationCanceledException) {
            // The scene is being torn down mid-combat — nothing left to show.
        } finally {
            _locks.Remove();
        }
    }

    private static StrikeStyle StyleFor(Weapon weapon) {
        switch (weapon.WeaponType) {
            case WeaponType.Bow: return StrikeStyle.Ranged;
            case WeaponType.Magic: return StrikeStyle.Magic;
            default: return StrikeStyle.Melee;
        }
    }
}
