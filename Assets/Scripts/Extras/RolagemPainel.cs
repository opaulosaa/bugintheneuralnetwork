using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Rolagem nos painéis dos puzzles. O enunciado (Titulo), a área do puzzle (Conteudo) e a resposta
/// (Feedback) passam a ficar numa "página" dentro de uma janela com rolagem:
///  - roda do mouse, barra pixelada à direita (pode arrastar) e setas / PageUp / PageDown;
///  - se a tela for baixa (janela larga, Game view pequena), a caixa encolhe para caber e o resto rola;
///  - se tudo couber, nada muda: a barra fica escondida.
/// Arrastar com o mouse em cima do puzzle NÃO rola (para não atrapalhar cliques nos botões).
/// Instalada por TemaPixel.NovoConteudo, então vale para os 5 puzzles sem mexer na cena.
/// </summary>
public class RolagemPainel : MonoBehaviour
{
    public const string VIEWPORT = "Rolagem_Janela";
    public const string PAGINA = "Rolagem_Pagina";

    [Tooltip("Espaço livre que a caixa deixa em cima e embaixo da tela quando precisa encolher.")]
    public float margemTela = 30f;
    public float margemInterna = 14f;
    public float velocidadeTeclado = 900f;

    RectTransform painel, janela, pagina;
    ScrollRect rolagem;
    Scrollbar barra;
    Text indicador;
    RectTransform canvasRt;
    float alturaProjeto;      // altura da caixa como foi desenhada
    float alturaConteudo;     // altura que a página precisa (>= alturaProjeto - margens)
    bool medir;
    Text feedback;
    string ultimoFeedback;
    float alvoRolagem = -1f;

    /// <summary>Garante a estrutura de rolagem no painel e devolve a página (onde o Conteudo deve ficar).</summary>
    public static RectTransform Garantir(Transform painelT)
    {
        var r = painelT.GetComponent<RolagemPainel>();
        if (r == null) r = painelT.gameObject.AddComponent<RolagemPainel>();
        r.Montar();
        return r.pagina;
    }

    /// <summary>Procura o Conteudo antigo (direto no painel ou dentro da página).</summary>
    public static Transform AcharConteudo(Transform painelT)
    {
        Transform c = painelT.Find("Conteudo");
        if (c != null) return c;
        return painelT.Find(VIEWPORT + "/" + PAGINA + "/Conteudo");
    }

    void Montar()
    {
        if (pagina != null) { alturaProjeto = Mathf.Max(alturaProjeto, painel.sizeDelta.y); medir = true; return; }
        painel = (RectTransform)transform;
        alturaProjeto = painel.sizeDelta.y;
        AcharCanvas();

        // Janela (máscara) do tamanho da caixa, menos a margem da borda pixelada.
        var gj = new GameObject(VIEWPORT, typeof(RectTransform), typeof(RectMask2D), typeof(Image));
        janela = (RectTransform)gj.transform;
        janela.SetParent(painel, false);
        janela.anchorMin = Vector2.zero; janela.anchorMax = Vector2.one;
        janela.offsetMin = new Vector2(margemInterna, margemInterna);
        janela.offsetMax = new Vector2(-margemInterna, -margemInterna);
        var fundo = gj.GetComponent<Image>();
        fundo.color = new Color(0f, 0f, 0f, 0f);   // invisível, mas recebe a roda do mouse em qualquer ponto
        fundo.raycastTarget = true;

        var gp = new GameObject(PAGINA, typeof(RectTransform));
        pagina = (RectTransform)gp.transform;
        pagina.SetParent(janela, false);
        pagina.anchorMin = new Vector2(0f, 1f); pagina.anchorMax = new Vector2(1f, 1f);
        pagina.pivot = new Vector2(0.5f, 1f);
        pagina.sizeDelta = new Vector2(0f, alturaProjeto - 2f * margemInterna);
        pagina.anchoredPosition = Vector2.zero;

        // Enunciado e resposta rolam junto com o puzzle (mantendo a posição de antes).
        int indice = -1;
        foreach (string nome in new[] { "Titulo", "Feedback" })
        {
            Transform t = painel.Find(nome);
            if (t == null) continue;
            if (indice < 0 || t.GetSiblingIndex() < indice) indice = t.GetSiblingIndex();
            t.SetParent(pagina, true);
            if (nome == "Feedback") feedback = t.GetComponent<Text>();
        }
        Transform sc = painel.Find("Scanlines");
        if (indice < 0) indice = sc != null ? sc.GetSiblingIndex() : painel.childCount - 1;
        janela.SetSiblingIndex(Mathf.Clamp(indice, 0, painel.childCount - 1));
        if (sc != null && sc.GetSiblingIndex() < janela.GetSiblingIndex()) sc.SetSiblingIndex(janela.GetSiblingIndex());

        rolagem = gj.AddComponent<RolagemSemArrastar>();
        rolagem.content = pagina;
        rolagem.viewport = janela;
        rolagem.horizontal = false;
        rolagem.vertical = true;
        rolagem.movementType = ScrollRect.MovementType.Clamped;
        rolagem.inertia = false;
        rolagem.scrollSensitivity = 45f;

        MontarBarra();
        medir = true;
    }

