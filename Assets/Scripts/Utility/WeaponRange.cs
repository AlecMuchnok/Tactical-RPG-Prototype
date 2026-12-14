using System;

/// <summary>Pure lookup: the inclusive Manhattan-distance band a WeaponType can strike.</summary>
public readonly struct WeaponRange
{
    public readonly int Min;
    public readonly int Max;

    private WeaponRange(int min, int max) {
        Min = min;
        Max = max;
    }

    public static WeaponRange For(WeaponType weaponType) {
        switch (weaponType) {
            case WeaponType.Axe:
            case WeaponType.Sword:
            case WeaponType.Lance: return new WeaponRange(1, 1);
            case WeaponType.Bow: return new WeaponRange(2, 2);
            case WeaponType.Magic: return new WeaponRange(1, 2);
            default: throw new ArgumentOutOfRangeException(nameof(weaponType), weaponType, null);
        }
    }
}
