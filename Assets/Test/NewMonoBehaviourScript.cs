using UnityEngine;
using UnityEngine.AI;
using Sirenix.OdinInspector;
using System;
using Unity.Mathematics;

public class NewMonoBehaviourScript : MonoBehaviour
{
    NavMeshAgent _agent;
    public Transform target;
    public float distanceRemaining;
    public float val;


    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
    }

    [Button]
    void Move()
    {
       // _agent.destination = target.position;
       _agent.velocity = val * Vector3.forward;
    }

    [Button]
    void Toggel()
    {

    }

}
