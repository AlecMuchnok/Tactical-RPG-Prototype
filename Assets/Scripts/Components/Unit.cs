using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Identity, position, and per-turn action state for one unit.</summary>
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(UnitView))]
public sealed class Unit : MonoBehaviour
{
    [SerializeField] private Team _team;
    [SerializeField] private Class _class;
    [SerializeField] private Character _character;
    [SerializeField] private List<Weapon> _weapons = new List<Weapon>();
    [SerializeField] private Vector2Int _startCell;

    private UnitRegistry _unitRegistry;

    public Team Team => _team;
    public Class Class => _class;
    public Character Character => _character;
    public IReadOnlyList<Weapon> Weapons => _weapons;
    public Vector2Int Cell { get; private set; }
    public Health Health { get; private set; }
    public UnitView View { get; private set; }
    public bool HasMoved { get; private set; }
    public bool HasActed { get; private set; }
    // Acting (Wait or Attack) ends the unit's turn outright — HasMoved no
    // longer factors in. It still exists to stop a second move and to
    // collapse the move range to 0 once used (UnitSelectedState.Enter).
    public bool IsDone => HasActed;

    public event Action<Vector2Int> CellChanged;

    private void Awake() {
        Health = GetComponent<Health>();
        View = GetComponent<UnitView>();
        Health.Initialize(_character.MaxHealth);
        Health.Died += OnDied;
        // Set directly (not via SetCell) so it's ready before any Start()
        // runs — UnitView.Start reads Cell to place itself, and Start-phase
        // ordering between sibling components is undefined, but the whole
        // scene's Awake phase always completes before any Start.
        Cell = _startCell;
    }

    private void Start() {
        _unitRegistry = ServiceLocator.Get<UnitRegistry>();
        _unitRegistry.Register(this);
    }

    private void OnDestroy() {
        if (Health != null) { Health.Died -= OnDied; }
        if (_unitRegistry != null) { _unitRegistry.Unregister(this); }
    }

    private void OnDied() {
        Destroy(gameObject);
    }

    /// <summary>True when at least one equipped weapon can strike at `distance`.</summary>
    public bool HasWeaponReaching(int distance) {
        foreach (Weapon weapon in _weapons) {
            if (weapon.CanReach(distance)) { return true; }
        }
        return false;
    }

    public void SetCell(Vector2Int cell) {
        if (Cell == cell) { return; }
        Cell = cell;
        CellChanged?.Invoke(Cell);
    }

    public void MarkMoved() {
        HasMoved = true;
    }

    /// <summary>Pairs with MarkMoved() — used by MoveCommand.Undo() to reverse a pre-move that the player backed out of.</summary>
    public void ClearMoved() {
        HasMoved = false;
    }

    public void MarkActed() {
        HasActed = true;
    }

    public void ResetForTurn() {
        HasMoved = false;
        HasActed = false;
    }
}
