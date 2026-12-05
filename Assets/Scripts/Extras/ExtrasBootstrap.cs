using UnityEngine;

/// <summary>
/// Alterações de dezembro (pedidas pela Clara), montadas sozinhas ao dar Play, sem mexer na cena:
///  1. Gênero: boneco azul (menino) ou rosa (menina), escolhido no menu inicial (SeletorPersonagem + AparenciaCris).
///  2. Coração na base de Cris, que fica maior, vermelho e pulsando quanto mais tempo sem interação (CoracaoBase).
///  3. Rolagem nos painéis dos puzzles (RolagemPainel, instalada por TemaPixel.NovoConteudo).
///  4. Remédio na escrivaninha, com lembrete na hora da ansiedade e respiração guiada (RemedioMesa).
///  5. Bit, o gato, escondido embaixo de uma pilha de roupas; depois segue Cris e ganha carinho (PetBit).
///  6. Música no menu inicial e "blip" nos botões (MusicaMenu). Também corrige a cama ao contrário (CorrecaoCama).
/// Cada parte pode ser desligada aqui embaixo. Para escolher onde ficam o remédio e o pet, crie na cena
/// objetos vazios chamados "Ancora_Remedio" e "Ancora_Pet" (a posição deles passa a valer).
/// </summary>
public static class ExtrasBootstrap
{
    public static bool genero = true;
    public static bool coracao = true;
    public static bool remedio = true;
    public static bool pet = true;
    public static bool musicaMenu = true;
    // A rolagem dos puzzles fica sempre ligada (é parte do TemaPixel.NovoConteudo).

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Instalar()
    {
        var gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null) return;   // outra cena (ou cena de teste): não faz nada

        GameObject jogador = gm.faiscaPlayer != null ? gm.faiscaPlayer : GameObject.Find("Faisca");

        if (CorrecaoCama.Corrigir()) Debug.Log("Cama girada: cabeceira na parede. Para salvar na cena: Versão Cris > 10. Corrigir cama.");

        if (genero)
        {
            if (jogador != null && jogador.GetComponent<AparenciaCris>() == null) jogador.AddComponent<AparenciaCris>();
            var tela = Object.FindFirstObjectByType<TelaInicial>(FindObjectsInactive.Include);
            var tema = TemaPixel.Instancia;
            if (tela != null && tela.painel != null && tema != null && tela.painel.GetComponent<SeletorPersonagem>() == null)
            {
                var sel = tela.painel.AddComponent<SeletorPersonagem>();
                sel.Montar(tema);
            }
        }

        if (musicaMenu)
        {
            var tela = Object.FindFirstObjectByType<TelaInicial>(FindObjectsInactive.Include);
            if (tela != null && tela.painel != null && Object.FindFirstObjectByType<MusicaMenu>() == null)
            {
                var m = new GameObject("Musica_Menu").AddComponent<MusicaMenu>();
                m.painelMenu = tela.painel;
            }
        }

        if (coracao && jogador != null)
        {
            Transform aura = gm.aura;
            if (aura == null)
                foreach (Transform t in jogador.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Aura") { aura = t; break; }
            if (aura != null) CoracaoBase.Instalar(aura);
        }

        if (remedio && Object.FindFirstObjectByType<RemedioMesa>() == null) RemedioMesa.Instalar();
        if (pet && Object.FindFirstObjectByType<PetBit>() == null) PetBit.Instalar();

        Debug.Log("Extras de dezembro instalados: gênero, coração, rolagem, remédio e pet.");
    }
}
