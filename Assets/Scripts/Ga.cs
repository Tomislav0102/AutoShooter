using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class Ga : MonoBehaviour
{
    public static Ga me;
    public static System.Action<Level.Phase> OnLevelPhase;
    public static System.Action<Brain, GenChange> OnBrainAddRemove;
    public static System.Action OnUltimateActivated;

    [SerializeField] GameObject[] players;
    public CameraRig camRig;
    public Drop dropPrefab;
    [SerializeField] Transform parWaypoints;
    [HideInInspector] public Transform[] waypoints;
    public Material matFrozen;

    [FoldoutGroup("Particles prefabs")] 
    public ParticleSystem psWoodBreak, psGenericImpact, psSpawn, psDeath, psDecalFire, psArmorBreak;
    [ReadOnly] public LevelManager levelManager;
    public SoGameData gameData;
    public RunData runData;
    public SoCharacter defCharacter;
    public SpellManager spells;
    public TeamManager team;
    public UiManager uiManager;
    public PoolManager pool;

    #region WAITS
    [HideInInspector] public WaitForEndOfFrame waitEndFrame;
    [HideInInspector] public WaitForSeconds wait01;
    [HideInInspector] public WaitForSeconds wait02;
    [HideInInspector] public WaitForSeconds wait03;
    [HideInInspector] public WaitForSeconds wait05;
    [HideInInspector] public WaitForSeconds wait10;
    [HideInInspector] public WaitForSeconds wait15;
    [HideInInspector] public WaitForSeconds wait20;
    [HideInInspector] public WaitForSeconds wait30;
    [HideInInspector] public WaitForSeconds wait50;
    [HideInInspector] public WaitForSeconds wait100;
    #endregion
    [ReadOnly] public Level.Phase levelPhase;
    [Title("Debug")] 
    public bool debug;
   
    
    void Awake()    
    {
        me = this;
        waypoints = Utils.AllChildren<Transform>(parWaypoints);
        team = new TeamManager();
        runData = new RunData();
        waitEndFrame = new WaitForEndOfFrame();
        wait01 = Utils.GetWait(0.1f);
        wait02 = Utils.GetWait(0.2f);
        wait03 = Utils.GetWait(0.3f);
        wait05 = Utils.GetWait(0.5f);
        wait10 = Utils.GetWait(1f);
        wait15 = Utils.GetWait(1.5f);
        wait20 = Utils.GetWait(2f);
        wait30 = Utils.GetWait(3f);
        wait50 = Utils.GetWait(5f);
        wait100 = Utils.GetWait(10f);
        
        OnLevelPhase += (Level.Phase phase) =>
        {
            levelPhase = phase;
        };

        
#if (UNITY_EDITOR)
#else
        SceneManager.LoadScene(gameData.sceneLevel, LoadSceneMode.Additive);
       // Utils.ActivateOneArrayElement(players, PlayerPrefs.GetInt(gameData.prefsTestChosenPlayer));
#endif
    }

    
    public void BtnRestart()
    {
        SceneManager.LoadScene(gameData.sceneGame);
    }
    public void BtnSpawnEnemies()
    {
       levelManager.DebugSpawnEnemies();
    }
    public void BtnBackToMain()
    {
        SceneManager.LoadScene(gameData.sceneMain);
    }
}


