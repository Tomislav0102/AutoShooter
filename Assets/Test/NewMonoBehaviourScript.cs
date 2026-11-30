using UnityEngine;
using Sirenix.OdinInspector;

public class NewMonoBehaviourScript : MonoBehaviour
{
    public int num;
    public string st;
    public MyClass myClass;
}

[System.Serializable]
public class MyClass
{
    public float fl;
}
