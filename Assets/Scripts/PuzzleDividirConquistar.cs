using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Puzzle 4: dividir e conquistar (notebook). Substitui o antigo puzzle do deadlock (mesmo script na cena).
///
/// "Preparar a apresentação de amanhã (2h)" é grande demais: Cris trava só de olhar. O jogador divide a
/// tarefa em partes menores, e as partes grandes de novo (recursão), até tudo caber em 30 minutos
/// (o caso base). Para cada tarefa grande há três jeitos de dividir, e só um é de verdade:
///  - o certo: partes menores que, somadas, dão o todo;
///  - o que não diminui nada ("fazer tudo perfeito", "esperar a inspiração");
///  - o que esquece pedaços (as partes não somam o todo).
/// Com tudo dividido, "Executar recursão" percorre a árvore em profundidade e mostra o primeiro passo.
/// A interface é montada pelo próprio script (TemaPixel).
/// </summary>
public class PuzzleDividirConquistar : Interactable
{
    [System.Serializable]
    public class Tarefa
    {
        public string nome;
        public int minutos;
        [Tooltip("Índice da tarefa mãe (-1 = raiz).")]
        public int mae = -1;
    }

    [System.Serializable]
    public class JeitoDeDividir
    {
        [Tooltip("Tarefa que este jeito divide.")]
        public int tarefa;
        public string texto;
        public bool certo;
        [Tooltip("Por que não funciona (só para os jeitos errados).")]
        public string porQue;
    }

    public GameObject painel;
    public Text textoFeedback;
    public StoryState storyState;
    public int numeroPuzzle = 4;
    [Tooltip("Caso base: cabe em até tantos minutos.")]
    public int casoBase = 30;

    public Tarefa[] tarefas =
    {
        new Tarefa { nome = "Preparar a apresentação de amanhã", minutos = 120, mae = -1 },  // 0
        new Tarefa { nome = "Slides", minutos = 60, mae = 0 },                               // 1
        new Tarefa { nome = "Ensaio", minutos = 40, mae = 0 },                               // 2
        new Tarefa { nome = "Separar a roupa e a mochila", minutos = 20, mae = 0 },          // 3
        new Tarefa { nome = "Abrir o arquivo e escrever os títulos", minutos = 15, mae = 1 },// 4
        new Tarefa { nome = "Slides do bug corrigido", minutos = 25, mae = 1 },              // 5
        new Tarefa { nome = "Revisar e salvar", minutos = 20, mae = 1 },                     // 6
        new Tarefa { nome = "Ensaiar sozinho, cronometrando", minutos = 20, mae = 2 },       // 7
        new Tarefa { nome = "Ensaiar para a Bia por chamada", minutos = 20, mae = 2 },       // 8
    };

    public JeitoDeDividir[] jeitos =
    {
        new JeitoDeDividir { tarefa = 0, certo = false, texto = "Fazer a apresentação perfeita (120)\n+ não errar nada (120)",
            porQue = "Isso não diminuiu nada: \"perfeita\" e \"sem erro\" continuam do tamanho do todo. Divida em pedaços que dá para fazer." },
        new JeitoDeDividir { tarefa = 0, certo = true, texto = "Slides (60) + Ensaio (40)\n+ Roupa e mochila (20)" },
        new JeitoDeDividir { tarefa = 0, certo = false, texto = "Slides (60)\n+ Ensaio (40)",
            porQue = "Faltou coisa: 60 + 40 = 100, mas o todo é 120. As partes precisam somar o todo, senão um pedaço fica para trás." },

        new JeitoDeDividir { tarefa = 1, certo = false, texto = "Abrir o arquivo (15)\n+ Revisar e salvar (20)",
            porQue = "15 + 20 = 35, e os slides são 60. Cadê o conteúdo? As partes precisam somar o todo." },
        new JeitoDeDividir { tarefa = 1, certo = false, texto = "Esperar a inspiração (?)\n+ Fazer tudo de uma vez (60)",
            porQue = "Esperar não é uma parte da tarefa: não diminui nada e pode não ter fim. \"Tudo de uma vez\" é o problema inteiro de novo." },
        new JeitoDeDividir { tarefa = 1, certo = true, texto = "Abrir o arquivo e títulos (15)\n+ Slides do bug (25) + Revisar (20)" },

        new JeitoDeDividir { tarefa = 2, certo = true, texto = "Ensaiar sozinho (20)\n+ Ensaiar para a Bia (20)" },
        new JeitoDeDividir { tarefa = 2, certo = false, texto = "Ensaiar até não ter mais medo (?)",
            porQue = "Medo não é tamanho de tarefa: essa parte nunca termina. Divida pelo que dá para fazer, não pelo que sentir." },
        new JeitoDeDividir { tarefa = 2, certo = false, texto = "Ensaiar sozinho (20)",
            porQue = "Faltou metade: 20 de 40. Ensaiar para alguém também faz parte (e a Bia ofereceu ajuda)." },
    };

