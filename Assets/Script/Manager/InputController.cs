using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;


/*
 Nh?n Input chu?t ho?c b?m c?m ?ng, xác ??nh ?ã b?m vào cube nào
 */
public class InputController : MonoBehaviour
{
    [Header("Raycast")]
    public Camera cam;
    [Tooltip("Nên ?? riêng m?t layer 'Block' ?? tia không trúng m?t ??t hay v?t khác")]
    public LayerMask blockMask = ~0;
    public float maxDistance = 200f;

    [Header("Options")]
    [Tooltip("B? qua cú b?m n?u con tr? ?ang n?m trên UI")]
    public bool ignoreWhenOverUI = true;
    public bool inputEnabled = true;

    public event System.Action<Block> OnBlockClicked;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        if (!inputEnabled || cam == null) return;

        var pointer = Pointer.current;          // chu?t, c?m ?ng ho?c bút: thi?t b? dùng g?n nh?t
        if (pointer == null || !pointer.press.wasPressedThisFrame) return;

        if (ignoreWhenOverUI && EventSystem.current != null
            && EventSystem.current.IsPointerOverGameObject())
            return;

        Vector2 screenPos = pointer.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(screenPos);

        if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, blockMask, QueryTriggerInteraction.Ignore))
            return;

        var block = hit.collider.GetComponentInParent<Block>();
        if (block != null) OnBlockClicked?.Invoke(block);
    }
}