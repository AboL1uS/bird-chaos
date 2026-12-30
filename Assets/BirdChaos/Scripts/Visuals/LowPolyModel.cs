using UnityEngine;

namespace BirdChaos
{
    public enum ModelKind
    {
        SeagullBody, SeagullWingRight, SeagullWingLeft, SeagullLegs,
        HumanBody, HumanLeg, HumanArm, // не используются: жители теперь в PersonRig
        Drone,
        Building, Tree, Car, Bin, Bench, CafeTable, Umbrella, Lamp, Feeder,
        Food, Cup, Statue, Poop, Splat, Slipper, Marker, Slab, Kiosk, Hydrant, Bush, Crate, Stall, RoadMarkings,
        Planter, TrafficLight, StreetSign, Bike, BusStop, Festoon, Hedge, Tool
    }

    /// <summary>
    /// Модель, которая строится кодом. Меш строится кодом при включении (в т.ч. в редакторе),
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

        // Одинаковые модели делят один меш: быстрее загрузка, меньше памяти, перезапуск раунда ничего не строит заново.
        static readonly System.Collections.Generic.Dictionary<(ModelKind, Vector3, PC, PC, int, int), Mesh> Cache =
            new System.Collections.Generic.Dictionary<(ModelKind, Vector3, PC, PC, int, int), Mesh>();

        void OnEnable()
        {
            Rebuild();
        }

        /// <summary>Сколько разных вариантов формы даёт seed (чтобы кэш не рос бесконечно).</summary>
        static int SeedVariants(ModelKind k)
        {
            switch (k)
            {
                case ModelKind.Building: return int.MaxValue;
                case ModelKind.Tree: return 6;
                case ModelKind.Bush: return 8;
                case ModelKind.Splat: return 12;
                case ModelKind.Planter: case ModelKind.Festoon: case ModelKind.Stall: case ModelKind.Hedge: return 5;
                default: return 1;
            }
        }

        public void Rebuild()
        {
            int sd = Mathf.Abs(seed) % SeedVariants(kind);
            var key = (kind, size, color, color2, variant, sd);
            if (!Cache.TryGetValue(key, out var mesh) || mesh == null)
            {
                mesh = LowPolyModels.Build(this, sd);
                mesh.hideFlags = HideFlags.DontSave;
                Cache[key] = mesh;
            }
            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshRenderer>().sharedMaterial = Palette.Material;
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
