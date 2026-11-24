using System;
using UnityEngine;
using Sirenix.OdinInspector;
using Random = UnityEngine.Random;

public class ChooseChild : MonoBehaviour
{
    public int startIndex = -1;
    [Button]
    void ChooseRand(int index)
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            transform.GetChild(i).gameObject.SetActive(false);
        }
        if (index < 0 || index >= transform.childCount) index = Random.Range(0, transform.childCount);
        transform.GetChild(index).gameObject.SetActive(true);
    }

    void Start()
    {
        ChooseRand(startIndex);
    }
}
