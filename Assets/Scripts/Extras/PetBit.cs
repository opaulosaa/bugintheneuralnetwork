using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bit, o gato de Cris, escondido embaixo de uma pilha de roupas no chão do quarto.
///  - No começo só aparece a ponta do rabo balançando; de vez em quando a pilha se mexe e ele mia.
///  - Aperte E na pilha: as roupas voam para o cesto e o Bit sai (Vontade sobe, o coração acalma).
///  - Depois ele segue Cris pelo quarto (pelo mesmo caminho que ela andou) e senta quando ela para.
///  - Se Cris trava por muito tempo, ele chega perto e mia; Aperte E perto dele para fazer carinho
///    (ronrona, solta coraçõezinhos e acalma o coração). O carinho tem um intervalo entre um e outro.
/// Montado sozinho num canto livre do chão (ou num objeto "Ancora_Pet", se existir na cena).
/// </summary>
public class PetBit : Interactable
{
    public enum Estado { Escondido, Saindo, Seguindo }

    [Header("Seguir")]
    public float distanciaSeguir = 1.1f;
    public float distanciaPerto = 0.65f;
    public float velocidadeMax = 3.2f;

    [Header("Carinho")]
    public float intervaloCarinho = 12f;
    public float vontadeCarinho = 6f;
    public float vontadeResgate = 10f;
    [Range(0f, 1f)] public float alarmeParaChamar = 0.55f;

    public Estado estado = Estado.Escondido;

    Transform visual, corpo, cabeca, rabo;
    readonly List<Transform> segmentosRabo = new List<Transform>();
    readonly Transform[] pernas = new Transform[4];
    readonly List<Transform> roupas = new List<Transform>();
    readonly List<Quaternion> rotRoupas = new List<Quaternion>();
    BoxCollider bloqueio;
    AudioSource fonte;
    AudioClip miado, ronrono;
    Transform jogador;

    readonly Queue<Vector3> trilha = new Queue<Vector3>();
    Vector3 ultimoRastro;
    float chaoY, faseAndar, velocidade, tempoParadoPet, sentar;
    float proximaMexida = 3f, mexendo, proximoMiado, proximoCarinho, proximoChamado, pulo, carinho;
    int falaCarinho;

    static readonly string[] FALAS_CARINHO =
    {
        "Bit ronrona. O coração de Cris desacelera um pouco.",
        "Bit encosta a cabeça na sua mão. Respira junto.",
        "Um carinho rápido também é uma pausa de verdade.",
        "Bit não liga para slides. Só quer que você esteja bem.",
    };

    // ---------------------------------------------------------------- montagem

