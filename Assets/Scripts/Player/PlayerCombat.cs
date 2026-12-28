using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

public class PlayerCombat : MonoBehaviour, IIniBrain, ITargetTracker
{
    public Brain Br { get; set; }
    public Brain MyTarget
    {
        set
        {
            if (value == null)
            {
                playerLoco.Alert = Alertness.Relaxed;
                return;
            }
            if (playerLoco.Alert == Alertness.IgnoreAnimConstraint) return;
            playerLoco.Alert = Br.combat.distanceToTarget > engageRange ? Alertness.Alarmed : Alertness.Fighting;
        }
    }

    public AnimAttackType animAttackType;
    public int engageRange = 10;
    [SerializeField] PlayerLoco playerLoco;
    public ParticleSystem psCast;
    [ReadOnly] public int numOfProjectiles = 1;

    void OnEnable()
    {
        Ga.OnUltimateActivated += CallEv_OnUltimateActivated;
    }
    void OnDisable()
    {
        Ga.OnUltimateActivated -= CallEv_OnUltimateActivated;
    }
    void CallEv_OnUltimateActivated()
    {
        Br.loco.AttackAnimation(AnimAttackType.Ultimate);
    }
}

