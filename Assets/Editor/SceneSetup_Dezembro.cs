using UnityEditor;
using UnityEngine;

// Ajustes de dezembro que valem a pena salvar na cena (o resto se monta sozinho ao dar Play).
public static partial class SceneSetup
{
    [MenuItem("Bug In The Neural Network/Versão Cris/10. Corrigir cama (cabeceira na parede)", false, 20)]
    public static void CorrigirCama()
    {
        GameObject cama = GameObject.Find("bedSingle");
        if (cama == null) { Debug.LogError("Cama 'bedSingle' não encontrada."); return; }
        Undo.RecordObject(cama.transform, "Corrigir cama");
        if (CorrecaoCama.Corrigir())
        {
            EditorUtility.SetDirty(cama.transform);
            MarcarCena();
            Debug.Log("Cama girada 180°: cabeceira na parede. Salve a cena (Ctrl+S).");
        }
        else Debug.Log("A cama já está com a cabeceira na parede.");
    }
}