    private bool[] dividida;
    private bool executando, concluido;
    private int selecionada = -1;
    private Button[] linhas;
    private RectTransform[] caixasLinha;   // o botão fica dentro (o BotaoPixel mexe na posição do próprio botão)
    private Text tituloDecisao;
    private Button[] botoesJeito;
    private int[] jeitoDoBotao;
    private Button botaoExecutar;
    private RectTransform arvore;
    private int destaque = -1;
    private readonly HashSet<int> resolvidas = new HashSet<int>();

    const float ALTURA_LINHA = 50f;
    const float RECUO = 44f;

    void Start()
    {
        if (painel != null) painel.SetActive(false);
        dividida = new bool[tarefas.Length];
        Montar();
    }

    public override void Interagir()
    {
        if (concluido) return;
        if (painel != null) painel.SetActive(true);
    }

    public void Fechar() { if (painel != null) painel.SetActive(false); }
    public override bool PainelAberto => painel != null && painel.activeInHierarchy;
    public override void FecharPainel() { if (!executando) Fechar(); }

    // ---------------------------------------------------------------- árvore

    bool Grande(int i) => tarefas[i].minutos > casoBase;

    List<int> Filhas(int i)
    {
        var l = new List<int>();
        for (int k = 0; k < tarefas.Length; k++) if (tarefas[k].mae == i) l.Add(k);
        return l;
    }

    /// <summary>Tarefas visíveis, em pré-ordem (a ordem em que a recursão visita), com a profundidade.</summary>
    void Visiveis(int i, int prof, List<KeyValuePair<int, int>> saida)
    {
        saida.Add(new KeyValuePair<int, int>(i, prof));
        if (!dividida[i]) return;
        foreach (int f in Filhas(i)) Visiveis(f, prof + 1, saida);
    }

    int Raiz()
    {
        for (int i = 0; i < tarefas.Length; i++) if (tarefas[i].mae < 0) return i;
        return 0;
    }

    /// <summary>Próxima tarefa grande ainda não dividida, em pré-ordem (-1 se não sobrou nenhuma).</summary>
    public int ProximaParaDividir()
    {
        var vis = new List<KeyValuePair<int, int>>();
        Visiveis(Raiz(), 0, vis);
        foreach (var kv in vis) if (Grande(kv.Key) && !dividida[kv.Key]) return kv.Key;
        return -1;
    }

    /// <summary>Índice (entre os jeitos desta tarefa) do jeito certo. Público para o teste automático.</summary>
    public int JeitoCerto(int tarefa)
    {
        int n = 0;
        foreach (var j in jeitos)
        {
            if (j.tarefa != tarefa) continue;
            if (j.certo) return n;
            n++;
        }
        return -1;
    }

    List<int> JeitosDa(int tarefa)
    {
        var l = new List<int>();
        for (int k = 0; k < jeitos.Length; k++) if (jeitos[k].tarefa == tarefa) l.Add(k);
        return l;
    }

    static string Tempo(int min) => min >= 60 ? (min / 60) + "h" + (min % 60 > 0 ? (min % 60).ToString("00") : "") : min + " min";

    // ---------------------------------------------------------------- interface

