using UnityEngine;

// Атмосферні теплі іскри та попіл поверх анімованого фону головного меню
public class MenuEmbersVFX : MonoBehaviour
{
    [Header("Налаштування частинок меню")]
    [SerializeField] private float emissionRate = 18f;
    [SerializeField] private Vector2 spawnBoxSize = new Vector2(18.5f, 2.2f);
    [SerializeField] private int sortingOrder = -1;

    private ParticleSystem _particleSystem;

    private void Awake()
    {
        SetupEmbers();
    }

    private void SetupEmbers()
    {
        _particleSystem = GetComponent<ParticleSystem>();
        if (_particleSystem == null)
        {
            _particleSystem = gameObject.AddComponent<ParticleSystem>();
        }

        var main = _particleSystem.main;
        main.playOnAwake = true;
        main.duration = 8f;
        main.loop = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 160;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.105f);

        Color warmEmber = new Color(1f, 0.62f, 0.24f, 0.85f);
        Color paleAsh = new Color(0.98f, 0.85f, 0.62f, 0.45f);
        main.startColor = new ParticleSystem.MinMaxGradient(warmEmber, paleAsh);

        var emission = _particleSystem.emission;
        emission.enabled = true;
        emission.rateOverTime = emissionRate;

        var shape = _particleSystem.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(spawnBoxSize.x, spawnBoxSize.y, 0.1f);

        // Легкий бічний вітерець вправо-вгору
        var velOverLifetime = _particleSystem.velocityOverLifetime;
        velOverLifetime.enabled = true;
        velOverLifetime.space = ParticleSystemSimulationSpace.Local;
        velOverLifetime.x = new ParticleSystem.MinMaxCurve(0.08f, 0.32f);
        velOverLifetime.y = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);

        // Органічне похитування іскор у повітрі
        var noise = _particleSystem.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.45f;
        noise.scrollSpeed = 0.25f;
        noise.damping = true;

        // Плавна поява знизу і згасання вгорі
        var colorOverLifetime = _particleSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.95f, 0.75f, 0.55f), 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.12f),
                new GradientAlphaKey(0.85f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

        var sizeOverLifetime = _particleSystem.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.35f));

        PixelVFXUtility.ApplyCrispPixelShape(_particleSystem);

        ParticleSystemRenderer renderer = GetComponent<ParticleSystemRenderer>();
        PixelVFXUtility.ConfigureRenderer(renderer, "Default", sortingOrder, null);

        _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        _particleSystem.Play();
    }
}
