using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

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
            _playerCombat = GetComponent<PlayerCombat>();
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
    PlayerCombat _playerCombat;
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
    SoSkill _skillFlashFoot;
    BuffStats _buffFlashFoot;
    SoSkill _skillOpeningVolley;
    SoSkill _skillDesperateFocus;
    BuffStats[] _buffsDesperateFocus = new BuffStats[2];
    SoSkill _skillThrillOfHunt;
    SoSkill _skillSlipstream;
    BuffStats _buffSlipstream;
    bool _canSlipstream;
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

    void Update()
    {
        slipStream();
        return;
        
        void slipStream()
        {
            if (_skillSlipstream is null) return;
            if (Br.loco.IsMoving)
            {
                if (!_canSlipstream) Br.character.CharacterInjectData(GenChange.Add, _buffSlipstream);
                _canSlipstream = true;
            }
            else
            {
                if (_canSlipstream) Br.character.CharacterInjectData(GenChange.Remove, _buffSlipstream);
                _canSlipstream = false;
            }
        }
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
            case SkillId.ChargeElectricity:
                _chargePair.SetValueByKey(Charge.Electricity, newSkill);
                break;
            case SkillId.ChargeMagic:
                _chargePair.SetValueByKey(Charge.Magic, newSkill);
                break;
            case SkillId.ChargeExplode:
                _chargePair.SetValueByKey(Charge.Explosion, newSkill);
                break;
            case SkillId.ChargeHail:
                _chargePair.SetValueByKey(Charge.Hail, newSkill);
                break;
            case SkillId.ChargeRoot:
                _chargePair.SetValueByKey(Charge.Root, newSkill);
                break;
            case SkillId.ChargeSplit:
                _chargePair.SetValueByKey(Charge.Split, newSkill);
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
            case SkillId.FlashFoot:
                _skillFlashFoot = newSkill;
                if (_buffFlashFoot is not null) Br.character.CharacterInjectData(GenChange.Remove, _buffFlashFoot);
                _buffFlashFoot = _skillFlashFoot.passData.stats[0];
                break;
            case SkillId.OpeningVolley:
                _skillOpeningVolley = newSkill;
                break;
            case SkillId.DesperateFocus:
                _skillDesperateFocus = newSkill;
                break;
            case SkillId.ThrillOfHunt:
                _skillThrillOfHunt = newSkill;
                for (int i = 0; i < 2; i++)
                {
                    Br.character.CharacterInjectData(GenChange.Remove, _skillThrillOfHunt.passData.stats[i]);
                }
                break;
            case SkillId.Slipstream:
                _skillSlipstream = newSkill;
                Br.character.CharacterInjectData(GenChange.Remove, _buffSlipstream);
                _buffSlipstream = _skillSlipstream.passData.stats[0];
                break;
            case SkillId.EvasiveRoll: //ultimate 1
            case SkillId.SpiritFalcon: //ultimate 2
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
                    SpellMain spell = SpellMain.Sp(_skillVanishInSmoke.spell, Br);
                    Br.character.ModifySpellStats(spell, _skillVanishInSmoke.passData);
                    PassData passData = new PassData()
                    {
                        hasEffect = true,
                        effects = _skillVanishInSmoke.passData.effects,
                    };
                    spell.transporter.target = Br.myTransform;
                    spell.InitializeMe(Br, passData);
                    Br.myTransform.position = Utils.GetRandomPositionOnMap(Ga.me.levelManager.spawnArea);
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
                thrillOfHunt();
                void thrillOfHunt()
                {
                    if (_skillThrillOfHunt is null) return;
                    for (int i = 0; i < 2; i++)
                    {
                        Br.character.CharacterInjectData(GenChange.Remove, _skillThrillOfHunt.passData.stats[i]);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        Br.character.CharacterInjectData(GenChange.Add, _skillThrillOfHunt.passData.stats[i]);
                    }
                }
                break;
            case CombatEvent.Dodge:
                break;
            case CombatEvent.CriticalHit:
                flashFoot();
                void flashFoot()
                {
                    if (_skillFlashFoot is null) return;
                    Br.character.CharacterInjectData(GenChange.Remove, _buffFlashFoot);
                    Br.character.CharacterInjectData(GenChange.Add, _buffFlashFoot);
                }
                break;
        }
    }
    
    //archers Ultimate (Evasion Roll) is not triggered by animation event
    void CallEv_OnUltimateActivated()
    {
        switch (Br.skills.myUltimate.skillId)
        {
            case SkillId.EvasiveRoll:
                evasiveRoll();
                void evasiveRoll()
                {
                    if (_rollCoroutine != null) StopCoroutine(_rollCoroutine);
                    _rollCoroutine = StartCoroutine(rollCoroutine());
                    return;
        
                    IEnumerator rollCoroutine()
                    {
                        if (!Br.loco.CanChangeMoveOverride(MoveOverrideType.Dash)) yield break;
                        Br.character.CharacterInjectData(GenChange.Add, Br.skills.myUltimate.passData.stats[0]);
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
                        psRoll.Stop();
                        Br.loco.CanChangeMoveOverride(MoveOverrideType.None);
                    }
                }
                break;
            case SkillId.SpiritFalcon:
                _playerLoco.Alert = Alertness.IgnoreAnimConstraint;
                break;
        }

    }
    public void AnimEv_UltimateCallback(int num = 0)
    {
        switch (Br.skills.myUltimate.skillId)
        {
            case SkillId.SpiritFalcon:
                _playerCombat.psCast.Play();
                Vector3 randomDirection = Utils.MakeV3(Random.onUnitCircle);
                PassData passData = new PassData()
                {
                    moveOverride = MoveOverrideType.ConstantDirectional,
                    moveOvrPower = Mathf.Max(3, Br.character.GetStat(Stats.KnockBack)),
                    moveOvrVector = randomDirection
                };
                SpellMain spell = SpellMain.Sp(Br.skills.myUltimate.spell, Br.myTransform.position, Quaternion.LookRotation(randomDirection));
                spell.transporter.target = Br.myTransform;
                spell.lifeTime = Br.skills.myUltimate.valueGeneric;
                spell.InitializeMe(Br, passData, () =>
                {
                    foreach (Brain validTarget in Ga.me.team.ValidTargets(Faction.GoodGuys))
                    {
                        validTarget.loco.InjectData(MoveOverrideType.None, int.MaxValue, Vector3.zero);
                    }
                });
                StartCoroutine(delay());
                IEnumerator delay()
                {
                    yield return Ga.me.wait05;
                    _playerLoco.Alert = Alertness.Fighting;
                }
                break;
        }
    }
    public void AnimEv_AttackCallback(int num = 0)
    {
        //defines charges in this shot, while '_chargePair' defines all charges player has
        HashSet<Charge> chargesThisShot = new HashSet<Charge>(); 
        //damage and proc chance are calculated beforehand, other effects on hit
        MyDuo<Element, float> extraDamage = new MyDuo<Element, float>();
        
        SoSkill skillRoot = _chargePair.GetValueByKey(Charge.Root); //this must trigger first, because rooted enemies can't be knockbacked. If it doesn't then HashSet should be replaced with a List.  
        if (skillRoot is not null && Random.value < skillRoot.valueGeneric)
        {
            chargesThisShot.Add(Charge.Root);
        }
        SoSkill skillFire = _chargePair.GetValueByKey(Charge.Fire);
        if (skillFire is not null && Random.value < skillFire.valueGeneric)
        {
            extraDamage.AddRange(skillFire.passData.damagePair);
            chargesThisShot.Add(Charge.Fire);
        }
        SoSkill skillIce = _chargePair.GetValueByKey(Charge.Ice);
        if (skillIce is not null && Random.value < skillIce.valueGeneric)
        {
            extraDamage.AddRange(skillIce.passData.damagePair);
            chargesThisShot.Add(Charge.Ice);
        }
        SoSkill skillElectricity = _chargePair.GetValueByKey(Charge.Electricity);
        if (skillElectricity is not null && Random.value < skillElectricity.valueGeneric)
        {
            extraDamage.AddRange(skillElectricity.passData.damagePair);
            chargesThisShot.Add(Charge.Electricity);
        }
        SoSkill skillMagic = _chargePair.GetValueByKey(Charge.Magic);
        if (skillMagic is not null && Random.value < skillMagic.valueGeneric)
        {
            extraDamage.AddRange(skillMagic.passData.damagePair);
            chargesThisShot.Add(Charge.Magic);
        }
        SoSkill skillExplode = _chargePair.GetValueByKey(Charge.Explosion);
        if (skillExplode is not null && Random.value < skillExplode.valueGeneric)
        {
            //extraDamage.AddRange(skillExplode.passData.damagePair);
            chargesThisShot.Add(Charge.Explosion);
        }
        SoSkill skillHail = _chargePair.GetValueByKey(Charge.Hail);
        if (skillHail is not null && Random.value < skillHail.valueGeneric)
        {
            chargesThisShot.Add(Charge.Hail);
        }
        SoSkill skillSplit = _chargePair.GetValueByKey(Charge.Split);
        if (skillSplit is not null && Random.value < skillSplit.valueGeneric)
        {
            chargesThisShot.Add(Charge.Split);
        }

        MyDuo<PassData.Misc, float> pairMisc = new MyDuo<PassData.Misc, float>();
        pairMisc.Add(PassData.Misc.ArcherPointBlankModifier, 1.5f);
        pairMisc.Add(PassData.Misc.ArcherPointBlankRange, _skillPointBlankShot is null ? 0f : _skillPointBlankShot.valueGeneric + Br.character.GetStat(Stats.Size) * 0.01f);
        if (_skillBore is not null) pairMisc.Add(PassData.Misc.ArcherBorePierceCount, _skillBore.level + 1);
        if (_skillOpeningVolley is not null) pairMisc.Add(PassData.Misc.ArcherOpeningVolley, 1);
        PassData pdBase = new PassData()
        {
            hasDamage = true,
            damagePair = Br.character.GetDamage(Element.Physical, 1f, extraDamage),
            pairMisc = pairMisc,
            hasEffect = _skillHeadshot is not null,
            effects = _skillHeadshot is null ? null : _skillHeadshot.passData.effects
        };
        
        SpellMain arrowSpell = SpellMain.Sp(Br.skills.myBasic.spell, Br, true);
        arrowSpell.myTransform.position = Utils.LevelV3(spawnPoint.position);
        arrowSpell.visual.SetSpawnHeight(spawnPoint.position.y);
        arrowSpell.visual.GetComponent<ArcherCharges>().InitializeMe(chargesThisShot);
        Br.character.ModifySpellStats(arrowSpell);
        arrowSpell.onBrainHit += (Brain brainHit) =>
        {
            if (chargesThisShot is null || chargesThisShot.Count == 0) return;
            foreach (Charge item in chargesThisShot)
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
                            SpellMain spell = SpellMain.Sp(skillFire.spell, arrowSpell.myTransform.position);
                            Br.character.ModifySpellStats(spell, skillFire.passData);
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
                            SpellMain spell = SpellMain.Sp(skillIce.spell, arrowSpell.myTransform.position);
                            Br.character.ModifySpellStats(spell, skillIce.passData);
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case Charge.Electricity:
                        electricity();
                        void electricity()
                        {
                            PassData passData = new PassData()
                            {
                                hasEffect = true,
                                effects = skillElectricity.passData.effects
                            };
                            SpellMain spell = SpellMain.Sp(skillElectricity.spell, arrowSpell.myTransform.position);
                            Br.character.ModifySpellStats(spell, skillElectricity.passData);
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case Charge.Magic:
                        magic();
                        void magic()
                        {
                            PassData passData = new PassData()
                            {
                                hasEffect = true,
                                effects = skillMagic.passData.effects
                            };
                            SpellMain spell = SpellMain.Sp(skillMagic.spell, arrowSpell.myTransform.position);
                            Br.character.ModifySpellStats(spell, skillMagic.passData);
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case Charge.Explosion:
                        explosion();
                        void explosion()
                        {
                            PassData passData = new PassData()
                            {
                                moveOverride = MoveOverrideType.KnockBack,
                                moveOvrPower = skillExplode.passData.moveOvrPower,
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(Element.Physical, 1f, skillExplode.passData.damagePair),
                            };
                            SpellMain spell = SpellMain.Sp(skillExplode.spell, arrowSpell.myTransform.position);
                            spell.visual.SetSpawnHeight(1.5f);
                            Br.character.ModifySpellStats(spell, skillExplode.passData);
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
                            SpellMain spell = SpellMain.Sp(skillHail.spell, arrowSpell.myTransform.position);
                            Br.character.ModifySpellStats(spell);
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case Charge.Root:
                        root();
                        void root()
                        {
                            PassData passData = new PassData()
                            {
                                hasStats = true,
                                stats = skillRoot.passData.stats
                            };
                            SpellMain spell = SpellMain.Sp(skillRoot.spell, arrowSpell.myTransform.position);
                            Br.character.ModifySpellStats(spell);
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case Charge.Split:
                        split();
                        void split()
                        {
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(new Element[2] { Element.Physical, Element.Magic }, 0.5f)
                            };
                            int splitNum = Br.character.ProjectileNum(skillSplit);
                            for (int i = 0; i < splitNum; i++)
                            {
                                SpellMain spell = SpellMain.Sp(skillSplit.spell, arrowSpell.myTransform.position, Quaternion.Euler(0, Random.Range(0f, 360f), 0f));
                                if (brainHit != null)
                                {
                                    Physics.IgnoreCollision(brainHit.myCollider, spell.mySphereCollider);
                                    Physics.IgnoreCollision(brainHit.myCollider, spell.myCapsuleCollider);
                                }
                                spell.InitializeMe(Br, passData);
                            }
                        }
                        break;
                }
            }
        };
        arrowSpell.InitializeMe(Br, pdBase);
    }

    public void HealthMonitor(float currentHealthPercentage)
    {
        desperateFocus();
        return;
        
        void desperateFocus()
        {
            if (_skillDesperateFocus is null) return;
            for (int i = 0; i < 2; i++)
            {
               Br.character.CharacterInjectData(GenChange.Remove, _buffsDesperateFocus[i]);
            }
            int missingHealth = Br.character.GetStat(Stats.Health) - (int)Br.health.HealthCurrent;
            if (missingHealth <= 0) return;
            if (missingHealth > _skillDesperateFocus.valueGeneric) missingHealth = (int)_skillDesperateFocus.valueGeneric;
            _buffsDesperateFocus = new BuffStats[2]
            {
                new BuffStats(Stats.CritMod, BuffType.Added, missingHealth),
                new BuffStats(Stats.MoveSpeed, BuffType.Added, missingHealth)
            };
            for (int i = 0; i < 2; i++)
            {
                Br.character.CharacterInjectData(GenChange.Add, _buffsDesperateFocus[i]);
            }
        }
    }
}


     #region OLD
    // // Shoot_Old();
    // // if (followUp > 0) StartCoroutine(ShootFollowUp());
    // IEnumerator ShootFollowUp()
    // {
    //     for (int i = 0; i < followUp; i++)
    //     {
    //         yield return Ga.me.wait01;
    //         Shoot_Old();
    //     }
    // }
    // void Shoot_Old()
    // {
    //     if (front)
    //     {
    //         spawnProjectile(0f);
    //     }
    //     if (back)
    //     {
    //         spawnProjectile(180f);
    //     }
    //     if (diagonal)
    //     {
    //         for (int i = 0; i < 2; i++)
    //         {
    //             spawnProjectile(45 * (i * 2 - 1));
    //         }
    //     }
    //     if (side)
    //     {
    //         for (int i = 0; i < 2; i++)
    //         {
    //             spawnProjectile(90 * (i * 2 - 1));
    //         }
    //     }
    //     
    //     Vector3 fw = Br.myTransform.forward;
    //     float angle = Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg;
    //     spawnProjectile(angle);
    //     
    //     void spawnProjectile(float rotation)
    //     {
    //         Vector3 rot = rotation * Vector3.up;
    //         PassData container = new PassData()
    //         {
    //             hasDamage = true,
    //             damagePair = Br.character.GetDamage(new Element[2] { Element.Physical , Element.Electricity})
    //         };
    //         int projectile = (int)Br.character.GetStat(Stats.Projectiles);
    //         for (int i = 0; i < projectile; i++)
    //         {
    //             float xOffset = i * CONST_HorGapBetweenProjectiles;
    //             SpellMain sp = SpellMain.Sp(Br.skills.myBasic.spell, Br);
    //             sp.visual.SetSpawnHeight(spawnPoint.position.y);
    //             sp.myTransform.Rotate(rot);
    //             sp.myTransform.Translate(xOffset * Vector3.right, Space.Self);
    //             float width = projectile * CONST_HorGapBetweenProjectiles;
    //             sp.myTransform.Translate((width - CONST_HorGapBetweenProjectiles) * 0.5f * Vector3.left, Space.Self);
    //             sp.InitializeMe(Br, container);
    //         }
    //     }
    // }
     #endregion
    