    void Montar()
    {
        var tema = TemaPixel.Instancia;
        if (tema == null || painel == null) { Debug.LogWarning("PuzzleDividirConquistar: sem TemaPixel no Canvas, a interface não foi montada."); return; }
        ((RectTransform)painel.transform).sizeDelta = new Vector2(1260f, 900f);
        AtualizarTextosDoPainel();
        var c = TemaPixel.NovoConteudo(painel.transform);

        // Esquerda: a árvore de tarefas (como uma lista com recuo).
        arvore = TemaPixel.Area(c, "Arvore", new Vector2(-250f, -10f), new Vector2(680f, 470f));
        tema.Texto(arvore, "Legenda", "[+] grande demais   [ok] caso base: cabe em " + casoBase + " min", 22, tema.corApagada,
            TextAnchor.MiddleLeft, new Vector2(0f, 222f), new Vector2(680f, 28f));
        linhas = new Button[tarefas.Length];
        caixasLinha = new RectTransform[tarefas.Length];
        for (int i = 0; i < tarefas.Length; i++)
        {
            var caixa = TemaPixel.Area(arvore, "Linha_" + i, Vector2.zero, new Vector2(560f, 44f));
            caixa.anchorMin = caixa.anchorMax = new Vector2(0f, 1f);
            caixa.pivot = new Vector2(0f, 1f);
            var b = tema.Botao(caixa, "Tarefa_" + i, "", Vector2.zero, new Vector2(560f, 44f), 24, false);
            var t = b.GetComponent<BotaoPixel>().texto;
            t.alignment = TextAnchor.MiddleLeft;
            t.rectTransform.offsetMin = new Vector2(18f, 4f);
            int indice = i;
            b.onClick.AddListener(() => Selecionar(indice));
            caixa.gameObject.SetActive(false);
            linhas[i] = b;
            caixasLinha[i] = caixa;
        }

        // Direita: como dividir a tarefa selecionada.
        var lado = TemaPixel.Area(c, "Decisao", new Vector2(355f, -10f), new Vector2(460f, 470f));
        tituloDecisao = tema.Texto(lado, "Pergunta", "", 26, tema.corAmbar, TextAnchor.MiddleCenter, new Vector2(0f, 190f), new Vector2(450f, 80f));
        botoesJeito = new Button[3];
        jeitoDoBotao = new int[3];
        for (int k = 0; k < 3; k++)
        {
            var b = tema.Botao(lado, "Jeito_" + k, "", new Vector2(0f, 90f - k * 112f), new Vector2(450f, 100f), 24, false);
            var t = b.GetComponent<BotaoPixel>().texto;
            t.alignment = TextAnchor.MiddleLeft;
            t.rectTransform.offsetMin = new Vector2(20f, 6f);
            int indice = k;
            b.onClick.AddListener(() => EscolherBotao(indice));
            botoesJeito[k] = b;
        }

        botaoExecutar = tema.Botao(lado, "BotaoExecutar", "Executar recursão  >", new Vector2(0f, -150f), new Vector2(420f, 60f), 28);
        botaoExecutar.onClick.AddListener(Executar);
        botaoExecutar.gameObject.SetActive(false);

        Selecionar(Raiz());
        var pp = painel.GetComponent<PainelPixel>();
        if (pp != null) pp.itens = new[] { arvore, lado };
    }

    // O painel veio da cena com os textos do deadlock: troca enunciado e selo.
    void AtualizarTextosDoPainel()
    {
        Transform tit = painel.transform.Find("Titulo");
        if (tit != null)
        {
            var t = tit.GetComponent<Text>();
            if (t != null)
                t.text = "\"Preparar a apresentação\" é grande demais e Cris trava. Divida e conquiste: quebre cada tarefa " +
                         "em partes menores que somem o todo, até tudo caber em " + casoBase + " minutos (o caso base). Depois, execute a recursão.";
        }
        Transform selo = painel.transform.Find("Badge_Puzzle/Texto");
        if (selo != null)
        {
            var t = selo.GetComponent<Text>();
            if (t != null) t.text = "PUZZLE " + numeroPuzzle + " DE 5 · DIVIDIR E CONQUISTAR";
        }
    }

