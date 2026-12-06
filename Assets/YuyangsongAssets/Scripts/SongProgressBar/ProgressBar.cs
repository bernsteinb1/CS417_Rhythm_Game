using System.Text.Json;
using UnityEngine;
using UnityEngine.UI;

public class ProgressBar : MonoBehaviour
{
    public Material sourceMaterial;
    public float fullTilingX = 10f;

    public Level level;
    public Slider slider;
    public float duration = 120f;

    public Image fillImage;
    private Material runtimeMaterial;

    public void SetDuration(float seconds)
    {
        duration = seconds;
    }

    public void SetTime(float seconds)
    {
        slider.value = duration > 0f
            ? Mathf.Clamp01(seconds / duration)
            : 0f;
    }

    public void UpdateTiling(float progress)
    {
        Vector4 tiling = runtimeMaterial.GetVector("_Tiling");
        tiling.x = progress * fullTilingX;
        runtimeMaterial.SetVector("_Tiling", tiling);
    }

    private void Awake()
    {
        runtimeMaterial = new Material(sourceMaterial);
        runtimeMaterial.name = sourceMaterial.name + " (Runtime)";
        fillImage.material = runtimeMaterial;
        UpdateTiling(slider.normalizedValue);
    }

    private void Start()
    {
        if (level == null)
            return;

        using var chart = JsonDocument.Parse(level.song.SongFile.text, new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        });
        SetDuration(chart.RootElement.GetProperty("length").GetSingle());
        SetTime(0f);
    }

    private void Update()
    {
        if (level != null)
            SetTime((float)level.SongTime);
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }
}
