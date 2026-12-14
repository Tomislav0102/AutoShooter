using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class Loco : MonoBehaviour, IIniBrain
{
    [SerializeField] UnityEvent<Brain> brainEv;
    [SerializeField] UnityEvent<Vector3> moveOverrideEv; //needed for magnet and const direction
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            OvrOrientation = false;
            _avoidancePriorityDefault = value.agent.avoidancePriority;
            value.agent.acceleration = float.MaxValue;
            myRenderer =  GetComponentInChildren<Renderer>();
            SetMaterial();
            brainEv.Invoke(value);
            moveSpeed = Br.character.GetStat(Stats.MoveSpeed) * 0.1f;
            value.character.onStatChange += (Stats s, float val) =>
            {
                switch (s)
                {
                    case Stats.MoveSpeed:
                        moveSpeed = val * 0.1f;
                        break;
                }
            };
        }
    }
    Brain _br;
    [SerializeField] Renderer myRenderer;
    [SerializeField] Material[] myMaterials;
    public Animator anim;
    [HideInInspector] public float moveSpeed = 1;
    [SerializeField] int knockBackResistance;
    public bool OvrOrientation //has player joystickLookAt, agent.updateRotation
    {
        get => _ovrOrientation;
        set
        {
            _ovrOrientation = value;
            if (value && isOrientationAlwaysFalse) OvrOrientation = false;
        }
    }
    [ShowInInspector, ReadOnly] bool _ovrOrientation;
    [SerializeField] bool isOrientationAlwaysFalse = true;
    
    [field:SerializeField, ReadOnly] public bool IsMoving { get; private set; }
    Coroutine _pushCoroutine;
    public MoveOverrideType MoveOverride
    {
        get => _moDebug;
        private set => _moDebug = value;
    }
    [ReadOnly] MoveOverrideType _moDebug;
    int _avoidancePriorityDefault;
    
    #region ANIMATOR
    int _moveHor = Animator.StringToHash("moveHor");
    int _moveVer = Animator.StringToHash("moveVer");
    int _walk = Animator.StringToHash("walk");
    int _attMelee = Animator.StringToHash("melee");
    int _attRanged = Animator.StringToHash("ranged");
    int _cast = Animator.StringToHash("cast");
    int _hit = Animator.StringToHash("hit");
    int _block = Animator.StringToHash("block");
    int _roll = Animator.StringToHash("roll");
    
    public bool IsAttackAnimationPlaying() => anim.GetCurrentAnimatorStateInfo(0 ).IsTag("Attacks");
    public void AE_Attack(int num) => Br.combat.FromAnimEv_Attack(num);
    public void AE_Ultimate(int num) => Br.combat.FromAnimEv_Ultimate(num);
    public void Direction_Move(float hor, float ver) //player
    {
        IsMoving = !(Mathf.Approximately(hor, 0f) && Mathf.Approximately(ver, 0f));
        anim.SetFloat(_moveHor, hor);
        anim.SetFloat(_moveVer, ver);
    }
    public void Toggle_Move(bool isMoving) //enemy
    {
        IsMoving = isMoving;
        anim.SetBool(_walk, isMoving);
    }
    public void AttackAnimation(AnimAttackType? attackType)
    {
        if (attackType == null)
        {
            anim.SetBool(_attMelee, false);
            anim.SetBool(_attRanged, false);
            return;
        }

        switch (attackType)
        {
            case AnimAttackType.Melee:
                anim.SetBool(_attRanged, false);
                anim.SetBool(_attMelee, true);
                break;
            case AnimAttackType.Ranged:
                anim.SetBool(_attMelee, false);
                anim.SetBool(_attRanged, true);
                break;
            case AnimAttackType.Ultimate:
                anim.SetTrigger(_cast);
                break;
        }
    }
    public void Roll() => anim.SetTrigger(_roll);
    public void Hit() => anim.SetTrigger(_hit);
    public void Block() => anim.SetTrigger(_block);
    #endregion

    #region TOOLS

    public void LocoInjectDash(int power, Vector2 direction)
    {
        if (!CanChangeMoveOverride(MoveOverrideType.Dash)) return;
        
        moveOverrideEv?.Invoke(Vector3.zero);
        Vector3 dashDirection = direction.Equals(Vector2.zero) ? Br.myTransform.forward : Utils.MakeV3(direction);
        PushMethod(dashDirection, power);
    }

    public void LocoInjectKnockback(Vector3 center, int power, Vector2 direction)
    {
        if (Br.character.GetStat(Stats.MoveSpeed) <= 0) return; //rooted agent, knockback should not work?
        if (!CanChangeMoveOverride(MoveOverrideType.KnockBack)) return;
        
        moveOverrideEv?.Invoke(Vector3.zero);
        Vector3 dirKnockback;
        if (direction.Equals(Vector2.zero)) dirKnockback = Utils.Direction(center, Br.myTransform.position);
        else dirKnockback = Utils.MakeV3(direction);
        PushMethod(dirKnockback, power);
    }

    public void LocoInjectOther(MoveOverrideType overrideType, int power, Vector3 v3)
    {
        if (!CanChangeMoveOverride(overrideType)) return;
        int diff = power - knockBackResistance;
        if (diff <= 0) return;
        Br.agent.ResetPath();
        moveOverrideEv?.Invoke(diff * v3);
    }

    
    void PushMethod(Vector3 dir, int intensity = 1)
    {
        float timer = Ga.me.gameData.dashTime;
        switch (MoveOverride)
        {
            case MoveOverrideType.KnockBack:
                intensity -= knockBackResistance;
                if (intensity <= 0)
                {
                    CanChangeMoveOverride(MoveOverrideType.None);
                    moveOverrideEv?.Invoke(Vector3.zero);
                    return;
                }
                break;
        }
            
        if (_pushCoroutine != null) StopCoroutine(_pushCoroutine);
        _pushCoroutine = StartCoroutine(pushDelay());
        return;
            

        IEnumerator pushDelay()
        {
            Br.agent.acceleration = 10;
            Br.agent.velocity = intensity * dir;
            _avoidancePriorityDefault = Br.agent.avoidancePriority;
            if (MoveOverride == MoveOverrideType.Dash) Br.agent.avoidancePriority = 40;
            while (timer > 0f)
            {
                timer -= Time.deltaTime;
                yield return Ga.me.waitEndFrame;
            }
            Br.agent.acceleration = float.MaxValue;
            if (MoveOverride == MoveOverrideType.Dash) Br.agent.avoidancePriority = _avoidancePriorityDefault;
            CanChangeMoveOverride(MoveOverrideType.None);
            moveOverrideEv?.Invoke(Vector3.zero);
        }
    }

    public bool CanChangeMoveOverride(MoveOverrideType newOverride)
    {
        bool canChange = newOverride == MoveOverrideType.None || (int)MoveOverride < (int)newOverride;
        if (canChange) MoveOverride = newOverride;
      //  print($"changed {canChange} from {MoveOverride} to {newOverride}");
        return canChange;
    }
    public void SetMaterial(Material mat = null)
    {
        if (mat == null)
        {
            myRenderer.material = myMaterials[(int)Br.Faction];
            return;
        }
        myRenderer.material = mat;
    }
    #endregion


}

