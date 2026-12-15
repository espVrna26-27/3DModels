using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlocVFX
{
    public enum LayerRole
    {
        Tongue, Hearth, Ember, Glow, Plume, Veil, Steam,
        Flash, Jet, Drizzle, Splash, Mist
    }

    /// <summary>Una capa de partículas. Su padre BlocEffect lleva el reloj y la dinámica.</summary>
    [DisallowMultipleComponent, AddComponentMenu("Bloc VFX/Capa de partículas")]
    public sealed class BlocLayer : MonoBehaviour
    {
        public LayerRole role;
        public Material material;
        [Min(0)] public float rate = 10;
        [Min(0.01f)] public float size = 1;
        [Range(0, 1)] public float opacity = 1;
        [Range(1, 12000)] public int capacity = 128;
        public Color tint = Color.white;

        internal struct Mote
        {
            public Vector3 pos, vel, drift;
            public float age, life, width, angle, spin, phase, ceiling, advance;
            public int node;
            public uint seed;
        }

        internal Mote[] motes;
        ParticleSystem.Particle[] buffer;
        ParticleSystem systemRef;
        internal int count;
        internal float fraction;
        public int LiveCount => count;
        public ParticleSystem System => systemRef ? systemRef : GetComponent<ParticleSystem>();

        // El mismo método sirve para generar una copia con los sistemas guardados en el editor.
        public void Prepare()
        {
            if (!TryGetComponent(out systemRef)) systemRef = gameObject.AddComponent<ParticleSystem>();
            systemRef.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = systemRef.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = Mathf.Clamp(capacity, 1, 12000);
            main.startSize3D = true;
            main.gravityModifier = 0;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = systemRef.emission;
            emission.enabled = false;
            var shape = systemRef.shape;
            shape.enabled = false;
            var r = systemRef.GetComponent<ParticleSystemRenderer>();
            if (!r) r = gameObject.AddComponent<ParticleSystemRenderer>();
            bool stretch = role == LayerRole.Jet || role == LayerRole.Drizzle ||
                           role == LayerRole.Splash || role == LayerRole.Ember;
            r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.View;
            r.allowRoll = false;
            r.lengthScale = 1.0f;
            r.velocityScale = role == LayerRole.Jet ? 0.013f : role == LayerRole.Ember ? 0.018f : 0.005f;
            r.cameraVelocityScale = 0;
            r.minParticleSize = 0;
            r.maxParticleSize = 3;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = material;
            r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent,
                ParticleSystemVertexStream.StableRandomX
            });
        }

        internal void Init()
        {
            Prepare();
            int len = systemRef.main.maxParticles;
            motes = new Mote[len];
            buffer = new ParticleSystem.Particle[len];
            systemRef.Play(false);
            systemRef.Pause(false);
        }

        internal void ResetLayer()
        {
            count = 0;
            fraction = 0;
            if (systemRef) systemRef.Clear(false);
        }

        internal void Draw(int i, float width, float height, float alpha, float frame)
        {
            ref Mote p = ref motes[i];
            ref ParticleSystem.Particle s = ref buffer[i];
            s.position = p.pos;
            s.velocity = p.vel;
            s.startLifetime = 1.0f;
            s.remainingLifetime = Mathf.Clamp(1.0f - frame, .0001f, 1);
            s.randomSeed = p.seed;
            s.rotation = p.angle;
            s.startSize3D = new Vector3(width, height, width) * size;
            var c = tint;
            c.a = Mathf.Clamp01(c.a * opacity * alpha);
            s.startColor = c;
        }

        internal void Upload()
        {
            if (systemRef && isActiveAndEnabled) systemRef.SetParticles(buffer, count);
        }

        void OnDisable()
        {
            if (Application.isPlaying) ResetLayer();
        }
    }
}
