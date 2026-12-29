using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;


public class Skills : MonoBehaviour, IIniBrain
{
    [HideInInspector] public System.Action<SoSkill> onSkillIncrease;
    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            if (!useShared && !useKnight && !useMage && !useArcher) return; //enemy

            List<SoSkill> tempSkills = new List<SoSkill>();
            if (useShared) tempSkills.AddRange(Resources.LoadAll<SoSkill>("skills shared"));
            if (useKnight) tempSkills.AddRange(Resources.LoadAll<SoSkill>("skills knight"));
            if (useMage) tempSkills.AddRange(Resources.LoadAll<SoSkill>("skills mage"));
            if (useArcher) tempSkills.AddRange(Resources.LoadAll<SoSkill>("skills archer"));
            tempSkills.Add(myBasic);

            int enumLength = System.Enum.GetNames(typeof(SkillId)).Length;
            Dictionary<SkillId, List<SoSkill>> dict = new Dictionary<SkillId, List<SoSkill>>();
            for (int i = 0; i < enumLength; i++)
            {
                dict.Add((SkillId)i, allSkillsByName((SkillId)i));
            }
            List<Group> tempGroups = new List<Group>();
            foreach (KeyValuePair<SkillId, List<SoSkill>> item in dict)
            {
                if (item.Value.Count == 0) continue;
                tempGroups.Add(new Group(item.Value.ToArray()));
            }
            _group = tempGroups.ToArray();
            OvrLevelSpecificSkill(myBasic.skillId);

            //debugs
           // OvrLevelSpecificSkill(SkillId.RotatingSwords, 1);
            if (useKnight)
            {
                OvrLevelSpecificSkill(SkillId.Statue);
                // OvrLevelSpecificSkill(SkillId.ArcaneHarvest);
                // OvrLevelSpecificSkill(SkillId.ExplosiveHit);
                // OvrLevelSpecificSkill(SkillId.GrandCrescendo);
                // OvrLevelSpecificSkill(SkillId.ElementalStrikes);
            }
            if (useMage)
            {
                OvrLevelSpecificSkill(SkillId.Fireball);
               // OvrLevelSpecificSkill(SkillId.RiftOfReprisal);
            }
            if (useArcher)
            {
              //  OvrLevelSpecificSkill(SkillId.ChargeFire);
              //  OvrLevelSpecificSkill(SkillId.ChargeIce); 
              // OvrLevelSpecificSkill(SkillId.ChargeExplode);
              //   OvrLevelSpecificSkill(SkillId.ChargeRoot);
              //   OvrLevelSpecificSkill(SkillId.ChargeHail);
                 OvrLevelSpecificSkill(SkillId.ChargeSplit);
            // OvrLevelSpecificSkill(SkillId.Headshot);
               // OvrLevelSpecificSkill(SkillId.EvasiveRoll);
              //   OvrLevelSpecificSkill(SkillId.Bore);
                // OvrLevelSpecificSkill(SkillId.PointBlankShot);
                // OvrLevelSpecificSkill(SkillId.FlashFoot);
               //  OvrLevelSpecificSkill(SkillId.OpeningVolley);
               //  OvrLevelSpecificSkill(SkillId.DesperateFocus);
                 OvrLevelSpecificSkill(SkillId.SpiritFalcon);
            }
            return;

