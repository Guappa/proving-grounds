using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // Particles are small solid meshes, never soft see-through sprites, which cost Quest overdraw. After unity-assets' ParticleKit.
    static class ParticleKit
    {
        // One burst each time a graph plays it.
        public static ParticleSystem Burst(Transform parent, string name, Mesh chip, Material look)
        {
            const int count = 16;
            var particles = Chips(parent, name, chip, look, 2 * count, 0.45f, false);
            particles.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            return particles;
        }

        // A steady flow from when a graph plays it until it stops it.
        public static ParticleSystem Stream(Transform parent, string name, Mesh chip, Material look, float perSecond)
        {
            const float longest = 0.6f;
            var particles = Chips(parent, name, chip, look, Mathf.CeilToInt(perSecond * longest) + 1, longest, true);
            var emission = particles.emission;
            emission.rateOverTime = perSecond;
            return particles;
        }

        // Pieces of something flat of this size, flying off its front; a graph emits them where it breaks.
        public static ParticleSystem Shatter(Transform parent, string name, Mesh shard, Material look, Vector3 size, int most)
        {
            var particles = Chips(parent, name, shard, look, most, 1.2f, false);
            var main = particles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
            main.gravityModifier = 1f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            shape.rotation = new Vector3(0f, 180f, 0f);
            shape.randomDirectionAmount = 0.3f;
            return particles;
        }

        static ParticleSystem Chips(Transform parent, string name, Mesh chip, Material look, int most, float longest, bool loop)
        {
            var particles = ExperimentParts.Child(parent, name, Vector3.zero).AddComponent<ParticleSystem>();
            particles.Stop();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = loop;
            main.duration = longest;
            main.maxParticles = most;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, longest);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            main.gravityModifier = 0.4f;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.04f;
            var shrink = particles.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0f)));
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = chip;
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }
    }
}
