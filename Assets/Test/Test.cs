using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Sirenix.OdinInspector;
using UnityEngine.AI;
using UnityEngine.Serialization;


public class Test : SerializedMonoBehaviour
{
    public int power = 1;
    public NavMeshAgent agent;
    public Transform[] trs;
    Vector3 _offset;
    bool _on;
    public GameObject wallSource;
    Coroutine _coroutine;
    [Button]
    void AddS()
    {
        _coroutine = StartCoroutine(Periods());

    }

    [Button]
    void Remove()
    {
        StopCoroutine(_coroutine);
        LocoInject(GenActivation.Off);
    }

    IEnumerator Periods()
    {
        while (true)
        {        
            LocoInject(GenActivation.On);
            yield return Ga.me.wait03;
        }
    }
    void LocoInject(GenActivation activation)
    {
        foreach (Brain validTarget in Ga.me.team.ValidTargets(Faction.GoodGuys))
        {
            validTarget.loco.LocoInjectOther(activation == GenActivation.On ? MoveOverrideType.ConstantDirectional : MoveOverrideType.None, power, transform.forward);
          //  validTarget.loco.LocoInjectOther(activation == GenActivation.On ? MoveOverrideType.Magnet : MoveOverrideType.None, power, transform.position);
        }
    }

    void Update()
    {
        if (!_on) return;
        agent.velocity = Vector3.right;
        agent.transform.rotation = Quaternion.Slerp(agent.transform.rotation, Quaternion.LookRotation((trs[0].position - agent.transform.position).normalized), 
            100 * Time.deltaTime * Mathf.Deg2Rad);
    }

    // void Start()
    // {
    //     _offset = -trs[1].position + trs[0].position;
    // }
    // void Update()
    // {
    //     trs[0].position = trs[1].position + _offset;
    // }


    public Brain brain;
    public BuffStats buffStat;
    public BuffEffects[] buffEffects;
    
   // brain.character.CharacterInjectData(GenChange.Add, buffStat);
    
    void SetBuff(GenChange genChange)
    {
        for (int i = 0; i < buffEffects.Length; i++)
        {
            brain.status.StatusInjectData(genChange, buffEffects[i]);
        }
    }

}

public class RememberQueueStack
{
    Queue<int> _q;
    Stack<int> _s;


    public RememberQueueStack(int startSize)
    {
        _q = new Queue<int>();
        _s = new Stack<int>();
        for (int i = 0; i < startSize; i++)
        {
            _q.Enqueue(i);
            _s.Push(i);
        }
    }

    public void Add(int value)
    {
        _q.Enqueue(value);
        _s.Push(value);
    }
    public void Remove()
    {
        _q.Dequeue();
        _s.Pop();
       
    }
    public List<int> Result(bool showQueue)
    {
        List<int> result = new List<int>();
        if (showQueue)
        {
            foreach (int item in _q)
            {
                result.Add(item);
            }
            
        }
        else
        {
            foreach (int item in _s)
            {
                result.Add(item);
            }
            
        }
        return  result;
    }
    
}


public class AngledShot
{
    public Transform tr;
    public float maxHeight;
    public float distance;
    public float flightTime;
    public float posY, posZ, timer;

    void UpdateLoop()
    {
        timer += Time.deltaTime / flightTime;
        if (timer >= 1)
        {
            timer = 0f;
        }
        else if (timer > 0.5f)
        {
            posY = Mathf.Sqrt(1 - timer) * maxHeight * 2;
        }
        else
        {
            posY = Mathf.Sqrt(timer) * maxHeight * 2;
        }
        posZ += Time.deltaTime * distance;
        tr.position = new Vector3(0f, posY, posZ);
    }
}


