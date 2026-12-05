using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Trilha do menu inicial: um lo-fi calmo de fim de tarde (Am9 - Fmaj7 - Cmaj7 - G6, 72 bpm), com
/// baixo, arpejo de videogame antigo (combina com a UI pixel), bumbo e chimbal macios e chiado de vinil.
/// É sintetizada por código ao abrir o jogo (nenhum arquivo de áudio) e toca em loop sem emenda.
///  - Entra em fade com o menu e sai em fade ao clicar em Jogar (o quarto fica só com os sons do jogo,
///    para o batimento do coração continuar sendo ouvido).
///  - Os botões do menu fazem um "blip" ao clicar.
///  - Tecla M liga/desliga a música no menu.
/// Para usar uma música de verdade, arraste um AudioClip em "musica" (substitui a sintetizada).
/// Montado pelo ExtrasBootstrap.
/// </summary>
public class MusicaMenu : MonoBehaviour
{
    public GameObject painelMenu;
    public AudioClip musica;
    [Range(0f, 1f)] public float volume = 0.45f;
    public float fadeEntrada = 2.5f;
    public float fadeSaida = 1.2f;

    AudioSource fonte, efeitos;
    AudioClip blip;
    bool mudo;

    void Start()
    {
        fonte = gameObject.AddComponent<AudioSource>();
        fonte.playOnAwake = false;
        fonte.loop = true;
        fonte.spatialBlend = 0f;
        fonte.ignoreListenerPause = true;
        fonte.volume = 0f;
        fonte.clip = musica != null ? musica : Sintetizar();
        fonte.Play();

        efeitos = gameObject.AddComponent<AudioSource>();
        efeitos.playOnAwake = false;
        efeitos.spatialBlend = 0f;
        blip = Blip();

        if (painelMenu != null)
            foreach (var b in painelMenu.GetComponentsInChildren<Button>(true))
                b.onClick.AddListener(Clique);
    }

    void Clique() { if (efeitos != null && blip != null) efeitos.PlayOneShot(blip, 0.5f); }

    void Update()
    {
        if (fonte == null) return;
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame && MenuAberto()) mudo = !mudo;

