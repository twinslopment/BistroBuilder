using UnityEngine;

namespace BistroBuilder.Cocinero
{
    /// <summary>Fuego de gas y vapor de los recipientes.</summary>
    public static class CocineroEfectos
    {
        private static ParticleSystem Crear(string nombre, Transform padre, Vector3 sitio, Material material)
        {
            var o = new GameObject(nombre);
            o.SetActive(false);
            o.transform.SetParent(padre, false);
            o.transform.localPosition = sitio;
            // El cono y el circulo emiten hacia su +Z.
            o.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var p = o.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule m = p.main;
            m.playOnAwake = false;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var r = o.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return p;
        }

        public static ParticleSystem Fuego(Transform padre, Vector3 sitio, Material material)
        {
            ParticleSystem p = Crear("Fuego", padre, sitio, material);
            ParticleSystem.MainModule m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            m.startSpeed = 0.05f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.16f, 0.38f, 1f, 0.85f), new Color(0.45f, 0.72f, 1f, 0.9f));
            m.maxParticles = 90;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = 260f;
            ParticleSystem.ShapeModule s = p.shape;
            s.shapeType = ParticleSystemShapeType.Circle;
            s.radius = 0.088f;
            s.radiusThickness = 0.12f;
            ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = 0f;
            v.y = 0.09f;
            v.z = 0f;
            ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            p.gameObject.SetActive(true);
            return p;
        }

        public static ParticleSystem Vapor(Transform padre, Vector3 sitio, Material material, bool olla)
        {
            ParticleSystem p = Crear("Vapor", padre, sitio, material);
            ParticleSystem.MainModule m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.startColor = new Color(1f, 1f, 1f, olla ? 0.16f : 0.18f);
            m.maxParticles = 60;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = olla ? 9f : 14f;
            ParticleSystem.ShapeModule s = p.shape;
            s.shapeType = ParticleSystemShapeType.Circle;
            s.radius = 0.09f;
            ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
            v.y = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            v.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
            p.gameObject.SetActive(true);
            return p;
        }
    }
}