    void AcharCanvas()
    {
        var canvas = GetComponentInParent<Canvas>(true);   // o painel ainda está desativado no Start dos puzzles
        if (canvas != null) canvasRt = (RectTransform)canvas.rootCanvas.transform;
    }

    void MontarBarra()
    {
        var tema = TemaPixel.Instancia;
        var gb = new GameObject("Rolagem_Barra", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        var rb = (RectTransform)gb.transform;
        rb.SetParent(painel, false);
        rb.anchorMin = new Vector2(1f, 0f); rb.anchorMax = new Vector2(1f, 1f);
        rb.pivot = new Vector2(1f, 0.5f);
        rb.offsetMin = new Vector2(-margemInterna - 20f, 70f);
        rb.offsetMax = new Vector2(-margemInterna - 4f, -70f);
        var trilho = gb.GetComponent<Image>();
        trilho.color = new Color(0.05f, 0.08f, 0.14f, 0.85f);

        var area = new GameObject("Area", typeof(RectTransform));
        var ra = (RectTransform)area.transform;
        ra.SetParent(rb, false);
        ra.anchorMin = Vector2.zero; ra.anchorMax = Vector2.one;
        ra.offsetMin = new Vector2(3f, 3f); ra.offsetMax = new Vector2(-3f, -3f);

        var alca = new GameObject("Alca", typeof(RectTransform), typeof(Image));
        var rh = (RectTransform)alca.transform;
        rh.SetParent(ra, false);
        rh.offsetMin = rh.offsetMax = Vector2.zero;
        var imgAlca = alca.GetComponent<Image>();
        imgAlca.color = tema != null ? tema.corAmbar : new Color(1f, 0.8f, 0.42f);

        barra = gb.GetComponent<Scrollbar>();
        barra.handleRect = rh;
        barra.targetGraphic = imgAlca;
        barra.direction = Scrollbar.Direction.BottomToTop;
        var cores = barra.colors;
        cores.highlightedColor = new Color(1f, 1f, 1f, 1f);
        cores.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        cores.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        barra.colors = cores;
        var nav = barra.navigation; nav.mode = Navigation.Mode.None; barra.navigation = nav;

        rolagem.verticalScrollbar = barra;
        rolagem.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        if (tema != null)
        {
            indicador = tema.Texto(painel, "Rolagem_Indicador", "v  role para ver mais  v", 24, tema.corAmbar, TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(420f, 30f));
            var ri = indicador.rectTransform;
            ri.anchorMin = ri.anchorMax = new Vector2(0.5f, 0f);
            ri.anchoredPosition = new Vector2(0f, margemInterna + 16f);
            indicador.enabled = false;
        }
    }

    void OnEnable()
    {
        medir = true;
        if (rolagem != null) StartCoroutine(Topo());
    }

    IEnumerator Topo()
    {
        yield return null;
        Medir();
        if (rolagem != null) rolagem.verticalNormalizedPosition = 1f;
        alvoRolagem = -1f;
        ultimoFeedback = feedback != null ? feedback.text : null;
    }

    // A página precisa caber tudo o que o puzzle montou (com folga simétrica, porque os itens são
    // posicionados a partir do centro).
    void Medir()
    {
        medir = false;
        if (pagina == null) return;
        float minimo = alturaProjeto - 2f * margemInterna;
        float centroY = pagina.rect.center.y;
        float maior = 0f;
        Transform conteudo = pagina.Find("Conteudo");
        if (conteudo != null)
        {
            var cantos = new Vector3[4];
            foreach (RectTransform rt in conteudo.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt == conteudo) continue;
                rt.GetWorldCorners(cantos);
                for (int i = 0; i < 4; i++)
                {
                    float y = pagina.InverseTransformPoint(cantos[i]).y - centroY;
                    maior = Mathf.Max(maior, Mathf.Abs(y));
                }
            }
        }
        // Título e resposta ocupam faixas em cima e embaixo: o conteúdo precisa de espaço entre elas.
        alturaConteudo = Mathf.Max(minimo, 2f * maior + 24f);
        pagina.sizeDelta = new Vector2(0f, alturaConteudo);
    }

