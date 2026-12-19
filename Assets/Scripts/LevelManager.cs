using System.Collections;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class LevelManager : MonoBehaviour
{
    public int myLevel;
    enum WaveSequenceMode
    {
        Timed, //next wave spawns after fixed time
        WaveAfterWave //next wave spawns after previous is killed
    }
    WaveSequenceMode _waveSequence;
    [SerializeField] float waveDuration;
    int _counterWave;
    [SerializeField] EnemyGroup[] allGroups;
    public EnemyGroup testGroup;
    //[SerializeField] MyDuo<Brain, float> pairs; //don't delete because of odin setup (range display in Values)
    public Transform spawnArea, parEnemies;
    [BoxGroup, SerializeField] Transform pointPlayerSpawn, pointPlayerStartMoveTo, pointPlayerExit;
    [BoxGroup, SerializeField] GameObject navObstacleEnter, navObstacleExit;
    public bool InsideLevel(Vector3 myPos)
    {
        if (myPos.y < 0.2f)  return false;
        Vector2 lowerLeft = new Vector2(spawnArea.position.x - spawnArea.localScale.x * 0.5f, spawnArea.position.z - spawnArea.localScale.z * 0.5f);
        Vector2 upperRight = new Vector2(spawnArea.position.x + spawnArea.localScale.x * 0.5f, spawnArea.position.z + spawnArea.localScale.z * 0.5f);
        if (myPos.x <= lowerLeft.x || myPos.x >= upperRight.x ||
            myPos.z <= lowerLeft.y || myPos.z >= upperRight.y) return false;
        
        return true;
    }

    [Title("debug")] 
    public bool useSpawner;
    
    void Start()
    {
        Ga.me.levelManager = this;
        if (useSpawner) Ga.OnLevelPhase?.Invoke(Level.Phase.Started);
        else Ga.OnLevelPhase?.Invoke(Level.Phase.Run);
        SceneManager.SetActiveScene(gameObject.scene);
    }


    void Update()
    {
        if (!useSpawner) return;
        switch (Ga.me.levelPhase)
        {
            case Level.Phase.Started:
                if (Mathf.Approximately(Ga.me.team.playersBrain.agent.remainingDistance, 0f)) Ga.OnLevelPhase?.Invoke(Level.Phase.Run);
                break;
            case Level.Phase.Run:
                break;
            case Level.Phase.Outro:
                if (Mathf.Approximately(Ga.me.team.playersBrain.agent.remainingDistance, 0f)) Ga.OnLevelPhase?.Invoke(Level.Phase.Finished);
                break;
            case Level.Phase.Finished:
                break;
        }
    }

    #region EVENTS
    
    void OnEnable()
    {
        Ga.OnBrainAddRemove += CallEvOnBrainAddRemove;
        Ga.OnLevelPhase += CallEv_OnLevelPhase;
    }

    void OnDisable()
    {
        Ga.OnBrainAddRemove -= CallEvOnBrainAddRemove;
        Ga.OnLevelPhase -= CallEv_OnLevelPhase;
    }

    void CallEvOnBrainAddRemove(Brain brain, GenChange change)
    {
        if (!useSpawner) return;
        switch (change)
        {
            case GenChange.Remove:
                StartCoroutine(delay());

                IEnumerator delay()
                {
                    yield return null;
                    if (parEnemies.childCount == 0) Spawn(); //all enemies are killed and new wave can commence  
                }
                break;
        }
    }

    void CallEv_OnLevelPhase(Level.Phase phase)
    {
        if (!useSpawner) return;
        switch (phase)
        {
            case Level.Phase.Started:
                navObstacleEnter.SetActive(false);
                navObstacleExit.SetActive(true);
                Ga.me.team.playersBrain.myTransform.position = pointPlayerSpawn.position;
                Ga.me.team.playersBrain.agent.destination = pointPlayerStartMoveTo.position;
                break;
            
            case Level.Phase.Run:
                navObstacleEnter.SetActive(true);
                _waveSequence = waveDuration == 0f ? WaveSequenceMode.WaveAfterWave : WaveSequenceMode.Timed;
                switch (_waveSequence)
                {
                    case WaveSequenceMode.Timed:
                        break;
                    case WaveSequenceMode.WaveAfterWave:
                        Spawn();
                        break;
                }
                break;
            
            case Level.Phase.Outro:
                navObstacleExit.SetActive(false);
                Ga.me.team.playersBrain.agent.destination = pointPlayerExit.position;
                break;
            case Level.Phase.Finished:
                break;
        }
    }
    #endregion

    [Button]
    public void DebugSpawnEnemies()
    {
        StartCoroutine(SpawnCoroutine(testGroup));
    }

    void Spawn()
    {
        if (_counterWave >= allGroups.Length)
        {
            //all enemy groups have spawned, this should be end of level
            Ga.OnLevelPhase?.Invoke(Level.Phase.Outro);
            return;
        }
        StartCoroutine(SpawnCoroutine(allGroups[_counterWave]));
        _counterWave++;
    }
    
    IEnumerator SpawnCoroutine(EnemyGroup enGroup)
    {
        int num = Random.Range(enGroup.numOfEnemiesRange.x, enGroup.numOfEnemiesRange.y);
        for (int i = 0; i < num; i++)
        {
            Instantiate(enGroup.brainsRandom[Random.Range(0, enGroup.brainsRandom.Length)], Utils.GetRandomPositionOnMap(spawnArea), Quaternion.identity, parEnemies);
            yield return null;
        }
        for (int i = 0; i < enGroup.brainsGuaranteed.Length(); i++)
        {
            for (int j = 0; j < enGroup.brainsGuaranteed.GetValue(i); j++)
            {
                Instantiate(enGroup.brainsGuaranteed.GetKey(i), Utils.GetRandomPositionOnMap(spawnArea), Quaternion.identity, parEnemies);
                yield return null;
            }
        }
    }

    [System.Serializable]
    public struct EnemyGroup
    {
        [Title("Random")]
        public Brain[] brainsRandom;
        public Vector2Int numOfEnemiesRange;
        [Title("Guaranteed")]
        public MyDuo<Brain, int> brainsGuaranteed;
    }

}
// if (enemyPrefabs == null || enemyPrefabs.Length == 0) return;
//
// numOfEnemies = PlayerPrefs.GetInt(Ga.me.gameData.prefsTestEnemyCount);
// SpawnEnemies();