            List<SoSkill> allSkillsByName(SkillId skillId)
            {
                List<SoSkill> temp = new List<SoSkill>();
                foreach (SoSkill s in tempSkills)
                {
                    if (s.skillId == skillId) temp.Add(s);
                }
                return temp;
            }

        }
    }
    Brain _br;

    [SerializeField] SoSkill[] replacements;
    public SoSkill myBasic, myUltimate;

    [SerializeField] bool useShared, useKnight, useMage, useArcher;
    Group[] _group;
    UiLevelUp _uiLevelUp;
    
    #region DEBUG
    [Title("Debug")]    
    public SoSkill[] skillsToLevel;
    [Button]
    public void LevelAboveSkills()
    {
        for (int i = 0; i < skillsToLevel.Length; i++)
        {
            if (skillsToLevel == null) continue;
            OvrLevelSpecificSkill(skillsToLevel[i].skillId, skillsToLevel[i].level);
        }
    }
    [Button]
    public void SelectNewPossibleSkills()
    {
        HashSet<SoSkill> skills = new HashSet<SoSkill>();

        foreach (Group g in _group)
        {
            if (!g.canAcquire) continue;
            if (myUltimate is not null &&
                g.MySkill().skillType == SkillType.Ultimate && 
                g.skillId != myUltimate.skillId) continue;
            if (g.CanLevel(out SoSkill nextLevelSkill)) skills.Add(nextLevelSkill);
        }

        List<SoSkill> tempSkills = new List<SoSkill>();
        foreach (SoSkill s in skills)
        {
            tempSkills.Add(s);
        }
        tempSkills = Utils.RandomListByType(tempSkills);
        SoSkill[] final = new SoSkill[3 + Br.character.GetStat(Stats.ExtraSkillChoice)];
        for (int i = 0; i < final.Length; i++)
        {
            if (tempSkills.Count > i)
            {
                final[i] = tempSkills[i];
                continue;
            }
            final[i] = replacements[Random.Range(0, replacements.Length)];
        }
        _uiLevelUp.InjectSkills(final);
    }
    [Button]
    void GetImprovedMagicMissile()
    {
        OvrLevelSpecificSkill(SkillId.ImprovedMagicMissile);
    }
    #endregion

    void Start()
    {
        _uiLevelUp = Ga.me.uiManager.PanelByType(PanelType.LevelUp).GetComponent<UiLevelUp>();
    }

    void OvrLevelSpecificSkill(SkillId skillId, int level = 0)
    {
        foreach (Group g in _group)
        {
            if (g.skillId != skillId) continue;
            g.levelCurrent = level;
            StartCoroutine(delay(g)); //debug
            return;
        }
        return;
        IEnumerator delay(Group g)
        {
            yield return Ga.me.waitEndFrame;
            onSkillIncrease?.Invoke(g.MySkill());
        }
    }
    public void SkillIncrease(SkillId skillId)
    {
        if (skillId == SkillId.ReplacementGold)
        {
            onSkillIncrease?.Invoke(replacements[0]);
            return;
        }
        if (skillId == SkillId.ReplacementHeal)
        {
            onSkillIncrease?.Invoke(replacements[1]);
            return;
        }
        foreach (Group g in _group)
        {
            if (g.skillId != skillId) continue;
            if (!g.CanLevel(out _)) return;
            g.levelCurrent++;
            onSkillIncrease?.Invoke(g.MySkill());
            break;
        }
    }

    [System.Serializable]
    public class Group
    {
        [FormerlySerializedAs("skillName")] public SkillId skillId;
        public bool canAcquire; //true by default, some skills have requirements (e.g. after finishing the game once)
        public int levelCurrent;
        SoSkill[] _mySkills;

        public Group(SoSkill[] skills)
        {
            canAcquire = true;
            levelCurrent = -1;
            _mySkills = skills;
            skillId = _mySkills[0].skillId;
        }
        public SoSkill MySkill()
        {
            return levelCurrent < 0 ? _mySkills[0] : _mySkills[levelCurrent];
        }
        public bool CanLevel(out SoSkill nextLevelSkill) 
        {
            if (levelCurrent + 1 < _mySkills.Length)
            {
                nextLevelSkill = _mySkills[levelCurrent + 1];
                return true;
            }
            nextLevelSkill = null;
           // print("Can't level " + skillName + ". Maxed out." );
            return false;
        }
    }

    //not optimized
    bool TryGetFromGroup(SkillId skillId, out SoSkill skill)
    {
        skill = null;
        foreach (Group item in _group)
        {
            if (item.skillId != skillId) continue;
            if (!item.canAcquire) return false;
            if (item.levelCurrent < 0) return false;
            skill = item.MySkill();
            return true;
        }
        skill = null;
        return false;
    }
    SoSkill[] CurrentSkills()
    {
        List<SoSkill> sk = new List<SoSkill>();
        foreach (Group item in _group)
        {
            if (!item.canAcquire) continue;
            if (item.levelCurrent < 0) continue;
            sk.Add(item.MySkill());
        }
        return sk.ToArray();
    }




}


