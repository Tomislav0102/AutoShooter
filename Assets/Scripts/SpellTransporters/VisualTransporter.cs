using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// should have 'warningDelay' = 0 in 'Spell'
/// </summary>
public class VisualTransporter : SpellTransporter
{
    public override SpellMain Spell
    {
        get => base.Spell;
        set
        {
            base.Spell = value;
            target = value.visual.transform;
            _targetRigid = target.GetComponent<Rigidbody>();
        }
    }

    enum MyType { Lob, Fall }
    [SerializeField] MyType myType;
    [SerializeField] bool randomizeYRot = true;
    Vector3 _rndRot;
    Rigidbody _targetRigid;
    bool _runUpdate;

    protected override void CallEv_PhaseChange(SpellMain.Phase phase)
    {
        base.CallEv_PhaseChange(phase);
        print(phase);
        switch (phase)
        {
            case SpellMain.Phase.Warning:
                break;
            case SpellMain.Phase.IntroParticle:
                _runUpdate = true;
                _targetRigid.isKinematic = false;
                switch (myType)
                {
                    case MyType.Lob:
                        int y = randomizeYRot ? Random.Range(0, 360) : 0;
                        target.rotation *= Quaternion.Euler(-45f, y, 0);
                        _targetRigid.useGravity = true;
                        _targetRigid.AddForce(7 * Random.Range(1f, 1.4f) * target.forward, ForceMode.VelocityChange);
                        _rndRot = Random.insideUnitSphere.normalized;
                        break;
            
                    //used only in meteor strike. Transforms of particles need to be aligned in prefab
                    case MyType.Fall:
                        if (randomizeYRot) target.RotateAround(Spell.myTransform.position, Vector3.up, Random.Range(0f, 360f));
                        _targetRigid.useGravity = false;
                        _targetRigid.linearVelocity = 10f * target.forward;
                        break;
                }
                break;
            case SpellMain.Phase.SpellRuns:
                break;
            case SpellMain.Phase.OutroParticle:
                break;
            case SpellMain.Phase.End:
                break;
        }
    }


    void Update()
    {
        if (!_runUpdate) return;
        switch (myType)
        {
            case MyType.Lob:
                target.Rotate(_rndRot);
                if (!Ga.me.levelManager.InsideLevel(target.position))
                {
                    Spell.myTransform.position = new Vector3(target.position.x, 0.2f, target.position.z);
                    Spell.MyPhase = SpellMain.Phase.OutroParticle;
                    _runUpdate = false;
                }
                break;
            
            case MyType.Fall:
                if (target.position.y < 0.1f)
                {
                    Spell.myTransform.position = new Vector3(Spell.myTransform.position.x, 0f, Spell.myTransform.position.z);
                    Spell.MyPhase = SpellMain.Phase.SpellRuns;
                    _runUpdate = false;
                }
                break;
        }
    }

}
