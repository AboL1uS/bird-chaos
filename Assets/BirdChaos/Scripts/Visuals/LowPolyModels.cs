using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Каталог моделей: по ModelKind выбирает, что построить. Сами формы лежат в папке Art
    /// (ArtBuildings — дома, ArtProps — предметы и машины, ArtPeople — жители, SeagullRig — чайка).
    /// </summary>
    public static class LowPolyModels
    {
        public static Mesh Build(LowPolyModel m, int seed)
        {
            if (m.kind == ModelKind.Marker)
            {
                var b = new LowPolyMeshBuilder();
                Marker(b, m);
                return b.Build("Marker");
            }

            var k = new MeshKit();
            Color32 c = Palette.Get(m.color), c2 = Palette.Get(m.color2);
            switch (m.kind)
            {
                case ModelKind.Tool: ArtPeople.Tool(k, m.variant); break;
                case ModelKind.Slipper: ArtPeople.Slipper(k, new Vector3(0, 0.03f, 0)); break;
                case ModelKind.Building: ArtBuildings.Build(k, m.size, c, c2, seed, m.variant); break;
                case ModelKind.Drone: ArtProps.Drone(k); break;
                case ModelKind.Tree: ArtProps.Tree(k, m.size.y, m.variant, seed); break;
                case ModelKind.Car: ArtProps.Car(k, c, m.variant); break;
                case ModelKind.Bin: ArtProps.Bin(k, c); break;
                case ModelKind.Bench: ArtProps.Bench(k); break;
                case ModelKind.CafeTable: ArtProps.CafeTable(k); break;
                case ModelKind.Umbrella: ArtProps.Umbrella(k, c); break;
                case ModelKind.Lamp: ArtProps.Lamp(k); break;
                case ModelKind.Feeder: ArtProps.Feeder(k); break;
                case ModelKind.Food: ArtProps.Food(k, m.variant); break;
                case ModelKind.Cup: ArtProps.Cup(k, c); break;
                case ModelKind.Statue: ArtProps.Statue(k); break;
                case ModelKind.Slab: ArtProps.Slab(k, m.size, m.color, m.color2); break;
                case ModelKind.Kiosk: ArtProps.Kiosk(k, c, c2); break;
                case ModelKind.Hydrant: ArtProps.Hydrant(k); break;
                case ModelKind.Bush: ArtProps.Bush(k, m.size, seed); break;
                case ModelKind.Crate: ArtProps.Crate(k); break;
                case ModelKind.Stall: ArtProps.Stall(k, c, seed); break;
                case ModelKind.RoadMarkings: ArtProps.RoadMarkings(k); break;
                case ModelKind.Planter: ArtProps.Planter(k, seed); break;
                case ModelKind.TrafficLight: ArtProps.TrafficLight(k); break;
                case ModelKind.StreetSign: ArtProps.StreetSign(k, m.variant); break;
                case ModelKind.Bike: ArtProps.Bike(k, c); break;
                case ModelKind.BusStop: ArtProps.BusStop(k); break;
                case ModelKind.Festoon: ArtProps.Festoon(k, m.size.x, seed); break;
                case ModelKind.Hedge: ArtProps.Hedge(k, m.size.x, seed); break;
                case ModelKind.Poop:
                    k.Brush(c, M.Plain, 0.7f);
                    k.Ellipsoid(Vector3.zero, new Vector3(0.09f, 0.08f, 0.12f), 12, 8);
                    break;
                case ModelKind.Splat: Splat(k, m.size.x, c, c2, seed); break;
            }
            return k.Build(m.kind.ToString());
        }

        /// <summary>Клякса: выпуклая лужица с брызгами вокруг.</summary>
        static void Splat(MeshKit k, float s, Color32 c, Color32 c2, int seed)
        {
            var rnd = new System.Random(seed);
            float ph = (float)rnd.NextDouble() * 6f;
            k.Brush(c, M.Plain, 0.75f);
            k.Ellipsoid(Vector3.zero, new Vector3(0.24f * s, 0.035f, 0.24f * s), 28, 6, null, u => u.y > 0.8f ? c2 : c, u =>
            {
                float a = Mathf.Atan2(u.z, u.x);
                float r = 1f + 0.22f * Mathf.Sin(a * 5f + ph) + 0.14f * Mathf.Sin(a * 9f + ph * 2f);
                return new Vector3(u.x * r, u.y, u.z * r);
            });
            for (int i = 0; i < 6; i++)
            {
                float a = (float)rnd.NextDouble() * 6.28f, r = (0.33f + (float)rnd.NextDouble() * 0.14f) * s;
                k.Ellipsoid(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), new Vector3(0.035f, 0.016f, 0.035f) * s, 8, 4);
            }
        }

        static void Marker(LowPolyMeshBuilder b, LowPolyModel m)
        {
            float s = m.size.x;
            Vector3[] ring =
            {
                new Vector3(-0.35f, 0.8f, 0) * s, new Vector3(0, 0.8f, 0.35f) * s,
                new Vector3(0.35f, 0.8f, 0) * s, new Vector3(0, 0.8f, -0.35f) * s
            };
            b.Pyramid(ring, Vector3.zero, m.color);
            b.Box(new Vector3(0, 1.25f, 0) * s, new Vector3(0.28f, 0.28f, 0.28f) * s, m.color, null, Quaternion.Euler(45, 0, 45));
        }
    }
}
