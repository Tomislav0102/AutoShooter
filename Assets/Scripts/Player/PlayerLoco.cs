using System;
using System.Collections;
using UnityEngine;
using Sirenix.OdinInspector;
using UnityEngine.AI;
using UnityEngine.Serialization;
using UnityEngine.Animations.Rigging;


public class PlayerLoco : MonoBehaviour, IIniBrain
{
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            Ga.me.team.playersBrain = value;
            value.agent.updateRotation = false;
        }
    }
    Brain _br;
    [SerializeField] bool lookAtTarget = true;
    [SerializeField] MultiRotationConstraint rotationConstraint;
    [SerializeField] PlayerCombat playerCombat;
    
    [SerializeField] ParticleSystem weaponTrail;
    public Alertness Alert
    {
        get => _alertnessDebug;
        set
        {
            if (value == _alertnessDebug) return;
            _alertnessDebug = value;
            Br.loco.anim.SetLayerWeight(1, 1);
            rotationConstraint.weight = 0;
            //  if (weaponTrail != null) weaponTrail.Stop();
            switch (_alertnessDebug)
            {
                case Alertness.Relaxed:
                    Br.loco.AttackAnimation(null);
                    Br.loco.anim.SetLayerWeight(1, 0);
                    break;
                case Alertness.Alarmed:
                    Br.loco.AttackAnimation(null);
                    break;
                case Alertness.Fighting:
                    //  if (weaponTrail != null) weaponTrail.Play();
                    Br.loco.AttackAnimation(playerCombat.animAttackType);
                    rotationConstraint.weight = 1;
                    break;
                case Alertness.IgnoreAnimConstraint:
                    break;
            }

        }
    }
    [ShowInInspector, ReadOnly] Alertness _alertnessDebug;
    [HideInInspector] public Vector2 effJoystickValue;

    void OnEnable()
    {
        Ga.OnLevelPhase += CallEv_OnLevelPhase;
    }

    void OnDisable()
    {
        Ga.OnLevelPhase -= CallEv_OnLevelPhase;
    }
    
    void CallEv_OnLevelPhase(Level.Phase phase)
    {
        switch (phase)
        {
            case Level.Phase.Started:
                playerScripted();
                break;
            case Level.Phase.Run:
                Br.agent.ResetPath();
                break;
            case Level.Phase.Outro:
                playerScripted();
                break;
            case Level.Phase.Finished:
                break;
        }
        return;

        void playerScripted()
        {
            Alert = Alertness.Relaxed;
            Br.agent.updatePosition = true;
            Br.agent.updateRotation = true;
            Br.agent.speed = Br.loco.moveSpeed;
            Br.loco.Direction_Move(0, 1);
        }
    }
    void Update()
    {
        switch (Ga.me.levelPhase)
        {
            case Level.Phase.Started:
                break;
            case Level.Phase.Run:
                if (Br.loco.MoveOverride != MoveOverrideType.None) return;
                orientation();
                move();

                void orientation()
                {
                    float camAngle = Ga.me.camRig.myTransform.eulerAngles.y;
                    effJoystickValue = Quaternion.Euler(0, 0, -camAngle) * Ga.me.uiManager.joystick.value;
                    Vector3 myForward;
                    if (lookAtTarget && Br.combat.MyTarget != null) myForward = Utils.Direction(Br.myTransform.position, Br.combat.MyTarget.myTransform.position);
                    else myForward = Utils.MakeV3(effJoystickValue);
                    if (myForward.Equals(Vector3.zero)) return;
                    
                    Br.myTransform.rotation = Quaternion.LookRotation(myForward);
                }
                void move()
                {
                    float dotVer = Vector3.Dot(Utils.MakeV3(effJoystickValue), Br.myTransform.forward);
                    float dotHor = Vector3.Dot(Utils.MakeV3(effJoystickValue), Br.myTransform.right);
                    Br.loco.Direction_Move(dotHor, dotVer);
                    Br.agent.velocity = Br.loco.moveSpeed * Utils.MakeV3(effJoystickValue);
                }
                break;
            
            case Level.Phase.Outro:
                break;
            case Level.Phase.Finished:
                Br.loco.Direction_Move(0, 0);
                break;
        }
    }
}
