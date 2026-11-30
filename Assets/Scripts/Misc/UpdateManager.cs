using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Optimization monobehaviour. Can run updates for other monobehaviours if they have appropriate interface
/// Not used anywhere, probably redundant (compiler does this anyway)
/// </summary>
public class UpdateManager : MonoBehaviour
{
    public List<IUpdates> myUpdates;
    void Update()
    {
        for (int i = 0; i < myUpdates.Count; i++)
        {
            myUpdates[i].UpdateLoop();
        }
    }

    void FixedUpdate()
    {
        for (int i = 0; i < myUpdates.Count; i++)
        {
            myUpdates[i].FixedUpdateLoop();
        }
    }

    void LateUpdate()
    {
        for (int i = 0; i < myUpdates.Count; i++)
        {
            myUpdates[i].LateUpdateLoop();
        }
    }
    
}

public interface IUpdates
{
    void UpdateLoop();
    void FixedUpdateLoop();
    void LateUpdateLoop();
}
