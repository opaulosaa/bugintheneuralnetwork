using UnityEngine;

/// <summary>
/// Pinta o boneco de Cris (manequim montado por Versão Cris > 1) de azul ou rosa, conforme a escolha
/// do menu, e mostra o coque quando é a menina. Troca na hora se a escolha mudar no menu.
/// Fica no objeto do jogador ("Faisca"); é adicionado sozinho ao dar Play (ExtrasBootstrap).
/// </summary>
public class AparenciaCris : MonoBehaviour
{
    Material corpo, juntas, detalhe;
    GameObject coque, franja;

    void Start()
    {
        Transform visual = transform.Find("Cris_Visual");
        if (visual == null) { Debug.LogWarning("AparenciaCris: 'Cris_Visual' não encontrado no jogador."); enabled = false; return; }

        corpo = ExtrasUtil.Material(Color.white, false, 0.35f);
        juntas = ExtrasUtil.Material(Color.white, false, 0.35f);
        detalhe = ExtrasUtil.Material(Color.white, false, 0.2f);
        corpo.name = "Cris_Corpo_Genero"; juntas.name = "Cris_Juntas_Genero"; detalhe.name = "Cris_Cabelo_Genero";

        foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
        {
            var m = r.sharedMaterial;
            if (m == null) continue;
            if (m.name.StartsWith("Cris_Boneco")) r.sharedMaterial = corpo;
            else if (m.name.StartsWith("Cris_Juntas")) r.sharedMaterial = juntas;
        }

        // Cabelo: franja curta para o menino, franja + coque para a menina (sem rosto, como antes).
        Transform corpoT = visual.Find("Corpo");
        Transform cabeca = corpoT != null ? corpoT.Find("Cabeca") : null;
        if (cabeca != null)
        {
            Vector3 c = cabeca.localPosition;   // centro da cabeça, em metros a partir dos pés
            franja = ExtrasUtil.Peca(corpoT, "Cabelo_Franja", PrimitiveType.Sphere, c + new Vector3(0f, 0.045f, -0.012f), new Vector3(0.205f, 0.17f, 0.215f), detalhe).gameObject;
            var c1 = ExtrasUtil.Peca(corpoT, "Cabelo_Coque", PrimitiveType.Sphere, c + new Vector3(0f, 0.10f, -0.10f), Vector3.one * 0.11f, detalhe);
            ExtrasUtil.Peca(c1, "Laco", PrimitiveType.Cube, new Vector3(0f, -0.35f, 0.25f), new Vector3(1.1f, 0.35f, 0.35f), juntas);
            coque = c1.gameObject;
        }

        Aplicar(PersonagemEscolhido.Atual);
        PersonagemEscolhido.Mudou += Aplicar;
    }

    void OnDestroy() { PersonagemEscolhido.Mudou -= Aplicar; }

    void Aplicar(PersonagemEscolhido.Genero g)
    {
        ExtrasUtil.DefinirCor(corpo, PersonagemEscolhido.CorCorpo(g));
        ExtrasUtil.DefinirCor(juntas, PersonagemEscolhido.CorJuntas(g));
        ExtrasUtil.DefinirCor(detalhe, PersonagemEscolhido.CorDetalhe(g));
        if (coque != null) coque.SetActive(g == PersonagemEscolhido.Genero.Menina);
        if (franja != null) franja.SetActive(true);
    }
}
