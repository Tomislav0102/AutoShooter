using UnityEngine;

public class SpellWellOfReprisal : MonoBehaviour, IIniSpell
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

    public void OnHit()
    {
        
    }

}
