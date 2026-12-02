using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

public class Archer : MonoBehaviour
{
    public enum Charge
    {
        Fire,
        Ice,
        Electricity,
        Magic,
        Explosion,
        Split,
        Hail,
        Root
    }
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            Br.skills.onSkillIncrease += SkillIncreaseCallback;
            _chargePair = new MyDuo<Charge, SoSkill>();
            int length = System.Enum.GetNames(typeof(Charge)).Length;
            for (int i = 0; i < length; i++)
            {
                _chargePair.Add((Charge)i,  null);
            }
            _playerLoco = value.loco.GetComponent<PlayerLoco>();
        }
    }
    Brain _br;

    [SerializeField] Transform spawnPoint;
    [SerializeField] bool front;
    [SerializeField] bool diagonal, side, back;
    [SerializeField][Range(0, 3)] int followUp;
    const float CONST_HorGapBetweenProjectiles = 0.3f;
    Coroutine _rollCoroutine;
    [SerializeField] ParticleSystem psRoll;
    PlayerLoco _playerLoco;
    #region DATA
    MyDuo<Charge, SoSkill> _chargePair;
    SoSkill _skillHeadshot;
    SoSkill _skillVanishInSmoke;
    bool _canVanishInSmoke;
    SoSkill _skillTempo;
    BuffStats _buffTempo = new BuffStats(Stats.AttackSpeed, BuffType.Added, 2f);
    List<BuffStats> _allBuffsTempo = new List<BuffStats>();
    int _maxTempoStacks;
    SoSkill _skillBore;
    SoSkill _skillPointBlankShot;
    #endregion

    void OnEnable()
    {
        Ga.OnUltimateActivated += CallEv_OnUltimateActivated;
    }
    void OnDisable()
    {
        Ga.OnUltimateActivated -= CallEv_OnUltimateActivated;
        Br.skills.onSkillIncrease -= SkillIncreaseCallback;
    }

    void SkillIncreaseCallback(SoSkill newSkill)
    {
        switch (newSkill.skillId)
        {
            case SkillId.ChargeFire:
                _chargePair.SetValueByKey(Charge.Fire, newSkill);
                break;
            case SkillId.ChargeIce:
                _chargePair.SetValueByKey(Charge.Ice, newSkill);
                break;
            case SkillId.ChargeExplode:
                _chargePair.SetValueByKey(Charge.Explosion, newSkill);
                break;
            case SkillId.ChargeHail:
                _chargePair.SetValueByKey(Charge.Hail, newSkill);
                break;
            case SkillId.Headshot:
                _skillHeadshot = newSkill;
                break;
            case SkillId.VanishInSmoke:
                _skillVanishInSmoke = newSkill;
                _canVanishInSmoke = true;
                break;
            case SkillId.Tempo:
                _skillTempo = newSkill;
                _maxTempoStacks = (int)(_skillTempo.valueGeneric * 0.5f);
                break;
            case SkillId.Bore:
                _skillBore = newSkill;
                break;
            case SkillId.PointBlankShot:
                _skillPointBlankShot = newSkill;
                break;
            case SkillId.EvasiveRoll: //ultimate 1
                Br.skills.myUltimate = newSkill;
                Ga.me.uiManager.ultimateUi.SetMeUp(newSkill.cooldownTime);
                break;

        }
    }
    public void CombatEventCallback(CombatEvent combatEvent, Brain otherBrain = null, SpellMain.Specialty specialty = SpellMain.Specialty.General)
    {
        switch (combatEvent)
        {
            case CombatEvent.Strike:
                break;
            case CombatEvent.Hit:
                tempoHit();
                void tempoHit()
                {
                    if (_skillTempo is null) return;  
                    if (_allBuffsTempo.Count >= _maxTempoStacks) return;
                    Br.character.CharacterInjectData(GenChange.Add, _buffTempo);
                    _allBuffsTempo.Add(_buffTempo);
                }
                break;
            case CombatEvent.Miss:
                tempoMiss();
                void tempoMiss()
                {
                    if (_skillTempo is null) return;
                    for (int i = 0; i < _allBuffsTempo.Count; i++)
                    {
                        Br.character.CharacterInjectData(GenChange.Remove, _allBuffsTempo[i]);
                    }
                    _allBuffsTempo.Clear();
                }
                break;
            case CombatEvent.BeginGetHit:
                break;
            case CombatEvent.GetHit:
                break;
            case CombatEvent.EndGetHit:
                vanishInSmoke();
                void vanishInSmoke()
                {
                    if (_skillVanishInSmoke is null) return;
                    if (!_canVanishInSmoke) return;
                    float duration = 3f + (Br.character.GetStat(Stats.Duration) * 0.01f);
                    BuffEffects buff = new BuffEffects(Status.Effect.Invisible, 0, duration);
                    Br.status.StatusInjectData(GenChange.Add, buff);
                    SpellMain spell = SpellMain.Sp(_skillVanishInSmoke.spell, Br);
                    spell.InitializeMe(Br);
                    Br.myTransform.position = Utils.GetRandomPosition(Ga.me.levelManager.spawnArea);
                    Combat.OnForceTargetSearch?.Invoke();
                    StartCoroutine(cooldown());
                    return;
                    IEnumerator cooldown()
                    {
                        _canVanishInSmoke = false;
                        yield return Utils.GetWait(_skillVanishInSmoke.cooldownTime);
                        _canVanishInSmoke = true;
                    }
                }
                break;
            case CombatEvent.Block:
                break;
            case CombatEvent.Kill:
                break;
            case CombatEvent.Dodge:
                break;
        }
    }
    
    //archers Ultimate (Evasion Roll) is not triggered by animation event
    void CallEv_OnUltimateActivated()
    {
        if (_rollCoroutine != null) StopCoroutine(_rollCoroutine);
        _rollCoroutine = StartCoroutine(rollCoroutine());
        return;
        
        IEnumerator rollCoroutine()
        {
            Br.character.CharacterInjectData(GenChange.Add, Br.skills.myUltimate.passData.stats[0]);
            Br.loco.OvrMotion = true;
            Br.loco.OvrOrientation = true;
            Br.loco.Roll();
            psRoll.Play();
            Vector3 dir = _playerLoco.effJoystickValue == Vector2.zero ? Br.myTransform.forward : Utils.MakeV3(_playerLoco.effJoystickValue);
            dir.Normalize();
            float duration = 0.3f;
            while (duration > 0)
            {
                duration -= Time.deltaTime;
                Br.agent.velocity = 20f * dir;
                yield return Ga.me.waitEndFrame;
            }
            Br.loco.OvrMotion = false;
            Br.loco.OvrOrientation = false;
            psRoll.Stop();
        }

    }
    public void AnimEv_AttackCallback(int num = 0)
    {
        //defines charges in this shot, while '_chargePair' defines all charges player has
        HashSet<Charge> chargesThisShot = new HashSet<Charge>(); 
        //damage and proc chance are calculated beforehand, other effects on hit
        MyDuo<Element, float> extraDamage = new MyDuo<Element, float>();
        
        SoSkill skillFire = _chargePair.GetValueByKey(Charge.Fire);
        if (skillFire != null && Random.value < skillFire.valueGeneric)
        {
            extraDamage.AddRange(skillFire.passData.damagePair);
            chargesThisShot.Add(Charge.Fire);
        }
        SoSkill skillIce = _chargePair.GetValueByKey(Charge.Ice);
        if (skillIce != null && Random.value < skillIce.valueGeneric)
        {
            extraDamage.AddRange(skillIce.passData.damagePair);
            chargesThisShot.Add(Charge.Ice);
        }
        SoSkill skillExplode = _chargePair.GetValueByKey(Charge.Explosion);
        if (skillExplode != null && Random.value < skillExplode.valueGeneric)
        {
            extraDamage.AddRange(skillExplode.passData.damagePair);
            chargesThisShot.Add(Charge.Explosion);
        }
        SoSkill skillHail = _chargePair.GetValueByKey(Charge.Hail);
        if (skillHail != null && Random.value < skillHail.valueGeneric)
        {
            chargesThisShot.Add(Charge.Hail);
        }

        bool crit = Random.value < Br.character.GetStat(Stats.CritChance) * 0.01f;
        PassData pdBase = new PassData()
        {
            hasDamage = true,
            damagePair = Br.character.GetDamage(Element.Physical, 1f, extraDamage),
            isCritical = crit,
            hasPointBlank = _skillPointBlankShot is not null,
            pointBlankModifier = 1.5f,
            pointBlankRange = _skillPointBlankShot is null ? 0f : _skillPointBlankShot.valueGeneric + Br.character.GetStat(Stats.Size) * 0.01f,
            hasEffect = _skillHeadshot is not null,
            effects = _skillHeadshot is null ? null : _skillHeadshot.passData.effects
        };
        SpellMain sp = SpellMain.Sp(Br.skills.myBasic.spell, Br, true);
        sp.myTransform.position = Utils.LevelV3(spawnPoint.position);
        sp.visual.SetSpawnHeight(spawnPoint.position.y);
        sp.visual.GetComponent<ArcherCharges>().InitializeMe(chargesThisShot);
        sp.transporter.pierce = Br.character.GetStat(Stats.Piercing);
        if (crit && _skillBore is not null) sp.transporter.pierce += _skillBore.level + 1;
        sp.transporter.ricochet = Br.character.GetStat(Stats.Ricochet);
        sp.transporter.bounce = Br.character.GetStat(Stats.Bounce);
        sp.InitializeMe(Br, pdBase, () =>  onAfterSpell(chargesThisShot));
        return;

        void onAfterSpell(HashSet<Charge> charges)
        {
            if (charges is null || charges.Count == 0) return;
            foreach (Charge item in charges)
            {
                switch (item)
                {
                    case Charge.Fire:
                        fire();
                        void fire()
                        {
                            PassData passData = new PassData()
                            {
                                hasEffect = true,
                                effects = skillFire.passData.effects
                            };
                            SpellMain spell = SpellMain.Sp(skillFire.spell, Br);
                            spell.myTransform.position = sp.myTransform.position;
                            spell.areaOfEffect = skillFire.passData.stats[0].value;
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case Charge.Ice:
                        ice();
                        void ice()
                        {
                            PassData passData = new PassData()
                            {
                                hasEffect = true,
                                effects = skillIce.passData.effects
                            };
                            SpellMain spell = SpellMain.Sp(skillIce.spell, Br);
                            spell.myTransform.position = sp.myTransform.position;
                            spell.areaOfEffect = skillIce.passData.stats[0].value;
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case Charge.Explosion:
                        explosion();
                        void explosion()
                        {
                            PassData passData = new PassData()
                            {
                                hasKnockback = true,
                                knockbackPower = skillExplode.passData.knockbackPower,
                            };
                            SpellMain spell = SpellMain.Sp(skillExplode.spell, Br);
                            spell.myTransform.position = sp.myTransform.position;
                            spell.visual.SetSpawnHeight(1.5f);
                            spell.areaOfEffect = skillExplode.passData.stats[0].value;
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case Charge.Hail:
                        hail();
                        void hail()
                        {
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage()
                            };
                            SpellMain spell = SpellMain.Sp(skillHail.spell, Br);
                            spell.myTransform.position = sp.myTransform.position;
                            spell.InitializeMe(Br, passData);
                        }
                        break;

                }
            }
        }
    }

    #region OLD
    // Shoot_Old();
    // if (followUp > 0) StartCoroutine(ShootFollowUp());
    IEnumerator ShootFollowUp()
    {
        for (int i = 0; i < followUp; i++)
        {
            yield return Ga.me.wait01;
            Shoot_Old();
        }
    }
    void Shoot_Old()
    {
        if (front)
        {
            spawnProjectile(0f);
        }
        if (back)
        {
            spawnProjectile(180f);
        }
        if (diagonal)
        {
            for (int i = 0; i < 2; i++)
            {
                spawnProjectile(45 * (i * 2 - 1));
            }
        }
        if (side)
        {
            for (int i = 0; i < 2; i++)
            {
                spawnProjectile(90 * (i * 2 - 1));
            }
        }
        
        Vector3 fw = Br.myTransform.forward;
        float angle = Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg;
        spawnProjectile(angle);
        
        void spawnProjectile(float rotation)
        {
            Vector3 rot = rotation * Vector3.up;
            PassData container = new PassData()
            {
                hasDamage = true,
                damagePair = Br.character.GetDamage(new Element[2] { Element.Physical , Element.Electricity})
            };
            int projectile = (int)Br.character.GetStat(Stats.Projectiles);
            for (int i = 0; i < projectile; i++)
            {
                float xOffset = i * CONST_HorGapBetweenProjectiles;
                SpellMain sp = SpellMain.Sp(Br.skills.myBasic.spell, Br);
                sp.visual.SetSpawnHeight(spawnPoint.position.y);
                sp.myTransform.Rotate(rot);
                sp.myTransform.Translate(xOffset * Vector3.right, Space.Self);
                float width = projectile * CONST_HorGapBetweenProjectiles;
                sp.myTransform.Translate((width - CONST_HorGapBetweenProjectiles) * 0.5f * Vector3.left, Space.Self);
                sp.InitializeMe(Br, container);
            }
        }
    }
    #endregion

}
