using UnityEngine;

/// <summary>
/// Troca o halo redondo do chão (a "Aura" de Cris) por um coração e liga o visual ao estado de Cris:
///  - andando ou interagindo: coração rosado, calmo, respirando devagar;
///  - quanto mais tempo sem interação (GameManager.Alarme), mais ele cresce, fica vermelho vivo,
///    pulsa no ritmo do batimento, solta ondas em volta e acende uma luz vermelha no chão.
/// Fica no próprio objeto do coração; o ExtrasBootstrap monta tudo sozinho ao dar Play.
/// </summary>
public class CoracaoBase : MonoBehaviour
{
    [Header("Cores")]
    public Color corCalma = new Color(1f, 0.62f, 0.72f);
    public Color corAlarme = new Color(1f, 0.08f, 0.14f);
    public Color corBatida = new Color(1f, 0.85f, 0.85f);

    [Header("Tamanho")]
    [Tooltip("Quanto o coração cresce com o alarme no máximo (0,6 = 60% maior).")]
    public float crescimento = 0.6f;
    public float pulsoCalmo = 0.06f;
    public float pulsoAlarme = 0.3f;

    [Header("Ondas e luz")]
    [Tooltip("A partir deste alarme cada batida solta uma onda em volta do coração.")]
    [Range(0f, 1f)] public float alarmeParaOndas = 0.3f;
    public float intensidadeLuzMax = 2.6f;

    Vector3 escalaBase;
    Material mat;
    Transform[] ondas = new Transform[3];
    Material[] matOndas = new Material[3];
    float[] idadeOnda = { 9f, 9f, 9f };
    int proximaOnda;
    float ultimoPulso, pulsoProprio, faseCalma;
    Light luz;

    /// <summary>Converte o halo (cilindro achatado) em coração. Chamado pelo ExtrasBootstrap.</summary>
    public static CoracaoBase Instalar(Transform aura)
    {
        if (aura == null) return null;
        var gm = GameManager.Instance != null ? GameManager.Instance : Object.FindFirstObjectByType<GameManager>();
        if (gm != null && gm.aura == aura) gm.aura = null;   // daqui em diante quem anima é o CoracaoBase
        aura.name = "Coracao_Base";                           // e o GameManager não acha mais "Aura" pelo nome
        var mf = aura.GetComponent<MeshFilter>();
        if (mf != null) mf.sharedMesh = ExtrasUtil.MalhaCoracao();
        var col = aura.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        var c = aura.GetComponent<CoracaoBase>();
        if (c == null) c = aura.gameObject.AddComponent<CoracaoBase>();
        return c;
    }

    void Start()
    {
        escalaBase = transform.localScale;
        if (escalaBase.y > 0.02f) escalaBase.y = 0.004f;
        var r = GetComponent<Renderer>();
        mat = ExtrasUtil.Material(corCalma, true);
        mat.name = "Coracao_Base";
        if (r != null) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        // Ondas: corações vazados que crescem e somem (irmãos do coração, para não herdar o pulso).
        for (int i = 0; i < ondas.Length; i++)
        {
            matOndas[i] = ExtrasUtil.MaterialTransparente(new Color(corAlarme.r, corAlarme.g, corAlarme.b, 0f));
            ondas[i] = ExtrasUtil.Coracao(transform.parent, "Coracao_Onda_" + i, transform.localPosition - Vector3.up * 0.002f, escalaBase, matOndas[i]);
            ondas[i].gameObject.SetActive(false);
        }

        var luzObj = new GameObject("Coracao_Luz");
        luzObj.transform.SetParent(transform.parent, false);
        luzObj.transform.localPosition = transform.localPosition + Vector3.up * 0.35f;
        luz = luzObj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = corAlarme;
        luz.range = 2.4f;
        luz.intensity = 0f;
        luz.shadows = LightShadows.None;
    }

    void LateUpdate()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.aura == transform) gm.aura = null;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float alarme = gm != null ? gm.Alarme : 0f;
        float tensao = gm != null ? gm.Tensao : 0f;
        float pulsoGm = gm != null ? gm.PulsoBatida : 0f;

        // Pulso: o da batida audível; antes do som começar, um pulso próprio cada vez mais rápido.
        bool batidaNova = pulsoGm > 0.95f && ultimoPulso <= 0.95f;
        ultimoPulso = pulsoGm;
        if (pulsoGm <= 0.01f)
        {
            float bpm = Mathf.Lerp(40f, 80f, alarme);
            faseCalma += dt * bpm / 60f;
            if (faseCalma >= 1f) { faseCalma -= 1f; pulsoProprio = 1f; if (alarme > alarmeParaOndas) batidaNova = true; }
        }
        pulsoProprio = Mathf.MoveTowards(pulsoProprio, 0f, dt * 4f);
        float pulso = Mathf.Max(pulsoGm, pulsoProprio * (0.4f + alarme));

        // Tamanho: cresce com o alarme e pulsa a cada batida.
        float amp = Mathf.Lerp(pulsoCalmo, pulsoAlarme, Mathf.Max(alarme, tensao));
        float k = (1f + crescimento * alarme) * (1f + amp * pulso);
        Vector3 e = escalaBase; e.x *= k; e.z *= k;
        transform.localScale = e;

        // Sempre com a ponta virada para a câmera (lido como coração na tela, gire Cris para onde girar).
        Camera cam = Camera.main;
        Vector3 cima = cam != null ? cam.transform.forward : Vector3.forward;
        cima.y = 0f;
        if (cima.sqrMagnitude < 0.0001f) cima = cam != null ? cam.transform.up : Vector3.forward;
        cima.y = 0f;
        if (cima.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(cima.normalized, Vector3.up);

        // Cor: rosado calmo -> vermelho, com um clarão rápido em cada batida forte.
        Color c = Color.Lerp(corCalma, corAlarme, Mathf.SmoothStep(0f, 1f, alarme));
        c = Color.Lerp(c, corBatida, pulso * alarme * 0.45f);
        float brilho = Mathf.Lerp(0.75f, 1.15f, alarme);
        ExtrasUtil.DefinirCor(mat, new Color(Mathf.Min(1f, c.r * brilho), Mathf.Min(1f, c.g * brilho), Mathf.Min(1f, c.b * brilho), 1f));

        if (luz != null)
        {
            luz.intensity = intensidadeLuzMax * alarme * alarme * (0.55f + 0.45f * pulso);
            luz.enabled = luz.intensity > 0.01f;
        }

        // Ondas.
        if (batidaNova && alarme > alarmeParaOndas)
        {
            idadeOnda[proximaOnda] = 0f;
            ondas[proximaOnda].gameObject.SetActive(true);
            proximaOnda = (proximaOnda + 1) % ondas.Length;
        }
        for (int i = 0; i < ondas.Length; i++)
        {
            if (ondas[i] == null || !ondas[i].gameObject.activeSelf) continue;
            idadeOnda[i] += dt;
            float t = idadeOnda[i] / 0.9f;
            if (t >= 1f) { ondas[i].gameObject.SetActive(false); continue; }
            float s = (1f + crescimento * alarme) * Mathf.Lerp(1.05f, 1.9f, t);
            ondas[i].localScale = new Vector3(escalaBase.x * s, escalaBase.y * 0.5f, escalaBase.z * s);
            ondas[i].rotation = transform.rotation;
            ondas[i].localPosition = transform.localPosition - Vector3.up * 0.002f;
            ExtrasUtil.DefinirCor(matOndas[i], new Color(corAlarme.r, corAlarme.g, corAlarme.b, (1f - t) * 0.55f * alarme));
        }
    }
}
