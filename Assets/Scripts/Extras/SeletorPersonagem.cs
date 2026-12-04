using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cartão "PERSONAGEM" no menu inicial: dois botões (MENINO azul / MENINA rosa) e uma prévia do
/// boneco em pixel que respira e acena quando a escolha muda. A última escolha vem pré-selecionada.
/// Tudo em tempo real (o menu pausa o jogo com timeScale = 0). Montado pelo ExtrasBootstrap.
/// </summary>
public class SeletorPersonagem : MonoBehaviour
{
    [Tooltip("Âncora do cartão no menu (0 a 1). Fica à esquerda dos botões Jogar/Como jogar/Sair.")]
    public Vector2 ancora = new Vector2(0.14f, 0.30f);
    public float atrasoEntrada = 1.3f;

    RectTransform cartao;
    CanvasGroup grupo;
    Button botaoMenino, botaoMenina;
    RectTransform boneco, bracoE, bracoD;
    Image[] pecasCorpo, pecasJuntas, pecasCabelo;
    GameObject coque;
    Text legenda;
    float tempo, aceno;
    Vector2 posCartao;

    public void Montar(TemaPixel tema)
    {
        var fundo = tema.Imagem(transform, "Seletor_Personagem", tema.painel, Color.white, Vector2.zero, new Vector2(420f, 380f), true);
        cartao = fundo.rectTransform;
        cartao.anchorMin = cartao.anchorMax = ancora;
        cartao.anchoredPosition = Vector2.zero;
        posCartao = cartao.anchoredPosition;
        // Fica por baixo da tela "Como jogar" (que abre por cima do menu).
        Transform comoJogar = transform.Find("Painel_ComoJogar");
        if (comoJogar != null) cartao.SetSiblingIndex(comoJogar.GetSiblingIndex());
        grupo = cartao.gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;

        tema.Texto(cartao, "Titulo", "PERSONAGEM", 16, tema.corAmbar, TextAnchor.MiddleCenter, new Vector2(0f, 150f), new Vector2(360f, 30f), true);

        // Prévia: boneco de blocos (mesmas proporções do manequim 3D), em "pixels" de 4 unidades.
        boneco = TemaPixel.Area(cartao, "Previa", new Vector2(0f, 38f), new Vector2(120f, 190f));
        var sombra = tema.Imagem(boneco, "Sombra", null, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -92f), new Vector2(76f, 8f), false);
        sombra.raycastTarget = false;
        var pernaE = Bloco(tema, "Perna_E", new Vector2(-12f, -56f), new Vector2(16f, 64f));
        var pernaD = Bloco(tema, "Perna_D", new Vector2(12f, -56f), new Vector2(16f, 64f));
        var quadril = Bloco(tema, "Quadril", new Vector2(0f, -22f), new Vector2(44f, 16f));
        var torso = Bloco(tema, "Torso", new Vector2(0f, 12f), new Vector2(48f, 60f));
        var pescoco = Bloco(tema, "Pescoco", new Vector2(0f, 46f), new Vector2(12f, 8f));
        var cabeca = Bloco(tema, "Cabeca", new Vector2(0f, 66f), new Vector2(36f, 36f));
        var cabelo = Bloco(tema, "Cabelo", new Vector2(0f, 80f), new Vector2(40f, 14f));
        var c = Bloco(tema, "Coque", new Vector2(0f, 94f), new Vector2(20f, 16f));
        coque = c.gameObject;
        bracoE = Bloco(tema, "Braco_E", new Vector2(-32f, 14f), new Vector2(12f, 56f)).rectTransform;
        bracoD = Bloco(tema, "Braco_D", new Vector2(32f, 14f), new Vector2(12f, 56f)).rectTransform;
        bracoE.pivot = bracoD.pivot = new Vector2(0.5f, 0.92f);
        bracoE.anchoredPosition += new Vector2(0f, 25f);
        bracoD.anchoredPosition += new Vector2(0f, 25f);
        pecasCorpo = new[] { pernaE, pernaD, torso, cabeca, bracoE.GetComponent<Image>(), bracoD.GetComponent<Image>() };
        pecasJuntas = new[] { quadril, pescoco };
        pecasCabelo = new[] { cabelo, c };

        legenda = tema.Texto(cartao, "Legenda", "", 24, tema.corApagada, TextAnchor.MiddleCenter, new Vector2(0f, -86f), new Vector2(380f, 28f));

