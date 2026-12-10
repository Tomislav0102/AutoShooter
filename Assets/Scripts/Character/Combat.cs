using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

public class Combat : MonoBehaviour, IIniBrain, ITargetTracker
{
    public static System.Action OnForceTargetSearch; //only for archers skill 'Vanish In Smoke'
    [SerializeField] UnityEvent<Brain> brainEv;
    [SerializeField] UnityEvent<Brain> targetEv;
    [SerializeField] UnityEvent<int> animAttackEv;
    [SerializeField] UnityEvent<int> animAttackUltimateEv;
    [SerializeField] UnityEvent<CombatEvent, Brain, SpellMain.Specialty> combatRegisterEv;
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            brainEv.Invoke(value);
            OnForceTargetSearch += FindTarget;
            StartCoroutine(searchTargetCoroutine(Random.Range(0.1f, 0.2f)));
            return;
            IEnumerator searchTargetCoroutine(float delay)
            {
                yield return new WaitForSeconds(delay);
                while (true)
                {
                    FindTarget();
                    yield return Ga.me.wait02;
                }
            }
        }
    }
    Brain _br;

    public Brain MyTarget
    {
        get => _myTarget;
        set
        {
            _myTarget = value;
            if (_myTarget != null)
            {
                distanceToTarget = Utils.Distance(Br.myTransform.position, _myTarget.myTransform.position);
            }
            else
            {
                Br.loco.AttackAnimation(null);
            }
            targetEv.Invoke(_myTarget);
        }
    }
    [ShowInInspector, ReadOnly] Brain _myTarget;
    [HideInInspector] public float distanceToTarget;
    float _timerBlockReady;
    const int CONST_BlockTimer = 2;
    [HideInInspector] public int counterHit, counterMiss, counterStrike;

    void FindTarget()
    {
        List<Brain> foundTargets = Utils.ChooseGroupTransforms(Br.myTransform.position, Ga.me.team.ValidTargets(Br.Faction));
        MyTarget = foundTargets.Count == 0 ? null : foundTargets[0];
    }
    
    public void CombatEventRegistered(CombatEvent combatEvent, Brain otherBrain = null, SpellMain.Specialty specialty = SpellMain.Specialty.General)
    {
        bool debugRegister = false;

        switch (combatEvent)
        {
            case CombatEvent.Hit:
                CombatEventRegistered(CombatEvent.Strike, otherBrain, specialty);
                counterHit++;
                debugRegister = true;
                break;
            case CombatEvent.Miss:
                CombatEventRegistered(CombatEvent.Strike, otherBrain, specialty);
                counterMiss++;
                debugRegister = true;
                break;
            case CombatEvent.Strike:
                counterStrike++;
                debugRegister = true;
                break;
        }   
        combatRegisterEv.Invoke(combatEvent, otherBrain, specialty);
        
        // if (!debugRegister) return;
        // string st = otherBrain == null ? "" : $", target is {otherBrain.name}."; 
        // print($"{combatEvent} {st}");

    }

    public void CheckBlock(out bool blocked, Brain otherBrain)
    {
        blocked = _timerBlockReady >= 0f && Random.value * 100 < Br.character.GetStat(Stats.Block) && !IsFlanked(Br.myTransform, otherBrain.myTransform);
        if (!blocked) return;
        StartCoroutine(resetBlockTimer());
        CombatEventRegistered(CombatEvent.Block, otherBrain);
        Br.loco.Block();
        return;
        
        IEnumerator resetBlockTimer()
        {
            _timerBlockReady = CONST_BlockTimer;
            while (_timerBlockReady > 0)
            {
                _timerBlockReady -= Time.deltaTime;
                yield return Ga.me.waitEndFrame;
            }
            _timerBlockReady = 0;
        }


    }

    public void CheckDodge(out bool dodged, Brain otherBrain)
    {
        if (Random.value < Br.character.GetStat(Stats.Dodge))
        {
            CombatEventRegistered(CombatEvent.Dodge, otherBrain);
            dodged = true;
            return;
        }
        dodged = false;
    }
    public void FromAnimEv_Attack(int num = 0)
    {
        if (!Br.canAttack) return;
        if (Br.singleAttack) Br.canAttack = false;
        animAttackEv.Invoke(num);
    }

    public void FromAnimEv_Ultimate(int num = 0)
    {
        animAttackUltimateEv.Invoke(num);
    }

    
    public static bool IsFlanked(Transform myTransform, Transform attackersTransform) //true -> target can be sneak attacked, false -> target can block
    {
        Vector2 attackDirection = (Utils.MakeV2(attackersTransform.position) - Utils.MakeV2(myTransform.position)).normalized;
        return Vector2.Dot(Utils.MakeV2(myTransform.forward), attackDirection) <= 0;
    }

    void OnDestroy()
    {
        OnForceTargetSearch -= FindTarget;
        StopAllCoroutines();
    }
}