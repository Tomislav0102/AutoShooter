using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class SpellVisual : MonoBehaviour, IIniSpell
{
    enum SizeModifierType
    {
        TransformScale, //ps needs to have empty parent that will be scaled. Ps.transform is never scaled by code because it will have its default scale defined in inspector (e.g. fireball)
        EmissionShape, 
        ShapeGroup,
        ShapeScale,
        VelocityOverLifetime, //not used
        StartSpeed, //flamethrower (capsule collider type)
        OtherNone
    }

    public SpellMain Spell
    {
        get => _spell;
        set
        {
            _spell = value;
            if (!Ga.me.gameData.showParticles) return;
            _spell.onPhaseChange += CallEv_PhaseChange;
            if (psDefault != null)
            {
                _lightDefault = psDefault.GetComponent<Light>();
                if (_lightDefault != null) _lightDefault.enabled = false;
            }
            if (psHit != null)
            {
                _lightHit = psHit.GetComponent<Light>();
                if (_lightHit != null) _lightHit.enabled = false;
            }
            if (myTiledSpriteRenderer != null) myTiledSpriteRenderer.size = new Vector2(myTiledSpriteRenderer.size.x, value.areaOfEffect);
            
            ParticleSystem.ShapeModule shape;
            if (psDefault != null) shape = psDefault.shape;
            switch (sizeModifier)
            {
                case SizeModifierType.EmissionShape:
                    ParticleSystem.EmissionModule emission = psDefault.emission;
                    emission.rateOverTime = value.areaOfEffect * 5;
                    shape.radius = value.areaOfEffect * 0.5f;
                    break;
                case SizeModifierType.ShapeGroup:
                    for (int i = 0; i < psExtra.Length; i++)
                    {
                        ParticleSystem.ShapeModule psShape = psExtra[i].shape;
                        psShape.radius = value.areaOfEffect * 0.5f - 0.1f * i;
                    }
                    break;
                case SizeModifierType.ShapeScale:
                    shape.radius = value.areaOfEffect * 0.5f;
                    break;
                case SizeModifierType.TransformScale:
                    transform.localScale = value.areaOfEffect * Vector3.one;
                    break;
                case SizeModifierType.VelocityOverLifetime: 
                    // ParticleSystem.MainModule myMain = psDefault.main;
                    // myMain.duration = value.lifeTime;
                    // myMain.startLifetime = value.lifeTime;
                    // ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = psDefault.velocityOverLifetime;
                    // velocityOverLifetime.y = (value.transporter as BulletTransporter).speed;
                    break;
                case SizeModifierType.StartSpeed:
                    ParticleSystem.MainModule main = psDefault.main;
                    float speedIncrease = value.areaOfEffect * 3;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(speedIncrease, speedIncrease + 5);
                    break;
                case SizeModifierType.OtherNone:
                    return;
            }
        }
    }
    SpellMain _spell;

    [SerializeField] ParticleSystem psDefault;
    [SerializeField] ParticleSystem[] psExtra;
    Light _lightDefault;
    [SerializeField] ParticleSystem psHit;
    Light _lightHit;
    [SerializeField] SizeModifierType sizeModifier;
    [SerializeField] GameObject go;
    [Tooltip("if != null, SizeModifierType should be Other_None")] [SerializeField] SpriteRenderer myTiledSpriteRenderer;



    public void PlayDefault()
    {
        if (!Ga.me.gameData.showParticles) return;
        if (psDefault != null) psDefault.Play();
        if (_lightDefault != null) StartCoroutine(LightDelay(_lightDefault));
        if (go != null) go.SetActive(true);
    }

    public void StopDefault()
    {
        if (!Ga.me.gameData.showParticles) return;
        if (psDefault != null)  psDefault.Stop();
        if (go != null) go.SetActive(false);
    }

    public void PlayHit()
    {
        if (psHit != null) psHit.Play();
        if (_lightDefault != null) StartCoroutine(LightDelay(_lightDefault));
    }

    public void SetSpawnHeight(float height, float targetHeight = -1)
    {
        Transform targetTr = go == null ? transform : go.transform;
        targetTr.localPosition = new Vector3(0, height, 0);
        if (targetHeight >= 0) StartCoroutine(goToTargetHeight());
        return;

        IEnumerator goToTargetHeight()
        {
            float currentHeight = targetTr.localPosition.y;
            while (Mathf.Abs(currentHeight - targetHeight) > 0.1f)
            {
                currentHeight = Mathf.Lerp(currentHeight, targetHeight, Time.deltaTime);
                targetTr.localPosition = new Vector3(0, currentHeight, 0);
                yield return Ga.me.waitEndFrame;
            }
        }
    }

    IEnumerator LightDelay(Light myLight)
    {
      //  if (myLight == null) yield break;
        myLight.enabled = true;
        float time = 0.4f;
        float intensity = myLight.intensity;
        while (myLight.intensity > 0f)
        {
            myLight.intensity -= Time.deltaTime * intensity /  time;
            yield return Ga.me.waitEndFrame;
        }
        myLight.enabled = false;
    }

    void OnDisable()
    {
        Spell.onPhaseChange -= CallEv_PhaseChange;
    }

    void CallEv_PhaseChange(SpellMain.Phase phase)
    {
        switch (phase)
        {
            case SpellMain.Phase.Warning:
                break;
            case SpellMain.Phase.IntroParticle:
                PlayDefault();
                break;
            case SpellMain.Phase.SpellRuns:
                break;
            case SpellMain.Phase.OutroParticle:
            case SpellMain.Phase.End:
                StopDefault();
                break;
        }
    }
}