        botaoMenino = tema.Botao(cartao, "Botao_Menino", "MENINO", new Vector2(-96f, -138f), new Vector2(176f, 58f), 28, false);
        botaoMenina = tema.Botao(cartao, "Botao_Menina", "MENINA", new Vector2(96f, -138f), new Vector2(176f, 58f), 28, false);
        botaoMenino.onClick.AddListener(() => Escolher(PersonagemEscolhido.Genero.Menino));
        botaoMenina.onClick.AddListener(() => Escolher(PersonagemEscolhido.Genero.Menina));
        // Faixinha da cor embaixo de cada botão.
        Faixa(tema, botaoMenino.transform, PersonagemEscolhido.CorCorpo(PersonagemEscolhido.Genero.Menino));
        Faixa(tema, botaoMenina.transform, PersonagemEscolhido.CorCorpo(PersonagemEscolhido.Genero.Menina));

        Atualizar(PersonagemEscolhido.Atual);
        PersonagemEscolhido.Mudou += Atualizar;
    }

    Image Bloco(TemaPixel tema, string nome, Vector2 pos, Vector2 tam)
    {
        var img = tema.Imagem(boneco, nome, null, Color.white, pos, tam, false);
        img.raycastTarget = false;
        return img;
    }

    static void Faixa(TemaPixel tema, Transform botao, Color cor)
    {
        var f = tema.Imagem(botao, "Cor", null, cor, Vector2.zero, new Vector2(0f, 8f), false);
        var rt = f.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f);
        rt.offsetMin = new Vector2(16f, 8f); rt.offsetMax = new Vector2(-16f, 16f);
    }

    void OnDestroy() { PersonagemEscolhido.Mudou -= Atualizar; }

    void Escolher(PersonagemEscolhido.Genero g)
    {
        bool mudou = PersonagemEscolhido.Atual != g;
        PersonagemEscolhido.Atual = g;
        if (!mudou) Atualizar(g);
    }

    void Atualizar(PersonagemEscolhido.Genero g)
    {
        aceno = 1f;
        foreach (var i in pecasCorpo) i.color = PersonagemEscolhido.CorCorpo(g);
        foreach (var i in pecasJuntas) i.color = PersonagemEscolhido.CorJuntas(g);
        foreach (var i in pecasCabelo) i.color = PersonagemEscolhido.CorDetalhe(g);
        if (coque != null) coque.SetActive(g == PersonagemEscolhido.Genero.Menina);
        Marcar(botaoMenino, g == PersonagemEscolhido.Genero.Menino);
        Marcar(botaoMenina, g == PersonagemEscolhido.Genero.Menina);
        if (legenda != null) legenda.text = g == PersonagemEscolhido.Genero.Menina ? "Cris · boneca rosa" : "Cris · boneco azul";
    }

    static void Marcar(Button b, bool sim)
    {
        if (b == null) return;
        var bp = b.GetComponent<BotaoPixel>();
        if (bp != null) bp.selecionado = sim;
    }

    void OnEnable() { tempo = 0f; }

    void Update()
    {
        if (cartao == null) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        tempo += dt;

        // Entrada junto com o resto do menu (fade + leve subida, como o MenuNeural).
        float t = Mathf.Clamp01((tempo - atrasoEntrada) / 0.7f);
        float e = 1f - Mathf.Pow(1f - t, 3f);
        grupo.alpha = e;
        grupo.interactable = grupo.blocksRaycasts = e > 0.5f;
        cartao.anchoredPosition = posCartao + Vector2.down * (1f - e) * 24f;

        // Respira e, quando a escolha muda, acena com o braço direito.
        float respira = Mathf.Round(Mathf.Sin(tempo * 2f) * 1.2f) * 2f;
        boneco.anchoredPosition = new Vector2(0f, 38f + respira);
        aceno = Mathf.MoveTowards(aceno, 0f, dt * 0.9f);
        float giro = aceno > 0f ? Mathf.Sin(aceno * Mathf.PI * 6f) * 35f * aceno + 150f * Mathf.Min(1f, aceno * 4f) : 0f;
        bracoD.localRotation = Quaternion.Euler(0f, 0f, Mathf.Round(giro / 15f) * 15f);
        bracoE.localRotation = Quaternion.identity;
    }
}