    void Organizar()
    {
        var tema = TemaPixel.Instancia;
        var vis = new List<KeyValuePair<int, int>>();
        Visiveis(Raiz(), 0, vis);
        var mostrar = new bool[tarefas.Length];
        float y = -14f;
        foreach (var kv in vis)
        {
            int i = kv.Key;
            mostrar[i] = true;
            var b = linhas[i];
            var caixa = caixasLinha[i];
            bool nova = !caixa.gameObject.activeSelf;
            float largura = Mathf.Max(300f, 640f - kv.Value * RECUO);
            caixa.sizeDelta = new Vector2(largura, 44f);
            caixa.anchoredPosition = new Vector2(kv.Value * RECUO, y);
            ((RectTransform)b.transform).sizeDelta = new Vector2(largura, 44f);
            caixa.gameObject.SetActive(true);
            if (nova && painel.activeInHierarchy) b.SendMessage("Tremer", SendMessageOptions.DontRequireReceiver);   // "chega" com um tremidinho
            y -= ALTURA_LINHA;

            var bp = b.GetComponent<BotaoPixel>();
            string marca = !Grande(i) ? "[ok]" : dividida[i] ? "[-]" : "[+]";
            string cor = !Grande(i) ? "#8CF2B3" : dividida[i] ? "#8FA0BF" : "#FFCC6B";
            bp.texto.text = "<color=" + cor + ">" + marca + "</color> " + tarefas[i].nome + " · " + Tempo(tarefas[i].minutos);
            if (resolvidas.Contains(i)) bp.texto.text = "<color=#8CF2B3>" + marca + " " + tarefas[i].nome + " · " + Tempo(tarefas[i].minutos) + "</color>";
            bp.selecionado = i == selecionada || i == destaque;
            bp.corTexto = tema != null ? tema.corTexto : Color.white;
        }
        for (int i = 0; i < tarefas.Length; i++) if (!mostrar[i]) caixasLinha[i].gameObject.SetActive(false);
    }

    void Selecionar(int i)
    {
        if (executando || concluido) return;
        selecionada = i;
        AtualizarDecisao();
        Organizar();
    }

    void AtualizarDecisao()
    {
        bool falta = ProximaParaDividir() >= 0;
        int i = selecionada;
        bool podeDividir = i >= 0 && Grande(i) && !dividida[i];
        var lista = podeDividir ? JeitosDa(i) : new List<int>();

        if (podeDividir) tituloDecisao.text = "Como dividir \"" + tarefas[i].nome + "\" (" + Tempo(tarefas[i].minutos) + ")?";
        else if (i >= 0 && !Grande(i)) tituloDecisao.text = "\"" + tarefas[i].nome + "\" já cabe em " + casoBase + " min.\nCaso base: não precisa dividir.";
        else if (falta) tituloDecisao.text = "Já dividida.\nClique numa tarefa [+] para dividir.";
        else tituloDecisao.text = "Tudo cabe em " + casoBase + " min!\nAgora execute a recursão.";

        for (int k = 0; k < botoesJeito.Length; k++)
        {
            bool ativo = k < lista.Count;
            botoesJeito[k].gameObject.SetActive(ativo);
            if (!ativo) continue;
            jeitoDoBotao[k] = lista[k];
            var bp = botoesJeito[k].GetComponent<BotaoPixel>();
            bp.texto.text = jeitos[lista[k]].texto;
            bp.selecionado = false;
        }
        botaoExecutar.gameObject.SetActive(!falta);
    }

    void EscolherBotao(int k) { if (k < botoesJeito.Length) Dividir(selecionada, IndiceLocal(selecionada, jeitoDoBotao[k])); }

    int IndiceLocal(int tarefa, int jeitoGlobal) => JeitosDa(tarefa).IndexOf(jeitoGlobal);

    // ---------------------------------------------------------------- regras

