using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;


public class EnemyCombat : MonoBehaviour, IIniBrain, ITargetTracker
{
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            if (weapons.Length > 0) SortWeaponsByRange();
        }
    }
    Brain _br;

    
    [System.Serializable]
    class WeaponSet
    {
        public SpellMain spellMain;
        public AnimAttackType animAttackType; 
    }
    [SerializeField] WeaponSet[] weapons;
    [Button]
    void SortWeaponsByRange() =>  System.Array.Sort(weapons, (x, y) => x.spellMain.range.CompareTo(y.spellMain.range));

    
    public AnimAttackType? InAttackRange()
    {
        if (Br.combat.MyTarget == null) return null;
        for (int i = 0; i < weapons.Length; i++)
        {
            if (Br.combat.distanceToTarget <= weapons[i].spellMain.range) return weapons[i].animAttackType;
        }
        return null;
    }
    SpellMain GetSpellByAttackType(AnimAttackType animAttackType)
    {
        foreach (WeaponSet item in weapons)
        {
            if (item.animAttackType == animAttackType) return item.spellMain;
        }
        return null;
    }
    float GetRangeByAttackType(AnimAttackType animAttackType)
    {
        foreach (WeaponSet item in weapons)
        {
            if (item.animAttackType == animAttackType) return item.spellMain.range;
        }
        return 0f;
    }
    [SerializeField] Transform spawnPoint;
    [Title("debug")]
    
    
    
    public void AnimEv_AttackCallback(int num = 0)
    {
        switch (num)
        {
            case 0:
                melee();
                void melee()
                {
                    PassData passData = new PassData()
                    {
                        hasDamage = true,
                        damagePair = Br.character.GetDamage()
                    };
                    SpellMain spell = SpellMain.Sp(GetSpellByAttackType(AnimAttackType.Melee), Br, true);
                    BuffStats buff = new BuffStats(Stats.Size, BuffType.Added, 1.1f * GetRangeByAttackType(AnimAttackType.Melee));
                    Br.character.ModifySpellStats(spell, new BuffStats[1] { buff });
                    spell.InitializeMe(Br, passData);
                }
                break;
            case 1:
                bullet();
                void bullet()
                {
                    PassData passData = new PassData()
                    {
                        hasDamage = true,
                        damagePair = Br.character.GetDamage(),
                        // hasEffect =  true,
                        // effects = new BuffEffects[1] { new BuffEffects(Status.Effect.Poisoned, 1, 20) }
                    };
                    SpellMain spell = SpellMain.Sp(GetSpellByAttackType(AnimAttackType.Ranged), Utils.LevelV3(spawnPoint.position), Br.myTransform.rotation);
                    Br.character.ModifySpellStats(spell);
                    spell.visual.SetSpawnHeight(spawnPoint.position.y);
                    spell.InitializeMe(Br, passData);
                }
                break;
            case 2: 
                lob();
                void lob()
                {
                    SpellMain spell = SpellMain.Sp(GetSpellByAttackType(AnimAttackType.Ranged), Utils.LevelV3(spawnPoint.position));
                    spell.visual.SetSpawnHeight(spawnPoint.position.y); 
                    
                    PassData passDataExplosion = new PassData()
                    {
                        hasDamage = true,
                        damagePair = Br.character.GetDamage()
                    };
                    spell.InitializeMe(Br, () =>
                    {
                        SpellMain explosion = SpellMain.Sp(Ga.me.spells.explosionFire, Utils.LevelV3(spell.myTransform.position));
                        Br.character.ModifySpellStats(spell);
                        explosion.visual.SetSpawnHeight(spell.myTransform.position.y);
                        explosion.InitializeMe(Br, passDataExplosion);
                    });
                }
                break;
            case 3: 
                SpellGroup.ComboDash(Br, Br.character.GetDamage());
                break;
        }
    }

}


