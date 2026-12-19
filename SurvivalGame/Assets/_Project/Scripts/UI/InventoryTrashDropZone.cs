using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Vùng nhận thả vật phẩm vào nút Thùng rác trong Ba lô.
    /// Tự động gắn ở runtime bởi BackpackPanelView (không cần kéo lại Inspector).
    /// </summary>
    public class InventoryTrashDropZone : MonoBehaviour, IDropHandler
    {
        public event Action<int> OnSlotDropped; // globalSlotIndex

        public void OnDrop(PointerEventData eventData)
        {
            if (eventData.pointerDrag == null) return;

            HotbarSlotView source = eventData.pointerDrag.GetComponent<HotbarSlotView>();
            if (source == null || !source.IsDraggableItem) return;

            OnSlotDropped?.Invoke(source.GlobalSlotIndex);
        }
    }
}