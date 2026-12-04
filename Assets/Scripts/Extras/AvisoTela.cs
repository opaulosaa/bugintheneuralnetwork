using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Avisos curtos na tela (caixa pixelada acima do centro), um de cada vez, na ordem em que chegam.
/// Usado pelo lembrete do remédio e pelo pet. Não aparece com o menu aberto nem depois da cortina.
/// </summary>
public class AvisoTela : MonoBehaviour
{
    static AvisoTela instancia;

    RectTransform caixa;
    Text texto;
    Image icone;
    CanvasGroup grupo;
    readonly Queue<KeyValuePair<string, float>> fila = new Queue<KeyValuePair<string, float>>();
    float restante, alpha;
    bool mostrando;

    public static void Mostrar(string mensagem, float segundos = 4.5f)
    {
        if (instancia == null)
        {
            var tema = TemaPixel.Instancia;
            if (tema == null) { Debug.Log(mensagem); return; }
            instancia = tema.gameObject.AddComponent<AvisoTela>();
            instancia.Montar(tema);
        }
        if (GameManager.Instance != null && GameManager.Instance.jogoTerminado) return;
        // Não repete o mesmo aviso se ele já está na fila ou na tela.
        if (instancia.mostrando && instancia.texto.text == mensagem) return;
        foreach (var kv in instancia.fila) if (kv.Key == mensagem) return;
        instancia.fila.Enqueue(new KeyValuePair<string, float>(mensagem, segundos));
    }

    void Montar(TemaPixel tema)
    {
        var img = tema.Imagem(transform, "Aviso_Extras", tema.painel, new Color(1f, 1f, 1f, 0.96f), Vector2.zero, new Vector2(820f, 100f), true);
        caixa = img.rectTransform;
        caixa.anchorMin = caixa.anchorMax = new Vector2(0.5f, 0.8f);
        caixa.anchoredPosition = Vector2.zero;
        icone = tema.Imagem(caixa, "Icone", ExtrasUtil.SpriteCoracao(), new Color(1f, 0.45f, 0.55f), new Vector2(-360f, 0f), new Vector2(52f, 48f), false);
        texto = tema.Texto(caixa, "Texto", "", 30, tema.corTexto, TextAnchor.MiddleLeft, new Vector2(40f, 0f), new Vector2(680f, 84f));
        grupo = caixa.gameObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
        grupo.alpha = 0f;
        // Por baixo dos painéis de puzzle e do menu inicial.
        Transform menu = transform.Find("Painel_Inicial");
        caixa.SetSiblingIndex(menu != null ? menu.GetSiblingIndex() : transform.childCount - 1);
        caixa.gameObject.SetActive(false);
    }

    void Update()
    {
        if (caixa == null) return;
        float dt = Time.unscaledDeltaTime;
        if (Time.timeScale <= 0f) return;   // menu aberto: espera

        if (!mostrando && fila.Count > 0)
        {
            var kv = fila.Dequeue();
            texto.text = kv.Key;
            restante = kv.Value;
            mostrando = true;
            caixa.gameObject.SetActive(true);
        }

        if (mostrando)
        {
            restante -= dt;
            if (restante <= 0f) mostrando = false;
        }
        alpha = Mathf.MoveTowards(alpha, mostrando ? 1f : 0f, dt * (mostrando ? 5f : 2.5f));
        grupo.alpha = Mathf.Round(alpha * 4f) / 4f;   // em degraus, no estilo pixel
        float sobe = Mathf.Round((1f - alpha) * 3f) * 4f;
        caixa.anchoredPosition = new Vector2(0f, -sobe);
        if (icone != null) icone.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 6f)));
        if (!mostrando && alpha <= 0f && fila.Count == 0) caixa.gameObject.SetActive(false);
    }
}
