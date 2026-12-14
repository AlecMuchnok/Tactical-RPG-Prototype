/// <summary>One swing in a combat: who made it, whether it landed, and the damage it dealt.</summary>
public readonly struct Strike
{
    public readonly bool ByInitiator;
    public readonly bool Hit;
    public readonly int Damage;

    public Strike(bool byInitiator, bool hit, int damage) {
        ByInitiator = byInitiator;
        Hit = hit;
        Damage = damage;
    }
}
