using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;


public class Character : SerializedMonoBehaviour, IIniBrain
{
    // public enum BuffStack //only to handle stacking (e.g. Inventory buffs don't stack, while Status do)
    // {
    //     Inventory, 
    //     Status, //slowed, wet, cold...
    //     Skill, //e.g. Ultimate increases attack speed for 10 sec
    //     Spell //buffs from cast spells
    // }
    
    [HideInInspector] public System.Action<Stats, float> onStatChange;
    public SoCharacter statsBase;
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            if (statsBase == null) statsBase = Ga.me.defCharacter;
            _buffTimers = new MyDuo<BuffStats, float>();
            ResetFinalStats();
            value.onAllChildrenInitialized += () =>
            {
                int statsLength = System.Enum.GetNames(typeof(Stats)).Length;
                for (int i = 0; i < statsLength; i++)
                {
                    onStatChange?.Invoke(_statsFinal.GetKey(i), _statsFinal.GetValue(i));
                }
            };
            bodySizeEvent();
            return;
            
            void bodySizeEvent()
            {
                _dataBodySizeChange = new MyDuo<Stats, float>();//Stat += float * (Stat-100)
                _dataBodySizeChange.Add(Stats.DamPhysical, 0.5f);
                _dataBodySizeChange.Add(Stats.ResistPhysical, 0.5f);
                _dataBodySizeChange.Add(Stats.Dodge, -1f);
                _dataBodySizeChange.Add(Stats.MoveSpeed, -0.2f);
                _dataBodySizeChange.Add(Stats.AttackSpeed, -0.15f);
                _dataBodySizeChange.Add(Stats.CritChance, -1f);
                _dataBodySizeChange.Add(Stats.Size, 2f);
                _dataBodySizeChange.Add(Stats.KnockBack, 0.1f);
                _dataBodySizeChange.Add(Stats.Health, 0.5f);
                onStatChange += (Stats st, float val) =>
                {
                    switch (st)
                    {
                        case Stats.BodySize:
                            for (int i = 0; i < _buffStatsBodySizeChange.Length; i++)
                            {
                                CharacterInjectData(GenChange.Remove, _buffStatsBodySizeChange[i]);
                            }
                            _buffStatsBodySizeChange = new BuffStats[_dataBodySizeChange.Length()];
                            for (int i = 0; i < _dataBodySizeChange.Length(); i++)
                            {
                                float fl = _dataBodySizeChange.GetValue(i) * (val - 100);
                                _buffStatsBodySizeChange[i] = new BuffStats(_dataBodySizeChange.GetKey(i), Operation.Add, fl);
                                CharacterInjectData(GenChange.Add, _buffStatsBodySizeChange[i]);
                            }
                            break;
                    }
                };
            }
            }

    }
    Brain _br;
    public MyDuo<Stats, float> _statsFinal = new MyDuo<Stats, float>();
    MyDuo<Stats, float> _ovrStatsFinal = new MyDuo<Stats, float>(); //for BuffType.Set
    public MyDuo<BuffStats, float> _buffTimers = new MyDuo<BuffStats, float>();
    BuffStats[] _buffStatsBodySizeChange = System.Array.Empty<BuffStats>();
    MyDuo<Stats, float> _dataBodySizeChange = new MyDuo<Stats, float>();
    
    void Update()
    {
        for (int i = 0; i < _buffTimers.Length(); i++)
        {
            BuffStats buff = _buffTimers.GetKey(i);
            if (buff.permanent || float.IsPositiveInfinity(buff.DurationBase)) continue;
            float duration = _buffTimers.GetValue(i);
            if (duration > 0)
            {
                duration -= Time.deltaTime;
                _buffTimers.SetValue(i, duration);
                continue;
            }
            RemoveBuff(buff);
        }
    }


    #region GET STATS

    public int GetStat(Stats stat)
    {
        if (_ovrStatsFinal.HasKey(stat)) return (int)_ovrStatsFinal.GetValueByKey(stat);
        return (int)_statsFinal.GetValueByKey(stat);
    }

    public MyDuo<Element, float> GetDamage(Element element = Element.Physical, float multiplier = 1f, MyDuo<Element, float> extraDamage = null)
    {
        if (extraDamage == null) return new MyDuo<Element, float>(new Element[1] { element }, new float[1] { GetStat(StatByElement(element)) * multiplier });
        
        MyDuo<Element, float> damage = new MyDuo<Element, float>();
        damage.Add(element, (GetStat(StatByElement(element)) + ExtraDamageValue(element, extraDamage)) * multiplier);
        for (int i = 0; i < extraDamage.Length(); i++)
        {
            if (extraDamage.GetKey(i) == element) continue;
            damage.Add(extraDamage.GetKey(i), (GetStat(StatByElement(extraDamage.GetKey(i))) + extraDamage.GetValue(i)) * multiplier);
        }

        return damage;
    }
    public MyDuo<Element, float> GetDamage(Element[] elements, float multiplier = 1f, MyDuo<Element, float> extraDamage = null)
    {
        MyDuo<Element, float> damage = new MyDuo<Element, float>();
        foreach (Element el in elements)
        {
            damage.Add(el, (GetStat(StatByElement(el)) + ExtraDamageValue(el, extraDamage)) * multiplier);
        }
        
        return damage;
    }

    public static Stats StatByElement(Element element, bool isDamage = true)
    {
        switch (element)
        {
            case Element.Fire:
                return isDamage ? Stats.DamFire : Stats.ResistFire;
            case Element.Ice:
                return isDamage ? Stats.DamIce : Stats.ResistIce;
            case Element.Electricity:
                return isDamage ? Stats.DamElectricity : Stats.ResistElectricity;
            case Element.Poison:
                return isDamage ? Stats.DamPoison : Stats.ResistPoison;
            case Element.Magic:
                return isDamage ? Stats.DamMagic : Stats.ResistMagic;
            default:
                return isDamage ? Stats.DamPhysical : Stats.ResistPhysical;
        }
    }
    float ExtraDamageValue(Element el, MyDuo<Element, float> extraDamage)
    {
        if (extraDamage != null && extraDamage.TryGetValueByKey(el, out float val)) return val;
        return 0f;
    }
    #endregion

    
    public void CharacterInjectData(GenChange change, BuffStats buffStats)
    {
        if (buffStats is null) return;
        switch (change)
        {
            case GenChange.Add:
                if (buffStats.operation == Operation.Add && Mathf.Approximately(buffStats.value, 0f))
                {
                    return;
                }
                Stats stat = buffStats.stat;
                int previousValueDebug = GetStat(stat);
                float finalValue = buffStats.value;
                switch (buffStats.operation)
                {
                    case Operation.Add:
                        finalValue += _statsFinal.GetValueByKey(stat);
                        _statsFinal.SetValueByKey(stat, finalValue);
                        break;
                    case Operation.Set:
                        if (_ovrStatsFinal.HasKey(stat)) _ovrStatsFinal.SetValueByKey(stat, finalValue);
                        else _ovrStatsFinal.Add(stat, finalValue);
                        break;
                }
                onStatChange?.Invoke(buffStats.stat, finalValue);
                _buffTimers.Add(buffStats, buffStats.DurationBase + buffStats.DurationExtra);
               // if (Br.debug) print($"{stat} changed from {previousValueDebug} to {GetStat(stat)}");
                break;
            case GenChange.Remove:
                RemoveBuff(buffStats);
                break;
        }
    }

    void RemoveBuff(BuffStats buffToRemove)
    {
        if (!_buffTimers.HasKey(buffToRemove)) return;
        switch (buffToRemove.operation)
        {
            case Operation.Add:
                float valAdded = _statsFinal.GetValueByKey(buffToRemove.stat) - buffToRemove.value;
                _statsFinal.SetValueByKey(buffToRemove.stat, valAdded);
                break;
            case Operation.Set:
                if (!_ovrStatsFinal.HasKey(buffToRemove.stat)) return;  
                _ovrStatsFinal.RemoveByKey(buffToRemove.stat);
                break;
        }
        onStatChange?.Invoke(buffToRemove.stat, GetStat(buffToRemove.stat));
        _buffTimers.RemoveByKey(buffToRemove);
        //to mitigate problem of float precision (baseStats are integers, while finalStats are floats)
        if (_buffTimers.Length() == 0) ResetFinalStats(); 

    }
    void ResetFinalStats()
    {
        _statsFinal = new MyDuo<Stats, float>();
        foreach (KeyValuePair<Stats, int> item in statsBase.baseStats)
        {
            _statsFinal.Add(item.Key, item.Value);
        }
    }
    public int ProjectileNum(SoSkill skill = null)
    {
        int num = 0;
        characterPart();
        skillPart();
        num = Mathf.Clamp(num, 1, 10);
        return num;

        void characterPart()
        {
            num += GetStat(Stats.Projectiles);
        }
        void skillPart()
        {
            if (skill is null) return;
            if (skill.passData.stats is null) return;
            foreach (BuffStats item in skill.passData.stats)
            {
                if (item.stat != Stats.Projectiles) continue;
                num += (int)item.value;
            }
        }
    }
    public void ModifySpellStats(SpellMain spell,  PassData passData = null)
    {
        float size = 0f;
        float sizeBase = spell.GetBaseValue(Stats.Size);
        OpSpellData sizeOp = spell.GetOperation(Stats.Size);
        float duration = 0f;
        float durationBase = spell.GetBaseValue(Stats.Duration);
        OpSpellData durationOp = spell.GetOperation(Stats.Duration);
        ProjectileTransporter pt = spell.transporter as ProjectileTransporter;
        bool isBullet = pt is not null && pt.projectileType == ProjectileTransporter.ProjType.Bullet;
        int pierce = 0;
        int ricochet = 0;
        int bounce = 0;

        characterPart();
        statsPart();
        effectPart();
        total();
        return;

        void characterPart()
        {
            size += GetStat(Stats.Size);
            duration += GetStat(Stats.Duration);
            if (!isBullet) return;
            pierce += GetStat(Stats.Piercing);
            ricochet += GetStat(Stats.Ricochet);
            bounce += GetStat(Stats.Bounce);
        }
        void statsPart()
        {
            if (passData?.stats is null) return;
            foreach (BuffStats item in passData.stats)
            {
                if (durationOp != OpSpellData.None) item.DurationExtra = GetStat(Stats.Duration);
                switch (item.stat)
                {
                    case Stats.Size:
                        size += item.value;
                        break;
                    case Stats.Duration:
                        duration += item.value;
                        break;
                    case Stats.Piercing:
                        if (isBullet) pierce += (int)item.value;
                        break;
                    case Stats.Ricochet:
                        if (isBullet) ricochet += (int)item.value;
                        break;
                    case Stats.Bounce:
                        if (isBullet) bounce += (int)item.value;
                        break;
                }
            }
        }
        void effectPart()
        {
            if (passData?.effects is null) return;
            foreach (BuffEffects item in passData.effects)
            {
                if (durationOp != OpSpellData.None) item.DurationExtra = GetStat(Stats.Duration);
            }
        }
        void total()
        {
            switch (sizeOp)
            {
                case OpSpellData.Add:
                    spell.areaOfEffect += size;
                    spell.SetFinalValue(Stats.Size, sizeBase + size);
                    break;
                case OpSpellData.Multiply:
                    spell.areaOfEffect *= size;
                    spell.SetFinalValue(Stats.Size, sizeBase * size);
                    break;
            }
            switch (durationOp)
            {
                case OpSpellData.Add:
                    spell.lifeTime += duration;
                    spell.SetFinalValue(Stats.Duration, durationBase + duration);
                    break;
                case OpSpellData.Multiply:
                    spell.lifeTime *= duration;
                    spell.SetFinalValue(Stats.Duration, durationBase * duration);
                    break;
            }
            
            if (!isBullet) return;
            spell.transporter.pierce += pierce;
            spell.transporter.ricochet += ricochet;
            spell.transporter.bounce += bounce;
        }
    }
    // public void ModifySpellStats(SpellMain spell,  PassData passData = null)
    // {
    //     float size = 0f;
    //     float duration = 0f;
    //     ProjectileTransporter pt = spell.transporter as ProjectileTransporter;
    //     bool isBullet = pt is not null && pt.projectileType == ProjectileTransporter.ProjType.Bullet;
    //     int pierce = 0;
    //     int ricochet = 0;
    //     int bounce = 0;
    //
    //     characterPart();
    //     statsPart();
    //     effectPart();
    //     total();
    //     return;
    //
    //     void characterPart()
    //     {
    //         size += GetStat(Stats.Size);
    //         duration += GetStat(Stats.Duration);
    //         if (!isBullet) return;
    //         pierce += GetStat(Stats.Piercing);
    //         ricochet += GetStat(Stats.Ricochet);
    //         bounce += GetStat(Stats.Bounce);
    //     }
    //     void statsPart()
    //     {
    //         if (passData?.stats is null) return;
    //         foreach (BuffStats item in passData.stats)
    //         {
    //             if (spell.statsInfluencing.GetValueByKey(Stats.Duration)) item.DurationExtra = GetStat(Stats.Duration);
    //             switch (item.stat)
    //             {
    //                 case Stats.Size:
    //                     size += item.value;
    //                     break;
    //                 case Stats.Duration:
    //                     duration += item.value;
    //                     break;
    //                 case Stats.Piercing:
    //                     if (isBullet) pierce += (int)item.value;
    //                     break;
    //                 case Stats.Ricochet:
    //                     if (isBullet) ricochet += (int)item.value;
    //                     break;
    //                 case Stats.Bounce:
    //                     if (isBullet) bounce += (int)item.value;
    //                     break;
    //             }
    //         }
    //     }
    //     void effectPart()
    //     {
    //         if (passData?.effects is null) return;
    //         foreach (BuffEffects item in passData.effects)
    //         {
    //             if (spell.statsInfluencing.GetValueByKey(Stats.Duration))
    //             {
    //                 item.DurationExtra = GetStat(Stats.Duration);
    //             }
    //         }
    //     }
    //     void total()
    //     {
    //         if (spell.statsInfluencing.GetValueByKey(Stats.Size)) spell.areaOfEffect += size;
    //         if (spell.statsInfluencing.GetValueByKey(Stats.Duration)) spell.lifeTime += duration;
    //         if (!isBullet) return;
    //         spell.transporter.pierce += pierce;
    //         spell.transporter.ricochet += ricochet;
    //         spell.transporter.bounce += bounce;
    //     }
    // }

    


}


