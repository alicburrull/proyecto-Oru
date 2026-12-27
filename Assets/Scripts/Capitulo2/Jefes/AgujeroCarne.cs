using UnityEngine;

/// <summary>Agujero en una pared de carne. Se hincha para avisar y se abre para dejar salir algo.</summary>
public class AgujeroCarne : MonoBehaviour
{
    public SkinnedMeshRenderer dibujo;
    [HideInInspector] public float hinchado, abierto;

    /// <summary>Hacia dónde mira la boca del agujero.</summary>
    public Vector3 Direccion => transform.forward;

    private float h, a;
    private MaterialPropertyBlock bloque;
    private static readonly int Aviso = Shader.PropertyToID("_Aviso");

    void Awake()
    {
        bloque = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        h = Mathf.Lerp(h, hinchado * (1f - abierto), 1f - Mathf.Exp(-Time.deltaTime * (abierto > 0f ? 26f : 9f)));
        a = Mathf.Lerp(a, abierto, 1f - Mathf.Exp(-Time.deltaTime * (abierto > 0f ? 30f : 7f)));
        float tiembla = hinchado > 0.05f && abierto <= 0f ? Mathf.Sin(Time.time * 34f) * 5f * hinchado : 0f;
        dibujo.SetBlendShapeWeight(0, Mathf.Clamp(h * 100f + tiembla, 0f, 112f));
        dibujo.SetBlendShapeWeight(1, a * 100f);
        bloque.SetFloat(Aviso, h * 0.55f);
        dibujo.SetPropertyBlock(bloque);
    }
}
