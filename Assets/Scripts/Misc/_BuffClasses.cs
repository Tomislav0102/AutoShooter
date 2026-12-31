using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

public class BuffData
{
    [ReadOnly] public Brain myBrain;
    public float value;
    public bool permanent = true;
    [field:SerializeField] public float DurationBase { get; private set; }
    public float DurationExtra { get; set; } //used only to change buff by its caster Stats.Duration

    protected BuffData(float val, float dur = float.PositiveInfinity, Brain brain = null)
    {
        value = val;
        DurationBase = dur;
        permanent = float.IsPositiveInfinity(DurationBase);
        myBrain = brain;
    }
}

[System.Serializable]
public class BuffStats: BuffData
{
    public Stats stat;
    [FormerlySerializedAs("buffType")] public Operation operation;

    public BuffStats(Stats stat, Operation operation, float val, float dur = float.PositiveInfinity) : base(val, dur)
    {
        this.stat = stat;
        this.operation = operation;
    }
}

[System.Serializable]
public class BuffEffects : BuffData
{
    public Status.Effect effect;
    
    public BuffEffects(Status.Effect effect, float val, float dur = float.PositiveInfinity, Brain brain = null) : base(val, dur, brain)
    {
        this.effect = effect;
    }
        
    public bool IsDot() => effect == Status.Effect.Bleeding_dot || 
                           effect == Status.Effect.Burning_dot || 
                           effect == Status.Effect.Chilled_dot || 
                           effect == Status.Effect.Jolted_dot ||  
                           effect == Status.Effect.Poisoned_dot;

    public bool IsDurationStackable() => effect == Status.Effect.Invulnerable ||
                                         effect == Status.Effect.Invisible ||
                                         effect == Status.Effect.Rooted ||
                                         effect == Status.Effect.Stunned ||
                                         effect == Status.Effect.Frozen ||
                                         effect == Status.Effect.Confused ||
                                         effect == Status.Effect.Blinded ||
                                         effect == Status.Effect.Charmed ||
                                         effect == Status.Effect.Fumbling;
}





