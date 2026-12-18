using UnityEngine;
using UnityEngine.InputSystem;

namespace Museo
{
    /// Movimiento del visitante: WASD o flechas para caminar, Shift para correr.
    /// La dirección es relativa a la cámara. Anima un modelo con Animation (legacy).
    [RequireComponent(typeof(CharacterController))]
    public class ControladorTerceraPersona : MonoBehaviour
    {
        public Transform camara;
        public Transform modelo;
        public float velocidadCaminar = 1.6f;
        public float velocidadCorrer = 4.0f;
        public float aceleracion = 10f;
        public float giroGradosPorSegundo = 720f;
        public float gravedad = -15f;

        [Header("Animaciones (nombre parcial del clip)")]
        public string clipReposo = "Idle";
        public string clipCaminar = "Walking";
        public string clipCorrer = "Running";
        [Tooltip("Velocidad (m/s) a la que avanza el clip a velocidad 1; 0 = sin sincronizar")]
        public float velocidadClipCaminar, velocidadClipCorrer;

        CharacterController cc;
        Animation anim;
        float velocidadActual;
        float velocidadVertical;
        string reposo, caminar, correr;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            anim = modelo ? modelo.GetComponentInChildren<Animation>() : null;
            if (anim)
            {
                foreach (AnimationState s in anim)
                {
                    if (reposo == null && s.name.Contains(clipReposo)) reposo = s.name;
                    if (caminar == null && s.name.Contains(clipCaminar) && !s.name.Contains("Jump")) caminar = s.name;
                    if (correr == null && s.name.Contains(clipCorrer)) correr = s.name;
                    s.wrapMode = WrapMode.Loop;
                }
                if (reposo != null) anim.Play(reposo);
            }
            if (!camara && Camera.main) camara = Camera.main.transform;
        }

        // Al pausar el control (p. ej. durante la inspección) el personaje queda en reposo
        void OnDisable()
        {
            velocidadActual = 0f;
            if (anim && reposo != null) anim.CrossFade(reposo, 0.2f);
        }

        void Update()
        {
            Vector2 entrada = LeerEntrada();
            bool corriendo = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

            Vector3 adelante = camara ? Vector3.ProjectOnPlane(camara.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 derecha = Vector3.Cross(Vector3.up, adelante);
            Vector3 dir = adelante * entrada.y + derecha * entrada.x;
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            float objetivo = dir.sqrMagnitude > 0.01f ? (corriendo ? velocidadCorrer : velocidadCaminar) : 0f;
            velocidadActual = Mathf.MoveTowards(velocidadActual, objetivo, aceleracion * Time.deltaTime);

            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion meta = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, meta, giroGradosPorSegundo * Time.deltaTime);
            }

            if (cc.isGrounded && velocidadVertical < 0f) velocidadVertical = -2f;
            velocidadVertical += gravedad * Time.deltaTime;

            Vector3 mov = transform.forward * velocidadActual + Vector3.up * velocidadVertical;
            cc.Move(mov * Time.deltaTime);

            Animar();
        }

        static Vector2 LeerEntrada()
        {
            var k = Keyboard.current;
            Vector2 v = Vector2.zero;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
            }
            var g = Gamepad.current;
            if (g != null && g.leftStick.ReadValue().sqrMagnitude > 0.04f) v = g.leftStick.ReadValue();
            return v;
        }

        void Animar()
        {
            if (!anim) return;
            string clip = reposo;
            float vel = 1f;
            // los pasos se sincronizan con la velocidad real para que los pies no patinen
            if (velocidadActual > 2.6f && correr != null)
            {
                clip = correr;
                vel = velocidadClipCorrer > 0.1f ? Mathf.Clamp(velocidadActual / velocidadClipCorrer, 0.6f, 2.2f)
                                                 : velocidadActual / velocidadCorrer * 1.1f;
            }
            else if (velocidadActual > 0.1f && caminar != null)
            {
                clip = caminar;
                vel = velocidadClipCaminar > 0.1f ? Mathf.Clamp(velocidadActual / velocidadClipCaminar, 0.5f, 2.2f)
                                                  : Mathf.Max(0.5f, velocidadActual / velocidadCaminar);
            }
            if (clip == null) return;
            if (!anim.IsPlaying(clip)) anim.CrossFade(clip, 0.2f);
            anim[clip].speed = vel;
        }
    }
}
