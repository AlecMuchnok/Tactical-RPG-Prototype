using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One side of the battle screen: the unit's sprite, name plate, weapon and forecast numbers, and HP bar. Owns every tween that plays on that side. No gameplay types.</summary>
public sealed class CombatantView : MonoBehaviour
{
    [SerializeField] private Image _spriteImage;
    [SerializeField] private Image _namePlate;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _weaponText;
    [SerializeField] private TMP_Text _hitText;
    [SerializeField] private TMP_Text _damageText;
    [SerializeField] private TMP_Text _hpText;
    [SerializeField] private Image _hpBarFill;
    [SerializeField] private TMP_Text _popupText;

    [Header("Timings")]
    [SerializeField, Min(0.01f)] private float _lungeDistance = 120f;
    [SerializeField, Min(0.01f)] private float _lungeOutTime = 0.15f;
    [SerializeField, Min(0f)] private float _lungeHoldTime = 0.1f;
    [SerializeField, Min(0.01f)] private float _lungeBackTime = 0.2f;
    [SerializeField, Min(0.01f)] private float _recoilDistance = 20f;
    [SerializeField, Min(0.01f)] private float _recoilTime = 0.1f;
    [SerializeField, Min(0.01f)] private float _chargeTime = 0.3f;
    [SerializeField, Min(0f)] private float _chargeScale = 0.15f;
    [SerializeField] private Color _chargeGlow = new Color(1f, 0.6f, 0.2f, 1f);
    [SerializeField, Min(0.01f)] private float _shakeDistance = 12f;
    [SerializeField, Min(0.01f)] private float _flashTime = 0.25f;
    [SerializeField, Min(0.01f)] private float _drainTime = 0.3f;
    [SerializeField, Min(0.01f)] private float _popupTime = 0.7f;
    [SerializeField, Min(0.01f)] private float _dodgeDistance = 40f;
    [SerializeField, Min(0.01f)] private float _dodgeTime = 0.25f;
    [SerializeField, Min(0.01f)] private float _deathSinkDistance = 30f;
    [SerializeField, Min(0.01f)] private float _deathTime = 0.4f;

    private Vector2 _restPosition;
    private Vector3 _restScale;
    private Vector2 _popupRestPosition;
    private Color _tint = Color.white;
    private int _shownHealth;
    private int _maxHealth = 1;

    public RectTransform SpriteRect => _spriteImage.rectTransform;

    private void Awake() {
        _restPosition = _spriteImage.rectTransform.anchoredPosition;
        _popupRestPosition = _popupText.rectTransform.anchoredPosition;
    }

    /// <summary>Resets the sprite to its rest pose and fills in this side's static text. `mirror` flips the sprite horizontally.</summary>
    public void Setup(string unitName, Sprite sprite, Color tint, bool mirror, Color plateColor,
        string weaponName, string hitText, string damageText, int health, int maxHealth) {
        _tint = tint;
        _spriteImage.sprite = sprite;
        _spriteImage.color = tint;
        _spriteImage.rectTransform.anchoredPosition = _restPosition;
        _restScale = new Vector3(mirror ? -1f : 1f, 1f, 1f);
        _spriteImage.rectTransform.localScale = _restScale;

        _namePlate.color = plateColor;
        _nameText.text = unitName;
        _weaponText.text = weaponName;
        _hitText.text = $"HIT  {hitText}";
        _damageText.text = $"DMG  {damageText}";
        _popupText.gameObject.SetActive(false);

        _maxHealth = Mathf.Max(1, maxHealth);
        SetHealth(health);
    }

    /// <summary>Slides toward the opponent and holds at the point of contact. `direction` is +1 for rightward, -1 for leftward.</summary>
    public async Awaitable PlayLungeOutAsync(float direction) {
        Vector2 target = _restPosition + new Vector2(direction * _lungeDistance, 0f);
        await MoveSpriteAsync(_restPosition, target, _lungeOutTime);
        await Awaitable.WaitForSecondsAsync(_lungeHoldTime, destroyCancellationToken);
    }

    public async Awaitable PlayLungeBackAsync(float direction) {
        Vector2 from = _restPosition + new Vector2(direction * _lungeDistance, 0f);
        await MoveSpriteAsync(from, _restPosition, _lungeBackTime);
    }

    /// <summary>A short kick away from the opponent, as when loosing an arrow. `awayDirection` is +1 rightward, -1 leftward.</summary>
    public async Awaitable PlayRecoilAsync(float awayDirection) {
        Vector2 target = _restPosition + new Vector2(awayDirection * _recoilDistance, 0f);
        await MoveSpriteAsync(_restPosition, target, _recoilTime);
        await MoveSpriteAsync(target, _restPosition, _recoilTime);
    }

