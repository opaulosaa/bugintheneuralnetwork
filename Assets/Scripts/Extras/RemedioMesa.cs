using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Remédio na escrivaninha, como um lembrete que ajuda com a ansiedade e a depressão.
///  - Quando Cris fica muito tempo sem interagir e o coração acelera, chega um lembrete do celular
///    ("17h, hora do remédio") e o frasco acende com um marcador piscando em cima.
///  - Aperte E perto do frasco: um painel explica que é o remédio receitado, para tomar no horário.
///    Tomar acalma o coração e devolve um pouco de Vontade (uma vez só: é a dose do dia).
///  - Depois de tomado, o frasco vira um atalho para respirar junto (inspira 4, segura 2, solta 4),
///    deixando claro que tomar mais não ajuda.
/// Montado sozinho em cima da escrivaninha (ou num objeto "Ancora_Remedio", se existir na cena).
/// </summary>
public class RemedioMesa : Interactable
{
    [Header("Lembrete")]
    [Tooltip("Alarme (GameManager) a partir do qual o lembrete aparece.")]
    [Range(0f, 1f)] public float alarmeParaLembrete = 0.45f;
    [Tooltip("Mesmo sem ansiedade, lembra depois de tantos segundos de jogo.")]
    public float lembrarDepoisDe = 90f;
    public float intervaloLembretes = 45f;

    [Header("Efeito")]
    public float vontadeAoTomar = 12f;
    public float vontadeAoRespirar = 6f;

    bool tomado, respirando, aberto, lembreteAtivo;
    float proximoLembrete, tempoJogo;
    Transform marcador, agua, tampa;
    Light brilho;
    AudioSource fonte;
    AudioClip plim;

    GameObject painel;
    Text titulo, corpo, contagem;
    Button botaoA, botaoB;
    Text rotuloA, rotuloB;
    RectTransform bolha;
    Image icone;
    Coroutine respiracao;

    public override bool PainelAberto => aberto;
    public override void FecharPainel() { Fechar(); }

    // ---------------------------------------------------------------- montagem

    public static RemedioMesa Instalar()
    {
        Vector3 pos; Quaternion rot;
        GameObject ancora = GameObject.Find("Ancora_Remedio");
        if (ancora != null) { pos = ancora.transform.position; rot = ancora.transform.rotation; }
        else if (!AcharLugarNaMesa(out pos, out rot)) { Debug.LogWarning("RemedioMesa: escrivaninha não encontrada; remédio não foi colocado."); return null; }

        var raiz = new GameObject("Remedio_Mesa");
        raiz.transform.SetPositionAndRotation(pos, rot);
        var r = raiz.AddComponent<RemedioMesa>();
        r.Construir();
        return r;
    }

    static bool AcharLugarNaMesa(out Vector3 pos, out Quaternion rot)
    {
        pos = Vector3.zero; rot = Quaternion.identity;
        Transform mesa = null;
        var p1 = Object.FindFirstObjectByType<PuzzlePriorityQueue>();
        if (p1 != null) mesa = p1.transform;
        if (mesa == null) { var g = GameObject.Find("Mesa_PostIts"); if (g != null) mesa = g.transform; }
        if (mesa == null) return false;
        Transform visual = mesa.Find("VisualModelo");
        if (visual == null) visual = mesa;
        Bounds b;
        if (!ExtrasUtil.TentarBounds(visual, out b)) return false;

        var ignorar = new System.Collections.Generic.List<Transform> { visual };
        var gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null && gm.faiscaPlayer != null) ignorar.Add(gm.faiscaPlayer.transform);
        var obst = ExtrasUtil.Obstaculos(ignorar);
        float topo = b.max.y;

        // Eixo da profundidade (frente/fundo) e do comprimento da mesa; a frente é o lado mais perto do centro do quarto.
        bool longaEmZ = b.size.z >= b.size.x;
        Vector3 eixoProf = longaEmZ ? Vector3.right : Vector3.forward;
        Vector3 eixoComp = longaEmZ ? Vector3.forward : Vector3.right;
        float prof = longaEmZ ? b.size.x : b.size.z;
        float comp = longaEmZ ? b.size.z : b.size.x;
        float sinalFrente = Vector3.Dot(-b.center, eixoProf) >= 0f ? 1f : -1f;