    public static PetBit Instalar()
    {
        var gm = Object.FindFirstObjectByType<GameManager>();
        Transform jogador = gm != null && gm.faiscaPlayer != null ? gm.faiscaPlayer.transform : null;
        if (jogador == null) { var f = GameObject.Find("Faisca"); if (f != null) jogador = f.transform; }

        Vector3 pos;
        GameObject ancora = GameObject.Find("Ancora_Pet");
        if (ancora != null) pos = ancora.transform.position;
        else pos = AcharLugarNoChao(jogador);

        var raiz = new GameObject("Pet_Bit");
        raiz.transform.position = pos;
        Vector3 paraCentro = -pos; paraCentro.y = 0f;
        if (paraCentro.sqrMagnitude > 0.01f) raiz.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, 70f, 0f) * paraCentro.normalized);
        var pet = raiz.AddComponent<PetBit>();
        pet.jogador = jogador;
        pet.chaoY = pos.y;
        pet.Construir();
        return pet;
    }

    static Vector3 AcharLugarNoChao(Transform jogador)
    {
        // Limites do quarto pelo chão (com folga das paredes).
        Bounds quarto = new Bounds(Vector3.zero, new Vector3(8f, 0.1f, 7f));
        foreach (string n in new[] { "Chao_Quarto", "Piso_Tabuas" })
        {
            var g = GameObject.Find(n);
            Bounds b;
            if (g != null && ExtrasUtil.TentarBounds(g.transform, out b) && b.size.x > 3f) { quarto = b; break; }
        }
        float y = quarto.max.y;
        float xi = quarto.extents.x - 0.6f, zi = quarto.extents.z - 0.6f;

        var ignorar = new List<Transform>();
        if (jogador != null) ignorar.Add(jogador);
        var obst = ExtrasUtil.Obstaculos(ignorar);
        var interativos = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None);
        Vector3? cama = null;
        var cel = GameObject.Find("Celular_Firewall");
        if (cel != null) cama = cel.transform.position;

        Vector3 melhor = new Vector3(quarto.center.x + xi * 0.5f, y, quarto.center.z - zi * 0.5f);
        float melhorNota = float.MinValue;
        var rnd = new System.Random(11);
        for (float x = -xi; x <= xi + 0.001f; x += 0.3f)
            for (float z = -zi; z <= zi + 0.001f; z += 0.3f)
            {
                Vector3 p = new Vector3(quarto.center.x + x, y, quarto.center.z + z);
                if (ExtrasUtil.Ocupado(obst, p, new Vector2(0.5f, 0.5f), y + 0.02f, y + 1.3f)) continue;
                if (Physics.CheckBox(p + Vector3.up * 0.65f, new Vector3(0.5f, 0.55f, 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (jogador != null && Plano(p - jogador.position).magnitude < 1.8f) continue;
                bool pertoDePuzzle = false;
                foreach (var it in interativos)
                    if (it != null && Plano(p - it.transform.position).magnitude < 1.5f) { pertoDePuzzle = true; break; }
                if (pertoDePuzzle) continue;

                // Prefere encostado (sem atrapalhar o caminho) e perto da cama.
                float parede = Mathf.Min(xi - Mathf.Abs(x), zi - Mathf.Abs(z));
                float nota = parede < 0.7f ? 1f : 0f;
                if (cama.HasValue) nota -= Mathf.Abs(Plano(p - cama.Value).magnitude - 1.8f) * 0.35f;
                nota += (float)rnd.NextDouble() * 0.2f;
                if (nota > melhorNota) { melhorNota = nota; melhor = p; }
            }
        return melhor;
    }

    static Vector3 Plano(Vector3 v) { v.y = 0f; return v; }

    void Construir()
    {
        textoPrompt = "Aperte E: a pilha de roupas está se mexendo...";
        prioridade = -0.3f;

        var laranja = ExtrasUtil.Material(new Color(0.98f, 0.60f, 0.24f), false, 0.25f);
        var listra = ExtrasUtil.Material(new Color(0.80f, 0.40f, 0.12f), false, 0.25f);
        var branco = ExtrasUtil.Material(new Color(0.98f, 0.95f, 0.90f), false, 0.25f);
        var preto = ExtrasUtil.Material(new Color(0.08f, 0.07f, 0.08f), false, 0.8f);
        var rosa = ExtrasUtil.Material(new Color(1f, 0.62f, 0.70f), false, 0.4f);

        visual = ExtrasUtil.Vazio(transform, "Bit", Vector3.zero);
        corpo = ExtrasUtil.Vazio(visual, "Bit_Corpo", Vector3.zero);
        ExtrasUtil.Peca(corpo, "Tronco", PrimitiveType.Capsule, new Vector3(0f, 0.15f, 0f), new Vector3(0.19f, 0.17f, 0.19f), laranja, new Vector3(90f, 0f, 0f));
        ExtrasUtil.Peca(corpo, "Peito", PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0.12f), new Vector3(0.15f, 0.15f, 0.12f), branco);
        for (int i = 0; i < 3; i++)
            ExtrasUtil.Peca(corpo, "Listra_" + i, PrimitiveType.Sphere, new Vector3(0f, 0.235f, -0.08f + i * 0.075f), new Vector3(0.15f, 0.03f, 0.045f), listra);

        cabeca = ExtrasUtil.Vazio(corpo, "Bit_Cabeca", new Vector3(0f, 0.25f, 0.2f));
        ExtrasUtil.Peca(cabeca, "Cranio", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.17f, 0.15f, 0.15f), laranja);
        ExtrasUtil.Peca(cabeca, "Focinho", PrimitiveType.Sphere, new Vector3(0f, -0.028f, 0.062f), new Vector3(0.075f, 0.05f, 0.04f), branco);
        ExtrasUtil.Peca(cabeca, "Nariz", PrimitiveType.Sphere, new Vector3(0f, -0.008f, 0.078f), new Vector3(0.022f, 0.015f, 0.014f), rosa);
        for (int l = -1; l <= 1; l += 2)
        {
            ExtrasUtil.Peca(cabeca, l < 0 ? "Orelha_E" : "Orelha_D", PrimitiveType.Cube, new Vector3(0.05f * l, 0.068f, -0.005f), new Vector3(0.052f, 0.052f, 0.02f), laranja, new Vector3(0f, 0f, 45f));
            ExtrasUtil.Peca(cabeca, l < 0 ? "Orelha_E_Dentro" : "Orelha_D_Dentro", PrimitiveType.Cube, new Vector3(0.05f * l, 0.064f, 0.004f), new Vector3(0.032f, 0.032f, 0.012f), rosa, new Vector3(0f, 0f, 45f));
            ExtrasUtil.Peca(cabeca, l < 0 ? "Olho_E" : "Olho_D", PrimitiveType.Sphere, new Vector3(0.036f * l, 0.014f, 0.066f), new Vector3(0.026f, 0.03f, 0.016f), preto);
            ExtrasUtil.Peca(cabeca, l < 0 ? "Brilho_E" : "Brilho_D", PrimitiveType.Sphere, new Vector3(0.032f * l, 0.022f, 0.073f), Vector3.one * 0.008f, branco);
        }

        Vector3[] posPernas = { new Vector3(-0.06f, 0.1f, 0.1f), new Vector3(0.06f, 0.1f, 0.1f), new Vector3(-0.06f, 0.1f, -0.1f), new Vector3(0.06f, 0.1f, -0.1f) };
        for (int i = 0; i < 4; i++)
        {
            pernas[i] = ExtrasUtil.Vazio(corpo, "Perna_" + i, posPernas[i]);
            ExtrasUtil.Peca(pernas[i], "Perna", PrimitiveType.Cylinder, new Vector3(0f, -0.045f, 0f), new Vector3(0.045f, 0.05f, 0.045f), laranja);
            ExtrasUtil.Peca(pernas[i], "Pata", PrimitiveType.Sphere, new Vector3(0f, -0.092f, 0.01f), new Vector3(0.05f, 0.028f, 0.06f), branco);
        }

        rabo = ExtrasUtil.Vazio(corpo, "Rabo", new Vector3(0f, 0.18f, -0.17f));
        Transform pai = rabo;
        for (int i = 0; i < 7; i++)
        {
            Transform seg = ExtrasUtil.Vazio(pai, "Seg_" + i, i == 0 ? Vector3.zero : new Vector3(0f, 0.042f, -0.012f));
            ExtrasUtil.Peca(seg, "Bola", PrimitiveType.Sphere, Vector3.zero, Vector3.one * (0.05f - i * 0.003f), i >= 5 ? listra : laranja);
            segmentosRabo.Add(seg);
            pai = seg;
        }

        // Pilha de roupas por cima, com as cores das roupas do quarto.
        var cores = CoresDasRoupas();
        var rnd = new System.Random(5);
        Transform pilha = ExtrasUtil.Vazio(transform, "Pilha_Roupas", Vector3.zero);
        for (int i = 0; i < 9; i++)
        {
            float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float r = (float)rnd.NextDouble() * 0.2f;
            Vector3 p = new Vector3(Mathf.Cos(ang) * r, 0.13f + i * 0.028f, Mathf.Sin(ang) * r + 0.03f);
            Vector3 esc = new Vector3(0.44f + (float)rnd.NextDouble() * 0.12f, 0.13f, 0.36f + (float)rnd.NextDouble() * 0.1f);
            Vector3 rot = new Vector3(((float)rnd.NextDouble() - 0.5f) * 20f, (float)rnd.NextDouble() * 360f, ((float)rnd.NextDouble() - 0.5f) * 20f);
            var peca = ExtrasUtil.Peca(pilha, "Roupa_Pet_" + i, PrimitiveType.Sphere, p, esc, cores[i % cores.Length], rot);
            roupas.Add(peca); rotRoupas.Add(peca.localRotation);
        }
        for (int i = 0; i < 2; i++)
        {
            float lado = i == 0 ? 1f : -1f;
            var manga = ExtrasUtil.Peca(pilha, "Manga_Pet_" + i, PrimitiveType.Cube, new Vector3(0.3f * lado, 0.03f, 0.12f * lado), new Vector3(0.36f, 0.03f, 0.12f),
                cores[(i + 3) % cores.Length], new Vector3(0f, 25f * lado, -6f * lado));
            roupas.Add(manga); rotRoupas.Add(manga.localRotation);
        }

        // Escondido: agachado, cabeça baixa, só o rabo para fora (deitado para trás).
        visual.localPosition = new Vector3(0f, -0.06f, 0f);
        cabeca.localRotation = Quaternion.Euler(25f, 0f, 0f);
        rabo.localRotation = Quaternion.Euler(-70f, 0f, 0f);

        var gatilho = gameObject.AddComponent<SphereCollider>();
        gatilho.isTrigger = true;
        gatilho.radius = 0.5f;
        gatilho.center = new Vector3(0f, 0.25f, 0f);
        bloqueio = gameObject.AddComponent<BoxCollider>();
        bloqueio.size = new Vector3(0.75f, 0.45f, 0.75f);
        bloqueio.center = new Vector3(0f, 0.22f, 0.02f);

        fonte = gameObject.AddComponent<AudioSource>();
        fonte.playOnAwake = false;
        fonte.spatialBlend = 0f;
        miado = ExtrasUtil.Miado();
        ronrono = ExtrasUtil.Ronronar();
    }

    static Material[] CoresDasRoupas()
    {
        var lista = new List<Material>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            string n = r.transform.parent != null ? r.transform.parent.name : "";
            if (!(n.Contains("Monte") || n.Contains("Camiseta") || n.Contains("Moletom"))) continue;
            var m = r.sharedMaterial;
            if (m != null && !lista.Contains(m) && !m.name.Contains("Sombra")) lista.Add(m);
            if (lista.Count >= 6) break;
        }
        if (lista.Count < 3)
        {
            lista.Clear();
            foreach (var c in new[] { new Color(0.25f, 0.55f, 0.55f), new Color(0.85f, 0.45f, 0.55f), new Color(0.3f, 0.32f, 0.45f), new Color(0.9f, 0.85f, 0.75f), new Color(0.55f, 0.35f, 0.6f) })
                lista.Add(ExtrasUtil.Material(c, false, 0.1f));
        }
        return lista.ToArray();
    }

    // ---------------------------------------------------------------- interação

    public override void Interagir()
    {
        if (estado == Estado.Escondido) { StartCoroutine(Sair()); return; }
        if (estado != Estado.Seguindo || Time.time < proximoCarinho) return;

        proximoCarinho = Time.time + intervaloCarinho;
        interagivel = false;
        carinho = 1.2f;
        pulo = 1f;
        if (fonte != null && ronrono != null) fonte.PlayOneShot(ronrono, 0.7f);
        CoracaoFlutuante.Soltar(transform.position + Vector3.up * 0.35f, 4);
        var gm = GameManager.Instance;
        if (gm != null) { gm.RecuperarVontade(vontadeCarinho); gm.Acalmar(0.6f); }
        AvisoTela.Mostrar(FALAS_CARINHO[falaCarinho % FALAS_CARINHO.Length], 3.5f);
        falaCarinho++;
    }

    IEnumerator Sair()
    {
        estado = Estado.Saindo;
        interagivel = false;
        if (bloqueio != null) Destroy(bloqueio);

        // As roupas voam para o cesto (ou ficam dobradas ao lado, se não houver cesto).
        Transform cesto = null;
        var arrumacao = FindFirstObjectByType<ArrumacaoQuarto>();
        if (arrumacao != null) cesto = arrumacao.cesto;
        if (cesto == null) { var g = GameObject.Find("Cesto_Roupa_Suja"); if (g == null) g = GameObject.Find("Cesto"); if (g != null) cesto = g.transform; }
        Vector3 destino;
        Bounds bc;
        if (cesto != null && ExtrasUtil.TentarBounds(cesto, out bc)) destino = new Vector3(bc.center.x, bc.max.y - 0.05f, bc.center.z);
        else destino = transform.position + transform.right * 0.7f + Vector3.up * 0.05f;

        for (int i = roupas.Count - 1; i >= 0; i--)
        {
            StartCoroutine(Voar(roupas[i], destino + new Vector3(Random.Range(-0.08f, 0.08f), (roupas.Count - i) * 0.012f, Random.Range(-0.08f, 0.08f)), cesto != null));
            yield return new WaitForSeconds(0.07f);
        }

        // Bit sai de baixo: levanta, sacode, mia.
        float t = 0f;
        Quaternion raboIni = rabo.localRotation, cabIni = cabeca.localRotation;
        Vector3 visIni = visual.localPosition;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.6f;
            float k = Mathf.SmoothStep(0f, 1f, t);
            visual.localPosition = Vector3.Lerp(visIni, Vector3.zero, k);
            cabeca.localRotation = Quaternion.Slerp(cabIni, Quaternion.identity, k);
            rabo.localRotation = Quaternion.Slerp(raboIni, Quaternion.Euler(-10f, 0f, 0f), k);
            corpo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 6f) * 8f * (1f - k));   // sacudida
            yield return null;
        }
        corpo.localRotation = Quaternion.identity;
        pulo = 1f;
        if (fonte != null && miado != null) fonte.PlayOneShot(miado, 0.8f);
        CoracaoFlutuante.Soltar(transform.position + Vector3.up * 0.35f, 5);

        var gm = GameManager.Instance;
        if (gm != null) { gm.RecuperarVontade(vontadeResgate); gm.Acalmar(0.5f); }
        AvisoTela.Mostrar("Era o Bit! Ele estava embaixo da pilha de roupas, esperando você.", 4.5f);
        AvisoTela.Mostrar("Bit agora vai com você pelo quarto. Aperte E perto dele para fazer carinho.", 4.5f);

        var gatilho = GetComponent<SphereCollider>();
        if (gatilho != null) { gatilho.radius = 0.45f; gatilho.center = new Vector3(0f, 0.2f, 0f); }
        textoPrompt = "Aperte E: fazer carinho no Bit";
        estado = Estado.Seguindo;
        proximoCarinho = Time.time + 4f;
        proximoChamado = Time.time + 20f;
        if (jogador != null) ultimoRastro = Plano(jogador.position);
    }

    IEnumerator Voar(Transform peca, Vector3 destino, bool someNoFim)
    {
        Vector3 ini = peca.position;
        Vector3 escIni = peca.localScale;
        Quaternion rotIni = peca.rotation;
        float altura = 0.6f + Vector3.Distance(ini, destino) * 0.25f;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.7f;
            float k = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(ini, destino, k);
            p.y += Mathf.Sin(k * Mathf.PI) * altura;
            peca.position = p;
            peca.rotation = rotIni * Quaternion.Euler(0f, k * 360f, k * 180f);
            peca.localScale = Vector3.Lerp(escIni, someNoFim ? escIni * 0.3f : new Vector3(escIni.x * 0.7f, 0.04f, escIni.z * 0.7f), k);
            yield return null;
        }
        if (someNoFim) Destroy(peca.gameObject);
        else peca.rotation = Quaternion.Euler(0f, rotIni.eulerAngles.y, 0f);
    }

    // ---------------------------------------------------------------- comportamento

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        var gm = GameManager.Instance;

        if (estado == Estado.Escondido) AtualizarEscondido(dt);
        else if (estado == Estado.Seguindo) AtualizarSeguindo(dt, gm);

        // Rabo: balança sempre (mais rápido quando ganha carinho).
        float ritmo = carinho > 0f ? 9f : estado == Estado.Escondido ? 3f : 2.2f;
        for (int i = 0; i < segmentosRabo.Count; i++)
        {
            float a = Mathf.Sin(Time.time * ritmo - i * 0.6f) * (estado == Estado.Escondido ? 14f : 9f);
            float curva = estado == Estado.Escondido ? 4f : -6f;
            if (i > 0) segmentosRabo[i].localRotation = Quaternion.Euler(curva, a, 0f);
            else segmentosRabo[i].localRotation = Quaternion.Euler(0f, a * 0.6f, 0f);
        }

        // Pulinho (ao sair e ao ganhar carinho).
        pulo = Mathf.MoveTowards(pulo, 0f, dt * 2.5f);
        carinho = Mathf.MoveTowards(carinho, 0f, dt);
        if (estado != Estado.Escondido && estado != Estado.Saindo)
        {
            float subida = Mathf.Sin(pulo * Mathf.PI) * 0.12f + Mathf.Abs(Mathf.Sin(faseAndar)) * 0.015f * Mathf.Clamp01(velocidade);
            visual.localPosition = new Vector3(0f, subida - sentar * 0.03f, 0f);
        }

        if (estado == Estado.Seguindo && !interagivel && Time.time >= proximoCarinho) interagivel = true;
    }

    void AtualizarEscondido(float dt)
    {
        if (Time.time >= proximaMexida)
        {
            mexendo = 0.6f;
            proximaMexida = Time.time + Random.Range(2.5f, 5f);
            bool perto = jogador != null && Plano(jogador.position - transform.position).magnitude < 3.5f;
            if (perto && Time.time >= proximoMiado && fonte != null && miado != null)
            {
                fonte.PlayOneShot(miado, 0.45f);
                proximoMiado = Time.time + Random.Range(6f, 10f);
            }
        }
        mexendo = Mathf.MoveTowards(mexendo, 0f, dt);
        float forca = mexendo > 0f ? Mathf.Sin(mexendo / 0.6f * Mathf.PI) : 0f;
        for (int i = 0; i < roupas.Count; i++)
            roupas[i].localRotation = rotRoupas[i] * Quaternion.Euler(Mathf.Sin(Time.time * 28f + i) * 6f * forca, 0f, Mathf.Cos(Time.time * 24f + i * 2f) * 6f * forca);
    }

    void AtualizarSeguindo(float dt, GameManager gm)
    {
        if (jogador == null) return;
        Vector3 alvoJogador = Plano(jogador.position);
        Vector3 aqui = Plano(transform.position);

        // Guarda o caminho que Cris fez (assim o Bit contorna os móveis do mesmo jeito que ela).
        if ((alvoJogador - ultimoRastro).sqrMagnitude > 0.2f * 0.2f)
        {
            trilha.Enqueue(alvoJogador);
            ultimoRastro = alvoJogador;
            while (trilha.Count > 120) trilha.Dequeue();
        }

        bool fim = gm != null && gm.jogoTerminado;
        bool chamar = !fim && gm != null && gm.Alarme >= alarmeParaChamar;
        float distancia = chamar ? distanciaPerto : distanciaSeguir;

        // Quando Cris trava, Bit chega perto e mia (uma vez por vez, com intervalo).
        if (chamar && Time.time >= proximoChamado)
        {
            proximoChamado = Time.time + 40f;
            if (fonte != null && miado != null) fonte.PlayOneShot(miado, 0.7f);
            AvisoTela.Mostrar("Bit percebeu que você travou e veio para perto. Que tal um carinho? (E)", 4.5f);
        }

        float caminho = 0f;
        Vector3 anterior = aqui;
        foreach (var p in trilha) { caminho += Vector3.Distance(anterior, p); anterior = p; }
        caminho += Vector3.Distance(anterior, alvoJogador);

        Vector3 alvo = trilha.Count > 0 ? trilha.Peek() : alvoJogador;
        float alvoVel = (caminho > distancia + 0.05f && !fim) ? Mathf.Clamp((caminho - distancia) * 2.5f, 0.6f, velocidadeMax) : 0f;
        velocidade = Mathf.MoveTowards(velocidade, alvoVel, dt * 8f);

        Vector3 dir = alvo - aqui;
        if (velocidade > 0.01f && dir.sqrMagnitude > 0.0001f)
        {
            float passo = Mathf.Min(velocidade * dt, dir.magnitude);
            transform.position = new Vector3(aqui.x, chaoY, aqui.z) + dir.normalized * passo;
            Quaternion olhar = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, olhar, 540f * dt);
            if (trilha.Count > 0 && (Plano(transform.position) - trilha.Peek()).sqrMagnitude < 0.06f * 0.06f) trilha.Dequeue();
            tempoParadoPet = 0f;
        }
        else
        {
            tempoParadoPet += dt;
            // Parado, joga fora o rastro que já está perto (não fica andando em círculos).
            while (trilha.Count > 0 && Vector3.Distance(trilha.Peek(), alvoJogador) < distancia) trilha.Dequeue();
            Vector3 paraJogador = alvoJogador - aqui;
            if (paraJogador.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(paraJogador.normalized), 120f * dt);
        }

        // Pernas, postura (senta depois de um tempinho parado) e cabeça olhando para Cris.
        faseAndar += velocidade * dt * 14f;
        float amp = Mathf.Clamp01(velocidade / 1.2f) * 30f;
        for (int i = 0; i < 4; i++)
        {
            float s = Mathf.Sin(faseAndar + (i == 0 || i == 3 ? 0f : Mathf.PI)) * amp;
            if (pernas[i] != null) pernas[i].localRotation = Quaternion.Euler(s, 0f, 0f);
        }
        sentar = Mathf.MoveTowards(sentar, tempoParadoPet > 0.8f ? 1f : 0f, dt * 3f);
        corpo.localRotation = Quaternion.Euler(-18f * sentar, 0f, 0f);
        if (pernas[2] != null) pernas[2].localRotation *= Quaternion.Euler(60f * sentar, 0f, 0f);
        if (pernas[3] != null) pernas[3].localRotation *= Quaternion.Euler(60f * sentar, 0f, 0f);

        Vector3 local = transform.InverseTransformPoint(jogador.position);
        float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -50f, 50f) * sentar;
        float inclina = carinho > 0f ? Mathf.Sin(Time.time * 10f) * 12f : 0f;
        cabeca.localRotation = Quaternion.Slerp(cabeca.localRotation, Quaternion.Euler(10f * sentar, yaw, inclina), 1f - Mathf.Exp(-6f * dt));
    }
}
