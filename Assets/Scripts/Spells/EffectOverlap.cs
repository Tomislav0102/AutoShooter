using System.Collections.Generic;
using UnityEngine;


public class EffectOverlap : MonoBehaviour, IIniSpell
{
    public SpellMain Spell
    {
        get => _spell;
        set
        {
            _spell= value;
            value.mySphereCollider.enabled = false;
            value.myCapsuleCollider.enabled = false;
            if (value.colliderType == ColliderType.Sphere) _arcCalculator = GetComponent<ArcCalculator>();

        }
    }
    SpellMain _spell;
    ArcCalculator _arcCalculator;

    public void Hit()
    {
        if (Spell.ForcePause) return;
        Collider[] colliders = System.Array.Empty<Collider>();
        bool hitBrain = false;
        int layerMask = Utils.MyLayer(Spell.isInterrupt ? Ga.me.gameData.laySpell : Ga.me.gameData.layActors);

        switch (Spell.colliderType)
        {
            case ColliderType.Sphere:
                colliders = Physics.OverlapSphere(Spell.myTransform.position,
                    Spell.areaOfEffect * 0.5f, layerMask);

                void optimizedOverlap()
                {
                    colliders = new Collider[10];
                    int numNonAlloc = Physics.OverlapSphereNonAlloc(Spell.myTransform.position, Spell.areaOfEffect * 0.5f, colliders, layerMask);
                    for (int i = 0; i < numNonAlloc; i++)
                    {
                        print(colliders[i].name);
                    }
                }

                break;

            case ColliderType.Capsule:
                Vector3 startPos = Spell.myTransform.position + 0.5f * Spell.myTransform.forward;
                Vector3 endPos = startPos + Mathf.Max(0, Spell.areaOfEffect - 1) * Spell.myTransform.forward;
                colliders = Physics.OverlapCapsule(startPos, endPos,
                    0.5f, layerMask);
                break;
        }

        foreach (Collider item in colliders)
        {
            if (_arcCalculator is not null && !_arcCalculator.TargetInsideArc(item.transform.position)) continue;
            
            Spell.HitGeneric(item, out Brain targetBrain);
            if (targetBrain == null || targetBrain == Spell.OwnersBrain || !Spell.combatEventsToRegister.GetValueByKey(CombatEvent.Hit)) continue;
            
            if (Spell.OwnersBrain.trap is null) Spell.OwnersBrain.combat.CombatEventRegistered(CombatEvent.Hit, targetBrain, Spell.specialty);
            hitBrain = true;
        }
        if (!hitBrain && Spell.OwnersBrain.trap is null && Spell.combatEventsToRegister.GetValueByKey(CombatEvent.Miss)) Spell.OwnersBrain.combat.CombatEventRegistered(CombatEvent.Miss, null, Spell.specialty);
    }

}

