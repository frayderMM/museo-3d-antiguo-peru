using UnityEngine;

namespace Museo
{
    /// Ficha de una pieza del museo. El constructor la rellena desde
    /// Assets/Museo/Textos/fichas.json; la usa InspeccionPiezas.
    public class PiezaExhibida : MonoBehaviour
    {
        public Transform modelo; // malla que se muestra en la vista de inspección
        public Vector3 frente = Vector3.back; // hacia dónde mira la pieza en la sala (mundo)
        public string titulo, cultura, periodo, material, medidas;
        [TextArea(4, 12)] public string descripcion;
        [TextArea(4, 12)] public string historia;
    }
}
