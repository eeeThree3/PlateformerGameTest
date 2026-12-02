using System.Collections.Generic;

public interface IDamageable
{
    void TakeDamage(float damage);
}

public static class DamageUtility
{
    public static bool TryApplyDamage<T>(
        T target,
        float damage,
        HashSet<T> damagedTargets)
        where T : class, IDamageable
    {
        if (target == null || !damagedTargets.Add(target))
            return false;

        target.TakeDamage(damage);
        return true;
    }
}