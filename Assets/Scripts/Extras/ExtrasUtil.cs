using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Utilitários das alterações de dezembro (gênero, coração, remédio, pet e rolagem):
/// materiais URP criados em tempo de execução, peças de primitivas sem collider, malha de coração,
/// busca de espaço livre no quarto (por bounds dos renderers, porque a bagunça não tem collider)
/// e sons sintetizados (miado e ronronar).
/// </summary>
public static class ExtrasUtil
{
    static Material baseLit, baseUnlit;
    static Mesh malhaCoracao;

    // ---------------------------------------------------------------- materiais

    static void AcharBases()
    {
        if (baseLit != null && baseUnlit != null) return;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var m = r.sharedMaterial;
            if (m == null || m.shader == null) continue;
            string n = m.shader.name;
            if (baseLit == null && n == "Universal Render Pipeline/Lit" && m.mainTexture == null) baseLit = m;
            if (baseUnlit == null && n == "Universal Render Pipeline/Unlit" && m.mainTexture == null) baseUnlit = m;
            if (baseLit != null && baseUnlit != null) break;
        }
    }

    /// <summary>Material novo (instância desta partida) no mesmo shader do quarto.</summary>
    public static Material Material(Color cor, bool unlit = false, float brilho = 0.3f)
    {
        AcharBases();
        Material m;
        Material b = unlit ? baseUnlit : baseLit;
        if (b != null) m = new Material(b);
        else
        {
            Shader sh = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
        }
        m.name = (unlit ? "Extra_Unlit_" : "Extra_Lit_") + ColorUtility.ToHtmlStringRGB(cor);
        DefinirCor(m, cor);
        if (!unlit && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brilho);
        return m;
    }

    public static void DefinirCor(Material m, Color cor)
    {
        if (m == null) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
        m.color = cor;
    }

    /// <summary>Unlit transparente (para ondas e brilhos que somem aos poucos).</summary>
    public static Material MaterialTransparente(Color cor)
    {
        var m = Material(cor, true);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    // ---------------------------------------------------------------- peças

    /// <summary>Primitiva sem collider (enfeite), posição/escala locais em metros.</summary>
    public static Transform Peca(Transform pai, string nome, PrimitiveType tipo, Vector3 pos, Vector3 escala, Material mat, Vector3 rot = default(Vector3))
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nome;
        var col = g.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        g.transform.SetParent(pai, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(rot);
        g.transform.localScale = escala;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.On;
        return g.transform;
    }

    public static Transform Vazio(Transform pai, string nome, Vector3 pos)
    {
        var g = new GameObject(nome);
        g.transform.SetParent(pai, false);
        g.transform.localPosition = pos;
        return g.transform;
    }

    // ---------------------------------------------------------------- coração

    /// <summary>
    /// Coração achatado no plano XZ, com 1 m de largura, a ponta para -Z e os lobos para +Z.
    /// A altura vai de -1 a 1 (como o cilindro da Unity), então a escala Y define a espessura.
    /// </summary>
    public static Mesh MalhaCoracao()
    {
        if (malhaCoracao != null) return malhaCoracao;
        const int N = 64;
        var contorno = new Vector2[N];
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < N; i++)
        {
            float t = i / (float)N * Mathf.PI * 2f;
            float s = Mathf.Sin(t);
            float x = 16f * s * s * s;
            float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
            contorno[i] = new Vector2(x, y);
            minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
            minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
        }
        float escala = 1f / (maxX - minX);
        float meioY = (minY + maxY) * 0.5f;
        for (int i = 0; i < N; i++) contorno[i] = new Vector2(contorno[i].x * escala, (contorno[i].y - meioY) * escala);
        Vector2 centro = new Vector2(0f, (-2f - meioY) * escala);   // ponto de onde todo o contorno é "visível"

        var v = new List<Vector3>();
        var tri = new List<int>();
        // Tampa de cima (normal +Y). O contorno anda em sentido horário visto de cima.
        int c0 = v.Count; v.Add(new Vector3(centro.x, 1f, centro.y));
        for (int i = 0; i < N; i++) v.Add(new Vector3(contorno[i].x, 1f, contorno[i].y));
        for (int i = 0; i < N; i++) { tri.Add(c0); tri.Add(c0 + 1 + i); tri.Add(c0 + 1 + (i + 1) % N); }
        // Tampa de baixo (normal -Y).
        int c1 = v.Count; v.Add(new Vector3(centro.x, -1f, centro.y));
        for (int i = 0; i < N; i++) v.Add(new Vector3(contorno[i].x, -1f, contorno[i].y));
        for (int i = 0; i < N; i++) { tri.Add(c1); tri.Add(c1 + 1 + (i + 1) % N); tri.Add(c1 + 1 + i); }
        // Lateral.
        for (int i = 0; i < N; i++)
        {
            Vector2 a = contorno[i], b = contorno[(i + 1) % N];
            int k = v.Count;
            v.Add(new Vector3(a.x, 1f, a.y)); v.Add(new Vector3(b.x, 1f, b.y));
            v.Add(new Vector3(a.x, -1f, a.y)); v.Add(new Vector3(b.x, -1f, b.y));
            tri.Add(k); tri.Add(k + 2); tri.Add(k + 1);
            tri.Add(k + 1); tri.Add(k + 2); tri.Add(k + 3);
        }
        malhaCoracao = new Mesh { name = "Coracao" };
        malhaCoracao.SetVertices(v);
        malhaCoracao.SetTriangles(tri, 0);
        malhaCoracao.RecalculateNormals();
        malhaCoracao.RecalculateBounds();
        return malhaCoracao;
    }

    /// <summary>Objeto com a malha de coração (sem collider).</summary>
    public static Transform Coracao(Transform pai, string nome, Vector3 pos, Vector3 escala, Material mat)
    {
        var g = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
        g.transform.SetParent(pai, false);
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        g.GetComponent<MeshFilter>().sharedMesh = MalhaCoracao();
        var r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return g.transform;
    }

    static Sprite spriteCoracao;

    /// <summary>Coração em pixel art (13x12) para a interface.</summary>
    public static Sprite SpriteCoracao()
    {
        if (spriteCoracao != null) return spriteCoracao;
        string[] desenho =
        {
            "..XXX...XXX..",
            ".XXXXX.XXXXX.",
            "XXXXXXXXXXXXX",
            "XXXXXXXXXXXXX",
            "XXXXXXXXXXXXX",
            ".XXXXXXXXXXX.",
            "..XXXXXXXXX..",
            "...XXXXXXX...",
            "....XXXXX....",
            ".....XXX.....",
            "......X......",
            ".............",
        };
        int w = 13, h = desenho.Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, h - 1 - y, desenho[y][x] == 'X' ? Color.white : new Color(1f, 1f, 1f, 0f));
        tex.Apply();
        spriteCoracao = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return spriteCoracao;
    }

    // ---------------------------------------------------------------- espaço livre

    /// <summary>Bounds dos renderers "de bagunça e móveis" (ignora chão, paredes e o que estiver em 'ignorar').</summary>
    public static List<Bounds> Obstaculos(ICollection<Transform> ignorar)
    {
        var lista = new List<Bounds>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            Bounds b = r.bounds;
            if (b.size.x > 3f || b.size.z > 3f) continue;   // chão, paredes, tapetes grandes
            bool fora = false;
            if (ignorar != null)
                foreach (var t in ignorar)
                    if (t != null && r.transform.IsChildOf(t)) { fora = true; break; }
            if (!fora) lista.Add(b);
        }
        return lista;
    }

    /// <summary>Verdadeiro se o retângulo (centro, meia-largura em XZ) entre as alturas yMin e yMax encosta em algum obstáculo.</summary>
    public static bool Ocupado(List<Bounds> obstaculos, Vector3 centro, Vector2 meio, float yMin, float yMax)
    {
        foreach (var b in obstaculos)
        {
            if (b.max.y < yMin || b.min.y > yMax) continue;
            if (b.max.x < centro.x - meio.x || b.min.x > centro.x + meio.x) continue;
            if (b.max.z < centro.z - meio.y || b.min.z > centro.z + meio.y) continue;
            return true;
        }
        return false;
    }

    public static bool TentarBounds(Transform raiz, out Bounds bounds)
    {
        bounds = new Bounds();
        bool achou = false;
        if (raiz == null) return false;
        foreach (var r in raiz.GetComponentsInChildren<Renderer>())
        {
            if (!achou) { bounds = r.bounds; achou = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return achou;
    }

    // ---------------------------------------------------------------- sons

    public static AudioClip Miado()
    {
        const int taxa = 44100;
        const float dur = 0.55f;
        int n = (int)(taxa * dur);
        var d = new float[n];
        float fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)taxa;
            float k = t / dur;
            float f = Mathf.Lerp(620f, 980f, Mathf.Sin(Mathf.Min(1f, k * 1.6f) * Mathf.PI * 0.5f)) - Mathf.Max(0f, k - 0.55f) * 700f;
            fase += 2f * Mathf.PI * f / taxa;
            float env = Mathf.Clamp01(t * 25f) * Mathf.Clamp01((dur - t) * 6f);
            float vogal = 0.5f + 0.5f * Mathf.Sin(k * Mathf.PI);   // "i-a-u"
            d[i] = env * (Mathf.Sin(fase) * 0.55f + Mathf.Sin(fase * 2f) * 0.25f * vogal + Mathf.Sin(fase * 3f) * 0.12f * (1f - vogal)) * 0.6f;
        }
        var c = AudioClip.Create("Miado", n, 1, taxa, false);
        c.SetData(d, 0);
        return c;
    }

    public static AudioClip Ronronar(float dur = 1.6f)
    {
        const int taxa = 22050;
        int n = (int)(taxa * dur);
        var d = new float[n];
        var rnd = new System.Random(7);
        float ruido = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)taxa;
            ruido = Mathf.Lerp(ruido, (float)rnd.NextDouble() * 2f - 1f, 0.08f);
            float pulsos = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 26f)), 3f);   // ~26 "tremidas" por segundo
            float respira = 0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 2f / 0.8f);
            float env = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((dur - t) * 4f);
            d[i] = env * respira * pulsos * (ruido * 0.9f + Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.4f) * 0.7f;
        }
        var c = AudioClip.Create("Ronronar", n, 1, taxa, false);
        c.SetData(d, 0);
        return c;
    }

    public static AudioClip Plim()
    {
        const int taxa = 44100;
        int n = (int)(taxa * 0.5f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)taxa;
            float env = Mathf.Exp(-t * 7f) * Mathf.Clamp01(t * 200f);
            d[i] = env * (Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.25f) * 0.5f;
        }
        var c = AudioClip.Create("Plim", n, 1, taxa, false);
        c.SetData(d, 0);
        return c;
    }
}
