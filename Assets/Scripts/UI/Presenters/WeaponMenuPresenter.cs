using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pure mediator between the weapon-picker View and the game: converts a
/// unit's weapons to labels, positions the menu at a board cell, computes the
/// hover preview (attack chance, the target's dodge chance, damage on a hit,
/// and the defender's counter) against a specific defender, and reports which weapon was chosen.
/// </summary>
public sealed class WeaponMenuPresenter : MonoBehaviour
{
    [SerializeField] private WeaponMenuView _view;
    [SerializeField] private Camera _uiCamera;

    private GridManager _grid;
    private CombatSystem _combat;

    private readonly List<string> _optionLabels = new List<string>();
    private readonly List<Weapon> _reachableWeapons = new List<Weapon>();
    private Unit _attacker;
    private Unit _defender;
    private Action<Weapon> _onChosen;

    // Registered here even though this lives in UI/Presenters, not Systems —
    // the plain-C# SelectingWeaponState isn't a MonoBehaviour and has no
    // scene reference otherwise.
    private void Awake() {
        ServiceLocator.Register(this);
    }

    private void OnDestroy() {
        ServiceLocator.Unregister<WeaponMenuPresenter>();
    }

    private void Start() {
        _grid = ServiceLocator.Get<GridManager>();
        _combat = ServiceLocator.Get<CombatSystem>();
    }

    private void OnEnable() {
        _view.WeaponChosen += OnWeaponChosen;
        _view.WeaponHovered += OnWeaponHovered;
        _view.WeaponUnhovered += _view.HidePreview;
    }

    private void OnDisable() {
        _view.WeaponChosen -= OnWeaponChosen;
        _view.WeaponHovered -= OnWeaponHovered;
        _view.WeaponUnhovered -= _view.HidePreview;
    }

    public void Show(Unit attacker, Unit defender, Action<Weapon> onChosen) {
        _attacker = attacker;
        _defender = defender;
        _onChosen = onChosen;

        int distance = GridMath.ManhattanDistance(attacker.Cell, defender.Cell);
        _reachableWeapons.Clear();
        _optionLabels.Clear();
        foreach (Weapon weapon in attacker.Weapons) {
            if (!weapon.CanReach(distance)) { continue; }
            _reachableWeapons.Add(weapon);
            _optionLabels.Add(weapon.WeaponType.ToString());
        }

        Vector3 worldPosition = _grid.CellToWorld(defender.Cell);
        Camera cam = _uiCamera != null ? _uiCamera : Camera.main;
        Vector2 screenPosition = cam.WorldToScreenPoint(worldPosition);
        _view.Show(screenPosition, _optionLabels);
    }

    public void Hide() {
        _view.Hide();
    }

    private void OnWeaponChosen(int index) {
        Weapon weapon = _reachableWeapons[index];
        Action<Weapon> callback = _onChosen;
        _onChosen = null;
        callback?.Invoke(weapon);
    }

    private void OnWeaponHovered(int index) {
        Weapon weapon = _reachableWeapons[index];
        float attackChance = CombatMath.AttackChance(_attacker.Character, weapon, _defender.Character, _defender.Class.ArmorType);
        float dodgeChance = CombatMath.DodgeChance(_defender.Character, _defender.Class.ArmorType);
        int damage = CombatMath.CalculateDamage(_attacker.Character, weapon, _defender.Character);
        string forecast = $"Attack: {Mathf.RoundToInt(attackChance)}%  Dodge: {Mathf.RoundToInt(dodgeChance)}%  Damage: {damage}";

        int distance = GridMath.ManhattanDistance(_attacker.Cell, _defender.Cell);
        Weapon counterWeapon = _combat.ChooseBestWeapon(_defender, _attacker, distance);
        if (counterWeapon == null) {
            forecast += "\nNo counter";
        } else {
            float counterChance = CombatMath.AttackChance(_defender.Character, counterWeapon, _attacker.Character, _attacker.Class.ArmorType);
            int counterDamage = CombatMath.CalculateDamage(_defender.Character, counterWeapon, _attacker.Character);
            forecast += $"\nCounter: {counterWeapon.WeaponType} {Mathf.RoundToInt(counterChance)}% · {counterDamage}";
        }
        _view.ShowPreview(forecast);
    }
}
