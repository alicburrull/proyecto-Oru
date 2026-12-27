using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Capa de parallax en bucle horizontal sin costura.
/// El hijo "content" contiene un periodo completo de sprite centrado en X = 0.
/// Desplazamiento aparente = movimiento de cámara × factor (0 = fijo al fondo, 1 = plano de juego).
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(50)]
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("0 = se queda fijo con la cámara, 1 = se mueve con el plano de juego, >1 = delante del jugador")]
    [Range(0f, 2f)] public float factor = 0.45f;

    [Tooltip("Ancho de un periodo en unidades de mundo (32 × escala del sprite)")]
    public float periodUnits = 32f;

    [Tooltip("Hijo con un periodo del sprite. Se clona a izquierda y derecha al empezar.")]
    public Transform content;

    [Tooltip("Vacío = Camera.main")]
    public Camera targetCamera;

    [Tooltip("Aplica también el parallax en vertical")]
    public bool vertical = true;

    [Tooltip("Repite el dibujo en espejo por arriba y por abajo para que en los saltos altos no se vea dónde acaba")]
    public bool espejoVertical = true;

    [Tooltip("Para niveles con pozos: el dibujo y su espejo se repiten sin fin hacia arriba y hacia abajo")]
    public bool bucleVertical = false;

    private Transform loop;
    private Vector3 startPos;
    private Vector3 camStart;
    private bool ready;
    private float altoDibujo;
    private readonly List<Sprite> recortes = new List<Sprite>();

    void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null || content == null)
        {
            Debug.LogWarning($"[ParallaxLayer] {name}: falta cámara o content; la capa queda fija.", this);
            return;
        }

        startPos = transform.position;
        camStart = targetCamera.transform.position;

        if (espejoVertical) AmpliarEnVertical();

        // Bucle: content + una copia a izquierda y otra a derecha
        loop = new GameObject("Bucle").transform;
        loop.SetParent(transform, false);
        content.SetParent(loop, true);

        for (int k = -1; k <= 1; k += 2)
        {
            Transform copy = Instantiate(content, loop);
            copy.name = content.name + (k < 0 ? "_izq" : "_der");
            copy.localPosition = content.localPosition + new Vector3(k * periodUnits, 0f, 0f);
        }

        ready = true;
    }

    void AmpliarEnVertical()
    {
        foreach (SpriteRenderer original in content.GetComponentsInChildren<SpriteRenderer>())
        {
            if (original.sprite == null) continue;

            Sprite recortado = SinBordes(original.sprite);
            original.sprite = recortado;
            Bounds b = recortado.bounds;
            altoDibujo = b.size.y * original.transform.lossyScale.y;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                GameObject obj = new GameObject(original.name + (lado > 0 ? "_arriba" : "_abajo"));
                obj.transform.SetParent(original.transform, false);
                obj.transform.localPosition = new Vector3(0f, 2f * b.center.y + lado * b.size.y * 0.9995f, 0f);

                SpriteRenderer copia = obj.AddComponent<SpriteRenderer>();
                copia.sprite = recortado;
                copia.flipX = original.flipX;
                copia.flipY = !original.flipY;
                copia.color = original.color;
                copia.sharedMaterial = original.sharedMaterial;
                copia.sortingLayerID = original.sortingLayerID;
                copia.sortingOrder = original.sortingOrder;
            }
        }
    }

    /// <summary>Quita las primeras y últimas filas: al comprimirse quedan algo más oscuras y se vería una línea en la unión.</summary>
    Sprite SinBordes(Sprite s)
    {
        Rect r = s.rect;
        float margen = Mathf.Ceil(r.height * 0.008f);
        Rect dentro = new Rect(r.x, r.y + margen, r.width, r.height - 2f * margen);
        Vector2 pivote = new Vector2(s.pivot.x / dentro.width, (s.pivot.y - margen) / dentro.height);
        Sprite nuevo = Sprite.Create(s.texture, dentro, pivote, s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        nuevo.name = s.name;
        recortes.Add(nuevo);
        return nuevo;
    }

    void OnDestroy()
    {
        foreach (Sprite s in recortes)
        {
            if (s != null) Destroy(s);
        }
    }

    void LateUpdate()
    {
        if (!ready || targetCamera == null) return;

        Vector3 cam = targetCamera.transform.position;
        Vector3 d = cam - camStart;
        float x = startPos.x + d.x * (1f - factor);
        float y = vertical ? startPos.y + d.y * (1f - factor) : startPos.y;
        transform.position = new Vector3(x, y, startPos.z);

        // Recoloca el bucle en el periodo más cercano a la cámara
        float rel = cam.x - x;
        float k = Mathf.Floor((rel + periodUnits * 0.5f) / periodUnits);
        float subida = 0f;
        if (bucleVertical && altoDibujo > 0f)
        {
            // El dibujo y su espejo forman un periodo de dos alturas
            float periodo = altoDibujo * 2f;
            subida = Mathf.Floor((cam.y - (y + content.localPosition.y) + periodo * 0.5f) / periodo) * periodo;
        }
        loop.localPosition = new Vector3(k * periodUnits, subida, 0f);
    }
}
