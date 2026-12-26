using System;
using UnityEngine;
using UnityEngine.Events;

public class EffectInterrupt : MonoBehaviour, IIniSpell
{
    public SpellMain Spell
    {
        get => _spell;
        set
        {
            _spell = value;
        }
    }
    SpellMain _spell;

    [SerializeField] SpellMain.CounteringSpellEffect effect;
    [SerializeField] SpellMain.Specialty[] spellsToInterrupt;
    [SerializeField] UnityEvent onOtherHitEv;

    public void OnTriggerEnterCallBack(Collider other)
    {
        if (Spell.collidersDetected.Contains(other)) return;
        if (!other.TryGetComponent(out SpellMain targetSpell)) return;
        if (targetSpell.OwnersBrain == Spell.OwnersBrain) return; //dont interrupt your own spells
        Spell.collidersDetected.Add(other);
        bool spellFound = false;
        for (int i = 0; i < spellsToInterrupt.Length; i++)
        {
            if (targetSpell.specialty != spellsToInterrupt[i]) continue;
            spellFound = true;
            break;
        }
        if (!spellFound) return;
        Spell.visual.PlayHit();
        switch (effect)
        {
            case SpellMain.CounteringSpellEffect.Nullify:
                targetSpell.MyPhase = SpellMain.Phase.End;
                break;
            case SpellMain.CounteringSpellEffect.Reflect:
                switch (targetSpell.specialty)
                {
                    case SpellMain.Specialty.General:
                        break;
                    case SpellMain.Specialty.Melee: 
                        targetSpell.transporter.reflexCount--;
                        targetSpell.OwnersBrain = Spell.OwnersBrain;
                        targetSpell.HitGeneric(Spell.OwnersBrain, out _);
                        break;
                    case SpellMain.Specialty.Projectile:
                        ProjectileTransporter pt = targetSpell.transporter as ProjectileTransporter;
                        if (pt is not null)
                        {
                            targetSpell.transporter.reflexCount--;
                            pt.ReflectProjectile(Spell.OwnersBrain);
                        }
                        break;
                }
                break;
            case SpellMain.CounteringSpellEffect.Other:
                targetSpell.MyPhase = SpellMain.Phase.End;
                onOtherHitEv?.Invoke();
                break;
        }
    }

    public void OnTriggerExitCallBack(Collider other)
    {
        if (!Spell.collidersDetected.Contains(other)) return;
        Spell.collidersDetected.Remove(other);
    }

    


}
