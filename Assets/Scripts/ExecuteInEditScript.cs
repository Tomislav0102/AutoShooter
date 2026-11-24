using System;
using UnityEngine;
using Sirenix.OdinInspector;

public class ExecuteInEditScript : MonoBehaviour
{
    public bool isActive;
    public LevelManager lm;
    float[] _prevWeights;
    //
    // [Button]
    // void LevelWeights(int index)
    // {
    //     if (Mathf.Approximately(currentSum(), 1f)) return;
    //
    //     for (int i = 0; i < lm.weights.Length; i++)
    //     {
    //         if (index == i) continue;
    //         lm.weights[i] += (1f - currentSum()) / (lm.weights.Length - 1);
    //         lm.weights[i] = Mathf.Clamp01(lm.weights[i]);
    //     }
    //     while (!Mathf.Approximately(currentSum(), 1f))
    //     {
    //         // print("iterating...");
    //         LevelWeights(index);
    //     }
    //     return;
    //
    //     float currentSum()
    //     {
    //         float val = 0f;
    //         for (int i = 0; i < lm.weights.Length; i++)
    //         {
    //             val += lm.weights[i];
    //         }
    //         return val;
    //     }
    //
    // }
    //
    // [Button]
    // void ResetWeights()
    // {
    //     for (int i = 0; i < lm.weights.Length; i++)
    //     {
    //         lm.weights[i] = 0f;
    //     }
    //
    //     lm.weights[0] = 0.8f;
    // }
    // void Update()
    // {
    //     if (!isActive) return;
    //     if (_prevWeights == null)
    //     {
    //         _prevWeights = lm.weights;
    //     }
    //
    //     for (int i = 0; i < lm.weights.Length; i++)
    //     {
    //         if (Mathf.Approximately(_prevWeights[i], lm.weights[i])) continue;
    //         LevelWeights(i);
    //         return;
    //     }
    // }
}
