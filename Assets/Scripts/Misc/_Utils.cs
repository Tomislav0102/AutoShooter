using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Random = UnityEngine.Random;


public static class Utils
{
    public static bool CanTargetFaction(Faction myFaction, Faction target, FactionToTarget targetFaction)
    {
        switch (targetFaction)
        {
            case FactionToTarget.Ally:
                return myFaction == target;
            case FactionToTarget.Enemy:
                return myFaction != target;
            case FactionToTarget.Neutral:
                return true;
        }
        return false;
    }
    
    public static int IndexFromMask(LayerMask mask) //only works if there is 1 layer in LayerMask
    {
        for (int i = 0; i < 32; ++i)
        {
            if ((1 << i) == mask) return i;
        }
        return -1;
    }
    public static int MyLayer(string layerName)
    {
        int lay = LayerMask.NameToLayer(layerName);
        return  (1 << lay);
    }
    public static int MyLayers(string[] layerNames)
    {
        int lay = LayerMask.NameToLayer(layerNames[0]);
        int result = (1 << lay);

        if (layerNames.Length <= 1) return result;
        for (int i = 1; i < layerNames.Length; i++)
        {
            result |= (1 << LayerMask.NameToLayer(layerNames[i]));
        }

        return result;
        // layerMask = (1 << layer); //set layer a layermask
        // layerMask |= (1 << layer); //add layer to layermask
        // layerMask &= ~(1 << layer); //remove layer from layermask
    }
    public static bool IsInLayerMask(GameObject go, LayerMask mask) => (mask & (1 << go.layer)) != 0;
    public static LayerMask CreateLayerMaskFromLayerInt(int layer) => 1 << layer;

    public static Vector2 RotateV2(Vector2 v, float deltaDegrees)
    {
        float deltaRadians = deltaDegrees * Mathf.Deg2Rad;
        return new Vector2
        (
            v.x * Mathf.Cos(deltaRadians) - v.y * Mathf.Sin(deltaRadians),
            v.x * Mathf.Sin(deltaRadians) + v.y * Mathf.Cos(deltaRadians)
        );
    }
    public static Vector2 MakeV2(Vector3 v3) => new Vector2(v3.x, v3.z);
    public static Vector3 MakeV3(Vector2 v2, float height = 0f) => new Vector3(v2.x, height, v2.y);
    public static Vector3 LevelV3(Vector3 v3, float height = 0f) => new Vector3(v3.x, height, v3.z); //it's different from MakeV2!!!!!!!

    public static float Distance(Vector3 v1, Vector3 v2) => Vector2.Distance(MakeV2(v1), MakeV2(v2));
    public static Vector3 Direction(Vector3 fromPos, Vector3 toPos) => MakeV3(MakeV2(toPos) - (MakeV2(fromPos))).normalized;

    public static List<Brain> AllOnScreen(HashSet<Brain> allTargets)
    {
        List<Brain> result = new List<Brain>();
        foreach (Brain item in allTargets)
        {
            Bounds bounds = new Bounds(item.myTransform.position, 0.5f * Vector3.one);
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(Ga.me.camRig.cam);
            if (GeometryUtility.TestPlanesAABB(planes, bounds)) result.Add(item);
        }
        
        return  result;
    }

    public static List<Brain> ChooseGroupTransforms(Vector3 fromPosition,
                                                    HashSet<Brain> allTargets,
                                                    GenDistance distanceType = GenDistance.Closest,
                                                    int count = 1,
                                                    float maxRange = float.PositiveInfinity,
                                                    bool seeInvisible = false)
    {
        List<Brain> result = new List<Brain>();
        if (allTargets.Count == 0 || count <= 0) return result;

        float sqrMaxRange = maxRange * maxRange;
        Dictionary<Brain, float> dic = new Dictionary<Brain, float>();
        foreach (Brain item in allTargets)
        {
            if (!seeInvisible && item.status.HasEffect(Status.Effect.Invisible)) continue;
            float distance = (item.myTransform.position - fromPosition).sqrMagnitude;
            if (distance <= sqrMaxRange) dic.Add(item, distance);
        }
        if (dic.Count == 0) return result;

        List<KeyValuePair<Brain, float>> sorted = dic.ToList();
        sorted.Sort((pair1, pair2) => pair1.Value.CompareTo(pair2.Value));
        Brain[] tempResults = new Brain[sorted.Count];
        int counter = 0;
        foreach (KeyValuePair<Brain, float> item in sorted)
        {
            tempResults[counter] = item.Key;
            counter++;
        }

        int effCount = Mathf.Min(count, tempResults.Length);
        switch (distanceType)
        {
            case GenDistance.Closest:
                for (int i = 0; i < effCount; i++)
                {
                    result.Add(tempResults[i]);
                }
                break;

            case GenDistance.Furthest:
                for (int i = 0; i < effCount; i++)
                {
                    result.Add(tempResults[tempResults.Length - 1 - i]);
                }
                break;

            case GenDistance.Random:
                List<Brain> rdn = Utils.RandomListByType(tempResults.ToList());
                for (int i = 0; i < effCount; i++)
                {
                    result.Add(rdn[i]);
                }
                break;

            case GenDistance.Middle:
                int mid = dic.Count / 2;
                result.Add(tempResults[mid]);
                break;
        }

        return result;
    }

