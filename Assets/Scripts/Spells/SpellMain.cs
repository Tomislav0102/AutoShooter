using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;


public class SpellMain : MonoBehaviour
{
    #region ENUMS
    public enum Phase
    {
        Warning,
        IntroParticle, //only 'VisualTransporter' needs this. Spell activates after particle/go finishes
        SpellRuns, //spell is active, triggers and all. Everything (except maybe particles) happens in this phase.
        OutroParticle, //spell is over, can't interact with anything. Needed for particles only, so they "deactivate" naturally
        End, //spell is removed from scene (Destroy or return to pool)
    }
    public enum Specialty
    {
        General,
        Melee,
        Projectile
    }
    public enum CounteringSpellEffect { Nullify, Reflect, Other }
    enum Termination
    {
        LifeTimeExpiration,
        HitAnything,
        HitBrain
    }
    #endregion
    System.Action _onAfterSpell;
    public System.Action<Brain> onBrainHit;
    public System.Action<Phase> onPhaseChange;
    public bool debug;
    [FoldoutGroup("Refs")] public Transform myTransform;
    [FoldoutGroup("Refs")] public Rigidbody myRigid;
    [FoldoutGroup("Refs")] public SphereCollider mySphereCollider;
    [FoldoutGroup("Refs")] public CapsuleCollider myCapsuleCollider;
    [FoldoutGroup("Refs")] [SerializeField] GameObject effectGo;
    [FoldoutGroup("Refs")] [SerializeField] WarningControl warning;
    [FoldoutGroup("Refs")] public SpellTransporter transporter;
    [FoldoutGroup("Refs")] public SpellVisual visual;

    public ColliderType colliderType;
    public bool isInterrupt;
    [SerializeField] bool canBeBlocked;
    [SerializeField] bool canBeDodged;
    [SerializeField] bool ignoreCollisionsWithOwner = true;
    [SerializeField] bool removeBuffsAfterEnd;
    bool _introParticle;
    [SerializeField] bool outroParticle;
    public MyDuo<CombatEvent, bool> combatEventsToRegister;
    public MyDuo<Stats, bool> statsInfluencing; //pierce, ricochet and bounce are defined by ProjectileTransporter
    #region ID
    bool HasId() => !string.IsNullOrEmpty(idSpell);
    [Button] [HideIf(nameof(HasId))] [GUIColor("red")]
    void SetId() => idSpell = System.Guid.NewGuid().ToString();
    [ReadOnly] public string idSpell;
    #endregion
    [ReadOnly] public PassData pd;
    public Brain OwnersBrain
    {
        get => _ownersBrain;
        set
        {
            if (_ownersBrain != null)
            {
                Physics.IgnoreCollision(mySphereCollider, OwnersBrain.myCollider, false);
                Physics.IgnoreCollision(myCapsuleCollider, OwnersBrain.myCollider, false);
            }
            
            _ownersBrain = value;
            Physics.IgnoreCollision(mySphereCollider, OwnersBrain.myCollider, false);
            Physics.IgnoreCollision(myCapsuleCollider, OwnersBrain.myCollider, false);
            mySphereCollider.enabled = false;
            myCapsuleCollider.enabled = false;
            switch (colliderType)
            {
                case ColliderType.Sphere:
                    if (ignoreCollisionsWithOwner) Physics.IgnoreCollision(mySphereCollider, OwnersBrain.myCollider);
                    mySphereCollider.enabled = true;
                    break;
                case ColliderType.Capsule:
                    if (ignoreCollisionsWithOwner) Physics.IgnoreCollision(myCapsuleCollider, OwnersBrain.myCollider);
                    myCapsuleCollider.enabled = true;
                    break;
            }

        }
    }
    [ReadOnly, ShowInInspector] Brain _ownersBrain;
    HashSet<Brain> _targetsBuff = new HashSet<Brain>();
    public Phase MyPhase
    {
        get => _phase;
        set
        {
            _phase = value;
            onPhaseChange?.Invoke(value);
            switch (value)
            {
                case Phase.Warning:
                    break;
                case Phase.IntroParticle:
                    visual.PlayDefault();
                    break;
                case Phase.SpellRuns:
                    _timerPhase = 0f;
                    OwnersBrain = pd.myBrain;
                    if (lifeTime == 0f)
                    {
                        StartCoroutine(delaySpellRun());
                        return;
                    
                        IEnumerator delaySpellRun()
                        {
                            yield return new WaitForFixedUpdate();
                            MyPhase = Phase.OutroParticle;
                        }
                    }
                    break;
                case Phase.OutroParticle:
                    visual.StopDefault();
                    _onAfterSpell?.Invoke();
                    foreach (Brain item in _targetsBuff)
                    {
                        if (pd.hasStats)
                        {
                            for (int i = 0; i < pd.stats.Length; i++)
                            {
                                item.character.CharacterInjectData(GenChange.Remove, pd.stats[i]);
                            }
                        }
                        if (!pd.hasEffect) continue;
                        for (int i = 0; i < pd.effects.Length; i++)
                        {
                            item.status.StatusInjectData(GenChange.Remove, pd.effects[i]);
                        }
                    } 
                    StartCoroutine(delayOutro());
                    IEnumerator delayOutro()
                    {
                        YieldInstruction wait = outroParticle ? Ga.me.wait50 : Ga.me.waitEndFrame;
                        yield return wait;
                        MyPhase = Phase.End;
                    }
                    break;
                case Phase.End:
                    Destroy(gameObject);
                    break;
            }
        }
    }
    [ShowInInspector, ReadOnly] Phase _phase;
    
