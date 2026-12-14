using UnityEngine;
using UnityEngine.UI;

/// <summary>The full-screen battle layout: shows and hides itself and choreographs one strike at a time between its left and right combatants. No gameplay types.</summary>
public sealed class BattleScreenView : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private CombatantView _left;
    [SerializeField] private CombatantView _right;
    [SerializeField] private Image _projectile;

    [Header("Timings")]
    [SerializeField, Min(0f)] private float _openPause = 0.3f;
    [SerializeField, Min(0f)] private float _closeHold = 0.6f;
    [SerializeField, Min(0.01f)] private float _fadeOutTime = 0.25f;
    [SerializeField, Min(0.01f)] private float _arrowFlightTime = 0.25f;
    [SerializeField, Min(0.01f)] private float _orbFlightTime = 0.3f;

    [Header("Projectiles")]
    [SerializeField] private Vector2 _arrowSize = new Vector2(70f, 8f);
    [SerializeField] private Color _arrowColor = new Color(0.9f, 0.8f, 0.5f, 1f);
    [SerializeField] private Vector2 _orbSize = new Vector2(48f, 48f);
    [SerializeField] private Color _orbColor = new Color(1f, 0.55f, 0.15f, 1f);

    public CombatantView Left => _left;
    public CombatantView Right => _right;

    private void Awake() {
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _projectile.gameObject.SetActive(false);
    }

    /// <summary>Cuts to the screen instantly, so a unit defeated by this combat is never seen vanishing from the map first.</summary>
    public void Show() {
        _canvasGroup.alpha = 1f;
        _canvasGroup.blocksRaycasts = true;
    }

    public async Awaitable PlayOpenPauseAsync() {
        await Awaitable.WaitForSecondsAsync(_openPause, destroyCancellationToken);
    }

    /// <summary>Plays one strike. `healthAfter` is the defender's HP once the strike lands.</summary>
    public async Awaitable PlayStrikeAsync(bool attackerIsLeft, StrikeStyle style, bool hit, int damage, int healthAfter) {
        CombatantView attacker = attackerIsLeft ? _left : _right;
        CombatantView defender = attackerIsLeft ? _right : _left;
        float towardOpponent = attackerIsLeft ? 1f : -1f;

        switch (style) {
            case StrikeStyle.Melee:
                await attacker.PlayLungeOutAsync(towardOpponent);
                Awaitable lungeBack = attacker.PlayLungeBackAsync(towardOpponent);
                await PlayReactionAsync(defender, towardOpponent, hit, damage, healthAfter);
                await lungeBack;
                break;
            case StrikeStyle.Ranged:
                await attacker.PlayRecoilAsync(-towardOpponent);
                await PlayProjectileAsync(attacker, defender, _arrowSize, _arrowColor, 1f, 1f, _arrowFlightTime);
                await PlayReactionAsync(defender, towardOpponent, hit, damage, healthAfter);
                break;
            default:
                await attacker.PlayChargeAsync();
                await PlayProjectileAsync(attacker, defender, _orbSize, _orbColor, 0.5f, 1.3f, _orbFlightTime);
                await PlayReactionAsync(defender, towardOpponent, hit, damage, healthAfter);
                break;
        }

        if (healthAfter <= 0) {
            await defender.PlayDeathAsync();
        }
    }

    public async Awaitable PlayCloseAsync() {
        await Awaitable.WaitForSecondsAsync(_closeHold, destroyCancellationToken);

        float elapsed = 0f;
        while (elapsed < _fadeOutTime) {
            elapsed += Time.deltaTime;
            _canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / _fadeOutTime);
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
    }

    private async Awaitable PlayReactionAsync(CombatantView defender, float towardOpponent, bool hit, int damage, int healthAfter) {
        if (hit) {
            await defender.PlayHitAsync(damage, healthAfter);
        } else {
            await defender.PlayDodgeAsync(towardOpponent);
        }
    }

    private async Awaitable PlayProjectileAsync(CombatantView attacker, CombatantView defender, Vector2 size, Color color, float startScale, float endScale, float flightTime) {
        RectTransform rect = _projectile.rectTransform;
        rect.sizeDelta = size;
        _projectile.color = color;
        _projectile.gameObject.SetActive(true);

        Vector3 from = attacker.SpriteRect.position;
        Vector3 to = defender.SpriteRect.position;

        float elapsed = 0f;
        while (elapsed < flightTime) {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flightTime);
            rect.position = Vector3.Lerp(from, to, t);
            rect.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }

        _projectile.gameObject.SetActive(false);
    }
}
