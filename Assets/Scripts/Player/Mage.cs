using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public class Mage : MonoBehaviour, IIniBrain
{
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            _playerCombat = GetComponent<PlayerCombat>();
            value.skills.onSkillIncrease += SkillIncreaseCallback;
        }
    }
    Brain _br;
    [SerializeField] Transform spawnPoint;
    PlayerCombat _playerCombat;
    int _numOfProjectiles = 1;
    bool _isCasting; //debug. all attacks must finish before new animation event triggers a cast coroutine

    #region SKILLS
    SoSkill _skillPyromania;
    BuffStats[] _buffsPyromania = System.Array.Empty<BuffStats>();
    SoSkill _skillPermafrostSkin;
    BuffStats _buffPermafrostSkin;
    List<SoSkill> _activeSkills = new List<SoSkill>();
    SoSkill _skillArcaneShield;
    SpellMain _spellArcaneShield;
    bool _canArcaneShield;
    Coroutine  _coroutineArcaneShield;
    SpellMain _spellManaShield;
    SpellMain _spellBastionPulse;
    SpellMain _spellDragonsBreath;
    SoSkill _skillChillingTouch;
    HashSet<Brain> _chilledBrains;
    BuffStats[] _buffsChillingTouch;
    SoSkill _skillGlacialShield;
    SpellMain _spellGlacialShield;
    bool _canGlacialShield;
    Queue<SpellMain> _gravityWells = new Queue<SpellMain>();
    List<SpellMain> _spellsRiftOfReprisal = new List<SpellMain>();
    const int CONST_RiftOfReprisalMaxCount = 7;
    #endregion

    void OnEnable()
    {
        RunData.OnEffectChange += CallEvStatusEffects;
    }
    void OnDisable()
    {
        Br.skills.onSkillIncrease -= SkillIncreaseCallback;
        RunData.OnEffectChange -= CallEvStatusEffects;
    }
    void CallEvStatusEffects(Brain brain, Status.Effect effect, bool on)
    {
        if (brain.Faction != Faction.BadGuys) return;
        switch (effect)
        {
            case Status.Effect.Burning_dot:
                if (_skillPyromania is null) return;
                for (int i = 0; i < _buffsPyromania.Length; i++)
                {
                    Br.character.CharacterInjectData(GenChange.Remove, _buffsPyromania[i]);
                    if (!on) break;
                    _buffsPyromania[i] = new BuffStats(Character.StatByElement((Element)i), Operation.Add, _skillPyromania.valueGeneric * Ga.me.runData.enUnderEffect.GetValueByKey(effect));
                    Br.character.CharacterInjectData(GenChange.Add, _buffsPyromania[i]);
                }
                break;
            case Status.Effect.Frozen:
                if (_skillPermafrostSkin is null) return;
                Br.character.CharacterInjectData(GenChange.Remove, _buffPermafrostSkin);
                if (on)
                {
                    _buffPermafrostSkin = new BuffStats(Stats.ResistPhysical, Operation.Add, _skillPermafrostSkin.passData.stats[0].value * Ga.me.runData.enUnderEffect.GetValueByKey(effect));
                    Br.character.CharacterInjectData(GenChange.Add, _buffPermafrostSkin);
                }
                break;
        }
    }

    void SkillIncreaseCallback(SoSkill newSkill)
    {
        if (newSkill.skillType == SkillType.Active) _activeSkills.Add(newSkill);
        switch (newSkill.skillId)
        {
            case SkillId.ArcaneShield:
                if (_spellArcaneShield is not null) _spellArcaneShield.MyPhase = SpellMain.Phase.End;
                _skillArcaneShield = newSkill;
                _spellArcaneShield = SpellMain.Sp(_skillArcaneShield.spell, Br);
                _spellArcaneShield.transporter.target = Br.myTransform;
                _spellArcaneShield.InitializeMe(Br);
                _canArcaneShield = true;
                Br.status.StatusInjectData(GenChange.Add, _skillArcaneShield.passData.effects[0]);
                break;
            case SkillId.ManaShield:
                if (_spellManaShield is not null) _spellManaShield.MyPhase = SpellMain.Phase.End;
                Br.health.HealthInjectDataManaShield(newSkill.passData.manaShieldPoints);
                _spellManaShield = SpellMain.Sp(newSkill.spell, Br);
                _spellManaShield.transporter.target = Br.myTransform;
                _spellManaShield.InitializeMe(Br);
                break;
            case SkillId.BastionPulse:
                if (_spellBastionPulse is not  null) _spellBastionPulse.MyPhase = SpellMain.Phase.End;
                _spellBastionPulse = SpellMain.Sp(newSkill.spell, Br);
                _spellBastionPulse.transporter.target = Br.myTransform;
                _spellBastionPulse.pd = newSkill.passData;
                _spellBastionPulse.areaOfEffect += newSkill.passData.stats[0].value;
                _spellBastionPulse.InitializeMe(Br);
                break;
            case SkillId.DragonsBreath:
                if (_spellDragonsBreath is not null) _spellDragonsBreath.MyPhase = SpellMain.Phase.End;
                _spellDragonsBreath = SpellMain.Sp(newSkill.spell, Br);
                _spellDragonsBreath.transporter.target = Br.myTransform;
                _spellDragonsBreath.areaOfEffect += newSkill.passData.stats[0].value;
                PassData pd = new PassData()
                {
                    moveOverride = MoveOverrideType.KnockBack,
                    moveOvrPower = Br.character.GetStat(Stats.KnockBack) + newSkill.passData.moveOvrPower,
                    hasDamage = true,
                    damagePair = Br.character.GetDamage(Element.Fire, 0.1f, newSkill.passData.damagePair),
                    hasEffect = true,
                    effects = newSkill.passData.effects,
                };
                _spellDragonsBreath.InitializeMe(Br, pd);
                break;
            case SkillId.BlazeTrail:
                SpellGroup groupBlazeTrail = SpellGroup.Gr(newSkill.spellGroup, Br);
                PassData pdBlazeTrail = new PassData()
                {
                    hasDamage = true,
                    damagePair = Br.character.GetDamage(Element.Fire)
                };
                groupBlazeTrail.groupPassData = new SpellGroup.GroupPassData()
                {
                    setAreaOfEffect = true,
                    areaOfEffect = 1 + Br.character.GetStat(Stats.Size) * 0.1f,
                    setLifeTime = true,
                    lifeTime = newSkill.valueGeneric + Br.character.GetStat(Stats.Duration) * 0.1f,
                };
                groupBlazeTrail.mainPrefabPair.SetValue(0, pdBlazeTrail);
                groupBlazeTrail.InitializeMe(Br);
                break;
            case SkillId.Meltdown:
                Ga.me.runData.AddAllVulnerabilities(Status.Effect.Burning_dot, (int)newSkill.valueGeneric);
                break;
            case SkillId.Pyromania:
                for (int i = 0; i < _buffsPyromania.Length; i++)
                {
                    Br.character.CharacterInjectData(GenChange.Remove, _buffsPyromania[i]);
                }
                _buffsPyromania = new BuffStats[System.Enum.GetNames(typeof(Element)).Length];
                _skillPyromania = newSkill;
                break;
            case SkillId.ChillingTouch:
                _skillChillingTouch = newSkill;
                if (newSkill.level > 0)
                {
                    foreach (Brain item in _chilledBrains)
                    {
                        for (int i = 0; i < _buffsChillingTouch.Length; i++)
                        {
                            item.character.CharacterInjectData(GenChange.Remove, _buffsChillingTouch[i]);   
                        }
                    }
                }
                _buffsChillingTouch = newSkill.passData.stats;
                _chilledBrains = new HashSet<Brain>(); 
                break;
            case SkillId.OrbitalBulwark:
                SpellGroup groupShields = SpellGroup.Gr(newSkill.spellGroup, Br);
                OrbitalGroup orbitalGroupShields = groupShields as OrbitalGroup;
                orbitalGroupShields.orbitingAnchor = Br.myTransform;
                int length = Br.character.ProjectileNum(newSkill);
                SpellMain spellShield = groupShields.mainPrefabPair.GetKey(0);
                groupShields.mainPrefabPair = new MyDuo<SpellMain, PassData>();
                for (int i = 0; i < length; i++)
                {
                    groupShields.mainPrefabPair.Add(spellShield, new PassData());
                }
                groupShields.InitializeMe(Br);
                break;
            case SkillId.GlacialShield:
                _skillGlacialShield = newSkill;
                _spellGlacialShield = SpellMain.Sp(_skillGlacialShield.spell, Br);
                _spellGlacialShield.transporter.target = Br.myTransform;
                _spellGlacialShield.InitializeMe(Br);
                _canGlacialShield = true;
                break;
            case SkillId.Shatter:
                Ga.me.runData.AddAllVulnerabilities(Status.Effect.Frozen, (int)newSkill.valueGeneric);
                break;
            case SkillId.AbsoluteZero:
                SpellGroup groupAbsoluteZero = SpellGroup.Gr(newSkill.spellGroup, Br);
                PassData pdAbsoluteZero = new PassData()
                {
                    hasDamage = true,
                    damagePair = Br.character.GetDamage(Element.Ice, 0.1f, newSkill.passData.damagePair),
                    hasStats = true,
                    stats = new BuffStats[1] {newSkill.passData.stats[0]}
                };
                groupAbsoluteZero.groupPassData = new SpellGroup.GroupPassData()
                {
                    setAreaOfEffect = true,
                    areaOfEffect = 1 + 0.1f * (Br.character.GetStat(Stats.Size) + newSkill.passData.stats[1].value),
                    setLifeTime = true,
                    lifeTime = newSkill.valueGeneric + Br.character.GetStat(Stats.Duration) * 0.1f,
                };
                groupAbsoluteZero.mainPrefabPair.SetValue(0, pdAbsoluteZero);
                groupAbsoluteZero.InitializeMe(Br);
                break;
            case SkillId.PermafrostSkin:
                _skillPermafrostSkin = newSkill;
                break;
            case SkillId.ImprovedMagicMissile:
                _activeSkills.Remove(Br.skills.myBasic);
                break;
            case SkillId.Armageddon: //ultimate
            case SkillId.Blizzard: //frozen effect should have a duration of tick time in SpellPeriod component
                Br.skills.myUltimate = newSkill;
                Ga.me.uiManager.ultimateUi.SetMeUp(newSkill.cooldownTime);
                break;

        }
        setEngageRange();
        return;

        void setEngageRange()
        {
            float engageRange = 0f;
            foreach (SoSkill item in _activeSkills)
            {
                if (item.hasSpell != SoSkill.HasSpell.Spell) continue;
                if (item.spell.range > engageRange)  engageRange = item.spell.range;
            }
            _playerCombat.engageRange = Mathf.CeilToInt(engageRange);
        }
    }
    
    public void CombatEventCallback(CombatEvent combatEvent, Brain otherBrain = null, SpellMain.Specialty specialty = SpellMain.Specialty.General)
    {
        switch (combatEvent)
        {
            case CombatEvent.Strike:
                break;
            case CombatEvent.Hit:
                chillTouch();
                void chillTouch()
                {
                    if (_skillChillingTouch is null) return;
                    if (otherBrain is null) return;
                    if (_chilledBrains.Contains(otherBrain)) return;
                    _chilledBrains.Add(otherBrain);
                    for (int i = 0; i < _buffsChillingTouch.Length; i++)
                    {
                        otherBrain.character.CharacterInjectData(GenChange.Add, _buffsChillingTouch[i]);
                    }
                    SpellMain spell = SpellMain.Sp(_skillChillingTouch.spell, otherBrain);
                    spell.transporter.target = otherBrain.myTransform;
                    spell.InitializeMe(Br);
                }
                break;
            case CombatEvent.Miss:
                break;
            case CombatEvent.BeginGetHit:
                break;
            case CombatEvent.GetHit:
                arcaneShield();
                glacialShield();

                void arcaneShield()
                {
                    if (_skillArcaneShield == null) return;
                    if (_coroutineArcaneShield != null) StopCoroutine(_coroutineArcaneShield);
                    _coroutineArcaneShield = StartCoroutine(arcaneShieldWait());
                    if (!_canArcaneShield) return;
                    Br.status.StatusInjectData(GenChange.Remove, _skillArcaneShield.passData.effects[0]);
                    _spellArcaneShield.visual.StopDefault();
                    _canArcaneShield = false;
                    return;
        
                    IEnumerator arcaneShieldWait()
                    {
                        yield return  new WaitForSeconds(_skillArcaneShield.valueGeneric);
                        Br.status.StatusInjectData(GenChange.Add, _skillArcaneShield.passData.effects[0]);
                        _spellArcaneShield.visual.PlayDefault();
                        _canArcaneShield = true;
                    }
                }
                void glacialShield()
                {
                    if (_skillGlacialShield is null) return;
                    if (otherBrain is null) return; 
                    if (specialty !=  SpellMain.Specialty.Melee) return;
                    if (!_canGlacialShield)  return;
                    _canGlacialShield = false;
                    otherBrain.status.StatusInjectData(GenChange.Add, _skillGlacialShield.passData.effects[0]);
                    _spellGlacialShield.visual.StopDefault();
                    StartCoroutine(glacialShieldWait());
                    return;
                    IEnumerator glacialShieldWait()
                    {
                        yield return new WaitForSeconds(_skillGlacialShield.cooldownTime);
                        _canGlacialShield = true;
                        _spellGlacialShield.visual.PlayDefault();
                    }
                }
                break;
            
            case CombatEvent.Block:
                break;
            case CombatEvent.Kill:
                break;
        }
    }

    public void AnimEv_AttackCallback(int num = 0)
    {
        if (_isCasting)
        {
            Debug.LogError("Still casting! Coroutine is taking too long or attack (animation) speed is too fast, fix needed!");
            return;
        }
        _playerCombat.psCast.Play();
        StartCoroutine(castSequence());
        return;
        
        IEnumerator castSequence()
        {
            if (Br.combat.MyTarget == null) yield break;
            _isCasting = true;
            foreach (SoSkill skill in _activeSkills)
            {
                _numOfProjectiles = Br.character.ProjectileNum(skill);

                switch (skill.skillId)
                {
                    case SkillId.MageBase:
                        yield return magicMissile();
                        IEnumerator magicMissile()
                        {
                            List<Brain> targetsHoming = Utils.ChooseGroupTransforms(Br.myTransform.position, Ga.me.team.ValidTargets(Br.Faction), GenDistance.Closest, _numOfProjectiles, skill.spell.range);
                            if (targetsHoming.Count > 0)
                            {
                                float[] anglesY = Utils.RadialSpreadAngles(_numOfProjectiles, false);
                                PassData passData = new PassData()
                                {
                                    hasDamage = true,
                                    damagePair = Br.character.GetDamage(Element.Magic)
                                };
                                int counter = 0;
                                for (int i = 0; i < _numOfProjectiles; i++)
                                {
                                    SpellMain spell = SpellMain.Sp(skill.spell, Utils.LevelV3(spawnPoint.position), Br.myTransform.rotation);
                                    spell.myTransform.rotation *= Quaternion.AngleAxis(anglesY[i], Vector3.up);
                                    spell.visual.SetSpawnHeight(spawnPoint.position.y, 1f);
                                    Transform target = targetsHoming[counter].myTransform;
                                    counter = (1 + counter) % targetsHoming.Count;
                                    spell.transporter.target = target;
                                    spell.InitializeMe(Br, passData);
                                    yield return Ga.me.wait01;
                                }
                            }
                        }
                        break;
                    case SkillId.ImprovedMagicMissile:
                        yield return improvedMagicMissile();
                        IEnumerator improvedMagicMissile()
                        {
                            List<Brain> targetsHoming = Utils.ChooseGroupTransforms(Br.myTransform.position, Ga.me.team.ValidTargets(Br.Faction), GenDistance.Closest, _numOfProjectiles, skill.spell.range);
                            if (targetsHoming.Count > 0)
                            {
                                float[] anglesY = Utils.RadialSpreadAngles(_numOfProjectiles, false);
                                int counter = 0;
                                for (int i = 0; i < _numOfProjectiles; i++)
                                {
                                    SpellMain spell = SpellMain.Sp(skill.spell, Utils.LevelV3(spawnPoint.position), Br.myTransform.rotation);
                                    spell.myTransform.rotation *= Quaternion.AngleAxis(anglesY[i], Vector3.up);
                                    spell.visual.SetSpawnHeight(spawnPoint.position.y, 1f);
                                    Transform target = targetsHoming[counter].myTransform;
                                    counter = (1 + counter) % targetsHoming.Count;
                                    spell.transporter.target = target;
                                    spell.onBrainHit += (Brain b) =>
                                    {
                                        magicExplosion(spell.myTransform.position);
                                        for (int j = 0; j < 3; j++)
                                        {
                                            SpellMain lob = SpellMain.Sp(Ga.me.spells.improvedMagicLob, spell.myTransform.position);
                                            lob.visual.SetSpawnHeight(1.5f);
                                            lob.InitializeMe(Br, () =>
                                            {
                                                magicExplosion(lob.myTransform.position);
                                            });
                                        }
                                    };
                                    spell.InitializeMe(Br);
                                    yield return Ga.me.wait01;
                                }
                            }
                        }
                        void magicExplosion(Vector3 pos)
                        {
                            SpellMain spell = SpellMain.Sp(Ga.me.spells.improvedMagicExplosion, pos);
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(Element.Magic)
                            };
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case SkillId.Fireball:
                        List<Brain> targetsFireball = Utils.ChooseGroupTransforms(Br.myTransform.position, Ga.me.team.ValidTargets(Br.Faction), GenDistance.Middle, 1, skill.spell.range);
                        Brain middleTarget = targetsFireball.Count == 0 ? null : targetsFireball[0];
                        if (middleTarget is not null)
                        {
                            Vector3 targetPosition = middleTarget.myTransform.position;
                            Vector3 direction = Utils.Direction(spawnPoint.position, targetPosition);
                            SpellMain carryFireball = SpellMain.Sp(skill.spell, Utils.LevelV3(spawnPoint.position), Quaternion.LookRotation(direction));
                            carryFireball.visual.SetSpawnHeight(spawnPoint.position.y, 1f);
                            carryFireball.InitializeMe(Br, () =>
                            {
                                explosion(targetPosition);
                                areaFire(targetPosition);
                            });
                        }

                        void explosion(Vector3 pos)
                        {
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(),
                                moveOverride = MoveOverrideType.KnockBack,
                                moveOvrPower = 3 + Br.character.GetStat(Stats.KnockBack)
                            };
                            SpellMain spell = SpellMain.Sp(skill.afterSpells[0], pos);
                            Br.character.ModifySpellStats(spell, skill.passData);
                            spell.InitializeMe(Br, passData);
                            Instantiate(Ga.me.psDecalFire, spell.myTransform.position, Quaternion.Euler(new Vector3(-90, 0, 0)), Ga.me.transform);
                        }

                        void areaFire(Vector3 pos)
                        {
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(Element.Fire)
                            };
                            SpellMain spell = SpellMain.Sp(skill.afterSpells[1], pos);
                            Br.character.ModifySpellStats(spell, skill.passData);
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case SkillId.MeteorStrike:
                        List<Brain> targetsMeteor = Utils.ChooseGroupTransforms(Br.myTransform.position, Ga.me.team.ValidTargets(Br.Faction), GenDistance.Random, _numOfProjectiles, skill.spell.range);
                        if (targetsMeteor.Count > 0)
                        {
                            int targetCounter = 0;
                            for (int i = 0; i < _numOfProjectiles; i++)
                            {
                                PassData containerMeteor = new PassData()
                                {
                                    moveOverride = MoveOverrideType.KnockBack,
                                    moveOvrPower = Br.character.GetStat(Stats.KnockBack) + skill.passData.moveOvrPower,
                                    moveOvrVector = Random.insideUnitSphere.normalized,
                                    hasDamage = true,
                                    damagePair = Br.character.GetDamage(Element.Physical, 1f, skill.passData.damagePair),
                                };
                                SpellMain meteorStrike = SpellMain.Sp(skill.spell, targetsMeteor[targetCounter]);
                                targetCounter = (1 + targetCounter) % targetsMeteor.Count;
                                meteorStrike.InitializeMe(Br, containerMeteor);
                                yield return Ga.me.wait01;
                            }
                        }
                        break;
                    case SkillId.FireNova:
                        BuffEffects burn = skill.passData.effects[0];
                        burn.myBrain = Br;
                        PassData pdFireNova = new PassData()
                        {
                            moveOverride = MoveOverrideType.KnockBack,
                            moveOvrPower = Br.character.GetStat(Stats.KnockBack) + skill.passData.moveOvrPower,
                            hasDamage = true,
                            damagePair = Br.character.GetDamage(Element.Physical, 1f, skill.passData.damagePair),
                            hasEffect = true,
                            effects = new BuffEffects[1] {burn}
                        };
                        SpellMain spellFireNova = SpellMain.Sp(skill.spell, Br);
                        spellFireNova.areaOfEffect += skill.passData.stats[0].value;
                        spellFireNova.InitializeMe(Br, pdFireNova);
                        break;
                    case SkillId.ChainLightning:
                        yield return chainLightning();
                        IEnumerator chainLightning()
                        {
                            List<Brain> potentialTargets = Utils.ChooseGroupTransforms(Br.myTransform.position, Ga.me.team.ValidTargets(Br.Faction), GenDistance.Random, _numOfProjectiles, skill.spell.range);
                            Vector3[] targetPositions = new Vector3[potentialTargets.Count];
                            for (int i = 0; i < potentialTargets.Count; i++)
                            {
                                targetPositions[i] = potentialTargets[i].myTransform.position;
                            }
                            for (int i = 0; i < potentialTargets.Count; i++)
                            {
                                singleLightning(i == 0 ? Br.myTransform.position : targetPositions[i - 1], targetPositions[i], i);
                                yield return new WaitForFixedUpdate();
                                yield return new WaitForFixedUpdate();
                            }

                            void singleLightning(Vector3 from, Vector3 to, int index) //index -> every consecutive strike does half damage
                            {
                                Vector3 direction = to - from;
                                SpellMain spell = SpellMain.Sp(skill.spell, from, Quaternion.LookRotation(direction.normalized));
                                spell.areaOfEffect = direction.magnitude;
                                MyDuo<Element, float> damagePair = Br.character.GetDamage(Element.Electricity, 1f, skill.passData.damagePair);
                                float dam = damagePair.GetValue(0);
                                dam /= (index * index + 1);
                                PassData passData = new PassData()
                                {
                                    hasDamage = true,
                                    damagePair = new MyDuo<Element, float>(new Element[1] { Element.Electricity }, new float[1] { dam })
                                };
                                // print($"at {index} damage is {dam}");
                                spell.InitializeMe(Br, passData);
                            }
                        }
                        break;
                    case SkillId.Overload:
                        yield return overload();
                        IEnumerator overload()
                        {
                            List<Brain> potentialTargets = Utils.ChooseGroupTransforms(Br.myTransform.position, Ga.me.team.ValidTargets(Br.Faction), GenDistance.Closest, _numOfProjectiles, skill.spell.range);
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(Element.Electricity)
                            };
                            int counterOverload = 0;
                            int finalNumOfProjectiles = potentialTargets.Count == 0 ? 0 : _numOfProjectiles;
                            for (int i = 0; i < finalNumOfProjectiles; i++)
                            {
                                Brain target = potentialTargets[counterOverload];
                                counterOverload = (1 + counterOverload) % potentialTargets.Count;
                                Vector3 distance = target.myTransform.position - Br.myTransform.position;
                                SpellMain spell = SpellMain.Sp(skill.spell, Br.myTransform.position, Quaternion.LookRotation(distance.normalized));
                                spell.areaOfEffect = distance.magnitude;
                                spell.transporter.target = target.myTransform;
                                spell.InitializeMe(Br, passData);
                                yield return Ga.me.wait01;
                            }
                        }
                        break;
                    case SkillId.LightningBolt:
                        lightningBolt();
                        void lightningBolt()
                        {
                            List<Brain> potentialTargets = Utils.ChooseGroupTransforms(Br.myTransform.position, Ga.me.team.ValidTargets(Br.Faction), GenDistance.Furthest, 1, skill.spell.range);
                            if (potentialTargets.Count == 0) return;
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(Element.Electricity, 1f, skill.passData.damagePair)
                            };
                            SpellMain spell = SpellMain.Sp(skill.spell, potentialTargets[0]);
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case SkillId.ShardWave:
                        shardWave();
                        void shardWave()
                        {
                            BuffEffects effect = new BuffEffects(Status.Effect.Frozen, 0, 2f + Br.character.GetStat(Stats.Duration));
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(new Element[2] { Element.Physical, Element.Ice }, 1f, skill.passData.damagePair),
                                hasEffect = true,
                                effects = new BuffEffects[1] { effect }
                            };
                            SpellMain spell = SpellMain.Sp(skill.spell, Br, true);
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case SkillId.IceSpear:
                        iceSpear();
                        void iceSpear()
                        {
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(new Element[2] { Element.Physical , Element.Ice }, 1f, skill.passData.damagePair),
                            };
                            SpellMain spell = SpellMain.Sp(skill.spell, Utils.LevelV3(spawnPoint.position));
                            Vector3 direction = Utils.Direction(spawnPoint.position, Br.combat.MyTarget.myTransform.position);
                            spell.myTransform.rotation = Quaternion.LookRotation(direction);
                            spell.visual.SetSpawnHeight(spawnPoint.position.y, 1.5f);
                            spell.transporter.pierce = Br.character.GetStat(Stats.Piercing) + (int)skill.passData.stats[0].value;
                            spell.InitializeMe(Br, passData);
                        }
                        break;
                    case SkillId.RiftOfReprisal:
                        riftOfReprisal();
                        void riftOfReprisal()
                        {
                            if (_spellsRiftOfReprisal.Count >= CONST_RiftOfReprisalMaxCount) return;
                            Vector3 pos = finalPositionOnScreen(skill.spell.idSpell, 2f, Utils.MyLayer(Ga.me.gameData.laySpellInterrupt));
                            SpellMain spell = SpellMain.Sp(skill.spell, pos, Quaternion.identity);
                            _spellsRiftOfReprisal.Add(spell);
                            spell.lifeTime = skill.valueGeneric;
                            spell.InitializeMe(Br, () =>
                            {
                                if (_spellsRiftOfReprisal.Contains(spell)) _spellsRiftOfReprisal.Remove(spell);
                            });
                            PassData passData = new PassData()
                            {
                                hasDamage = true,
                                damagePair = Br.character.GetDamage(Element.Magic)
                            };
                            SpellRiftOfReprisal rift = spell.GetComponent<SpellRiftOfReprisal>();
                            rift.Spell = spell;
                            rift.Initialize(passData);
                        }
                        break;
                    case SkillId.GravityWell:
                        gravityWell();
                        void gravityWell()
                        {
                            float areaOfEffect = 3f;
                            Vector3 pos = finalPositionOnScreen(skill.spell.idSpell, areaOfEffect + 1f, Utils.MyLayer(Ga.me.gameData.laySpell));
                            SpellMain spell = SpellMain.Sp(skill.spell, pos, Quaternion.identity);
                            PassData passData = new PassData()
                            {
                                moveOverride = MoveOverrideType.Magnet,
                                moveOvrPower = 10,
                                moveOvrVector = spell.myTransform.position
                            };
                            spell.areaOfEffect = areaOfEffect;
                            spell.InitializeMe(Br, passData, () =>
                            {
                                foreach (Collider item in spell.collidersDetected)
                                {
                                    if (!item.TryGetComponent(out Brain br)) continue;
                                    br.loco.InjectData(MoveOverrideType.None, int.MaxValue, Vector3.zero);
                                }
                            });
                            _gravityWells.Enqueue(spell);
                            if (_gravityWells.Count <= _numOfProjectiles) return;
                            SpellMain wellToRemove = _gravityWells.Dequeue();
                            wellToRemove.MyPhase = SpellMain.Phase.OutroParticle;
                        }
                        break;
                }
            }

            yield return Ga.me.waitEndFrame;
            _isCasting = false;
        }

        Vector3 finalPositionOnScreen(string spellId, float overlapRadius, int spellLayer)
        {
            Vector3 pos = Vector3.zero;
            bool canSpawn = false;
            Collider[] colliders = new Collider[10];
            int safeCounter = 0;
            while (!canSpawn)
            {
                pos = Utils.GetRandomPositionOnScreen(Ga.me.levelManager.spawnArea);
                int numOfHits = Physics.OverlapSphereNonAlloc(pos, overlapRadius, colliders, spellLayer);
                canSpawn = true;
                safeCounter++; 
              //  print(safeCounter);
                if (safeCounter > 50) break;
                for (int i = 0; i < numOfHits; i++)
                {
                    if (colliders[i].GetComponent<SpellMain>().idSpell == spellId)
                    {
                        canSpawn = false;
                        break;
                    }
                }
            }

            return pos;
        }

    }

    public void ShieldMonitor(bool shieldOn)
    {
        if (_spellManaShield is null) return;
        if (shieldOn) _spellManaShield.visual.PlayDefault();
        else _spellManaShield.visual.StopDefault();
    }   

    public void AnimEv_UltimateCallback(int num = 0)
    {
        if (Br.skills.myUltimate is null) return;
        switch (Br.skills.myUltimate.skillId)
        {
            case SkillId.Armageddon:
                SpellMain armageddon = SpellMain.Sp(Br.skills.myUltimate.spell, Br);
                armageddon.transporter.target = Br.myTransform;
                armageddon.lifeTime = Br.skills.myUltimate.valueGeneric;
                BuffStats[] spellBuffs = Br.skills.myUltimate.passData.stats;
                for (int i = 0; i < spellBuffs.Length; i++)
                {
                    Br.character.CharacterInjectData(GenChange.Add, spellBuffs[i]);
                }
                PassData pdArmageddon = new PassData()
                {
                    moveOverride = MoveOverrideType.KnockBack,
                    moveOvrPower = Br.character.GetStat(Stats.KnockBack) + Br.skills.myUltimate.passData.moveOvrPower,
                    hasDamage = true,
                    damagePair = Br.character.GetDamage(new Element[2] { Element.Physical, Element.Fire }, 1f, Br.skills.myUltimate.passData.damagePair),
                    hasEffect =  true,
                    effects = Br.skills.myUltimate.passData.effects
                };
                for (int i = 0; i < spellBuffs.Length; i++)
                {
                    Br.character.CharacterInjectData(GenChange.Remove, spellBuffs[i]);
                }
                armageddon.InitializeMe(Br, pdArmageddon);
                break;
            
            case SkillId.Blizzard:
                SpellMain blizzard = SpellMain.Sp(Br.skills.myUltimate.spell, Br);
                blizzard.transporter.target = Br.myTransform;
                blizzard.lifeTime = Br.skills.myUltimate.valueGeneric;
                BuffStats[] spellBuffsBlizzard = Br.skills.myUltimate.passData.stats;
                for (int i = 0; i < spellBuffsBlizzard.Length; i++)
                {
                    Br.character.CharacterInjectData(GenChange.Add, spellBuffsBlizzard[i]);
                }

                PassData pdBlizzard = new PassData()
                {
                    hasDamage = true,
                    damagePair = Br.character.GetDamage(new Element[2] { Element.Physical, Element.Ice },1f, Br.skills.myUltimate.passData.damagePair),
                    hasEffect =  true,
                    effects = Br.skills.myUltimate.passData.effects
                };
                for (int i = 0; i < spellBuffsBlizzard.Length; i++)
                {
                    Br.character.CharacterInjectData(GenChange.Add, spellBuffsBlizzard[i]);
                }

                blizzard.InitializeMe(Br, pdBlizzard);
                break;
        }
    }

}
