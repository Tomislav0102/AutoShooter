using System;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

public class EnemyLoco : MonoBehaviour, IIniBrain
{
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            _behCurrent = behIdlingDefault;
            value.agent.enabled = true;
            value.agent.angularSpeed = Ga.me.gameData.agentRotSpeed;
            value.agent.updateRotation = false; //orientation is handled by code
        }
    }
    Brain _br;
    public Brain MyTarget
    {
        set
        {
            if (_behCurrent == Behavior.Overriden) return;
            _behCurrent = value is null ? behIdlingDefault: behFightingDefault;
        }
    }
    enum Behavior { Stationary, Roam, Patrol, Follow, Chase, Flee, Overriden }
    [SerializeField] Behavior behIdlingDefault;
    [SerializeField] Behavior behFightingDefault;
    [ReadOnly, ShowInInspector] Behavior _behCurrent;
    [SerializeField] bool useLookAt = true;
    [SerializeField] bool isStationary = false;
    [SerializeField] EnemyCombat eCombat;

    #region MOVEMENT SPECIFIC VARIABLES
    float _timerGeneral;
    float _timerStationary, _timerStationaryMaxTime;
    float StationaryTimeIdle() => Random.Range(5f, 10f);
    float StationaryTimeRotating() => Random.Range(1f, 3f);
    bool _stationaryIsTurning; 
    Vector3 _stationaryRotAxis;
    int _counterWaypoints;
    Transform FollowTarget() //placeholder
    {
        if (_followTarget == null)  _followTarget = Ga.me.team.playersBrain.myTransform;
        return _followTarget;
    }
    Transform _followTarget;
    const float CONST_FollowDistance = 5f;
    Vector3 _overrideVector;
    #endregion
    
    void Update()
    {
        AnimAttackType? animAttackType = eCombat.InAttackRange();
        switch (_behCurrent)
        {
            case Behavior.Stationary:
                stationary();
                break;

            case Behavior.Roam:
                roam();
                void roam()
                {
                    _timerGeneral += Time.deltaTime;
                    if (Br.agent.remainingDistance <= 0.5f || _timerGeneral > 10f)
                    {
                        Vector3 newDestination = Utils.GetRandomPosition(Ga.me.levelManager.spawnArea);
                        Br.agent.destination = newDestination;
                        _timerGeneral = 0f;
                    }
                }
                break;

            case Behavior.Patrol:
                patrol();
                void patrol()
                {
                    if (Ga.me.waypoints == null || Ga.me.waypoints.Length == 0)
                    {
                        _behCurrent = Behavior.Stationary;
                        return;
                    }

                    _timerGeneral += Time.deltaTime;
                    if (Br.agent.remainingDistance <= 0.5f || _timerGeneral > 10f)
                    {
                        Br.agent.destination = Ga.me.waypoints[_counterWaypoints].position;
                        _counterWaypoints = (1 + _counterWaypoints) % Ga.me.waypoints.Length;
                        _timerGeneral = 0f;
                    }
                }
                break;

            case Behavior.Follow:
                follow();
                void follow()
                {
                    if (Utils.Distance(Br.myTransform.position, FollowTarget().position) > CONST_FollowDistance)  Br.agent.destination = FollowTarget().position;
                    else
                    {
                        if (Br.agent.hasPath) Br.agent.ResetPath();
                        stationary();
                    }
                }
                break;

            case Behavior.Chase:
                chase();
                void chase()
                {
                    if (animAttackType == null)
                    {
                        Br.agent.destination = Br.combat.MyTarget.myTransform.position;
                    }
                    else if (Br.agent.hasPath) Br.agent.ResetPath();
                }
                break;

            case Behavior.Flee:
                flee();
                void flee()
                {
                    if (animAttackType == null) return;
                    Vector3 direction = Br.myTransform.position - Br.combat.MyTarget.myTransform.position;
                    direction.y = 0f;
                    direction.Normalize();
                    Vector3 targetPosition = Br.myTransform.position + 2f * direction;
                    NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, 4f, NavMesh.AllAreas);
                    if (!hit.hit) return;
                    Br.agent.destination = hit.position;
                }
                break;
            case Behavior.Overriden:
                overriden();
                void overriden()
                {
                    Br.loco.AttackAnimation(animAttackType);
                    Br.loco.Toggle_Move(false);
                    switch (Br.loco.MoveOverride)
                    {
                        case MoveOverrideType.ConstantDirectional:
                            Br.agent.velocity = _overrideVector;
                            break;
                        case MoveOverrideType.Magnet:
                            if (!Br.agent.hasPath) Br.agent.destination = _overrideVector;
                            Br.agent.speed = 5;
                            break;
                    }
                    lookAtTarget();
                }
                return;
        }
        lookAtTarget();
        Br.loco.AttackAnimation(animAttackType);
        bool canMove = !isStationary && _behCurrent != Behavior.Stationary && animAttackType == null && !Br.loco.IsAttackAnimationPlaying();
        Br.loco.Toggle_Move(canMove);
        Br.agent.speed = canMove ? Br.loco.moveSpeed : 0;
        return;
        
        void stationary()
        {
           // if (!Br.loco.OvrOrientation) return; //maybe will cause bugs
            if (_stationaryIsTurning) Br.myTransform.Rotate(_stationaryRotAxis, _timerStationary * 0.2f);

            _timerStationary += Time.deltaTime;
            if (_timerStationary < _timerStationaryMaxTime) return;
            
            _timerStationary = 0f;
            _stationaryRotAxis = Random.value > 0.5f ? Vector3.up : Vector3.down;
            _timerStationaryMaxTime = _stationaryIsTurning ? StationaryTimeIdle() : StationaryTimeRotating();
            _stationaryIsTurning = !_stationaryIsTurning;
        }

        void lookAtTarget()
        {
            if (!useLookAt) return;
            if (Br.combat.MyTarget is null) return;
            
            Quaternion rot = Quaternion.LookRotation(Utils.Direction(Br.myTransform.position, Br.combat.MyTarget.myTransform.position));
            float t = Br.agent.angularSpeed * Time.deltaTime * Mathf.Deg2Rad;
            Br.myTransform.rotation = Quaternion.Slerp(Br.myTransform.rotation, rot, t);
        }
    }

    public void ForceMoveOverride(Vector3 v3)
    {
        switch (Br.loco.MoveOverride)
        {
            case MoveOverrideType.None:
                _behCurrent = Behavior.Stationary;
                break;
            default:
                _behCurrent = Behavior.Overriden;
                _overrideVector = v3;
                break;
        }
    }


    void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(Br.agent.destination, 0.2f);
    }

}

