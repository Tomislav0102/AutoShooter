using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using UnityEngine.Serialization;

public class Health: MonoBehaviour, IIniBrain
{
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            HealthCurrent = value.character.GetStat(Stats.Health);
            _dictPsElements = new Dictionary<Element, ParticleSystem>();
            for (int i = 0; i < psElements.Length; i++)
            {
                _dictPsElements.Add((Element)i, psElements[i]);
            }
        }
    }
    Brain _br;
    const float CONST_MinDamageToRegister = 0.1f;
    
    #region HP
    
    float _timerRegen;
    public float HealthCurrent
    {
        get => _healthCurrent;
        private set
        {
            _healthCurrent = value;
            float healthMax = Br.character.GetStat(Stats.Health);
            if (_healthCurrent > healthMax)  _healthCurrent = healthMax;
            onHealthChange?.Invoke(_healthCurrent / healthMax);
            Br.uiControl.UiUpdate();
        }
    }
    float _healthCurrent;
    [ReadOnly] public int life;
    [SerializeField] UnityEvent<float> onHealthChange;
    public bool IsAtFullHealth() => HealthCurrent >= Br.character.GetStat(Stats.Health);
    #endregion

    #region SHIELD
    
    public float ShieldCurrent
    {
        get => _shieldCurrent;
        set
        {
            if (shieldMax <= 0f) return;
            _shieldCurrent = value;
            _shieldCurrent = Mathf.Clamp(_shieldCurrent, 0, shieldMax);
            Br.uiControl.UiUpdate();
        }
    }
    [ShowInInspector, ReadOnly] float _shieldCurrent;
    [ReadOnly] public float shieldMax;
    const int CONST_ShieldRegenAmount = 10;
    bool _canRegenerateShield = true;
    Coroutine _coroutineShieldRegen;
    [SerializeField] UnityEvent<bool> onShieldActivate;
    bool _shiftShieldActive;
    #endregion

    [Title("Particles")]
    [SerializeField] ParticleSystem[] psElements;
    Dictionary<Element, ParticleSystem> _dictPsElements;
    [SerializeField] ParticleSystem psHeal;
    [Title("Spell defences")]
    [SerializeField] SpellMain[] immuneSpells;
    public bool IsImmuneToSpell(string id)
    {
        for (int i = 0; i < immuneSpells.Length; i++)
        {
            if (id == immuneSpells[i].idSpell)
            {
                Ga.me.uiManager.FloatText(Br.myTransform.position, "Immune", Color.deepPink);
                return true;
            }
        }
        return false;
    }

    void Update()
    {
        if (_canRegenerateShield) ShieldCurrent += CONST_ShieldRegenAmount * Time.deltaTime;
        if (ShieldCurrent > 0f)
        {
            if (!_shiftShieldActive) onShieldActivate?.Invoke(true);
            _shiftShieldActive = true;
        }
        else
        {
            if (_shiftShieldActive) onShieldActivate?.Invoke(false);
            _shiftShieldActive = false;
        }
        
        _timerRegen += Time.deltaTime;
        if (_timerRegen < 1f) return;
        _timerRegen = 0f;
        if (!IsAtFullHealth())  HealthCurrent += Br.character.GetStat(Stats.RegenerationRate) * 0.01f;
    }

    public void HealthInjectDataManaShield(int val)
    {
        shieldMax = val;
        ShieldCurrent = shieldMax;
        HealthCurrent = HealthCurrent; //only to update UI
    }
    public void HealthInjectDataDamage(PassData pd, bool canBeBlocked, bool canBeDodged, SpellMain.Specialty specialty = SpellMain.Specialty.General)
    {
        Br.combat.CombatEventRegistered(CombatEvent.BeginGetHit, pd.myBrain, specialty);
        if (canBeDodged)
        {
            Br.combat.CheckDodge(out bool dodged, pd.myBrain);
            if (dodged)
            {
                Ga.me.uiManager.FloatText(Br.myTransform.position, "Dodged!", Color.gold);
                return;
            }
        }
        bool blocked = false;
        if (canBeBlocked)
        {
            Br.combat.CheckBlock(out blocked, pd.myBrain);
            if (blocked)
            {
                Br.combat.CombatEventRegistered(CombatEvent.GetHit, pd.myBrain, specialty);
                Ga.me.uiManager.FloatText(Br.myTransform.position, "Blocked!", Color.gold);
            }
        }
        if (!blocked && pd.hasDamage)
        {
            damageCalculation();
            Br.combat.CombatEventRegistered(CombatEvent.GetHit, pd.myBrain, specialty);
            void damageCalculation()
            {
                float totalDamage = 0f;
                MyDuo<Element, float> damageFinal = damageModified(pd.damagePair);
                for (int i = 0; i < damageFinal.Length(); i++)
                {
                    float val = damageFinal.GetValue(i);
                    switch (val)
                    {
                        case < 0: //heal
                            if (Ga.me.gameData.showParticles) psHeal.Play();
                            break;
                        case > 0:
                        {
                            ParticleSystem ps = _dictPsElements[damageFinal.GetKey(i)];
                            if (Ga.me.gameData.showParticles && ps != null) ps.Play();
                            if (_coroutineShieldRegen != null) StopCoroutine(_coroutineShieldRegen);
                            _coroutineShieldRegen = StartCoroutine(shieldRegen());
                            
                            IEnumerator shieldRegen()
                            {
                                _canRegenerateShield = false;
                                yield return Ga.me.wait100;
                                _canRegenerateShield = true;
                            }
                            break;
                        }
                    }
                    totalDamage += val;
                }

                float shield = ShieldCurrent;
                ShieldCurrent -= totalDamage;
                if (ShieldCurrent <= 0)
                {
                    HealthCurrent -= (totalDamage - shield);
                    if (HealthCurrent <= 0)
                    {
                        Death(pd.myBrain);
                        return;
                    }
                }
                Ga.me.uiManager.FloatText(Br.myTransform.position, damageFinal, pd.isCritical);
                return;

                MyDuo<Element, float> damageModified(MyDuo<Element, float> damageRaw)
                {
                    MyDuo<Element, float> finalPair = new MyDuo<Element, float>();
                    float crit = criticalMultiplier();
                    float pointBlank = pointBlankMultiplier();
                    for (int i = 0; i < damageRaw.Length(); i++)
                    {
                        Element el = damageRaw.GetKey(i);
                        int resistance = 100 - Br.character.GetStat(Character.StatByElement(el, false));
                        if (resistance > 100) Ga.me.uiManager.FloatText(Br.myTransform.position, $"Vulnerable to {el}", Color.floralWhite, 2.5f);
                        float val = damageRaw.GetValue(i) * resistance * 0.01f * crit * pointBlank;
                        if (Mathf.Abs(val) > CONST_MinDamageToRegister) finalPair.Add(el, val);
                        else Ga.me.uiManager.FloatText(Br.myTransform.position, "Damage resisted!", Color.gold, 2.5f);
                    }
                    return finalPair; //can be negative, turns to heal
                    
                    float criticalMultiplier()
                    {
                        if (!pd.isCritical) return 1f;
                        return pd.myBrain.character.GetStat(Stats.CritMod) * 0.01f + 2f;
                    }
                    float pointBlankMultiplier()
                    {
                        if (!pd.hasPointBlank || pd.pointBlankModifier < 1f) return 1f; //point blank can only increase damage
                        float distance = Utils.Distance(pd.myBrain.myTransform.position, Br.myTransform.position);
                        if (distance > pd.pointBlankRange) return 1f;
                        return pd.pointBlankModifier;
                    }

                }

            }
        }

        enemyAggro();
        Br.combat.CombatEventRegistered(CombatEvent.EndGetHit, pd.myBrain, specialty);
        return;

        void enemyAggro()
        {
            if (pd.myBrain == null) return;
            if (Br == Ga.me.team.playersBrain) return;
            if (Br.combat.MyTarget != null) return;
            if (pd.myBrain.status.HasEffect(Status.Effect.Invisible)) return;
            print("UnderAttack");
            Br.combat.MyTarget = pd.myBrain;
        }
    }

    public void Death(Brain brainThatKilledMe)
    {
        if (brainThatKilledMe != null) brainThatKilledMe.combat.CombatEventRegistered(CombatEvent.Kill, Br);

        if (life <= 0)
        {
            Quaternion rot  = Quaternion.LookRotation(Br.myTransform.forward) * Quaternion.Euler(new Vector3(-90f, 0f, 0f));
            ParticleSystem ps = Instantiate(Ga.me.psDeath, Br.myTransform.position, rot,Ga.me.transform);
            ps.Play();
            Ga.me.team.Death(Br);
            Destroy(Br.gameObject);
            return;
        }
        life--;
        print($"Extra life saved you, {life} lives remaining");
    }

}