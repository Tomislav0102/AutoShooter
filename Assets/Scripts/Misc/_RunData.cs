using System.Collections.Generic;
using UnityEngine;

public class RunData
{
    public static System.Action<Brain, Status.Effect, bool> OnEffectChange;

    public Dictionary<string, int> dic;
    public MyDuo<Status.Effect, int> enUnderEffect;
    //int[] is value for Stats[] but only Resists
    public MyDuo<Status.Effect, int[]> enEffectVulnerabilities;
    int _elementsLength;
    public RunData()
    {
        enUnderEffect = new MyDuo<Status.Effect, int>();
        OnEffectChange += CallEvStatusEffects;
        int length = System.Enum.GetNames(typeof(Status.Effect)).Length;
        for (int i = 0; i < length; i++)
        {
            enUnderEffect.Add((Status.Effect)i, 0);
        }
        _elementsLength =  System.Enum.GetNames(typeof(Element)).Length;
        enEffectVulnerabilities = new MyDuo<Status.Effect, int[]>();
        enEffectVulnerabilities.Add(Status.Effect.Frozen, new int[_elementsLength]);
        enEffectVulnerabilities.Add(Status.Effect.Stunned, new int[_elementsLength]);
        enEffectVulnerabilities.Add(Status.Effect.Burning_dot, new int[_elementsLength]);
    }

    void CallEvStatusEffects(Brain brain, Status.Effect effect, bool on)
    {
        switch (effect)
        {
            case Status.Effect.Burning_dot:
            case  Status.Effect.Frozen:
                change();
                break;
                void change()
                {
                    int prevValue = enUnderEffect.GetValueByKey(effect);
                    if (on) prevValue++;
                    else prevValue--;
                    enUnderEffect.SetValueByKey(effect, prevValue);
                    
                }
        }
    }

    public void AddAllVulnerabilities(Status.Effect effect, int valueToAdd)
    {
        int[] previousValues = Ga.me.runData.enEffectVulnerabilities.GetValueByKey(effect);
        for (int i = 0; i < _elementsLength; i++)
        {
            previousValues[i] += valueToAdd;
            Ga.me.runData.enEffectVulnerabilities.SetValueByKey(effect, previousValues);
        }
    }
    public void PrintVulnerabilities()
    {
        for (int i = 0; i < enEffectVulnerabilities.Length(); i++)
        {
            for (int j = 0; j < enEffectVulnerabilities.GetValue(i).Length; j++)
            {
                Debug.Log($"effect: {enEffectVulnerabilities.GetKey(i)} at element {(Element)j}({enEffectVulnerabilities.GetValue(i)[j]})");
            }
        }
    }

}

/// <summary>
/// For simpler use cases. Real buffs need other classes
/// </summary>
[System.Serializable]
public struct ValueCalc
{
    public float Result
    {
        get
        {
            if (_buffsSet.Count > 0)
            {
                int set = 0;
                for (int i = 0; i < _buffsSet.Count; i++)
                {
                    set += _buffsSet[i];
                }
                return set;
            }

            int add = 0;
            for (int i = 0; i < _buffsAdded.Count; i++)
            {
                add += _buffsAdded[i];
            }
            return _baseValue + add;
        }
    }
    int _baseValue;
    List<int> _buffsAdded;
    List<int> _buffsSet;

    public ValueCalc(int baseValue)
    {
        _baseValue = baseValue;
        _buffsAdded = new List<int>();
        _buffsSet = new List<int>();
    }
    public void ChangeBuff(GenChange change, Operation operation, int value)
    {
        switch (change)
        {
            case GenChange.Add:
                switch (operation)
                {
                    case Operation.Add:
                        _buffsAdded.Add(value);
                        break;
                    case Operation.Set:
                        _buffsSet.Add(value);
                        break;
                }
                break;
            case GenChange.Remove:
                switch (operation)
                {
                    case Operation.Add:
                        if (_buffsAdded.Contains(value)) _buffsAdded.Remove(value);
                        break;
                    case Operation.Set:
                        if (_buffsSet.Contains(value)) _buffsSet.Remove(value);
                        break;
                }
                break;
        }
    }
}