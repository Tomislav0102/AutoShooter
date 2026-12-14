using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;


/// <summary>
/// used in traps and maybe spells
/// </summary>
public class OvrPassData : MonoBehaviour
{
    public PassData passData;
}

[System.Serializable]
public class PassData
{
    [ReadOnly] public Brain myBrain;

    public bool hasDamage;
    [ShowIf(nameof(hasDamage))] public MyDuo<Element, float> damagePair;
    [ReadOnly] public bool isCritical;
    
    public bool hasKnockback;
    [ShowIf(nameof(hasKnockback))] public int knockbackPower;
    [ShowIf(nameof(hasKnockback)), ReadOnly] public Vector2 knockbackDirection; //ignored if = Vector2.zero
    
    public bool hasDash;
    [ShowIf(nameof(hasDash))] public int dashPower;
    [ShowIf(nameof(hasDash)), ReadOnly] public Vector2 dashDirection;

    public bool hasConstantDirectionPush;
    [ShowIf(nameof(hasKnockback))] public int constDirPower;
    [ShowIf(nameof(hasKnockback)), ReadOnly] public Vector3 constDirection; //ignored if = Vector3.zero

    public bool hasManaShield;
    [ShowIf(nameof(hasManaShield))] public int manaShieldPoints;

    public bool hasStats;
    [ShowIf(nameof(hasStats))] public BuffStats[] stats;
    
    public bool hasEffect;
    [ShowIf(nameof(hasEffect))] public BuffEffects[] effects;

    [ReadOnly] public MyDuo<Misc, float> pairMisc = new MyDuo<Misc, float>();

    public void DamageIncreasedByReflex(int reflexValue)
    {
        if (!(hasDamage && reflexValue > 100)) return;
        for (int i = 0; i < damagePair.Length(); i++)
        {
            float val = damagePair.GetValue(i) * reflexValue * 0.01f;
            damagePair.SetValue(i, val);
        }
    }

    public enum Misc
    {
        ArcherPointBlank, //defined by 'ProjectileTransporter'. Float functions as a bool (0f->false, 1f->true)
        ArcherPointBlankModifier, //defined by 'Combat.Archer'
        ArcherPointBlankRange, //defined by 'Combat.Archer'
        ArcherBorePierceCount,
        ArcherOpeningVolley
    }
}



