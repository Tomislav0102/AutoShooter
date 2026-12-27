using System.Collections.Generic;
using UnityEngine;


public class EffectScreen : MonoBehaviour, IIniSpell
{
    public SpellMain Spell
    {
        get => _spell;
        set
        {
            _spell = value;
            value.mySphereCollider.enabled = false;
            value.myCapsuleCollider.enabled = false;

        }
    }
    SpellMain _spell;
    
    public void Hit()
    {
        if (Spell.ForcePause) return;
        List<Brain> targets = Utils.AllOnScreen(Ga.me.team.ValidTargets(Spell.OwnersBrain.Faction));
        bool hitBrain = false;
        foreach (Brain item in targets)
        {
            Spell.HitGeneric<Brain>(item, out Brain targetBrain);
            if (targetBrain == null || targetBrain == Spell.OwnersBrain || !Spell.combatEventsToRegister.GetValueByKey(CombatEvent.Hit)) continue;
            
            if (Spell.OwnersBrain.trap is null) Spell.OwnersBrain.combat.CombatEventRegistered(CombatEvent.Hit, targetBrain, Spell.specialty);
            hitBrain = true;
        }
        if (!hitBrain && Spell.OwnersBrain.trap is null && Spell.combatEventsToRegister.GetValueByKey(CombatEvent.Miss)) Spell.OwnersBrain.combat.CombatEventRegistered(CombatEvent.Miss, null, Spell.specialty);

    }
}
