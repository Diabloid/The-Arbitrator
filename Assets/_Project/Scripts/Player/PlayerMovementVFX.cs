using UnityEngine;

// Процедурні піксельні частинки руху та ударів біля ніг гравця (Land, Roll, Plunge Impact)
public class PlayerMovementVFX : MonoBehaviour
{
    [Header("Точка спавну та освітлення")]
    [SerializeField] private Transform feetAnchor;
    [SerializeField] private Material particleMaterial;

    private ParticleSystem _particleSystem;
    private ParticleSystem.EmitParams _emitParams;

    private void Awake()
    {
        if (feetAnchor == null)
        {
            Transform found = transform.Find("GroundCheck");
            feetAnchor = found != null ? found : transform;
        }

        if (particleMaterial == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                particleMaterial = sr.sharedMaterial;
            }
        }

        SetupParticleSystem();
    }

    private void SetupParticleSystem()
    {
        Transform existing = transform.Find("PixelMovementVFX");
        GameObject vfxObj;
        if (existing != null)
        {
            vfxObj = existing.gameObject;
        }
        else
        {
            vfxObj = new GameObject("PixelMovementVFX");
            vfxObj.transform.SetParent(transform, false);
        }

        vfxObj.transform.position = feetAnchor != null ? feetAnchor.position : transform.position;
        vfxObj.layer = gameObject.layer;

        _particleSystem = vfxObj.GetComponent<ParticleSystem>();
        if (_particleSystem == null)
        {
            _particleSystem = vfxObj.AddComponent<ParticleSystem>();
        }

        var main = _particleSystem.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 96;
        main.startLifetime = 0.35f;
        main.startSpeed = 0f;
        main.startSize = 0.1f;

        var emission = _particleSystem.emission;
        emission.enabled = false;

        var shape = _particleSystem.shape;
        shape.enabled = false;

        // Плавне згасання прозорості до нуля наприкінці життя
        var colorOverLifetime = _particleSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fadeGrad = new Gradient();
        fadeGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fadeGrad);

        // Поступове зменшення розміру пікселя
        var sizeOverLifetime = _particleSystem.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));

        // М'яке гальмування в повітрі
        var limitVel = _particleSystem.limitVelocityOverLifetime;
        limitVel.enabled = true;
        limitVel.limit = 0.4f;
        limitVel.dampen = 0.22f;

        PixelVFXUtility.ApplyCrispPixelShape(_particleSystem);

        ParticleSystemRenderer renderer = vfxObj.GetComponent<ParticleSystemRenderer>();
        PixelVFXUtility.ConfigureRenderer(renderer, "Player", 1, particleMaterial);
    }

    private const float GroundOffsetY = -0.14f;

    // Пил у боки при приземленні (6 частинок)
    public void EmitLandDust()
    {
        if (_particleSystem == null) return;

        Vector3 origin = GetFeetWorldPos();
        Color dustLight = new Color(0.84f, 0.86f, 0.90f, 0.78f);
        Color dustDark = new Color(0.58f, 0.61f, 0.68f, 0.72f);

        for (int i = 0; i < 6; i++)
        {
            float side = (i % 2 == 0) ? -1f : 1f;
            float speedX = side * Random.Range(1.4f, 2.9f);
            float speedY = Random.Range(0.45f, 1.35f);

            EmitPixel(
                origin + new Vector3(side * Random.Range(0.05f, 0.22f), GroundOffsetY + Random.Range(0f, 0.06f), 0f),
                new Vector3(speedX, speedY, 0f),
                Random.Range(0.08f, 0.13f),
                Random.Range(0.24f, 0.36f),
                Color.Lerp(dustDark, dustLight, Random.value)
            );
        }
    }

    // Ривок пилу назад за спину на старті перекату (8 частинок)
    public void EmitRollDust(float facingDir)
    {
        if (_particleSystem == null) return;

        Vector3 origin = GetFeetWorldPos();
        float backDir = facingDir >= 0f ? -1f : 1f;
        Color rollLight = new Color(0.64f, 0.65f, 0.67f, 0.82f);
        Color rollMuted = new Color(0.40f, 0.42f, 0.45f, 0.76f);

        for (int i = 0; i < 8; i++)
        {
            float speedX = backDir * Random.Range(1.8f, 4.1f);
            float speedY = Random.Range(0.20f, 1.25f);

            EmitPixel(
                origin + new Vector3(backDir * Random.Range(0.02f, 0.2f), GroundOffsetY + Random.Range(-0.02f, 0.08f), 0f),
                new Vector3(speedX, speedY, 0f),
                Random.Range(0.08f, 0.14f),
                Random.Range(0.26f, 0.42f),
                Color.Lerp(rollMuted, rollLight, Random.value)
            );
        }
    }

    // Ударний сплеск віялом вліво/вправо при Plunge Impact (16 частинок: уламки + крижані іскри)
    public void EmitPlungeImpactBurst()
    {
        if (_particleSystem == null) return;

        Vector3 origin = GetFeetWorldPos();
        Color stoneDust = new Color(0.75f, 0.78f, 0.84f, 0.9f);
        Color darkDebris = new Color(0.42f, 0.45f, 0.52f, 0.9f);
        Color arcaneSpark = new Color(0.58f, 0.93f, 1f, 0.95f);

        for (int i = 0; i < 16; i++)
        {
            float side = (i % 2 == 0) ? -1f : 1f;
            bool isSpark = i >= 10;

            float speedX = side * Random.Range(isSpark ? 3.2f : 2.2f, isSpark ? 6.8f : 5.4f);
            float speedY = Random.Range(isSpark ? 1.8f : 0.9f, isSpark ? 4.4f : 2.8f);
            Color c = isSpark ? arcaneSpark : Color.Lerp(darkDebris, stoneDust, Random.value);

            EmitPixel(
                origin + new Vector3(side * Random.Range(0.05f, 0.35f), Random.Range(0f, 0.14f), 0f),
                new Vector3(speedX, speedY, 0f),
                Random.Range(isSpark ? 0.08f : 0.1f, isSpark ? 0.13f : 0.16f),
                Random.Range(0.28f, 0.48f),
                c
            );
        }
    }

    private Vector3 GetFeetWorldPos()
    {
        return feetAnchor != null ? feetAnchor.position : transform.position;
    }

    private void EmitPixel(Vector3 pos, Vector3 velocity, float size, float lifetime, Color32 color)
    {
        _emitParams.position = pos;
        _emitParams.velocity = velocity;
        _emitParams.startSize = size;
        _emitParams.startLifetime = lifetime;
        _emitParams.startColor = color;
        _particleSystem.Emit(_emitParams, 1);
    }
}
