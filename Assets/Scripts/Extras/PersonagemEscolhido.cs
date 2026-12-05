using UnityEngine;

/// <summary>
/// Gênero escolhido no menu inicial: boneco azul (menino) ou rosa (menina).
/// A escolha fica salva (PlayerPrefs) e já vem pré-selecionada na próxima vez que o jogo abrir.
/// O nome continua Cris nos dois casos.
/// </summary>
public static class PersonagemEscolhido
{
    public enum Genero { Menino = 0, Menina = 1 }

    const string CHAVE = "BugNeural_Genero";
    /// <summary>Pré-seleção da primeira vez que o jogo abre (depois vale a última escolha).</summary>
    public static Genero padrao = Genero.Menina;

    static bool carregado;
    static Genero atual;

    public static event System.Action<Genero> Mudou;

    public static Genero Atual
    {
        get
        {
            if (!carregado)
            {
                atual = (Genero)Mathf.Clamp(PlayerPrefs.GetInt(CHAVE, (int)padrao), 0, 1);
                carregado = true;
            }
            return atual;
        }
        set
        {
            carregado = true;
            if (atual == value) return;
            atual = value;
            PlayerPrefs.SetInt(CHAVE, (int)value);
            PlayerPrefs.Save();
            Mudou?.Invoke(value);
        }
    }

    public static bool EhMenina => Atual == Genero.Menina;

    public static Color CorCorpo(Genero g) => g == Genero.Menina ? new Color(0.96f, 0.58f, 0.74f) : new Color(0.38f, 0.60f, 0.94f);
    public static Color CorJuntas(Genero g) => g == Genero.Menina ? new Color(0.86f, 0.44f, 0.62f) : new Color(0.27f, 0.45f, 0.80f);
    public static Color CorDetalhe(Genero g) => g == Genero.Menina ? new Color(0.62f, 0.26f, 0.42f) : new Color(0.16f, 0.26f, 0.52f);

    public static Color CorCorpo() => CorCorpo(Atual);
    public static Color CorJuntas() => CorJuntas(Atual);
    public static Color CorDetalhe() => CorDetalhe(Atual);
}
