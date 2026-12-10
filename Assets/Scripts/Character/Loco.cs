using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class Loco : MonoBehaviour, IIniBrain
{
    [SerializeField] UnityEvent<Brain> brainEv;
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            OvrMotion = false;
            OvrOrientation = false;
            _avoidancePriorityDefault = value.agent.avoidancePriority;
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
    [ReadOnly] public float moveSpeed = 1;
    [SerializeField] protected int knockBackResistance;
    [field: SerializeField, ReadOnly] public bool OvrMotion { get; set; } //can control player, override agent destination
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
    [SerializeField] protected bool isOrientationAlwaysFalse = true;
    [field:SerializeField, ReadOnly] public bool IsMoving { get; private set; }
    Coroutine _pushCoroutine;
    bool _magnetActive;
    enum MoveOverrideType { None, KnockBack, Dash, ConstantDirectional, Magnet }
    MoveOverrideType _currentMoveOverride = MoveOverrideType.None;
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
    public void Orientation(Vector3 lookAtDirection)
    {
        lookAtDirection.y = 0;
        OrientationFinal(lookAtDirection);
    }
    public void Orientation(Transform lookAtPosition)
    {
        if (lookAtPosition == null) return;
        OrientationFinal(Utils.Direction(Br.myTransform.position, lookAtPosition.position));
    }
    void OrientationFinal(Vector3 look)
    {
        if (look.Equals(Vector3.zero)) return;
        
        //instant
        Br.myTransform.rotation = Quaternion.LookRotation(look);
        return;
        
        //animated
        Quaternion rot = Quaternion.LookRotation(look);
        Br.myTransform.rotation = Quaternion.RotateTowards(Br.myTransform.rotation, rot, Ga.me.gameData.agentRotSpeed * Time.deltaTime);
    }

    public void LocoInjectDataDash(int power, Vector2 direction)
    {
        if (_currentMoveOverride == MoveOverrideType.ConstantDirectional) return;
        Vector3 dashDirection = direction.Equals(Vector2.zero) ? Br.myTransform.forward : Utils.MakeV3(direction);
        PushMethod(dashDirection, MoveOverrideType.Dash, power);
    }

    public void LocoInjectDataKnockback(Vector3 center, int power, Vector2 direction)
    {
        if (_currentMoveOverride == MoveOverrideType.ConstantDirectional) return;
        if (Br.character.GetStat(Stats.MoveSpeed) <= 0) return; //rooted agent, knockback should not work?

        Vector3 dirKnockback;
        if (direction.Equals(Vector2.zero)) dirKnockback = Utils.Direction(center, Br.myTransform.position);
        else dirKnockback = Utils.MakeV3(direction);
       PushMethod(dirKnockback, MoveOverrideType.KnockBack, power);
    }

    public void LocoInjectDataConstantDirection(GenActivation activation, Vector3 direction)
    {
        switch (activation)
        {
            case GenActivation.On:
                _currentMoveOverride = MoveOverrideType.ConstantDirectional;
                OvrMotion = true;
                Br.agent.ResetPath();
                Br.agent.velocity = 10f * direction;
                break;
            case GenActivation.Off:
                _currentMoveOverride = MoveOverrideType.None;
                OvrMotion = false;
                break;
        }
    }
    
    void PushMethod(Vector3 dir, MoveOverrideType moveOverrideType = MoveOverrideType.KnockBack, int intensity = 1)
    {
        float timer = Ga.me.gameData.dashTime;
        switch (moveOverrideType)
        {
            case MoveOverrideType.KnockBack:
                if (_currentMoveOverride == MoveOverrideType.Dash) return;
                intensity -= knockBackResistance;
                if (intensity <= 0) return;
                break;
        }
        _currentMoveOverride =  moveOverrideType;
            
        if (_pushCoroutine != null) StopCoroutine(_pushCoroutine);
        _pushCoroutine = StartCoroutine(pushDelay());
        return;
            

        IEnumerator pushDelay()
        {
            OvrMotion = true;
            Br.agent.acceleration = 10;
            Br.agent.velocity = intensity * dir;
            _avoidancePriorityDefault = Br.agent.avoidancePriority;
            if (_currentMoveOverride == MoveOverrideType.Dash) Br.agent.avoidancePriority = 40;
            while (timer > 0f)
            {
                timer -= Time.deltaTime;
                yield return Ga.me.waitEndFrame;
            }
            Br.agent.acceleration = 10000;
            OvrMotion = false;
            if (_currentMoveOverride == MoveOverrideType.Dash) Br.agent.avoidancePriority = _avoidancePriorityDefault;
            _currentMoveOverride = MoveOverrideType.None;
        }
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