        bool tocar = MenuAberto() && !mudo;
        float alvo = tocar ? volume : 0f;
        float vel = volume / Mathf.Max(0.05f, tocar ? fadeEntrada : fadeSaida);
        fonte.volume = Mathf.MoveTowards(fonte.volume, alvo, Time.unscaledDeltaTime * vel);
        if (!MenuAberto() && fonte.volume <= 0f && fonte.isPlaying) fonte.Stop();
        else if (MenuAberto() && !fonte.isPlaying) fonte.Play();
    }

    // O menu pausa o jogo (timeScale = 0); ao clicar em Jogar o tempo volta antes do fade do painel.
    bool MenuAberto() => painelMenu != null && painelMenu.activeInHierarchy && Time.timeScale <= 0f;

    // ---------------------------------------------------------------- síntese

    const int TAXA = 22050;
    const float BPM = 72f;

    static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    static AudioClip Sintetizar()
    {
        float batida = 60f / BPM;
        int[][] acordes =
        {
            new[] { 57, 60, 64, 67, 71 },   // Am9
            new[] { 53, 57, 60, 64 },       // Fmaj7
            new[] { 55, 59, 60, 64 },       // Cmaj7 (com a terça embaixo)
            new[] { 55, 59, 62, 64 },       // G6
        };
        int[] baixos = { 45, 41, 48, 43 };
        const int voltas = 2;                       // 2 voltas de 4 acordes, 4 tempos cada
        int tempos = acordes.Length * 4 * voltas;
        int n = Mathf.RoundToInt(tempos * batida * TAXA);
        var d = new float[n];
        var rnd = new System.Random(17);

        for (int v = 0; v < voltas; v++)
            for (int c = 0; c < acordes.Length; c++)
            {
                float inicio = ((v * acordes.Length + c) * 4) * batida;
                float dur = 4f * batida;

                // Pad: senos levemente desafinados (coro), ataque lento, cauda que invade o próximo acorde.
                foreach (int nota in acordes[c])
                {
                    float f = Freq(nota);
                    Somar(d, inicio, dur + 1.2f, (t, k) =>
                    {
                        float env = Mathf.Clamp01(t / 0.8f) * (t > dur ? Mathf.Clamp01(1f - (t - dur) / 1.2f) : 1f);
                        float s = Mathf.Sin(2f * Mathf.PI * f * 0.9985f * t) + Mathf.Sin(2f * Mathf.PI * f * 1.0015f * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * f * t);
                        return s * env * 0.035f;
                    });
                }

                // Baixo nos tempos 1 e 3.
                float fb = Freq(baixos[c]);
                for (int b = 0; b < 4; b += 2)
                    Somar(d, inicio + b * batida, batida * 1.8f, (t, k) =>
                        (Mathf.Sin(2f * Mathf.PI * fb * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * fb * t)) * Mathf.Clamp01(t * 60f) * Mathf.Exp(-t * 1.6f) * 0.16f);

                // Arpejo em colcheias, uma oitava acima; na segunda volta o desenho muda e sobe no fim.
                int[] desenho = v == 0 ? new[] { 0, 2, 1, 3, 2, 1, 3, 2 } : new[] { 0, 1, 2, 3, 2, 3, 1, 4 };
                for (int i = 0; i < 8; i++)
                {
                    int[] ac = acordes[c];
                    int idx = desenho[i] % ac.Length;
                    int nota = ac[idx] + 12 + (desenho[i] >= ac.Length ? 12 : 0);
                    float fa = Freq(nota);
                    float vel = (i % 2 == 0 ? 1f : 0.7f) * (v == 1 && c == 3 && i > 4 ? 1.2f : 1f);
                    Somar(d, inicio + i * batida * 0.5f, batida * 1.2f, (t, k) =>
                    {
                        float fase = fa * t;
                        // "quadrada macia": harmônicos ímpares decrescentes
                        float s = Mathf.Sin(2f * Mathf.PI * fase) + Mathf.Sin(6f * Mathf.PI * fase) / 5f + Mathf.Sin(10f * Mathf.PI * fase) / 12f;
                        return s * Mathf.Clamp01(t * 200f) * Mathf.Exp(-t * 5f) * 0.045f * vel;
                    });
                }

                // Bumbo (1 e 3) e chimbal (contratempos), bem baixinhos.
                for (int b = 0; b < 4; b++)
                {
                    if (b % 2 == 0)
                        Somar(d, inicio + b * batida, 0.35f, (t, k) =>
                        {
                            float f = Mathf.Lerp(45f, 95f, Mathf.Exp(-t * 30f));
                            return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 9f) * 0.22f;
                        });
                    var r2 = new System.Random(b * 31 + c * 7 + v * 101);
                    Somar(d, inicio + (b + 0.5f) * batida, 0.08f, (t, k) => ((float)r2.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.035f);
                }
            }

        // Chiado de vinil: estalinhos esparsos e um ruído bem baixo.
        for (int i = 0; i < n; i++)
        {
            float ruido = ((float)rnd.NextDouble() * 2f - 1f) * 0.004f;
            if (rnd.NextDouble() < 0.00012) ruido += ((float)rnd.NextDouble() - 0.5f) * 0.12f;
            d[i] += ruido;
        }

        // Filtro passa-baixa (som "quente", de fita) e normalização.
        float y = 0f, maior = 0f;
        for (int pass = 0; pass < 2; pass++)   // duas passadas para o início do loop já sair filtrado
            for (int i = 0; i < n; i++)
            {
                y += (d[i] - y) * 0.42f;
                if (pass == 1) { d[i] = y; maior = Mathf.Max(maior, Mathf.Abs(y)); }
            }
        if (maior > 0f) for (int i = 0; i < n; i++) d[i] *= 0.8f / maior;

        var clip = AudioClip.Create("Musica_Menu", n, 1, TAXA, false);
        clip.SetData(d, 0);
        return clip;
    }

    // Soma um som que começa em "inicio" (segundos) e dura "dur", dando a volta no fim do loop.
    static void Somar(float[] d, float inicio, float dur, System.Func<float, int, float> som)
    {
        int a = Mathf.RoundToInt(inicio * TAXA);
        int m = Mathf.RoundToInt(dur * TAXA);
        for (int i = 0; i < m; i++)
        {
            int k = (a + i) % d.Length;
            d[k] += som(i / (float)TAXA, k);
        }
    }

    static AudioClip Blip()
    {
        int n = (int)(TAXA * 0.09f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float f = t < 0.035f ? 660f : 990f;
            float s = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.5f + Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f;
            d[i] = s * Mathf.Exp(-t * 25f) * 0.35f;
        }
        var c = AudioClip.Create("Blip_Menu", n, 1, TAXA, false);
        c.SetData(d, 0);
        return c;
    }
}
