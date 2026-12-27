using System.Collections.Generic;
using UnityEngine;

public class SpellRiftOfReprisal : MonoBehaviour, IIniSpell
{
    public SpellMain Spell
    {
        get => _spell;
        set
        {
            _spell = value;
            _spell.onPhaseChange += CallEv_PhaseChange;
        }
    }
    SpellMain _spell;
    PassData _passData;
    List<SpellMain> _beams;
    const int CONST_MaxBeams = 10;

    public void Initialize(PassData passData)
    {
        _passData = passData;
        _beams = new List<SpellMain>();
    }
    public void OnHit()
    {
        int beamsThisHit = Random.Range(1, 4);
        for (int i = 0; i < beamsThisHit; i++)
        {
            if (_beams.Count >= CONST_MaxBeams) return;
            SpellMain spell = SpellMain.Sp(Ga.me.spells.riftOfReprisalBeam,
                Spell.myTransform.position,
                Quaternion.Euler(0, Random.Range(0f, 360f), 0f));
            spell.InitializeMe(Spell.OwnersBrain, _passData);
            _beams.Add(spell);
        }
    }
    
    void CallEv_PhaseChange(SpellMain.Phase phase)
    {
        switch (phase)
        {
            case SpellMain.Phase.OutroParticle:
                for (int i = 0; i < _beams.Count; i++)
                {
                    _beams[i].MyPhase = SpellMain.Phase.End;
                }
                break;
        }
    }


}