        float[] fProf = { 0.4f, 0.34f, 0.26f, 0.18f, 0.1f };   // a partir do centro, rumo à frente
        float[] fComp = { -0.42f, 0.42f, -0.36f, 0.36f, -0.3f, 0.3f, -0.22f, 0.22f, -0.14f, 0.14f, 0f };
        Vector3 centroTopo = new Vector3(b.center.x, topo, b.center.z);
        foreach (float fp in fProf)
            foreach (float fc in fComp)
            {
                Vector3 p = centroTopo + eixoProf * (sinalFrente * fp * prof) + eixoComp * (fc * comp);
                float paraDentro = -Mathf.Sign(fc == 0f ? 1f : fc);   // copo fica do lado de dentro da mesa
                Vector3 meioPegada = p + eixoComp * (paraDentro * 0.05f);
                Vector2 meio = longaEmZ ? new Vector2(0.08f, 0.13f) : new Vector2(0.13f, 0.08f);
                if (ExtrasUtil.Ocupado(obst, meioPegada, meio, topo + 0.004f, topo + 0.45f)) continue;
                pos = p;
                rot = Quaternion.LookRotation(eixoComp * paraDentro, Vector3.up);
                return true;
            }
        // Sem espaço livre: ponta da mesa, na frente.
        pos = centroTopo + eixoProf * (sinalFrente * 0.35f * prof) + eixoComp * (-0.42f * comp);
        rot = Quaternion.LookRotation(eixoComp, Vector3.up);
        return true;
    }

    void Construir()
    {
        textoPrompt = "Aperte E: remédio das 17h";
        // Fica na ponta da escrivaninha: com este desconto, na metade de cá da mesa o E escolhe o remédio
        // e no meio/outra metade continua escolhendo o puzzle 1.
        prioridade = 0.35f;
        Transform t = transform;
        var ambar = ExtrasUtil.Material(new Color(0.88f, 0.48f, 0.14f), false, 0.75f);
        var branco = ExtrasUtil.Material(new Color(0.95f, 0.95f, 0.93f), false, 0.4f);
        var vidro = ExtrasUtil.Material(new Color(0.80f, 0.90f, 1f), false, 0.9f);
        var azul = ExtrasUtil.Material(new Color(0.35f, 0.62f, 0.96f), false, 0.9f);
        var laranja = ExtrasUtil.Material(new Color(1f, 0.6f, 0.25f), false, 0.5f);

        ExtrasUtil.Peca(t, "Frasco", PrimitiveType.Cylinder, new Vector3(0f, 0.055f, 0f), new Vector3(0.075f, 0.055f, 0.075f), ambar);
        ExtrasUtil.Peca(t, "Rotulo", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(0.078f, 0.024f, 0.078f), branco);
        tampa = ExtrasUtil.Peca(t, "Tampa", PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.082f, 0.012f, 0.082f), branco);
        ExtrasUtil.Peca(t, "Comprimido_1", PrimitiveType.Capsule, new Vector3(0.055f, 0.007f, -0.035f), new Vector3(0.014f, 0.012f, 0.014f), branco, new Vector3(0f, 30f, 90f));
        ExtrasUtil.Peca(t, "Comprimido_2", PrimitiveType.Capsule, new Vector3(0.065f, 0.007f, -0.01f), new Vector3(0.014f, 0.012f, 0.014f), laranja, new Vector3(0f, -20f, 90f));
        ExtrasUtil.Peca(t, "Copo", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0.1f), new Vector3(0.068f, 0.05f, 0.068f), vidro);
        agua = ExtrasUtil.Peca(t, "Agua", PrimitiveType.Cylinder, new Vector3(0f, 0.062f, 0.1f), new Vector3(0.07f, 0.034f, 0.07f), azul);

        var mat = ExtrasUtil.Material(new Color(1f, 0.82f, 0.35f), true);
        marcador = ExtrasUtil.Peca(t, "Marcador", PrimitiveType.Cube, new Vector3(0f, 0.36f, 0.04f), Vector3.one * 0.055f, mat, new Vector3(45f, 0f, 45f));
        marcador.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        marcador.gameObject.SetActive(false);

        var luz = new GameObject("Remedio_Brilho");
        luz.transform.SetParent(t, false);
        luz.transform.localPosition = new Vector3(0f, 0.25f, 0.05f);
        brilho = luz.AddComponent<Light>();
        brilho.type = LightType.Point;
        brilho.color = new Color(1f, 0.78f, 0.4f);
        brilho.range = 1.3f;
        brilho.intensity = 0f;
        brilho.shadows = LightShadows.None;

        var col = gameObject.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.28f;
        col.center = new Vector3(0f, 0.08f, 0.05f);

        fonte = gameObject.AddComponent<AudioSource>();
        fonte.playOnAwake = false;
        fonte.spatialBlend = 0f;
        plim = ExtrasUtil.Plim();
    }

    // ---------------------------------------------------------------- lembrete

    void Update()
    {
        var gm = GameManager.Instance;
        float dt = Time.deltaTime;
        if (dt <= 0f || gm == null) return;

        bool jogando = !gm.jogoTerminado && (gm.faiscaPlayer == null || PodeMover(gm));
        if (jogando) tempoJogo += dt;

        if (!tomado && jogando && !aberto)
        {
            bool ansiedade = gm.Alarme >= alarmeParaLembrete || gm.Tensao > 0.3f;
            bool hora = tempoJogo >= lembrarDepoisDe;
            if ((ansiedade || hora) && Time.time >= proximoLembrete)
            {
                lembreteAtivo = true;
                proximoLembrete = Time.time + intervaloLembretes;
                if (fonte != null && plim != null) fonte.PlayOneShot(plim, 0.6f);
                AvisoTela.Mostrar(ansiedade
                    ? "Lembrete do celular: 17h, hora do remédio.\nEle está na escrivaninha."
                    : "Lembrete do celular: 17h, hora do remédio.", 5f);
            }
        }

        // Marcador e brilho: piscam enquanto o lembrete está de pé (mais forte se o coração acelerar).
        bool chamar = !tomado && lembreteAtivo && !gm.jogoTerminado;
        if (marcador != null)
        {
            marcador.gameObject.SetActive(chamar);
            if (chamar)
            {
                marcador.localPosition = new Vector3(0f, 0.36f + Mathf.Sin(Time.time * 3f) * 0.03f, 0.04f);
                marcador.Rotate(Vector3.up, 120f * dt, Space.World);
            }
        }
        if (brilho != null)
        {
            float alvo = chamar ? (0.6f + 0.9f * gm.Alarme) * (0.6f + 0.4f * Mathf.Sin(Time.time * 4f)) : 0f;
            brilho.intensity = Mathf.MoveTowards(brilho.intensity, alvo, dt * 3f);
            brilho.enabled = brilho.intensity > 0.01f;
        }
    }

    static bool PodeMover(GameManager gm)
    {
        var mov = gm.faiscaPlayer.GetComponent<PlayerMovement>();
        return mov == null || mov.podeMover;
    }

    // ---------------------------------------------------------------- painel

    public override void Interagir()
    {
        if (aberto) return;
        if (painel == null) MontarPainel();
        if (painel == null) return;
        aberto = true;
        MostrarInicio();          // antes de ativar: o PainelPixel pega o título novo e digita
        painel.SetActive(true);
    }

    void MontarPainel()
    {
        var tema = TemaPixel.Instancia;
        if (tema == null) { Debug.LogWarning("RemedioMesa: sem TemaPixel no Canvas."); return; }

        var fundo = tema.Imagem(tema.transform, "Painel_Remedio", tema.painel, Color.white, Vector2.zero, new Vector2(1000f, 520f), true);
        fundo.raycastTarget = true;
        painel = fundo.gameObject;
        painel.SetActive(false);
        Transform menu = tema.transform.Find("Painel_Inicial");
        if (menu != null) painel.transform.SetSiblingIndex(menu.GetSiblingIndex());
        Transform p = painel.transform;

        titulo = tema.Texto(p, "Titulo", "", 18, tema.corAmbar, TextAnchor.MiddleCenter, new Vector2(0f, 205f), new Vector2(860f, 40f), true);

        // Ícone: cápsula (no início) ou bolha de respiração.
        bolha = TemaPixel.Area(p, "Icone", new Vector2(-340f, 30f), new Vector2(150f, 150f));
        icone = tema.Imagem(bolha, "Capsula_A", null, new Color(0.95f, 0.95f, 0.93f), new Vector2(-22f, 0f), new Vector2(44f, 40f), false);
        tema.Imagem(bolha, "Capsula_B", null, new Color(1f, 0.6f, 0.25f), new Vector2(22f, 0f), new Vector2(44f, 40f), false);
        bolha.localRotation = Quaternion.Euler(0f, 0f, 35f);

        corpo = tema.Texto(p, "Corpo", "", 30, tema.corTexto, TextAnchor.MiddleLeft, new Vector2(90f, 40f), new Vector2(680f, 260f));
        contagem = tema.Texto(p, "Contagem", "", 24, tema.corAmbar, TextAnchor.MiddleCenter, new Vector2(-340f, 30f), new Vector2(150f, 60f), true);
        contagem.enabled = false;

        botaoA = tema.Botao(p, "BotaoA", "", new Vector2(-170f, -170f), new Vector2(360f, 62f), 28);
        botaoB = tema.Botao(p, "BotaoB", "", new Vector2(210f, -170f), new Vector2(300f, 62f), 28);
        rotuloA = botaoA.GetComponent<BotaoPixel>().texto;
        rotuloB = botaoB.GetComponent<BotaoPixel>().texto;
        botaoA.onClick.AddListener(ClicarA);
        botaoB.onClick.AddListener(Fechar);

        var esc = tema.Texto(p, "Dica_Esc", "[ESC] fechar", 26, new Color(0.45f, 0.75f, 0.85f, 0.7f), TextAnchor.MiddleRight, Vector2.zero, new Vector2(220f, 30f));
        esc.rectTransform.anchorMin = esc.rectTransform.anchorMax = new Vector2(1f, 0f);
        esc.rectTransform.anchoredPosition = new Vector2(-130f, 26f);

        painel.AddComponent<CanvasGroup>();
        var pp = painel.AddComponent<PainelPixel>();
        pp.titulo = titulo;
        pp.itens = new[] { bolha, corpo.rectTransform, (RectTransform)botaoA.transform, (RectTransform)botaoB.transform };
    }

    void MostrarInicio()
    {
        respirando = false;
        contagem.enabled = false;
        bolha.localScale = Vector3.one;
        bolha.localRotation = Quaternion.Euler(0f, 0f, 35f);
        botaoA.gameObject.SetActive(true);
        botaoB.gameObject.SetActive(true);
        var gm = GameManager.Instance;
        bool acelerado = gm != null && (gm.Alarme > 0.4f || gm.Tensao > 0.25f);
        if (!tomado)
        {
            DefinirTitulo("LEMBRETE · 17H · REMÉDIO");
            corpo.text = (acelerado ? "Seu coração está acelerado.\n" : "") +
                         "É o remédio que o médico receitou. Tomar no horário, todo dia, faz parte do tratamento: " +
                         "ele não resolve tudo sozinho, mas ajuda com a ansiedade e a tristeza.";
            rotuloA.text = "Tomar com água";
            rotuloB.text = "Agora não";
        }
        else
        {
            DefinirTitulo("REMÉDIO DE HOJE: TOMADO");
            corpo.text = "Você já tomou o remédio de hoje. Tomar mais não ajuda (e pode fazer mal).\n" +
                         (acelerado ? "Quer respirar junto comigo um pouquinho?" : "Se a ansiedade apertar, dá para respirar junto comigo.");
            rotuloA.text = "Respirar junto";
            rotuloB.text = "Fechar";
        }
        DefinirIcone(true);
    }

    void DefinirTitulo(string s)
    {
        titulo.text = s;
        var pp = painel.GetComponent<PainelPixel>();
        if (pp != null) pp.DefinirTitulo(s);
    }

    void DefinirIcone(bool capsula)
    {
        foreach (Transform f in bolha) f.gameObject.SetActive(capsula ? f.name.StartsWith("Capsula") : f.name == "Bolha");
    }

    void ClicarA()
    {
        if (!tomado) StartCoroutine(Tomar());
        else if (!respirando) respiracao = StartCoroutine(Respirar());
    }

    IEnumerator Tomar()
    {
        tomado = true;
        lembreteAtivo = false;
        textoPrompt = "Aperte E: respirar fundo";
        botaoA.gameObject.SetActive(false);
        botaoB.gameObject.SetActive(false);
        if (fonte != null && plim != null) fonte.PlayOneShot(plim, 0.8f);
        var gm = GameManager.Instance;
        if (gm != null) { gm.RecuperarVontade(vontadeAoTomar); gm.Acalmar(0.7f); }
        CoracaoFlutuante.Soltar(transform.position + Vector3.up * 0.25f, 3, 0.07f);
        DefinirTitulo("PRONTO");
        corpo.text = "Remédio tomado no horário, com um copo d'água.\nCuidar de você também faz parte do plano de hoje.";

        // Tampa abre e fecha, água do copo baixa.
        Vector3 tampaBase = tampa.localPosition;
        Vector3 aguaBase = agua.localScale, aguaPos = agua.localPosition;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 1.2f;
            float k = Mathf.Clamp01(t);
            tampa.localPosition = tampaBase + new Vector3(0.05f, 0.04f, 0f) * Mathf.Sin(k * Mathf.PI);
            float nivel = Mathf.Lerp(1f, 0.35f, k);
            agua.localScale = new Vector3(aguaBase.x, aguaBase.y * nivel, aguaBase.z);
            agua.localPosition = aguaPos - Vector3.up * aguaBase.y * (1f - nivel);
            yield return null;
        }
        tampa.localPosition = tampaBase;
        yield return new WaitForSecondsRealtime(1.6f);
        Fechar();
    }

    IEnumerator Respirar()
    {
        respirando = true;
        botaoA.gameObject.SetActive(false);
        rotuloB.text = "Parar";
        DefinirTitulo("RESPIRE COMIGO");
        DefinirIcone(false);
        Image b = null;
        Transform tb = bolha.Find("Bolha");
        if (tb == null)
        {
            var tema = TemaPixel.Instancia;
            b = tema.Imagem(bolha, "Bolha", tema.botao, new Color(0.55f, 0.85f, 1f), Vector2.zero, new Vector2(120f, 120f), true);
        }
        else b = tb.GetComponent<Image>();
        b.gameObject.SetActive(true);
        bolha.localRotation = Quaternion.identity;
        contagem.enabled = true;

        string[] fases = { "Inspire pelo nariz, devagar...", "Segure um pouquinho...", "Solte pela boca, bem devagar..." };
        float[] duracoes = { 4f, 2f, 4f };
        for (int ciclo = 0; ciclo < 2; ciclo++)
            for (int f = 0; f < 3; f++)
            {
                corpo.text = fases[f] + "\n\n<color=#8FA0BF>(" + (ciclo + 1) + " de 2)</color>";
                float t = 0f;
                while (t < duracoes[f])
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / duracoes[f]);
                    float esc = f == 0 ? Mathf.Lerp(0.45f, 1.1f, k) : f == 1 ? 1.1f : Mathf.Lerp(1.1f, 0.45f, k);
                    esc = Mathf.Round(esc * 20f) / 20f;   // cresce em degraus, no estilo pixel
                    bolha.localScale = new Vector3(esc, esc, 1f);
                    contagem.text = Mathf.CeilToInt(duracoes[f] - t).ToString();
                    yield return null;
                }
            }

        var gm = GameManager.Instance;
        if (gm != null) { gm.RecuperarVontade(vontadeAoRespirar); gm.Acalmar(1f); }
        contagem.enabled = false;
        DefinirTitulo("MELHOR?");
        corpo.text = "O coração desacelerou um pouco.\nUm passo de cada vez.";
        rotuloB.text = "Fechar";
        respirando = false;
        respiracao = null;
        yield return new WaitForSecondsRealtime(2.2f);
        if (aberto) Fechar();
    }

    void Fechar()
    {
        if (!aberto) return;
        if (respiracao != null) { StopCoroutine(respiracao); respiracao = null; }
        respirando = false;
        aberto = false;
        if (painel != null) painel.SetActive(false);
    }
}
