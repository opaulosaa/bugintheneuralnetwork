using UnityEngine;

/// <summary>
/// A cama (modelo Kenney "bedSingle") estava ao contrário: o modelo tem a cabeceira no +Z local, mas a
/// montagem da cama-ninho supunha -Z. Resultado: cabeceira virada para o meio do quarto e o travesseiro
/// (e o ninho) do lado da parede. Esta correção gira só a cama 180° em volta do próprio centro, então
/// o edredom, o travesseiro e o celular continuam onde estão, agora com a cabeceira na parede.
/// Roda sozinha ao dar Play (ExtrasBootstrap) e também pelo menu
/// Bug In The Neural Network > Versão Cris > 10. Corrigir cama (para deixar salvo na cena).
/// Não faz nada se a cama já estiver certa.
/// </summary>
public static class CorrecaoCama
{
    /// <summary>Devolve verdadeiro se girou a cama.</summary>
    public static bool Corrigir()
    {
        GameObject cama = GameObject.Find("bedSingle");
        Bounds b;
        if (cama == null || !ExtrasUtil.TentarBounds(cama.transform, out b)) return false;

        // A cabeceira (+Z local) tem que apontar para a parede, ou seja, para longe do centro do quarto.
        Vector3 cabeceira = cama.transform.forward; cabeceira.y = 0f;
        Vector3 paraParede = new Vector3(b.center.x, 0f, b.center.z);
        if (cabeceira.sqrMagnitude < 0.01f || paraParede.sqrMagnitude < 0.01f) return false;
        if (Vector3.Dot(cabeceira.normalized, paraParede.normalized) > 0f) return false;   // já está certa

        cama.transform.RotateAround(new Vector3(b.center.x, cama.transform.position.y, b.center.z), Vector3.up, 180f);
        return true;
    }
}
