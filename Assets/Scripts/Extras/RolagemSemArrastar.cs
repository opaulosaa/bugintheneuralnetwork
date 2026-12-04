using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>ScrollRect que só rola pela roda do mouse e pela barra (arrastar o conteúdo não faz nada).</summary>
public class RolagemSemArrastar : ScrollRect
{
    public override void OnInitializePotentialDrag(PointerEventData eventData) { }
    public override void OnBeginDrag(PointerEventData eventData) { }
    public override void OnDrag(PointerEventData eventData) { }
    public override void OnEndDrag(PointerEventData eventData) { }
}