    void LateUpdate()
    {
        if (painel == null || pagina == null) return;
        if (medir && isActiveAndEnabled) Medir();

        // Encolhe a caixa se a tela for mais baixa do que ela (e volta ao tamanho original se couber).
        if (canvasRt == null) AcharCanvas();
        if (canvasRt != null)
        {
            float disponivel = canvasRt.rect.height - 2f * margemTela;
            float alvo = Mathf.Min(alturaProjeto, Mathf.Max(320f, disponivel));
            if (Mathf.Abs(painel.sizeDelta.y - alvo) > 0.5f) painel.sizeDelta = new Vector2(painel.sizeDelta.x, alvo);
        }

        bool rola = alturaConteudo > janela.rect.height + 1f;
        if (rola && Keyboard.current != null)
        {
            float d = 0f;
            if (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed) d += 1f;
            if (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed) d -= 1f;
            float passo = d * velocidadeTeclado * Time.unscaledDeltaTime;
            if (Keyboard.current.pageUpKey.wasPressedThisFrame) passo += janela.rect.height * 0.8f;
            if (Keyboard.current.pageDownKey.wasPressedThisFrame) passo -= janela.rect.height * 0.8f;
            float sobra = alturaConteudo - janela.rect.height;
            if (passo != 0f) alvoRolagem = -1f;
            if (passo != 0f && sobra > 0f)
                rolagem.verticalNormalizedPosition = Mathf.Clamp01(rolagem.verticalNormalizedPosition + passo / sobra);
        }

        // Resposta nova do puzzle (acerto ou erro): desce sozinho até ela, se estiver fora da janela.
        if (feedback != null && feedback.text != ultimoFeedback)
        {
            ultimoFeedback = feedback.text;
            if (rola && !string.IsNullOrEmpty(ultimoFeedback)) alvoRolagem = 0f;
        }
        if (alvoRolagem >= 0f)
        {
            float v = Mathf.MoveTowards(rolagem.verticalNormalizedPosition, alvoRolagem, Time.unscaledDeltaTime * 3f);
            rolagem.verticalNormalizedPosition = v;
            if (Mathf.Abs(v - alvoRolagem) < 0.001f || !rola) alvoRolagem = -1f;
        }

        if (indicador != null)
        {
            bool mostrar = rola && rolagem.verticalNormalizedPosition > 0.02f;
            indicador.enabled = mostrar && Mathf.Repeat(Time.unscaledTime, 1f) < 0.7f;
        }
    }
}
