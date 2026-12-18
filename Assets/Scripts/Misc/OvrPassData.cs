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

    public MoveOverrideType moveOverride;
    bool ShowMoveOverride() => moveOverride != MoveOverrideType.None;
    [ShowIf(nameof(ShowMoveOverride))] public int moveOvrPower;
    [ReadOnly, ShowIf(nameof(ShowMoveOverride))] public Vector3 moveOvrVector;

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



