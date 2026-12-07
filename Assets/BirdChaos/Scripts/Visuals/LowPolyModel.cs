using UnityEngine;

namespace BirdChaos
{
    public enum ModelKind
    {
        SeagullBody, SeagullWingRight, SeagullWingLeft, SeagullLegs,
        HumanBody, HumanLeg, HumanArm,
        Drone,
        Building, Tree, Car, Bin, Bench, CafeTable, Umbrella, Lamp, Feeder,
        Food, Cup, Statue, Poop, Splat, Slipper, Marker, Slab, Kiosk, Hydrant, Bush, Crate, Stall, RoadMarkings
    }

    /// <summary>
    /// Процедурная low-poly модель. Меш строится кодом при включении (в т.ч. в редакторе),
    /// поэтому сцена не зависит от внешних 3D-ассетов. Хочешь заменить на FBX из Blender —
    /// просто выключи этот компонент и добавь свой MeshRenderer/дочерний объект.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class LowPolyModel : MonoBehaviour
    {
        public ModelKind kind;
        public Vector3 size = Vector3.one;
        public PC color = PC.White;
        public PC color2 = PC.Gray;
        public int variant;
        public int seed;

        [System.NonSerialized] Mesh _mesh;

        void OnEnable()
        {
            Rebuild();
        }

        void OnDestroy()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh);
                else DestroyImmediate(_mesh);
            }
        }

        public void Rebuild()
        {
            var mf = GetComponent<MeshFilter>();
            var mr = GetComponent<MeshRenderer>();
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh);
                else DestroyImmediate(_mesh);
            }
            var b = new LowPolyMeshBuilder();
            LowPolyModels.Build(b, this);
            _mesh = b.Build(kind.ToString());
            _mesh.hideFlags = HideFlags.DontSave;
            mf.sharedMesh = _mesh;
            mr.sharedMaterial = Palette.Material;
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            // Пересобрать при изменении параметров в инспекторе (с задержкой, т.к. в OnValidate нельзя менять меш напрямую).
            if (!isActiveAndEnabled || Application.isPlaying) return;
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Rebuild(); };
        }
#endif

        public static LowPolyModel Add(GameObject go, ModelKind kind, Vector3 size, PC color, PC color2 = PC.Gray, int variant = 0, int seed = 0)
        {
            var m = go.GetComponent<LowPolyModel>();
            if (m == null) m = go.AddComponent<LowPolyModel>();
            m.kind = kind;
            m.size = size;
            m.color = color;
            m.color2 = color2;
            m.variant = variant;
            m.seed = seed;
            m.Rebuild();
            return m;
        }
    }
}
