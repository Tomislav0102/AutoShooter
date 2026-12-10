using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class WarningControl : MonoBehaviour, IIniSpell
{
    enum Type
    {
        Circular,
        Line
    }

    [SerializeField] Type myType;
    [SerializeField] Material[] mats;
    public SpellMain Spell
    {
        get => _spell;
        set
        {
            _spell = value;
            if (warningDelay > 0f) _spell.onPhaseChange += CallEv_PhaseChange;
        }
    }
    SpellMain _spell;
    public float warningDelay;
    [SerializeField] DecalProjector decal;

    void CallEv_PhaseChange(SpellMain.Phase phase)
    {
        switch (phase)
        {
            case SpellMain.Phase.Warning:
                decal.material = mats[(int)myType];
                switch (myType)
                {
                    case Type.Circular:
                        decal.size = new Vector3(Spell.areaOfEffect, Spell.areaOfEffect, 20);
                        break;
                    case Type.Line:
                        decal.size = new Vector3(0.5f, 10f, 20);
                        break;
                }
                decal.enabled = true;
                break;
            case SpellMain.Phase.IntroParticle:
                decal.enabled = false;
                break;
        }
    }

    void OnDisable()
    {
        if (warningDelay > 0f) Spell.onPhaseChange -= CallEv_PhaseChange;
    }

}