    //used by OrbitalSwords spell
    bool _forcePause;
    public bool ForcePause
    {
        get => _forcePause;
        set
        {
            _forcePause = value;
            if (value)
            {
                visual.StopDefault();
                return;
            }
            visual.PlayDefault();
        }
    } 
    float _timerPhase;
    public FactionToTarget myFactionTarget = FactionToTarget.Enemy;
    public float range = 1f;
    [InfoBox("Range info: in melee transporter defines 'area of effect'. With enemies, mage and archer defines attack distance.")]
    public float areaOfEffect = 1f;
    public float lifeTime;
    public DynamicStats[] dynamic; //negative duration is endless
    public HashSet<Collider> collidersDetected = new HashSet<Collider>();
    [ReadOnly] public Specialty specialty;
    [SerializeField, FoldoutGroup("Events")] UnityEvent<Collider> onTrigEnter;
    [SerializeField, FoldoutGroup("Events")] UnityEvent<Collider> onTrigExit;
    [SerializeField, FoldoutGroup("Events")] UnityEvent<Collision> onCollEnter;
    // [Button]
    // void ShowCollidersDetected()
    // {
    //     foreach (Collider item in collidersDetected)
    //     {
    //         print(item.name);
    //     }
    // }

    #region INITIALIZATION
    /// <summary>
    /// Damage is from inspector, no after spell
    /// </summary>
    public void InitializeMe(Brain brain)
    {
        if (brain == null) //it's a hack, but it works
        {
            print($"Destroying spell {gameObject.name}, no brain");
            Destroy(gameObject);
            return;
        }
        if (!HasId()) print($"{gameObject.name} ID is 0, need to assign ID in inspector!");
        if (isInterrupt) gameObject.layer = LayerMask.NameToLayer(Ga.me.gameData.laySpellInterrupt);
        if (transporter.GetComponent<MeleeTransporter>() != null)
        {
            specialty = Specialty.Melee;
            areaOfEffect = range;
        }
        else if (transporter.GetComponent<ProjectileTransporter>() != null)
        {
            specialty = Specialty.Projectile;
        }
        else specialty = Specialty.General;
        
        mySphereCollider.radius = areaOfEffect * 0.5f;
        myCapsuleCollider.height = areaOfEffect;
        myCapsuleCollider.center = areaOfEffect * 0.5f * Vector3.forward;
        
        OvrPassData ovrPassData = GetComponent<OvrPassData>();
        if (ovrPassData != null) pd = ovrPassData.passData;
        if (pd == null)
        {
            print($"No PassData found, destroying {gameObject.name} spell.");
            Destroy(gameObject);
            return;
        }
        pd.myBrain = brain;
        
        transporter.Spell = this;
        _introParticle = transporter as VisualTransporter;
        visual.Spell = this;
        IIniSpell[] effects = effectGo.GetComponents<IIniSpell>();
        foreach (IIniSpell item in effects)
        {
            item.Spell = this;
        }
        warning.Spell = this;
        MyPhase = Phase.Warning;
    }
    /// <summary>
    /// Damage is from code, no after spell
    /// </summary>
    public void InitializeMe(Brain brain, PassData passData)
    {
        pd = passData;
        InitializeMe(brain); 
    }
    /// <summary>
    /// Damage is from inspector, with after spell
    /// </summary>
    public void InitializeMe(Brain brain, System.Action onAfterSpell)
    {
        _onAfterSpell = onAfterSpell;
        InitializeMe(brain);        
    }
    /// <summary>
    /// Damage is from code, with after spell
    /// </summary>
    public void InitializeMe(Brain brain, PassData passData, System.Action onAfterSpell)
    {
        pd = passData;
        _onAfterSpell = onAfterSpell;
        InitializeMe(brain); 
    }
    #endregion

