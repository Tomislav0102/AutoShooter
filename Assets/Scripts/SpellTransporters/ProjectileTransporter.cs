using System.Collections.Generic;
using UnityEngine;


public class ProjectileTransporter : SpellTransporter
{
    public enum  ProjType
    {
        Bullet,
        Homing //can't have piercing, ricochet or bounce
    }
    public ProjType projectileType;
    public override SpellMain Spell
    {
        get => base.Spell;
        set
        {
            base.Spell = value;
            value.myRigid.isKinematic = false;
            switch (projectileType)
            {
                case ProjType.Bullet:
                    value.pd.pairMisc.Add(PassData.Misc.ArcherPointBlank, 1f);
                    _pointBlankTargetTime = value.pd.pairMisc.GetValueByKey(PassData.Misc.ArcherPointBlankRange) / speed;
                    break;
            }
        }
    }
    [SerializeField] float speed;
    float _pointBlankTimer;
    float _pointBlankTargetTime;

    protected override void CallEv_PhaseChange(SpellMain.Phase phase)
    {
        base.CallEv_PhaseChange(phase);
        switch (phase)
        {
            case SpellMain.Phase.SpellRuns:
                SetSpeed();
                break;
        }
    }

    void Update()
    {
        if (Spell.MyPhase != SpellMain.Phase.SpellRuns) return;
        switch (projectileType)
        {
            case ProjType.Homing:
                if (target == null) return;
                Vector3 dir = Utils.Direction(Spell.myTransform.position, target.position);
                Spell.myTransform.rotation = Quaternion.Slerp(Spell.myTransform.rotation, Quaternion.LookRotation(dir), speed * Time.deltaTime);
                break;
        }
    }
    
    
    void FixedUpdate()
    {
        if (Spell.MyPhase != SpellMain.Phase.SpellRuns) return;
        switch (projectileType)
        {
            case ProjType.Homing:
                SetSpeed();
                break;
            case ProjType.Bullet:
                if (Spell.pd.pairMisc.GetValueByKey(PassData.Misc.ArcherPointBlank) == 0f) return;
                _pointBlankTimer += Time.fixedDeltaTime;
                if (_pointBlankTimer >= _pointBlankTargetTime)
                {
                    Spell.pd.pairMisc.SetValueByKey(PassData.Misc.ArcherPointBlank, 0f);
                }
                break;
        }
    }

    void SetSpeed()
    {
        Spell.myRigid.linearVelocity = speed * Spell.myTransform.forward;
    }

    public bool CanRicochet(Collider other)
    {
        if (ricochet == 0) return false;
        float range = 3f;
        Collider[] colliders = Physics.OverlapSphere(Spell.myTransform.position, range, Utils.MyLayer(Ga.me.gameData.layActors));
        List<Transform> myTargets = new List<Transform>();
        foreach (Collider item in colliders)
        {
            if (item == other) continue;
            if (item.TryGetComponent(out Brain ricochetTargetBrain) &&
                Utils.CanTargetFaction(Spell.OwnersBrain.Faction, ricochetTargetBrain.Faction, Spell.myFactionTarget))
            {
                myTargets.Add(item.transform);
            }
        }
        if (myTargets.Count == 0) return false;
        
        target = myTargets[Random.Range(0, myTargets.Count)];
        Vector3 dir = target.position - Spell.myTransform.position;
        SubtractCounter(ref ricochet);
        Spell.myTransform.forward = dir.normalized;
        SetSpeed();
        Ga.me.uiManager.FloatText(Spell.myTransform.position, "Ricochet!", Color.cornflowerBlue, 3f);
        return true;
    }
    public bool CanBounce(Vector3 normal)
    {
        if (bounce == 0) return false;
        SubtractCounter(ref bounce);
        Vector3 dir = Vector3.Reflect(Spell.myTransform.forward, normal);
        dir.y = 0f;
        Spell.myTransform.forward = dir.normalized;
        SetSpeed();
        Ga.me.uiManager.FloatText(Spell.myTransform.position, "Bounce!", Color.aquamarine, 3f);
        return true;
    }
    public bool CanPierce()
    {
        if (pierce == 0) return false;
        if (projectileType == ProjType.Homing)
        {
            projectileType = ProjType.Bullet;
            SetSpeed();
        }
        SubtractCounter(ref pierce);
        Ga.me.uiManager.FloatText(Spell.myTransform.position, "Pierce!", Color.coral, 3f);
        return true;
    }

    public void ReflectProjectile(Brain newBrain)
    {
        Spell.OwnersBrain = newBrain;
        Spell.myTransform.rotation *= Quaternion.Euler(0f, 180f, 0f);
        if (projectileType == ProjType.Homing)
        {
            projectileType = ProjType.Bullet;
        }
        SetSpeed();
        Ga.me.uiManager.FloatText(Spell.myTransform.position, "Reflected!", Color.dimGray, 3f);
    }

    void SubtractCounter(ref int counter)
    {
        counter--;
        if (counter < 0) counter = 0;
    }

}
