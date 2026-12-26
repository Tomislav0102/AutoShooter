using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

public class SpellTransporter : MonoBehaviour, IIniSpell
{
    public virtual SpellMain Spell
    {
        get => _spell;
        set
        {
            _spell = value;
            _spell.onPhaseChange += CallEv_PhaseChange;
        }
    }
    SpellMain _spell;
    [ReadOnly] public Transform target;
    [BoxGroup, ReadOnly] public int ricochet;
    [BoxGroup, ReadOnly] public int bounce;
    [BoxGroup, ReadOnly] public int pierce;
    [HideInInspector] public int reflexCount = 2;


    protected virtual void CallEv_PhaseChange(SpellMain.Phase phase) { }

    protected virtual void OnDisable()
    {
        Spell.onPhaseChange -= CallEv_PhaseChange;
    }
}