    void Update()
    {
        switch (MyPhase)
        {
            case Phase.Warning:
                if (_timerPhase >= warning.warningDelay) MyPhase = Phase.IntroParticle;
                break;
            case Phase.IntroParticle:
                if (!_introParticle) MyPhase = Phase.SpellRuns;
                break;
            case Phase.SpellRuns:
                if (lifeTime <= 0) return;
                if (_timerPhase > lifeTime) MyPhase = Phase.OutroParticle;
                break;
        }
        _timerPhase += Time.deltaTime;
    }

    public void HitGeneric<T>(T targetGeneric, out Brain targetsBrain) where T : Component
    {
      //  if (specialty != Specialty.Projectile && termination == Termination.HitAnything) MyPhase = Phase.OutroParticle;
        if (!(targetGeneric.TryGetComponent(out targetsBrain) &&
              Utils.CanTargetFaction(OwnersBrain.Faction, targetsBrain.Faction, myFactionTarget))) return;
        
        onBrainHit?.Invoke(targetsBrain);
        visual.PlayHit();
        if (hasReflected(targetsBrain)) return;
        
       // if (specialty != Specialty.Projectile && termination == Termination.HitBrain) MyPhase = Phase.OutroParticle;
        if (targetsBrain.health.IsImmuneToSpell(idSpell)) return;

        if (pd.hasManaShield) targetsBrain.health.HealthInjectDataManaShield(pd.manaShieldPoints);
        
        moveOverride(targetsBrain);
        
        if (pd.hasEffect)
        {
            for (int i = 0; i < pd.effects.Length; i++)
            {
                targetsBrain.status.StatusInjectData(GenChange.Add, pd.effects[i]);
                if (removeBuffsAfterEnd) _targetsBuff.Add(targetsBrain);
            }
        }
        if (pd.hasStats)
        {
            for (int i = 0; i < pd.stats.Length; i++)
            {
                targetsBrain.character.CharacterInjectData(GenChange.Add, pd.stats[i]);
                if (removeBuffsAfterEnd) _targetsBuff.Add(targetsBrain);
            }
        }
        if (!pd.hasDamage) return;
        if (targetsBrain.status.HasEffect(Status.Effect.Invulnerable))
        {
            Ga.me.uiManager.FloatText(targetsBrain.myTransform.position, "Invulnerable!", Color.brown);
            return;
        }
        targetsBrain.health.HealthInjectDataDamage(pd, canBeBlocked, canBeDodged, specialty);
        return;

        bool hasReflected(Brain brain)
        {
            if (transporter.reflexCount < 0) return false;

            int reflexStat;
            switch (specialty)
            {
                case Specialty.General: //canceled feature
                    reflexStat = brain.character.GetStat(Stats.ReflexSpells);
                    if (Random.value < reflexStat * 0.01f)
                    {
                        transporter.reflexCount--;
                        return true;
                    }
                    break;
                case Specialty.Melee:
                    reflexStat = brain.character.GetStat(Stats.ReflectMelee);
                    if (Random.value < reflexStat * 0.01f)
                    {
                        transporter.reflexCount--;
                        OwnersBrain = brain;
                        pd.DamageIncreasedByReflex(reflexStat);
                        HitGeneric(OwnersBrain, out _);
                        return true;
                    }
                    break;
                case Specialty.Projectile:
                    ProjectileTransporter projectileTransporter = transporter as ProjectileTransporter;
                    if (projectileTransporter is null) return false;
                    reflexStat = brain.character.GetStat(Stats.ReflectProjectiles);
                    if (Random.value < reflexStat * 0.01f)
                    {
                        transporter.reflexCount--;
                        pd.DamageIncreasedByReflex(reflexStat);
                        projectileTransporter.ReflectProjectile(brain);
                        return true;
                    }
                    break;
            }
            return false;
        }
        void moveOverride(Brain brain)
        {
            Vector3 v3 = pd.moveOvrVector;
            switch (pd.moveOverride)
            {
                case MoveOverrideType.None:
                    return;
                case MoveOverrideType.KnockBack:
                    if (v3.Equals(Vector3.zero)) v3 = Utils.Direction(OwnersBrain.myTransform.position, brain.myTransform.position);
                    break;
            }
            brain.loco.InjectData(pd.moveOverride, pd.moveOvrPower, v3);
        }

    }

