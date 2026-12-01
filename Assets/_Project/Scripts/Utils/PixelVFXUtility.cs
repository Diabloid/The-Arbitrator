using UnityEngine;

// Загальні утиліти для процедурних піксельних VFX (без зовнішніх текстур і замилених кіл)
public static class PixelVFXUtility
{
    private static Sprite _crispPixelSprite;
    private static Material _unlitSpriteMaterial;

    // Повертає кешований 4x4 білий спрайт із FilterMode.Point для ідеально чітких пікселів
    public static Sprite GetCrispPixelSprite()
    {
        if (_crispPixelSprite != null) return _crispPixelSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "ProceduralCrispPixel"
        };

        Color32[] pixels = new Color32[16];
        Color32 white = new Color32(255, 255, 255, 255);
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = white;
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        _crispPixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        _crispPixelSprite.name = "ProceduralCrispPixelSprite";
        return _crispPixelSprite;
    }

    // Призначає частинкам чіткий піксельний спрайт через TextureSheetAnimation (Sprites mode)
    public static void ApplyCrispPixelShape(ParticleSystem ps)
    {
        if (ps == null) return;

        var texAnim = ps.textureSheetAnimation;
        texAnim.enabled = true;
        texAnim.mode = ParticleSystemAnimationMode.Sprites;

        while (texAnim.spriteCount > 0)
        {
            texAnim.RemoveSprite(0);
        }

        texAnim.AddSprite(GetCrispPixelSprite());
    }

    // Налаштовує рендерер частинок із потрібним матеріалом і шаром сортування
    public static void ConfigureRenderer(ParticleSystemRenderer renderer, string sortingLayerName, int sortingOrder, Material litMaterial = null)
    {
        if (renderer == null) return;

        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingLayerName = sortingLayerName;
        renderer.sortingOrder = sortingOrder;

        if (litMaterial != null)
        {
            renderer.sharedMaterial = litMaterial;
        }
        else if (renderer.sharedMaterial == null || renderer.sharedMaterial.name.StartsWith("Default-Particle"))
        {
            if (_unlitSpriteMaterial == null)
            {
                Shader spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (spriteShader == null) spriteShader = Shader.Find("Sprites/Default");

                if (spriteShader != null)
                {
                    _unlitSpriteMaterial = new Material(spriteShader) { name = "ProceduralPixelParticleMat" };
                }
            }

            if (_unlitSpriteMaterial != null)
            {
                renderer.sharedMaterial = _unlitSpriteMaterial;
            }
        }
    }
}
