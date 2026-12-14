using System;
using UnityEngine;

/// <summary>Cross-system signal carrying the full result of one combat — drives the battle screen.</summary>
[CreateAssetMenu(menuName = "Game/Event Channels/Combat Report Channel")]
public sealed class CombatReportEventChannel : ScriptableObject
{
    public event Action<CombatReport> Raised;

    public void Raise(CombatReport report) => Raised?.Invoke(report);
}