    //used by Auras, Zones etc...
    public void HitExit(Collider other)
    {
        if (!(other.TryGetComponent(out Brain br) &&
              Utils.CanTargetFaction(OwnersBrain.Faction, br.Faction, myFactionTarget))) return;

        if (pd.hasStats)
        {
            PassData removeContainer = pd;
            for (int i = 0; i < removeContainer.stats.Length; i++)
            {
                br.character.CharacterInjectData(GenChange.Remove, removeContainer.stats[i]);
            }
        }

    }
    
    #region TRIGGERS/COLLSIONS
    
    bool UseTriggers() => !ForcePause && MyPhase == Phase.SpellRuns;
    void OnTriggerEnter(Collider other)
    {
        if (UseTriggers()) onTrigEnter.Invoke(other);
    }
    void OnTriggerExit(Collider other)
    {
        if (UseTriggers()) onTrigExit.Invoke(other);
    }
    void OnCollisionEnter(Collision collision)
    {
        if (UseTriggers()) onCollEnter.Invoke(collision);
    }
    #endregion

    #region STATIC METHODS
    public static SpellMain Sp(SpellMain spell, Brain brain, bool brainsRotation = false)
    {
        return Instantiate(spell, brain.myTransform.position, brainsRotation ? brain.myTransform.rotation : Quaternion.identity, Ga.me.spells.myTransform);
    }
    public static SpellMain Sp(SpellMain spell, Vector3 pos)
    {
        return Instantiate(spell, pos, Quaternion.identity, Ga.me.spells.myTransform);
    }
    public static SpellMain Sp(SpellMain spell, Vector3 pos, Quaternion rot)
    {
        return Instantiate(spell, pos, rot, Ga.me.spells.myTransform);
    }
    #endregion

    #region DYNAMIC METHODS
    public OpSpellData GetOperation(Stats stat)
    {
        foreach (DynamicStats item in dynamic)
        {
            if (item.stat == stat) return item.operation;
        }
        return OpSpellData.None;
    }
    public float GetBaseValue(Stats stat)
    {
        foreach (DynamicStats item in dynamic)
        {
            if (item.stat == stat) return item.baseValue;
        }
        return 0f;
    }
    public void SetFinalValue(Stats stat, float value)
    {
        foreach (DynamicStats item in dynamic)
        {
            if (item.stat != stat) continue;
            item.finalValue = value;
            return;
        }
    }
    #endregion

}
[System.Serializable]
public class DynamicStats
{
    public Stats stat;
    public float baseValue;
    public OpSpellData operation;
    [HideInInspector] public float finalValue;
}



