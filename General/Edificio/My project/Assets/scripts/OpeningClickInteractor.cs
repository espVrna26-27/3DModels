using UnityEngine;
using UnityEngine.InputSystem;

public sealed class OpeningClickInteractor : MonoBehaviour
{
    public Camera playerCamera;
    public float reach = 3f;
    private void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera == null) return;
        Vector2 screenPoint = Cursor.lockState == CursorLockMode.Locked
            ? new Vector2(playerCamera.pixelWidth * 0.5f, playerCamera.pixelHeight * 0.5f)
            : Mouse.current.position.ReadValue();
        Ray ray = playerCamera.ScreenPointToRay(screenPoint);
        if (Physics.Raycast(ray, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var opening = hit.collider.GetComponentInParent<OpenableElement>();
            if (opening != null) opening.Toggle();
        }
    }
}
