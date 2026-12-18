using UnityEngine;
using UnityEngine.InputSystem;

namespace Museo
{
    /// Cámara orbital en tercera persona.
    /// Clic para capturar el ratón (Esc lo libera); mover el ratón gira la vista;
    /// la rueda acerca o aleja. Evita atravesar muros con un SphereCast.
    public class CamaraTerceraPersona : MonoBehaviour
    {
        public Transform objetivo;
        public float alturaPivote = 2.3f;
        public float desplazamientoLateral = 0.45f; // vista sobre el hombro derecho
        public float distancia = 4.4f;
        public float distanciaMin = 1.2f;
        public float distanciaMax = 7f;
        public float sensibilidad = 0.12f;
        public float pitchMin = -35f, pitchMax = 70f;
        public float radioColision = 0.25f;
        public LayerMask capasColision = ~(1 << 2); // ignora "Ignore Raycast" (el jugador)

        float yaw, pitch = 20f, distanciaActual;

        void Start()
        {
            if (objetivo) yaw = objetivo.eulerAngles.y;
            distanciaActual = distancia;
        }

        void LateUpdate()
        {
            if (!objetivo) return;
            var raton = Mouse.current;
            var k = Keyboard.current;

            if (raton != null && raton.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            if (k != null && k.escapeKey.wasPressedThisFrame)
            { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

            bool girar = Cursor.lockState == CursorLockMode.Locked || (raton != null && raton.rightButton.isPressed);
            if (raton != null && girar)
            {
                Vector2 d = raton.delta.ReadValue();
                yaw += d.x * sensibilidad;
                pitch = Mathf.Clamp(pitch - d.y * sensibilidad, pitchMin, pitchMax);
            }
            var g = Gamepad.current;
            if (g != null)
            {
                Vector2 s = g.rightStick.ReadValue();
                yaw += s.x * 120f * Time.deltaTime;
                pitch = Mathf.Clamp(pitch - s.y * 90f * Time.deltaTime, pitchMin, pitchMax);
            }
            if (raton != null)
            {
                float rueda = raton.scroll.ReadValue().y;
                if (Mathf.Abs(rueda) > 0.01f) distancia = Mathf.Clamp(distancia - Mathf.Sign(rueda) * 0.4f, distanciaMin, distanciaMax);
            }

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 pivote = objetivo.position + Vector3.up * alturaPivote;
            Vector3 lateral = rot * Vector3.right * desplazamientoLateral;
            if (!Physics.SphereCast(pivote, radioColision * 0.8f, lateral.normalized, out _, desplazamientoLateral, capasColision, QueryTriggerInteraction.Ignore))
                pivote += lateral;
            float dist = distancia;
            if (Physics.SphereCast(pivote, radioColision, rot * Vector3.back, out RaycastHit hit, distancia, capasColision, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.3f, hit.distance);
            distanciaActual = dist < distanciaActual ? dist : Mathf.Lerp(distanciaActual, dist, 6f * Time.deltaTime);

            transform.SetPositionAndRotation(pivote + rot * Vector3.back * distanciaActual, rot);
        }
    }
}
