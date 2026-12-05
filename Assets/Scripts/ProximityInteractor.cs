using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Coloque no objeto da Faísca (player). Detecta o Interactable mais próximo
/// dentro do raio e, ao apertar E, chama Interagir() nele.
/// Arraste um Text da UI (Legacy) em "textoPrompt" para mostrar a dica.
/// </summary>
public class ProximityInteractor : MonoBehaviour
{
    public float raioInteracao = 2.5f;
    public LayerMask camadaInteragiveis = ~0;
    public Text textoPrompt;

    private Interactable atual;

    void Update()
    {
        AtualizarAlvo();

        if (atual != null && textoPrompt != null)
        {
            textoPrompt.gameObject.SetActive(atual.interagivel);
            textoPrompt.text = atual.textoPrompt;
        }
        else if (textoPrompt != null)
        {
            textoPrompt.gameObject.SetActive(false);
        }

        // Esc fecha qualquer painel de puzzle aberto.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            foreach (var i in FindObjectsByType<Interactable>(FindObjectsSortMode.None)) i.FecharPainel();

        if (atual != null && atual.interagivel && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            atual.Interagir();
        }
    }

    void AtualizarAlvo()
    {
        atual = EscolherEm(transform.position);
    }

    /// <summary>
    /// Qual objeto o E escolheria com Cris nesta posição (público para o teste automático).
    /// Mede até a borda do collider (objetos grandes, como a escrivaninha, não perdem para objetos
    /// pequenos em cima deles só porque o centro está longe), usa o centro como desempate, desconta
    /// a "prioridade" de cada um e deixa por último o que não está interagível agora.
    /// </summary>
    public Interactable EscolherEm(Vector3 p)
    {
        Collider[] proximos = Physics.OverlapSphere(p, raioInteracao, camadaInteragiveis);
        Interactable maisProximo = null;
        float menorDistancia = float.MaxValue;

        foreach (var col in proximos)
        {
            var interactable = col.GetComponent<Interactable>();
            if (interactable == null || !interactable.isActiveAndEnabled) continue;

            Vector3 borda = PontoMaisProximo(col, p);
            borda.y = p.y;
            Vector3 centro = col.bounds.center; centro.y = p.y;
            float distancia = Vector3.Distance(p, borda) + 0.15f * Vector3.Distance(p, centro) - interactable.prioridade;
            if (!interactable.interagivel) distancia += 1f;
            if (distancia < menorDistancia)
            {
                menorDistancia = distancia;
                maisProximo = interactable;
            }
        }
        return maisProximo;
    }

    static Vector3 PontoMaisProximo(Collider col, Vector3 p)
    {
        var malha = col as MeshCollider;
        if (malha != null && !malha.convex) return col.bounds.ClosestPoint(p);
        return col.ClosestPoint(p);
    }
}
