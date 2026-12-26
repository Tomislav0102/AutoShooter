using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

public class EffectTrigger : MonoBehaviour, IIniSpell
{
    public SpellMain Spell
    {
        get => _spell;
        set
        {
            _spell = value;
            _projectileTransporter = value.transporter as ProjectileTransporter;
            if (value.colliderType == ColliderType.Sphere) _arcCalculator = GetComponent<ArcCalculator>();
            if (solidCollider == null) return;
        
            solidCollider.enabled = value.transporter.bounce > 0;
            solidCollider.radius = value.mySphereCollider.radius + 0.5f; //if proj speed is > 10 collision might not work and radius needs to be increased 

        }
    }
    SpellMain _spell;
    [SerializeField] bool detectObstacles = true;
    [SerializeField] bool onEnter = true;
    [SerializeField] bool onFakeStay;
    [SerializeField] bool onExit;
    ArcCalculator _arcCalculator;
    ProjectileTransporter _projectileTransporter;
    [SerializeField] SphereCollider solidCollider;

    public void Hit()
    {
        if (!onFakeStay) return;
        bool hitBrain = false;
        foreach (Collider item in Spell.collidersDetected)
        {
            if (item == null) continue;
            
            Spell.HitGeneric(item, out Brain targetBrain);
            if (targetBrain == null || targetBrain == Spell.OwnersBrain) continue;
            
            if (Spell.OwnersBrain.trap is null) Spell.OwnersBrain.combat.CombatEventRegistered(CombatEvent.Hit, targetBrain, Spell.specialty);
            hitBrain = true;
        }
        if (!hitBrain && Spell.OwnersBrain.trap is null) Spell.OwnersBrain.combat.CombatEventRegistered(CombatEvent.Miss, null, Spell.specialty);
    }


    public void OnTriggerEnterCallBack(Collider other)
    {
        if (_arcCalculator != null && !_arcCalculator.TargetInsideArc(other.transform.position)) return;
        if (other.gameObject.layer == LayerMask.NameToLayer(Ga.me.gameData.laySpellInterrupt)) return;
        if (Spell.collidersDetected.Contains(other)) return;
        Spell.collidersDetected.Add(other);
        if (!onEnter || onFakeStay) return;

        if (other.TryGetComponent(out Brain targetBrain))
        {
            critCalculation();
            Spell.HitGeneric(targetBrain, out _);
            if (Spell.OwnersBrain.trap is null && Spell.combatEventsToRegister.GetValueByKey(CombatEvent.Hit)) Spell.OwnersBrain.combat.CombatEventRegistered(CombatEvent.Hit, targetBrain, Spell.specialty);
            switch (Spell.specialty)
            {
                case SpellMain.Specialty.Projectile:
                    if (Spell.OwnersBrain == targetBrain) //needed for reflection?
                    {
                        Spell.collidersDetected.Clear();
                        return;
                    }
                    if (_projectileTransporter is not null && _projectileTransporter.CanRicochet(other)) return;
                    if (_projectileTransporter is not null && _projectileTransporter.CanPierce()) return;
                    Vector3 normal = Utils.Direction(other.transform.position, Spell.myTransform.position);
                    if (_projectileTransporter is not null && _projectileTransporter.CanBounce(normal)) return;
                    Spell.MyPhase = SpellMain.Phase.OutroParticle;
                    break;
            }
        }
        else if (detectObstacles) 
        {
            if (Spell.OwnersBrain.trap is null && Spell.combatEventsToRegister.GetValueByKey(CombatEvent.Miss)) Spell.OwnersBrain.combat.CombatEventRegistered(CombatEvent.Miss, null, Spell.specialty);
            Spell.MyPhase = SpellMain.Phase.OutroParticle;
        }
        void critCalculation()
        {
            if (Spell.OwnersBrain.trap is not null) return;
            bool crit = Random.value < Spell.OwnersBrain.character.GetStat(Stats.CritChance) * 0.01f;
            if (Spell.pd.pairMisc.GetValueByKey(PassData.Misc.ArcherOpeningVolley) == 1f && targetBrain.health.IsAtFullHealth()) crit = true;
            if (crit)
            {
                Spell.pd.isCritical = true;
                Spell.transporter.pierce += (int)Spell.pd.pairMisc.GetValueByKey(PassData.Misc.ArcherBorePierceCount);
            }
        }

    }


    public void OnTriggerExitCallBack(Collider other)
    {
        if (_arcCalculator != null && !_arcCalculator.TargetInsideArc(other.transform.position)) return;
        if (other.gameObject.layer == LayerMask.NameToLayer(Ga.me.gameData.laySpellInterrupt)) return;
        if (!Spell.collidersDetected.Contains(other)) return;
        Spell.collidersDetected.Remove(other);
        
        if (!onExit) return;
        Spell.HitExit(other);
    }
    
    public void OnCollisionEnterCallBack(Collision collision)
    {
        if (_projectileTransporter is null) return;
        if (Spell.debug)
        {
            print(Spell.gameObject.name + " collided with " + collision.gameObject.name);
            for (int i = 0; i < collision.contactCount; i++)
            {
                print($"normal is {collision.GetContact(i).normal}");
            }
        }
        if (!_projectileTransporter.CanBounce(collision.GetContact(0).normal)) Spell.MyPhase = SpellMain.Phase.OutroParticle;
    }


}