    /// <summary>Scale-pulses with a colour glow while a spell gathers.</summary>
    public async Awaitable PlayChargeAsync() {
        float elapsed = 0f;
        while (elapsed < _chargeTime) {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _chargeTime);
            float pulse = Mathf.Sin(t * Mathf.PI);
            _spriteImage.rectTransform.localScale = _restScale * (1f + _chargeScale * pulse);
            _spriteImage.color = Color.Lerp(_tint, _chargeGlow, pulse);
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        _spriteImage.rectTransform.localScale = _restScale;
        _spriteImage.color = _tint;
    }

    /// <summary>Flash, shake, damage number and HP drain, all in one timeline.</summary>
    public async Awaitable PlayHitAsync(int damage, int healthAfter) {
        _popupText.text = damage.ToString();
        int healthBefore = _shownHealth;
        await PlayReactionAsync(true, 0f, healthBefore, healthAfter);
    }

    /// <summary>Hops away from the attacker and back, with a "Miss" label. `awayDirection` is +1 rightward, -1 leftward.</summary>
    public async Awaitable PlayDodgeAsync(float awayDirection) {
        _popupText.text = "Miss";
        await PlayReactionAsync(false, awayDirection, _shownHealth, _shownHealth);
    }

    /// <summary>Fades out while sinking.</summary>
    public async Awaitable PlayDeathAsync() {
        float elapsed = 0f;
        while (elapsed < _deathTime) {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _deathTime);
            _spriteImage.rectTransform.anchoredPosition = _restPosition + new Vector2(0f, -_deathSinkDistance * t);
            Color color = _tint;
            color.a = 1f - t;
            _spriteImage.color = color;
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        Color hidden = _tint;
        hidden.a = 0f;
        _spriteImage.color = hidden;
    }

    private async Awaitable PlayReactionAsync(bool isHit, float dodgeDirection, int healthBefore, int healthAfter) {
        float duration = Mathf.Max(_popupTime, _dodgeTime);
        RectTransform popupRect = _popupText.rectTransform;
        _popupText.gameObject.SetActive(true);

        float elapsed = 0f;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;

            if (isHit) {
                float flashT = Mathf.Clamp01(elapsed / _flashTime);
                float shake = Mathf.Sin(flashT * Mathf.PI * 6f) * (1f - flashT) * _shakeDistance;
                _spriteImage.rectTransform.anchoredPosition = _restPosition + new Vector2(shake, 0f);
                _spriteImage.color = Color.Lerp(Color.white, _tint, flashT);

                float drainT = Mathf.Clamp01(elapsed / _drainTime);
                SetHealth(Mathf.RoundToInt(Mathf.Lerp(healthBefore, healthAfter, drainT)));
            } else {
                float dodgeT = Mathf.Clamp01(elapsed / _dodgeTime);
                float hop = Mathf.Sin(dodgeT * Mathf.PI) * _dodgeDistance * dodgeDirection;
                _spriteImage.rectTransform.anchoredPosition = _restPosition + new Vector2(hop, 0f);
            }

            float popT = Mathf.Clamp01(elapsed / _popupTime);
            float punch = 1f + 0.5f * Mathf.Sin(Mathf.Clamp01(popT * 4f) * Mathf.PI);
            popupRect.localScale = Vector3.one * punch;
            popupRect.anchoredPosition = _popupRestPosition + new Vector2(0f, 30f * popT);
            Color popupColor = _popupText.color;
            popupColor.a = popT < 0.6f ? 1f : 1f - (popT - 0.6f) / 0.4f;
            _popupText.color = popupColor;

            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }

        _spriteImage.rectTransform.anchoredPosition = _restPosition;
        _spriteImage.color = _tint;
        SetHealth(healthAfter);
        _popupText.gameObject.SetActive(false);
        popupRect.anchoredPosition = _popupRestPosition;
        Color resetColor = _popupText.color;
        resetColor.a = 1f;
        _popupText.color = resetColor;
    }

    private async Awaitable MoveSpriteAsync(Vector2 from, Vector2 to, float duration) {
        float elapsed = 0f;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            _spriteImage.rectTransform.anchoredPosition = Vector2.Lerp(from, to, t);
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        _spriteImage.rectTransform.anchoredPosition = to;
    }

    private void SetHealth(int health) {
        _shownHealth = health;
        _hpText.text = $"HP {health}";
        _hpBarFill.fillAmount = (float)health / _maxHealth;
    }
}
