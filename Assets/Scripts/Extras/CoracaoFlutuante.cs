using UnityEngine;

/// <summary>Coraçõezinhos 3D que sobem, balançam e somem (carinho no pet, remédio tomado).</summary>
public class CoracaoFlutuante : MonoBehaviour
{
    static Material[] mats;
    float idade, duracao, fase, tamanho;
    Vector3 deriva;

    public static void Soltar(Vector3 posicao, int quantidade, float tamanho = 0.09f)
    {
        if (mats == null)
            mats = new[]
            {
                ExtrasUtil.Material(new Color(1f, 0.42f, 0.55f), true),
                ExtrasUtil.Material(new Color(1f, 0.62f, 0.72f), true),
                ExtrasUtil.Material(new Color(1f, 0.3f, 0.4f), true),
            };
        for (int i = 0; i < quantidade; i++)
        {
            var t = ExtrasUtil.Coracao(null, "Coracao_Flutuante", posicao + new Vector3(Random.Range(-0.12f, 0.12f), 0f, Random.Range(-0.12f, 0.12f)),
                Vector3.zero, mats[Random.Range(0, mats.Length)]);
            var c = t.gameObject.AddComponent<CoracaoFlutuante>();
            c.duracao = Random.Range(1.1f, 1.6f);
            c.fase = Random.value * 6f;
            c.tamanho = tamanho * Random.Range(0.8f, 1.2f);
            c.deriva = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.45f, 0.7f), Random.Range(-0.15f, 0.15f));
            c.idade = -i * 0.12f;
        }
    }

    void Update()
    {
        idade += Time.deltaTime;
        if (idade < 0f) return;
        float k = idade / duracao;
        if (k >= 1f) { Destroy(gameObject); return; }
        transform.position += deriva * Time.deltaTime + Vector3.right * Mathf.Sin(idade * 6f + fase) * 0.002f;
        float s = tamanho * Mathf.Sin(Mathf.Min(1f, k * 4f) * Mathf.PI * 0.5f) * (1f - k * k);
        transform.localScale = new Vector3(s, s * 0.15f, s);
        // De frente para a câmera: o plano do coração (XZ) vira para ela, com os lobos para cima na tela.
        Camera cam = Camera.main;
        if (cam != null) transform.rotation = Quaternion.LookRotation(cam.transform.up, -cam.transform.forward);
    }
}