    public static Vector3 GetRandomPositionOnMap(Transform horizontalSurface)
    {
        float width = horizontalSurface.localScale.x * 0.5f;
        float length = horizontalSurface.localScale.z * 0.5f;
        float x = horizontalSurface.position.x + UnityEngine.Random.Range(-width, width);
        float z = horizontalSurface.position.z + UnityEngine.Random.Range(-length, length);
        return new Vector3(x, 0f, z);
    }
    public static Vector3 GetRandomPositionOnScreen(Transform horizontalSurface)
    {
        Vector3 v3 = Vector3.zero;
        bool posFound = false;
        int safeCounter = 0;
        while (!posFound)
        {
            v3 = GetRandomPositionOnMap(horizontalSurface);
            Bounds bounds = new Bounds(v3, 0.5f * Vector3.zero);
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(Ga.me.camRig.cam);
            posFound = GeometryUtility.TestPlanesAABB(planes, bounds);
            safeCounter++;
          //  Debug.Log(safeCounter);
            if (safeCounter > 100) break;
        }
        return v3;
    }

    public static float[] RadialSpreadAngles(int numOfElements, bool fullCircle = true, int arc = 180)
    {
        float angle = 0f;
        float[] result = new float[numOfElements];
        if (fullCircle)
        {
            angle = 360 / (float)numOfElements;
            for (int i = 0; i < numOfElements; i++)
            {
                result[i] = angle * (i + 1) - (360f / numOfElements);
            }
        }
        else
        {
            angle = arc / (float)(numOfElements + 1);
            for (int i = 0; i < numOfElements; i++)
            {
                result[i] = angle * (i + 1) - arc * 0.5f;
            }
        }

        return result;
    }

    static readonly Dictionary<float, WaitForSeconds> WaitDictionary = new Dictionary<float, WaitForSeconds>();
    public static WaitForSeconds GetWait(float time)
    {
        if (WaitDictionary.TryGetValue(time, out WaitForSeconds wait)) return wait;
        WaitDictionary[time] = new WaitForSeconds(time);
        return WaitDictionary[time];
    }
    
    #region NOT USED
    public static Vector2 GetWorldPositionOfCanvasElement(RectTransform rectElement) //sets gameobject behind the UI element
    {
        RectTransformUtility.ScreenPointToWorldPointInRectangle(rectElement, rectElement.position, null, out Vector3 result);
        return result;
    }
    
    public static IEnumerator PositionRects(RectTransform rectLeft, RectTransform rectRight)
    {
        yield return new WaitForEndOfFrame();
        //any textMeshPro.rectTransform needs to have ContentSizeFitter component
        float xOffset = (rectRight.sizeDelta.x + rectLeft.sizeDelta.x) * 0.5f ;
        Vector2 newPos = new Vector2(rectRight.anchoredPosition.x - xOffset - 30, rectRight.anchoredPosition.y);
        rectLeft.anchoredPosition = newPos;
    }

    public static string ThousandsSeparator(int num) => num.ToString("N0").Replace(',', '.');
    
    public static IEnumerator CheckInternetConnection(System.Action<bool> isConnected)
    {
        UnityWebRequest request = new UnityWebRequest("https://google.com");
        yield return request.SendWebRequest();
        if (request.error == null)
        {
            // Debug.Log("success, connected to internet");
            isConnected?.Invoke(true);
        }
        else
        {
            // Debug.Log("no internet connection");
            isConnected?.Invoke(false);
        }
    }
    
    public static void Activation<T>(T tip, GenActivation activation)
    {
        if (tip == null) return;
    
        switch (tip)
        {
            case GameObject go:
            {
                if (go.activeSelf != (activation == GenActivation.On)) go.SetActive(activation == GenActivation.On);
                break;
            }
            case Transform tr:
            {
                if (tr.gameObject.activeSelf != (activation == GenActivation.On)) tr.gameObject.SetActive(activation == GenActivation.On);
                break;
            }
            case Image img:
                img.enabled = activation == GenActivation.On;
                break;
            case MeshRenderer meshRenderer:
                meshRenderer.enabled = activation == GenActivation.On;
                break;
        }
    }
    public static GameObject[] AllChildrenGameObjects(Transform parGos)
    {
        GameObject[] gos = new GameObject[parGos.childCount];
        for (int i = 0; i < gos.Length; ++i)
        {
            gos[i] = parGos.GetChild(i).gameObject;
        }
        return gos;
    }
    public static T[] AllChildren<T>(Transform parTransform) where T : Component
    {
        T[] children = new T[parTransform.childCount];
        for (int i = 0; i < children.Length; ++i)
        {
            children[i] = parTransform.GetChild(i).GetComponent<T>();
        }
        return children;
    }
    public static void ActivateOneArrayElement<T>(T[] arr, int ordinal = System.Int32.MaxValue)
    {
        if (arr == null) return;
        for (int i = 0; i < arr.Length; i++)
        {
            Activation(arr[i], GenActivation.Off);
        }
        if (ordinal < arr.Length) Activation(arr[ordinal], GenActivation.On);
    }
    public static List<int> RandomList(int size)
    {
        List<int> ints = Enumerable.Range(0, size).ToList();
        return RandomListByType(ints);
    }
    public static List<T> RandomListByType<T>(List<T> startList)
    {
        int count = startList.Count;
        List<T> result = new List<T>(count);
        for (int i = 0; i < count; i++)
        {
            T t = startList[Random.Range(0, startList.Count)];
            result.Add(t);
            startList.Remove(t);
        }
        return  result;
        
        System.Random rnd = new System.Random(); 
        IOrderedEnumerable<T> randNums = startList.OrderBy(n => rnd.Next());
        return randNums.ToList();
    }
    #endregion

}