    /// <summary>Divide a tarefa com o jeito "opcao" (0 a 2, na ordem da lista). Público para o teste automático.</summary>
    public void Dividir(int tarefa, int opcao)
    {
        if (executando || concluido || tarefa < 0 || tarefa >= tarefas.Length) return;
        if (!Grande(tarefa) || dividida[tarefa]) return;
        var lista = JeitosDa(tarefa);
        if (opcao < 0 || opcao >= lista.Count) return;
        var j = jeitos[lista[opcao]];
        selecionada = tarefa;

        if (!j.certo)
        {
            GameManager.Instance?.ErroNoPuzzle();
            Feedback(j.porQue);
            if (textoFeedback != null) textoFeedback.SendMessage("Repetir", SendMessageOptions.DontRequireReceiver);
            for (int k = 0; k < botoesJeito.Length; k++)
                if (botoesJeito[k] != null && botoesJeito[k].gameObject.activeSelf && jeitoDoBotao[k] == lista[opcao])
                    botoesJeito[k].SendMessage("Tremer", SendMessageOptions.DontRequireReceiver);
            return;
        }

        dividida[tarefa] = true;
        int soma = 0;
        foreach (int f in Filhas(tarefa)) soma += tarefas[f].minutos;
        int proxima = ProximaParaDividir();
        Feedback("Dividido: " + Tempo(soma) + " em partes menores, e nada ficou de fora." +
                 (proxima >= 0 ? "\nAinda tem parte grande demais: \"" + tarefas[proxima].nome + "\"." : "\nTodas as partes cabem. Execute a recursão."));
        GameManager.Instance?.RecuperarVontade(3f);
        selecionada = proxima >= 0 ? proxima : -1;
        AtualizarDecisao();
        Organizar();
    }

    /// <summary>Roda a recursão (público para o teste automático). Só funciona com tudo dividido.</summary>
    public void Executar()
    {
        if (executando || concluido) return;
        int falta = ProximaParaDividir();
        if (falta >= 0)
        {
            GameManager.Instance?.ErroNoPuzzle();
            Feedback("Ainda tem tarefa grande demais: \"" + tarefas[falta].nome + "\". Sem caso base, a recursão não termina.");
            return;
        }
        StartCoroutine(Rodar());
    }

    IEnumerator Rodar()
    {
        executando = true;
        botaoExecutar.gameObject.SetActive(false);
        foreach (var b in botoesJeito) b.gameObject.SetActive(false);
        tituloDecisao.text = "resolver(tarefa):\n  se cabe em " + casoBase + " min: faz\n  senão: resolver(cada parte)";
        var primeiros = new List<int>();
        yield return Resolver(Raiz(), 0, primeiros);
        destaque = primeiros.Count > 0 ? primeiros[0] : -1;
        Organizar();

        concluido = true;
        interagivel = false;
        string primeiro = destaque >= 0 ? tarefas[destaque].nome : "";
        Feedback("Primeiro passo: \"" + primeiro + "\" (" + (destaque >= 0 ? Tempo(tarefas[destaque].minutos) : "") + "). Isso dá para começar agora.\n" +
                 "Tarefa grande trava. Dividida até caber, ela anda.");
        GameManager.Instance?.ProgressoNoPuzzle();
        storyState?.ConcluirPuzzle(numeroPuzzle);
        executando = false;
        Invoke(nameof(Fechar), 3.5f);
    }

    IEnumerator Resolver(int i, int prof, List<int> folhas)
    {
        destaque = i;
        Organizar();
        if (!Grande(i))
        {
            resolvidas.Add(i);
            folhas.Add(i);
            Feedback(new string(' ', prof * 2) + "caso base: \"" + tarefas[i].nome + "\" cabe (" + Tempo(tarefas[i].minutos) + ")  >  faz");
            Organizar();
            yield return new WaitForSeconds(0.45f);
            yield break;
        }
        Feedback(new string(' ', prof * 2) + "resolver(\"" + tarefas[i].nome + "\") é grande: resolve cada parte...");
        yield return new WaitForSeconds(0.4f);
        foreach (int f in Filhas(i)) yield return Resolver(f, prof + 1, folhas);
        resolvidas.Add(i);
    }

    void Feedback(string msg) { if (textoFeedback != null) textoFeedback.text = msg; }
}
